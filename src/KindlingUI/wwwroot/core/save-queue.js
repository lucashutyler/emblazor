const PAUSE = 1000;
const MAX_WAIT = 5000;
const GUARD_AGE = 30000;
const MAX_SET_BYTES = 900 * 1024;
const MAX_SET_OPERATIONS = 5000;

const encoder = new TextEncoder();

/**
 * Edits waiting to be saved, as change sets (ADR 0013). Edits join the newest open set until it is sent. A set is
 * frozen once sent, so a retry repeats exactly the same operations under the same number.
 */
export class SaveQueue {
    #sets = [];
    #sequence = 0;

    constructor(merge) {
        this.merge = merge;
    }

    get isEmpty() {
        return this.#sets.length === 0;
    }

    get sets() {
        return this.#sets;
    }

    /** When the oldest edit that isn't saved was made, or null. */
    get oldest() {
        return this.#sets[0]?.firstAt ?? null;
    }

    has(key) {
        return this.#sets.some(set => set.values.has(key));
    }

    /**
     * `units` are what the operations set, remembered as what the server will have once the set is saved.
     * `operations` stay together in one set. `guardFrom` puts them in a set of their own that the server applies only
     * where nothing has changed since that revision.
     */
    add(operations, { units = [], revision, urgent = false, guardFrom = null, now = Date.now() }) {
        const bytes = encoder.encode(JSON.stringify(operations)).length;
        let set = this.#sets.at(-1);
        if (!set || set.frozen || set.guard || guardFrom !== null || set.bytes + bytes > MAX_SET_BYTES || set.operations.length + operations.length > MAX_SET_OPERATIONS) {
            set = { operations: [], values: new Map(), bytes: 0, from: guardFrom ?? revision, guard: guardFrom !== null, firstAt: now, lastAt: now, urgent: false, frozen: false, waited: new Set(), done: [] };
            this.#sets.push(set);
        }
        for (const operation of operations) {
            if (operation.group !== undefined || !this.merge(set.operations, operation)) {
                set.operations.push(operation);
            }
        }
        for (const { key, value } of units) {
            set.values.set(key, value);
        }
        set.bytes += bytes;
        set.lastAt = now;
        set.urgent ||= urgent;
        return set;
    }

    /** Sends what is waiting without the batching pause. */
    hurry() {
        for (const set of this.#sets) {
            set.urgent = true;
        }
    }

    /** The set to send now, or null while there's a reason to wait. */
    next(now = Date.now()) {
        const set = this.#sets[0];
        if (!set) {
            return null;
        }
        const due = set.frozen || set.urgent || this.#sets.length > 1 || now - set.lastAt >= PAUSE || now - set.firstAt >= MAX_WAIT;
        if (!due) {
            return null;
        }
        if (!set.frozen) {
            set.frozen = true;
            set.sequence = ++this.#sequence;
            set.body = new Blob([JSON.stringify(set.operations)], { type: 'application/json' });
        }
        set.guard ||= now - set.firstAt > GUARD_AGE;
        return set;
    }

    settle(set) {
        this.#sets.splice(this.#sets.indexOf(set), 1);
    }
}
