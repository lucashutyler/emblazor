import { setFlag, slot } from '../core/dom.js';

/**
 * KChart: tooltips on hover and keyboard focus (one per bar or slice; every series at the hovered category on
 * line and area charts, with a crosshair), arrow-key navigation between marks, and legend entries that toggle
 * their series. The chart is complete without this; it only adds the hover layer.
 */
export function init(root) {
    const svg = root.querySelector('svg[data-k-plot]');
    const tooltip = root.querySelector('[data-k-chart-tooltip]');
    if (!svg || !tooltip) {
        return {};
    }
    const canvas = root.querySelector('[data-k-chart-canvas]');
    const crosshair = svg.querySelector('[data-k-crosshair]');
    const rowTemplate = tooltip.querySelector('template[data-k-chart-tooltip-row]');
    const type = root.dataset.kType;
    const columns = type === 'line' || type === 'area';
    const left = Number(svg.dataset.kLeft);
    const band = Number(svg.dataset.kBand);
    let active = [];
    let pointerInside = false;

    const visibleMarks = () => [...svg.querySelectorAll('[data-k-mark]')].filter(mark => !mark.closest('[data-state="hidden"]'));
    const indexOf = mark => ({ i: Number(mark.dataset.kI), s: Number(mark.dataset.kS) });
    const markAt = (i, s) => visibleMarks().find(mark => Number(mark.dataset.kI) === i && Number(mark.dataset.kS) === s);
    const groupFor = mark => (columns ? visibleMarks().filter(other => other.dataset.kI === mark.dataset.kI) : [mark]);

    function row(mark) {
        const element = rowTemplate.content.firstElementChild.cloneNode(true);
        slot(element, 'key').style.color = getComputedStyle(mark).color;
        slot(element, 'value').textContent = mark.dataset.kValue;
        slot(element, 'series').textContent = mark.closest('[data-k-title]')?.dataset.kTitle ?? '';
        return element;
    }

    function place(anchor) {
        const box = anchor.getBoundingClientRect();
        const area = canvas.getBoundingClientRect();
        const tip = tooltip.getBoundingClientRect();
        const gap = 8;
        let x = box.left + box.width / 2 - area.left - tip.width / 2;
        let y = box.top - area.top - tip.height - gap;
        if (y < 0) {
            // No room above a tall mark: sit beside its top rather than below it, over the axis labels and legend.
            y = box.top - area.top;
            x = box.right - area.left + gap;
            if (x + tip.width > area.width) {
                x = box.left - area.left - gap - tip.width;
            }
        }
        x = Math.min(Math.max(x, 0), Math.max(0, area.width - tip.width));
        y = Math.min(Math.max(y, 0), Math.max(0, area.height - tip.height));
        tooltip.style.transform = `translate(${Math.round(x)}px, ${Math.round(y)}px)`;
    }

    function show(mark) {
        const group = groupFor(mark);
        for (const other of active) {
            other.removeAttribute('data-active');
        }
        active = group;
        for (const other of group) {
            other.setAttribute('data-active', '');
        }
        slot(tooltip, 'label').textContent = mark.dataset.kCategory;
        slot(tooltip, 'rows').replaceChildren(...group.map(row));
        tooltip.hidden = false;
        if (crosshair) {
            crosshair.setAttribute('x1', mark.getAttribute('cx'));
            crosshair.setAttribute('x2', mark.getAttribute('cx'));
            setFlag(crosshair, 'hidden', false);
        }
        const highest = group.reduce((top, other) => (other.getBoundingClientRect().top < top.getBoundingClientRect().top ? other : top), mark);
        place(highest);
    }

    function hide() {
        for (const other of active) {
            other.removeAttribute('data-active');
        }
        active = [];
        tooltip.hidden = true;
        if (crosshair) {
            setFlag(crosshair, 'hidden', true);
        }
    }

    // ── Pointer: the whole category column is the hit target, not just the painted mark ──

    function markNear(event) {
        if (type === 'pie' || type === 'donut') {
            return event.target.closest?.('[data-k-mark]') ?? null;
        }
        const point = new DOMPoint(event.clientX, event.clientY).matrixTransform(svg.getScreenCTM().inverse());
        const category = Math.floor((point.x - left) / band);
        const candidates = visibleMarks().filter(mark => Number(mark.dataset.kI) === category);
        if (candidates.length === 0) {
            return null;
        }
        const distance = mark => {
            const box = mark.getBBox();
            return point.x < box.x ? box.x - point.x : point.x > box.x + box.width ? point.x - box.x - box.width : 0;
        };
        return candidates.reduce((best, mark) => (distance(mark) < distance(best) ? mark : best));
    }

    function onPointerMove(event) {
        pointerInside = true;
        const mark = markNear(event);
        if (mark) {
            show(mark);
        } else if (!svg.contains(document.activeElement)) {
            hide();
        }
    }

    function onPointerLeave() {
        pointerInside = false;
        if (!svg.contains(document.activeElement)) {
            hide();
        }
    }

    // ── Keyboard: one tab stop; arrows move between categories, and between series on bar and line charts ──

    function resetTabStop() {
        const marks = visibleMarks().sort((a, b) => indexOf(a).i - indexOf(b).i || indexOf(a).s - indexOf(b).s);
        const current = marks.find(mark => mark.tabIndex === 0) ?? marks[0];
        for (const mark of svg.querySelectorAll('[data-k-mark]')) {
            mark.tabIndex = mark === current ? 0 : -1;
        }
    }

    function focusMark(mark) {
        for (const other of svg.querySelectorAll('[data-k-mark][tabindex="0"]')) {
            other.tabIndex = -1;
        }
        mark.tabIndex = 0;
        mark.focus();
    }

    function onKeyDown(event) {
        const mark = event.target.closest?.('[data-k-mark]');
        if (!mark) {
            return;
        }
        const { i, s } = indexOf(mark);
        const marks = visibleMarks();
        const sameSeries = marks.filter(other => indexOf(other).s === s).map(other => indexOf(other).i).sort((a, b) => a - b);
        const sameCategory = marks.filter(other => indexOf(other).i === i).map(other => indexOf(other).s).sort((a, b) => a - b);
        const next = {
            ArrowRight: () => markAt(sameSeries.find(other => other > i) ?? i, s),
            ArrowLeft: () => markAt(sameSeries.findLast(other => other < i) ?? i, s),
            ArrowDown: () => markAt(i, sameCategory.find(other => other > s) ?? s),
            ArrowUp: () => markAt(i, sameCategory.findLast(other => other < s) ?? s),
            Home: () => markAt(sameSeries[0], s),
            End: () => markAt(sameSeries.at(-1), s),
            Escape: () => {
                hide();
                return null;
            },
        }[event.key];
        if (!next) {
            return;
        }
        event.preventDefault();
        const target = next();
        if (target && target !== mark) {
            focusMark(target);
        }
    }

    function onFocusIn(event) {
        const mark = event.target.closest?.('[data-k-mark]');
        if (mark) {
            show(mark);
        }
    }

    function onFocusOut(event) {
        if (!svg.contains(event.relatedTarget) && !pointerInside) {
            hide();
        }
    }

    // ── Legend: series entries become toggles ──

    const legendItems = [...root.querySelectorAll('[data-k-legend][data-k-toggles] [data-k-legend-item]')];

    function toggle(item) {
        const shown = item.getAttribute('aria-pressed') !== 'true';
        item.setAttribute('aria-pressed', String(shown));
        const series = svg.querySelector(`[data-k-series="${CSS.escape(item.dataset.kLegendItem)}"]`);
        if (shown) {
            series?.removeAttribute('data-state');
        } else {
            series?.setAttribute('data-state', 'hidden');
        }
        hide();
        resetTabStop();
    }

    function onLegendClick(event) {
        const item = event.target.closest('[data-k-legend-item]');
        if (item && legendItems.includes(item)) {
            toggle(item);
        }
    }

    function onLegendKeyDown(event) {
        const item = event.target.closest('[data-k-legend-item]');
        if (item && legendItems.includes(item) && (event.key === 'Enter' || event.key === ' ')) {
            event.preventDefault();
            toggle(item);
        }
    }

    for (const item of legendItems) {
        item.setAttribute('role', 'button');
        item.setAttribute('aria-pressed', 'true');
        item.tabIndex = 0;
    }
    resetTabStop();

    svg.addEventListener('pointermove', onPointerMove);
    svg.addEventListener('pointerleave', onPointerLeave);
    svg.addEventListener('keydown', onKeyDown);
    svg.addEventListener('focusin', onFocusIn);
    svg.addEventListener('focusout', onFocusOut);
    root.addEventListener('click', onLegendClick);
    root.addEventListener('keydown', onLegendKeyDown);
    return {
        dispose() {
            svg.removeEventListener('pointermove', onPointerMove);
            svg.removeEventListener('pointerleave', onPointerLeave);
            svg.removeEventListener('keydown', onKeyDown);
            svg.removeEventListener('focusin', onFocusIn);
            svg.removeEventListener('focusout', onFocusOut);
            root.removeEventListener('click', onLegendClick);
            root.removeEventListener('keydown', onLegendKeyDown);
        },
    };
}
