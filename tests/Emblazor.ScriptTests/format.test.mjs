import assert from 'node:assert/strict';
import { test } from 'node:test';
import { fill, localeOrDefault, validationText } from '../../src/Emblazor/wwwroot/core/format.js';

const strings = {
    culture: 'de-DE',
    required: 'Pflichtfeld',
    invalidValue: 'Ungültig.',
    minimumValue: 'Mindestens {0}.',
    maximumValue: 'Höchstens {0}.',
    stepValue: 'In Schritten von {0}.',
    earliestValue: 'Frühestens {0}.',
    latestValue: 'Spätestens {0}.',
    tooShort: 'Mindestens {0} Zeichen.',
    tooLong: 'Höchstens {0} Zeichen.',
};

const invalid = (validity, control = {}) => validationText({ type: 'text', validationMessage: 'from the browser', ...control, validity: { valid: false, ...validity } }, strings);

test('plain placeholders are inserted as they are and N placeholders follow the culture', () => {
    assert.equal(fill('{0} of {1} rows', 'de-DE', 1000, 25000), '1000 of 25000 rows');
    assert.equal(fill('{0:N0} of {1:N2}', 'de-DE', 1234567, 1.5), '1.234.567 of 1,50');
    assert.equal(fill('{0} and {1}', 'de-DE', 'one'), 'one and {1}');
});

test('a tag Intl would reject falls back to the default locale', () => {
    assert.equal(localeOrDefault('not a tag'), undefined);
    assert.equal(localeOrDefault(''), undefined);
    assert.equal(localeOrDefault('de-de'), 'de-DE');
});

test('validation messages come from the app strings, with bounds in its culture', () => {
    assert.equal(invalid({ valueMissing: true }), 'Pflichtfeld');
    assert.equal(invalid({ rangeUnderflow: true }, { type: 'number', min: '1.5' }), 'Mindestens 1,5.');
    assert.equal(invalid({ rangeOverflow: true }, { type: 'date', max: '2026-03-05' }), 'Spätestens 5.3.2026.');
    assert.equal(invalid({ stepMismatch: true }, { type: 'number', step: '0.25' }), 'In Schritten von 0,25.');
    assert.equal(invalid({ stepMismatch: true }, { type: 'time' }), 'Ungültig.');
    assert.equal(invalid({ tooShort: true }, { minLength: 3 }), 'Mindestens 3 Zeichen.');
    assert.equal(invalid({ typeMismatch: true }, { type: 'email' }), 'Ungültig.');
    assert.equal(invalid({ patternMismatch: true }, { title: 'AA-99' }), 'Ungültig. AA-99');
});

test('a message the app set itself is kept', () => {
    assert.equal(invalid({ customError: true }), 'from the browser');
});
