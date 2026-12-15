import { Engine } from './engine.js';

// Runs the formula engine off the main thread, so a large recalculation doesn't hold up typing or scrolling.
let engine;
let scheduled = false;
let edited = false;

const handlers = {
    open({ sheets }) {
        engine = new Engine(sheets, {
            need: (sheet, from, to) => postMessage({ type: 'need', sheet, from, to }),
            total: request => postMessage({ type: 'total', ...request }),
        });
    },
    adopt: ({ sheets }) => engine.model.adopt(sheets),
    remember: ({ sheet, positions }) => engine.model.sheet(sheet)?.remember(positions),
    place: ({ sheet, top, rows, viewed, rowCount }) => engine.place(sheet, top, rows, viewed, rowCount),
    write: ({ units }) => engine.write(units),
    apply: ({ op }) => engine.apply(op),
    total: ({ key, total }) => engine.setTotal(key, total),
};

onmessage = ({ data }) => {
    handlers[data.type](data);
    edited ||= data.edited === true;
    if (!scheduled) {
        scheduled = true;
        setTimeout(recalculate);
    }
};

function recalculate() {
    scheduled = false;
    const results = engine.recalculate();
    postMessage({ type: 'results', results, edited, waiting: engine.waiting.size });
    edited = engine.waiting.size > 0 && edited;
}
