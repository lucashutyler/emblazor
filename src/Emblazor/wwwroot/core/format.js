/**
 * Fills a .NET composite format string as far as built-in text needs: `{0}` as it is, and `{0:N0}` grouped and rounded
 * the way the culture writes it.
 */
export function fill(template, culture, ...values) {
    return template.replace(/\{(\d+)(?::[Nn](\d*))?\}/g, (match, index, digits) => {
        const value = values[Number(index)];
        if (value === undefined) {
            return match;
        }
        if (digits === undefined) {
            return String(value);
        }
        const places = digits === '' ? 2 : Number(digits);
        return new Intl.NumberFormat(localeOrDefault(culture), { minimumFractionDigits: places, maximumFractionDigits: places }).format(value);
    });
}

/** A culture or language tag `Intl` accepts, or undefined (the browser's) for one it would throw on. */
export function localeOrDefault(tag) {
    if (!tag) {
        return undefined;
    }
    try {
        return Intl.getCanonicalLocales(tag)[0];
    } catch {
        return undefined;
    }
}

const DATE = { year: 'numeric', month: 'numeric', day: 'numeric' };
const TIME = { hour: 'numeric', minute: '2-digit' };
const TEMPORAL = {
    date: ['T00:00Z', DATE],
    'datetime-local': ['Z', { ...DATE, ...TIME }],
    time: ['Z', TIME],
};

function bound(type, value, culture) {
    const locale = localeOrDefault(culture);
    const temporal = TEMPORAL[type];
    if (!temporal) {
        return new Intl.NumberFormat(locale, { useGrouping: false, maximumFractionDigits: 20 }).format(Number(value));
    }
    const [suffix, options] = temporal;
    const date = new Date(type === 'time' ? `1970-01-01T${value}${suffix}` : value + suffix);
    return Number.isNaN(date.getTime()) ? value : new Intl.DateTimeFormat(locale, { ...options, timeZone: 'UTC' }).format(date);
}

/**
 * Why a control's value is invalid, in the app's language rather than the browser's. A message the app set with
 * `setCustomValidity` is left as it is.
 */
export function validationText(control, strings) {
    const { validity, type } = control;
    if (validity.valid || validity.customError) {
        return control.validationMessage;
    }
    const temporal = type in TEMPORAL;
    const say = (template, value) => fill(template, strings.culture, value);
    if (validity.valueMissing) {
        return strings.required;
    }
    if (validity.tooShort) {
        return say(strings.tooShort, control.minLength);
    }
    if (validity.tooLong) {
        return say(strings.tooLong, control.maxLength);
    }
    if (validity.rangeUnderflow) {
        return say(temporal ? strings.earliestValue : strings.minimumValue, bound(type, control.min, strings.culture));
    }
    if (validity.rangeOverflow) {
        return say(temporal ? strings.latestValue : strings.maximumValue, bound(type, control.max, strings.culture));
    }
    if (validity.stepMismatch && !temporal) {
        return say(strings.stepValue, bound(type, control.step || '1', strings.culture));
    }
    return validity.patternMismatch && control.title ? `${strings.invalidValue} ${control.title}` : strings.invalidValue;
}
