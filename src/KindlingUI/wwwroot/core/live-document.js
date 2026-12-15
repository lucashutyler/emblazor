import { sendAction } from './action.js';
import { chunk } from './chunk.js';
import { confirmAction } from './confirm.js';
import { SaveQueue } from './save-queue.js';

const TICK = 250;
const SYNC_EVERY = 5000;
const SYNC_TIMEOUT = 5000;
const SAVE_TIMEOUT = 10000;
const MAX_UNSAVED = 15000;
const SLEEP_GAP = 10000;
const MAX_BACKOFF = 30000;
const CHECK_OUT_DELAY = 500;
const LEASE = 45000;
const RENEW_EVERY = 15000;
const IDLE_LIMIT = 60000;
const KEEPALIVE_LIMIT = 60000;
const LEAVE_WAIT = 1500;
const MAX_UNDO = 200;
const JOIN_WITHIN = 2000;
const MAX_PART_LENGTH = 250000;
const MAX_PART_OPERATIONS = 5000;
const RELOAD_WAIT = 1000;

/**
 * Keeps one document saved and in step with other tabs (ADR 0013). The tool owns the model and the DOM; this owns what
 * has been sent, what the server has, who is editing what, and when editing has to stop.
 *
 * Everything that can be overwritten is a unit: a key (a cell, a block, an element) with a value. The tool translates
 * between units and operations:
 *
 * - `read(key)`, `write(key, value)`: the model's value for a unit.
 * - `explode(op)`: the units an operation sets, as `[{ key, value, item }]`, or null when it's structural.
 * - `implode(units)`: operations that set those units.
 * - `apply(op)`: changes the model, for the tool's own, undone and other people's structural operations.
 * - `invert(op)`: the operations that undo a structural one, read before it is applied.
 * - `merge(operations, op)`: folds an operation into a waiting set, returning true when it did.
 * - `removes(op)`: for an operation that takes units away, a function telling whether a key is one of them, or null.
 * - `checkOut(target)`, `checkIn(target)`, `targetOf(op)`: those operations for a target, and back.
 * - `reload()`: reads the stored version again. Resolves to false when that has to be tried again. `changed()`: the model changed, draw it.
 * - `state(name, message)`, `editable(on)`, `checkouts()`, `taken(target, by)`, `lost(items)`, `refused(message)`.
 */
export class LiveDocument {
    #queue;
    #tool;
    #form;
    #fields;
    #url = location.href;
    #reloading = false;
    #busy = false;
    #timer = null;
    #stored = new Map();
    #ownRevisions = new Map();
    #foreign = new Map();
    #clock = 0;
    #mine = new Map();
    #group = 0;
    #failures = 0;
    #syncFailures = 0;
    #retryAt = 0;
    #lastSync;
    #lastSave = 0;
    #lastTick;
    #lastSaveFailed = false;
    #needsSync = false;
    #needsReload = false;
    #stopped = false;
    #locked = false;
    #message = null;
    #state = null;
    #wasEditable = null;
    #undo = [];
    #redo = [];
    #waiters = [];
    #leaving = false;
    #mayLeave = false;
    #abort = new AbortController();

    constructor({ form, documentId, revision, readOnly, preview, strings, tool }) {
        this.#form = form;
        this.#tool = tool;
        this.client = randomId();
        // By the time the last save goes out, enhanced navigation may have made this form into one of the next page's.
        this.#fields = { _handler: new FormData(form).get('_handler'), 'k.doc': documentId, 'k.client': this.client };
        this.revision = revision;
        this.readOnly = readOnly;
        this.preview = preview;
        this.strings = strings;
        this.others = new Map();
        /** How many of this tab's edits the server has turned down. */
        this.lostCount = 0;
        this.#queue = new SaveQueue(tool.merge);
        this.#lastSync = this.#lastTick = Date.now();

        const { signal } = this.#abort;
        if (!preview) {
            this.#timer = setInterval(() => this.#tick(), TICK);
            document.addEventListener('visibilitychange', () => this.#onVisibility(), { signal });
            addEventListener('online', () => this.#retryNow(), { signal });
            addEventListener('beforeunload', event => this.isSaved || this.#mayLeave || event.preventDefault(), { signal });
            addEventListener('pagehide', () => this.#sendLast(), { signal });
            document.addEventListener('click', event => this.#onLinkClick(event), { signal, capture: true });
        }
        this.#report();
    }

    get isSaved() {
        return this.#queue.isEmpty || this.preview;
    }

    get isEditable() {
        return !this.readOnly && !this.#locked && !this.#stopped && !this.#needsSync;
    }

    get canUndo() {
        return this.#undo.length > 0;
    }

    get canRedo() {
        return this.#redo.length > 0;
    }

    newGroup() {
        return ++this.#group;
    }

    /**
     * Applies operations to the model and queues them. With `group`, the server applies all of them or none.
     * `guardFrom` is for an edit whose check-out ran out while it was open. Edits in quick succession with the same
     * `join` are undone together.
     */
    edit(operations, { group = false, undoable = true, urgent = false, guardFrom = null, apply = true, join = null } = {}) {
        if (operations.length === 0 || !this.isEditable) {
            return false;
        }
        // More than one change set can hold is sent as several, and then it can't apply whole or not at all.
        const parts = split(operations);
        group &&= parts.length === 1;
        const inverse = [];
        const units = this.#perform(operations, inverse, apply);
        const last = this.#undo.at(-1);
        const now = Date.now();
        if (undoable && join !== null && last?.join === join && now - last.at < JOIN_WITHIN) {
            last.at = now;
            this.#redo = [];
        } else if (undoable) {
            this.#undo.push({ operations: inverse, group, clock: this.#clock, join, at: now });
            this.#redo = [];
            if (this.#undo.length > MAX_UNDO) {
                this.#undo.shift();
            }
        }
        this.#enqueueParts(parts, units, { group, urgent, guardFrom });
        return true;
    }

    /** Whether the server can be asked to apply these operations all or not at all. */
    fitsOneSet(operations) {
        return split(operations).length === 1;
    }

    undo() {
        return this.#revert(this.#undo, this.#redo);
    }

    redo() {
        return this.#revert(this.#redo, this.#undo);
    }

    /** Whether something has been saved over this unit since `clock`, as given by `now()`. */
    changedSince(key, clock) {
        return (this.#foreign.get(key) ?? 0) > clock;
    }

    now() {
        return this.#clock;
    }

    /** For a unit just read from the server: what to show, which is the tab's own value while that isn't saved. */
    settleRead(key, value) {
        const stored = this.#stored.get(key);
        if (!stored) {
            return value;
        }
        stored.value = value;
        stored.revision = this.revision;
        return this.#tool.read(key);
    }

    hasUnsaved(key) {
        return this.#stored.has(key);
    }

    get hasUnsavedStructure() {
        return this.#queue.sets.some(set => set.operations.some(op => this.#isStructural(op)));
    }

    /**
     * Reserves a target while it's being edited. Within the first half second nothing is sent, so a value typed and
     * committed at once costs no extra request.
     */
    checkOut(target, { delay = CHECK_OUT_DELAY } = {}) {
        const now = Date.now();
        const held = this.#mine.get(target);
        if (held) {
            held.lastKey = now;
            return;
        }
        this.#mine.set(target, { opened: now, from: this.revision, lastKey: now, sentAt: null, confirmed: false, delay });
        if (delay === 0) {
            this.#sendCheckOuts(now);
        }
    }

    /** Keeps a check-out alive: call it on every keystroke. */
    touch(target) {
        const held = this.#mine.get(target);
        if (held) {
            held.lastKey = Date.now();
        }
    }

    /** Whether another tab can have taken the target since it was opened here. */
    hasLapsed(target) {
        const held = this.#mine.get(target);
        return held !== undefined && held.sentAt !== null && Date.now() - held.sentAt > LEASE;
    }

    openedAt(target) {
        return this.#mine.get(target)?.from ?? null;
    }

    /** Gives a target back. Returns the operation when the caller should send it with its edit, or null. */
    checkIn(target, { send = true } = {}) {
        const held = this.#mine.get(target);
        this.#mine.delete(target);
        if (!held || held.sentAt === null || this.preview) {
            return null;
        }
        const operation = this.#tool.checkIn(target);
        if (send) {
            this.#enqueue([operation], [], { urgent: true });
        }
        return operation;
    }

    /** Checks several targets out and waits for the answer. Resolves to the ones somebody else has. */
    async checkOutAll(targets) {
        const missing = targets.filter(target => !this.#mine.get(target)?.confirmed);
        if (missing.length === 0 || this.preview) {
            return [];
        }
        for (const target of missing) {
            this.checkOut(target, { delay: Infinity });
            this.#mine.get(target).sentAt = Date.now();
        }
        const answers = await Promise.all(chunk(missing, MAX_PART_OPERATIONS).map(async part => {
            const set = this.#enqueue(part.map(target => this.#tool.checkOut(target)), [], { urgent: true, group: part.length > 1 });
            part.forEach(target => set.waited.add(target));
            return { part, dropped: await new Promise(resolve => set.done.push(resolve)) };
        }));
        if (answers.some(({ dropped }) => dropped === null)) {
            return missing;
        }
        if (answers.every(({ dropped }) => dropped.length === 0)) {
            return [];
        }
        for (const { part, dropped } of answers) {
            part.forEach(target => dropped.length > 0 ? this.#mine.delete(target) : this.checkIn(target));
        }
        const taken = missing.filter(target => this.others.has(target));
        return taken.length > 0 ? taken : missing;
    }

    /** Saves what is waiting now. Resolves to whether everything is saved. */
    async flush(wait = SAVE_TIMEOUT) {
        this.#queue.hurry();
        this.#pump();
        if (this.isSaved) {
            return true;
        }
        return new Promise(resolve => {
            const timer = setTimeout(() => resolve(this.isSaved), wait);
            this.#waiters.push(() => {
                clearTimeout(timer);
                resolve(true);
            });
        });
    }

    /**
     * Posts one of the tool's own reads. Its answer also syncs, so what it returns belongs to a known revision; an
     * answer older than what the tab has already applied is asked for again.
     */
    async request(action, fields, { signal, timeout = SAVE_TIMEOUT } = {}) {
        for (let attempt = 0; attempt < 3; attempt++) {
            const result = await this.#send({ 'k.action': action, 'k.since': this.revision, ...fields }, { signal, timeout });
            if (!result.ok || typeof result.data?.revision !== 'number') {
                return null;
            }
            if (result.data.revision >= this.revision) {
                this.#receive(result.data, null);
                return result.data;
            }
        }
        return null;
    }

    /** Reads the stored version again, for as long as it takes. */
    async reload() {
        if (this.#reloading) {
            this.#needsReload = true;
            return;
        }
        this.#reloading = true;
        this.#needsReload = false;
        for (let wait = RELOAD_WAIT; !this.#abort.signal.aborted && !this.#stopped && await this.#tool.reload() === false; wait = Math.min(wait * 2, MAX_BACKOFF)) {
            await new Promise(resolve => setTimeout(resolve, wait));
        }
        this.#reloading = false;
        if (this.#needsReload && !this.hasUnsavedStructure) {
            await this.reload();
        }
    }

    dispose() {
        this.#sendLast();
        clearInterval(this.#timer);
        this.#abort.abort();
    }

    #isStructural(op) {
        return op.op !== 'checkout' && op.op !== 'checkin' && op.op !== 'results' && this.#tool.explode(op) === null;
    }

    #perform(operations, inverse, apply = true) {
        const changed = [];
        for (const op of operations) {
            const units = this.#tool.explode(op);
            if (units === null) {
                if (op.op !== 'results') {
                    inverse.unshift(...this.#tool.invert(op));
                }
                this.#tool.apply(op);
                continue;
            }
            const before = units.map(({ key }) => ({ key, value: this.#tool.read(key) }));
            inverse.unshift(...this.#tool.implode(before));
            changed.push(...units);
            units.forEach(({ key, value }, i) => {
                if (!this.#stored.has(key)) {
                    this.#stored.set(key, { value: before[i].value, revision: 0 });
                }
                if (apply) {
                    this.#tool.write(key, value);
                }
            });
        }
        return changed;
    }

    #enqueueParts(parts, units, options) {
        for (const part of parts) {
            this.#enqueue(part, parts.length === 1 ? units : part.flatMap(op => this.#tool.explode(op) ?? []), options);
        }
    }

    #enqueue(operations, units, { group = false, urgent = false, guardFrom = null }) {
        if (this.preview) {
            this.#stored.clear();
            void sendAction(this.#form, {}, { optimistic: true });
            return { done: [], waited: new Set() };
        }
        const number = group ? this.newGroup() : undefined;
        const set = this.#queue.add(group ? operations.map(op => ({ ...op, group: number })) : operations, { units, revision: this.revision, urgent, guardFrom });
        this.#report();
        if (urgent) {
            queueMicrotask(() => this.#pump());
        }
        return set;
    }

    #revert(from, to) {
        if (!this.isEditable) {
            return null;
        }
        const step = from.pop();
        if (!step) {
            return null;
        }
        let skipped = 0;
        const operations = step.operations.flatMap(op => {
            const units = this.#tool.explode(op);
            if (units === null) {
                const removes = this.#tool.removes(op);
                const taken = removes !== null && [...this.#foreign].some(([key, clock]) => clock > step.clock && removes(key));
                skipped += taken ? 1 : 0;
                return taken ? [] : [op];
            }
            const kept = units.filter(({ key }) => !this.changedSince(key, step.clock));
            skipped += units.length - kept.length;
            return kept.length === units.length ? [op] : this.#tool.implode(kept);
        });
        if (operations.length > 0) {
            const inverse = [];
            const units = this.#perform(operations, inverse);
            const parts = split(operations);
            const group = step.group && parts.length === 1;
            to.push({ operations: inverse, group, clock: this.#clock });
            this.#enqueueParts(parts, units, { group });
            this.#tool.changed();
        }
        return { operations, skipped };
    }

    #tick() {
        const now = Date.now();
        const slept = now - this.#lastTick > SLEEP_GAP && !document.hidden;
        this.#lastTick = now;
        if (this.#stopped) {
            return;
        }
        if (slept) {
            this.#needsSync = true;
            this.#retryAt = 0;
        }
        if (!this.#locked && !this.#queue.isEmpty && now - Math.max(this.#queue.oldest, this.#lastSave) > MAX_UNSAVED) {
            this.#locked = true;
        }
        this.#sendCheckOuts(now);
        this.#report();
        this.#pump();
    }

    #sendCheckOuts(now) {
        if (document.hidden || !this.isEditable || this.#failures > 0) {
            return;
        }
        const due = [...this.#mine].filter(([, held]) => held.sentAt === null
            ? now - held.opened >= held.delay
            : now - held.sentAt >= RENEW_EVERY && now - held.sentAt <= LEASE && now - held.lastKey < IDLE_LIMIT);
        if (due.length === 0 || this.preview) {
            return;
        }
        for (const [, held] of due) {
            held.sentAt = now;
        }
        this.#enqueue(due.map(([target]) => this.#tool.checkOut(target)), [], { urgent: true });
    }

    async #pump() {
        if (this.#busy || this.#stopped || this.preview) {
            return;
        }
        const now = Date.now();
        if (now < this.#retryAt) {
            return;
        }
        // After a failure a sync goes first: it finds out cheaply whether the server is back, and brings what an old
        // edit has to be compared with. A server that answers syncs but fails saves still gets its saves retried.
        const probe = this.#needsSync || this.#locked || this.#syncFailures > 0 || this.#lastSaveFailed;
        const set = probe ? null : this.#queue.next(now);
        const syncDue = probe || (!document.hidden && now - this.#lastSync >= SYNC_EVERY);
        if (!set && !syncDue) {
            return;
        }
        this.#busy = true;
        try {
            if (set) {
                await this.#save(set);
            } else {
                await this.#sync();
            }
        } finally {
            this.#busy = false;
            this.#report();
        }
        if (this.#needsReload && !this.hasUnsavedStructure) {
            await this.reload();
        }
        if (this.#failures === 0 || this.#retryAt === 0) {
            this.#pump();
        }
    }

    async #save(set) {
        this.#report();
        const result = await this.#send(
            { 'k.action': 'save', 'k.seq': set.sequence, 'k.since': this.revision, 'k.from': set.from, ...(set.guard ? { 'k.guard': '1' } : {}) },
            { timeout: SAVE_TIMEOUT, files: [['k.ops', set.body]] });
        if (!this.#check(result)) {
            this.#lastSaveFailed = true;
            return;
        }
        this.#lastSave = Date.now();
        this.#lastSaveFailed = false;
        this.#succeed();
        this.#receive(result.data, set);
    }

    async #sync() {
        const result = await this.#send({ 'k.action': 'sync', 'k.since': this.revision }, { timeout: SYNC_TIMEOUT });
        if (!this.#check(result)) {
            this.#syncFailures++;
            this.#locked ||= this.#syncFailures >= 2;
            return;
        }
        this.#needsSync = false;
        this.#succeed();
        this.#receive(result.data, null);

        // Only a save that gets through says that saves work again.
        const set = this.#locked || this.#lastSaveFailed ? this.#queue.next() : null;
        if (set) {
            await this.#save(set);
        }
    }

    #send(fields, options) {
        return sendAction(this.#form, { ...this.#fields, ...fields }, { quiet: true, followRedirect: false, recoverToken: true, url: this.#url, ...options });
    }

    #check(result) {
        if (result.ok && typeof result.data?.revision === 'number') {
            return true;
        }
        if (result.status >= 400 && result.status < 500 && !['antiforgery', 'redirected'].includes(result.code)) {
            this.#stopped = true;
            this.#message = result.error ?? this.strings.refused;
            this.#queue.sets.forEach(set => set.done.forEach(resolve => resolve(null)));
            this.#tool.refused(this.#message);
            return false;
        }
        this.#message = result.code === 'redirected' ? this.strings.signedOut : null;
        this.#failures++;
        this.#retryAt = this.#failures === 1 ? 0 : Date.now() + Math.min(1000 * 2 ** (this.#failures - 2), MAX_BACKOFF);
        return false;
    }

    #succeed() {
        this.#syncFailures = 0;
        this.#lastSync = Date.now();
        if (this.#lastSaveFailed) {
            return;
        }
        this.#failures = 0;
        this.#retryAt = 0;
        this.#message = null;
    }

    #receive(data, set) {
        let structural = false;
        if (set) {
            structural = set.operations.some(op => this.#isStructural(op));
            this.#acknowledge(set, data);
        }
        if (data.reload) {
            this.#needsReload = true;
        }
        const hadUnsavedStructure = structural || this.hasUnsavedStructure;
        let changed = false;
        for (const change of data.changes ?? []) {
            if (change.revision <= this.revision) {
                continue;
            }
            changed = true;
            this.#clock++;
            if (change.touched) {
                this.#needsReload = true;
                continue;
            }
            for (const op of change.ops) {
                this.#applyForeign(op, change.revision, hadUnsavedStructure);
            }
        }
        this.revision = Math.max(this.revision, data.revision);
        this.#receiveCheckOuts(data.checkouts ?? []);
        if (set && this.#queue.isEmpty) {
            this.#locked = false;
            this.#waiters.splice(0).forEach(resolve => resolve());
        } else if (!set && this.#queue.isEmpty) {
            this.#locked = false;
        }
        if (changed || set) {
            this.#tool.changed();
        }
        if (this.#needsReload && !this.#busy && !this.hasUnsavedStructure) {
            void this.reload();
        }
    }

    #applyForeign(op, revision, hadUnsavedStructure) {
        const units = op.op === 'results' ? null : this.#tool.explode(op);
        if (units === null) {
            // Both sides changed the order of things, and each has applied them in a different order.
            this.#needsReload ||= hadUnsavedStructure && this.#isStructural(op);
            this.#tool.apply(op, { foreign: true });
            return;
        }
        for (const { key, value } of units) {
            this.#foreign.set(key, this.#clock);
            const stored = this.#stored.get(key);
            if (stored) {
                stored.value = value;
                stored.revision = revision;
            } else if ((this.#ownRevisions.get(key) ?? 0) < revision) {
                this.#tool.write(key, value);
            }
        }
    }

    #acknowledge(set, data) {
        this.#queue.settle(set);
        const lost = [];
        const lostKeys = new Set();
        for (const { op: index, items, why } of data.dropped ?? []) {
            const op = set.operations[index];
            if (op.op === 'checkout') {
                lost.checkOuts = [...(lost.checkOuts ?? []), op];
                continue;
            }
            const units = this.#tool.explode(op);
            if (units === null) {
                this.#needsReload = true;
                lost.push({ op, why });
                continue;
            }
            for (const unit of units) {
                if (!items || items.includes(unit.item)) {
                    lostKeys.add(unit.key);
                    lost.push({ ...unit, why });
                }
            }
        }

        const saved = data.saved ?? data.revision;
        for (const [key, value] of set.values) {
            const stored = this.#stored.get(key);
            if (!stored) {
                continue;
            }
            const isLost = lostKeys.has(key);
            if (!isLost) {
                this.#ownRevisions.set(key, saved);
            }
            if (this.#queue.has(key)) {
                if (!isLost && stored.revision < saved) {
                    stored.value = value;
                    stored.revision = saved;
                }
                continue;
            }
            this.#stored.delete(key);
            if (isLost || stored.revision > saved) {
                this.#tool.write(key, stored.value);
            }
        }

        for (const op of set.operations) {
            if (op.op === 'checkout' && !lost.checkOuts?.includes(op)) {
                const held = this.#mine.get(this.#tool.targetOf(op));
                if (held) {
                    held.confirmed = true;
                }
            }
        }
        this.#receiveCheckOuts(data.checkouts ?? []);
        for (const target of (lost.checkOuts ?? []).map(op => this.#tool.targetOf(op)).filter(target => !set.waited.has(target))) {
            this.#mine.delete(target);
            this.#tool.taken(target, this.others.get(target) ?? null);
        }
        set.done.forEach(resolve => resolve((lost.checkOuts ?? []).filter(op => set.waited.has(this.#tool.targetOf(op)))));
        if (lost.length > 0) {
            this.lostCount += lost.length;
            this.#tool.lost(lost);
        }
    }

    #receiveCheckOuts(checkouts) {
        const others = new Map(checkouts.filter(c => !c.mine).map(c => [c.target, c.by ?? this.strings.someone]));
        const same = others.size === this.others.size && [...others].every(([target, by]) => this.others.get(target) === by);
        this.others = others;
        if (!same) {
            this.#tool.checkouts();
        }
    }

    #report() {
        const state = this.#stopped || this.#locked ? 'disconnected'
            : this.#failures > 0 ? 'retrying'
            : this.isSaved ? 'saved'
            : this.#busy && this.#queue.sets[0].frozen ? 'saving'
            : 'unsaved';
        const key = `${state} ${this.#message ?? ''}`;
        if (key !== this.#state) {
            this.#state = key;
            this.#tool.state(state, this.#message);
        }
        if (this.isEditable !== this.#wasEditable) {
            this.#wasEditable = this.isEditable;
            this.#tool.editable(this.isEditable);
        }
    }

    #onVisibility() {
        if (document.hidden) {
            this.#queue.hurry();
        } else {
            // Back within a heartbeat, the tab is no further behind than a visible one.
            this.#needsSync ||= Date.now() - this.#lastSync >= SYNC_EVERY;
            this.#lastTick = Date.now();
            this.#retryAt = 0;
            this.#leaving = false;
        }
        this.#report();
        this.#pump();
    }

    #retryNow() {
        this.#retryAt = 0;
        this.#pump();
    }

    // Browsers cap what a page can send while it goes away, and a set behind one in flight can't overtake it.
    #sendLast() {
        if (this.#busy || this.#stopped || this.preview || this.#leaving) {
            return;
        }
        for (const target of [...this.#mine.keys()]) {
            this.checkIn(target);
        }
        this.#queue.hurry();
        const set = this.#queue.next();
        if (set && set.body.size < KEEPALIVE_LIMIT) {
            this.#leaving = true;
            void this.#send(
                { 'k.action': 'save', 'k.seq': set.sequence, 'k.since': this.revision, 'k.from': set.from, ...(set.guard ? { 'k.guard': '1' } : {}) },
                { files: [['k.ops', set.body]], keepalive: true });
        }
    }

    async #onLinkClick(event) {
        const link = event.target.closest?.('a[href]');
        const leaves = link && event.button === 0 && !event.defaultPrevented && !event.ctrlKey && !event.metaKey && !event.shiftKey && !event.altKey
            && (!link.target || link.target === '_self') && !link.hasAttribute('download') && link.href.split('#')[0] !== location.href.split('#')[0] && !link.isContentEditable;
        if (!leaves || this.isSaved || this.#mayLeave) {
            return;
        }
        event.preventDefault();
        event.stopPropagation();
        if (await this.flush(LEAVE_WAIT) || await confirmAction({ title: this.strings.leaveTitle, message: this.strings.leaveMessage, danger: true })) {
            this.#mayLeave = true;
            link.click();
        }
    }
}

/** Divides operations into what one change set can hold, and those that list many cells with them. */
function split(operations) {
    const parts = [[]];
    let length = 0;
    for (const { operation, own } of operations.flatMap(divide)) {
        if (length > 0 && (length + own > MAX_PART_LENGTH || parts.at(-1).length === MAX_PART_OPERATIONS)) {
            parts.push([]);
            length = 0;
        }
        parts.at(-1).push(operation);
        length += own;
    }
    return parts;
}

function divide(operation) {
    const own = JSON.stringify(operation).length;
    if (own <= MAX_PART_LENGTH || !(operation.cells?.length > 1)) {
        return [{ operation, own }];
    }
    const half = Math.ceil(operation.cells.length / 2);
    return chunk(operation.cells, half).flatMap(cells => divide({ ...operation, cells }));
}

export function randomId(length = 10) {
    const alphabet = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789';
    return Array.from(crypto.getRandomValues(new Uint8Array(length)), byte => alphabet[byte % alphabet.length]).join('');
}
