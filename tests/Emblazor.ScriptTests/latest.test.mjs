import assert from 'node:assert/strict';
import test from 'node:test';
import { latestWins } from '../../src/Emblazor/wwwroot/core/latest.js';

test('saves run one at a time and only the newest of those waiting', async () => {
    const queue = latestWins();
    const ran = [];
    let release;
    const first = queue(async superseded => {
        await new Promise(resolve => { release = resolve; });
        ran.push(['first', superseded()]);
    });
    await Promise.resolve();
    queue(async () => ran.push(['skipped']));
    const last = queue(async superseded => ran.push(['last', superseded()]));

    release();
    await Promise.all([first, last]);

    assert.deepEqual(ran, [['first', true], ['last', false]]);
});

test('a save that throws does not stop the ones after it', async context => {
    context.mock.method(console, 'error', () => {});
    const queue = latestWins();
    let ran = false;

    await queue(async () => { throw new Error('lost'); });
    await queue(async () => { ran = true; });

    assert.ok(ran);
});
