// Parses and evaluates stored formulas (see references.js). It knows nothing about sheets: `env` answers for cells.

export class FormulaError {
    constructor(code) {
        this.code = code;
    }
}

export const ERRORS = Object.fromEntries(['#DIV/0!', '#N/A', '#NAME?', '#NUM!', '#REF!', '#VALUE!', '#CYCLE!', '#LIMIT!', '#ERROR!'].map(code => [code, new FormulaError(code)]));

const TOKEN = /\s+|("(?:[^"]|"")*")|(\d+\.?\d*(?:[eE][+-]?\d+)?|\.\d+(?:[eE][+-]?\d+)?)|(\{(?:[\w-]+!)?\$?[\w-]+\.\$?(?:[\w-]+|\*)\})|(#(?:DIV\/0!|N\/A|NAME\?|NUM!|REF!|VALUE!))|([\p{L}_][\p{L}\p{N}_.]*)|(<>|<=|>=|[-+*/^&=<>(),;%:])/uy;

function tokenize(text) {
    const tokens = [];
    TOKEN.lastIndex = 1;
    while (TOKEN.lastIndex < text.length) {
        const match = TOKEN.exec(text);
        if (!match) {
            throw ERRORS['#ERROR!'];
        }
        const [, string, number, reference, error, name, symbol] = match;
        if (string !== undefined) {
            tokens.push({ type: 'value', value: string.slice(1, -1).replaceAll('""', '"') });
        } else if (number !== undefined) {
            tokens.push({ type: 'value', value: Number(number) });
        } else if (reference !== undefined) {
            const [, sheet, column, row] = /^\{(?:([\w-]+)!)?\$?([\w-]+)\.\$?([\w-]+|\*)\}$/.exec(reference);
            tokens.push({ type: 'cell', sheet, column, row });
        } else if (error !== undefined) {
            tokens.push({ type: 'value', value: ERRORS[error] });
        } else if (name !== undefined) {
            tokens.push({ type: 'name', name: name.toUpperCase() });
        } else if (symbol !== undefined) {
            tokens.push({ type: symbol });
        }
    }
    return tokens;
}

const BINARY = [['=', '<>', '<', '>', '<=', '>='], ['&'], ['+', '-'], ['*', '/'], ['^']];
const MAX_DEPTH = 100;

/** The formula as a tree. Throws a FormulaError when it can't be read. */
export function parse(text) {
    const tokens = tokenize(text);
    let position = 0;
    let depth = 0;
    const peek = type => tokens[position]?.type === type;
    const take = type => peek(type) ? tokens[position++] : null;
    const expect = type => take(type) ?? fail();

    function fail() {
        throw ERRORS['#ERROR!'];
    }

    function binary(level) {
        if (level === BINARY.length) {
            return unary();
        }
        let left = binary(level + 1);
        while (BINARY[level].includes(tokens[position]?.type)) {
            left = { type: 'binary', operator: tokens[position++].type, left, right: binary(level + 1) };
        }
        return left;
    }

    function unary() {
        if (take('-')) {
            return { type: 'negate', operand: unary() };
        }
        if (take('+')) {
            return unary();
        }
        let operand = primary();
        while (take('%')) {
            operand = { type: 'percent', operand };
        }
        return operand;
    }

    function primary() {
        const token = tokens[position++];
        switch (token?.type) {
            case 'value':
                return token;
            case 'cell': {
                if (!take(':')) {
                    return token.row === '*' ? fail() : token;
                }
                const to = expect('cell');
                return { type: 'range', sheet: token.sheet, from: token, to };
            }
            case '(': {
                const inner = expression();
                expect(')');
                return inner;
            }
            case 'name': {
                if (!take('(')) {
                    return token.name === 'TRUE' ? { type: 'value', value: true } : token.name === 'FALSE' ? { type: 'value', value: false } : { type: 'value', value: ERRORS['#NAME?'] };
                }
                const args = [];
                if (!take(')')) {
                    do {
                        args.push(peek(',') || peek(';') || peek(')') ? { type: 'value', value: null } : expression());
                    } while (take(',') || take(';'));
                    expect(')');
                }
                return { type: 'call', name: token.name.replace(/^_XLFN\./, ''), args };
            }
            default:
                return fail();
        }
    }

    function expression() {
        if (++depth > MAX_DEPTH) {
            fail();
        }
        const result = binary(0);
        depth--;
        return result;
    }

    const tree = expression();
    return position === tokens.length ? tree : fail();
}

/** Every cell and range in a tree. */
export function references(tree, found = []) {
    switch (tree.type) {
        case 'cell': case 'range': found.push(tree); break;
        case 'binary': references(tree.left, found); references(tree.right, found); break;
        case 'negate': case 'percent': references(tree.operand, found); break;
        case 'call': tree.args.forEach(arg => references(arg, found)); break;
    }
    return found;
}

export function isVolatile(tree) {
    return tree.type === 'call' ? ['NOW', 'TODAY', 'RAND', 'RANDBETWEEN'].includes(tree.name) || tree.args.some(isVolatile)
        : tree.type === 'binary' ? isVolatile(tree.left) || isVolatile(tree.right)
        : tree.operand ? isVolatile(tree.operand) : false;
}

/**
 * The value of a tree: a number, text, a boolean, null for blank, or a FormulaError. `env.cell(node)` returns one
 * cell's value and `env.range(node)` a `{ height, width, at(row, column) }`; both may throw to say the cells aren't here.
 */
export function evaluate(tree, env) {
    try {
        const value = evaluateNode(tree, env);
        const single = isRange(value) ? value.height === 1 && value.width === 1 ? value.at(0, 0) : ERRORS['#VALUE!'] : value;
        return typeof single === 'number' && !Number.isFinite(single) ? ERRORS['#NUM!'] : single ?? 0;
    } catch (error) {
        if (error instanceof FormulaError) {
            return error;
        }
        throw error;
    }
}

function evaluateNode(node, env) {
    switch (node.type) {
        case 'value': return node.value;
        case 'cell': return env.cell(node);
        case 'range': return env.range(node);
        case 'negate': return -number(scalar(evaluateNode(node.operand, env)));
        case 'percent': return number(scalar(evaluateNode(node.operand, env))) / 100;
        case 'binary': return operate(node.operator, scalar(evaluateNode(node.left, env)), scalar(evaluateNode(node.right, env)));
        case 'call': {
            const fn = FUNCTIONS[node.name];
            if (!fn) {
                throw ERRORS['#NAME?'];
            }
            return LAZY.has(node.name) ? fn(node.args, env) : fn(...node.args.map(arg => IGNORES_TEXT.has(node.name) ? evaluateReference(arg, env) : evaluateNode(arg, env)));
        }
    }
}

// For these functions one cell is like a range of one: text in it doesn't count, where typed into the formula it would.
const IGNORES_TEXT = new Set(['AND', 'OR', 'XOR', 'PRODUCT', 'MEDIAN', 'STDEV', 'STDEV.S', 'STDEV.P', 'VAR', 'VAR.S', 'VAR.P']);

function evaluateReference(node, env) {
    const value = evaluateNode(node, env);
    return node.type === 'cell' ? { height: 1, width: 1, at: () => value } : value;
}

const isRange = value => typeof value === 'object' && value !== null && 'height' in value;

function check(value) {
    if (value instanceof FormulaError) {
        throw value;
    }
    return value;
}

function scalar(value) {
    return isRange(value) ? value.height === 1 && value.width === 1 ? check(value.at(0, 0)) : check(ERRORS['#VALUE!']) : check(value);
}

function number(value) {
    value = scalar(value);
    if (typeof value === 'number') {
        return value;
    }
    if (value === null || typeof value === 'boolean') {
        return Number(value);
    }
    const parsed = value.trim() === '' ? NaN : Number(value);
    return Number.isNaN(parsed) ? check(ERRORS['#VALUE!']) : parsed;
}

function text(value) {
    value = scalar(value);
    return value === null ? '' : typeof value === 'boolean' ? (value ? 'TRUE' : 'FALSE') : typeof value === 'number' ? String(Number(value.toPrecision(15))) : value;
}

function boolean(value) {
    value = scalar(value);
    if (typeof value === 'string') {
        const upper = value.toUpperCase();
        return upper === 'TRUE' ? true : upper === 'FALSE' ? false : check(ERRORS['#VALUE!']);
    }
    return Boolean(value);
}

const rank = value => typeof value === 'number' ? 0 : typeof value === 'string' ? 1 : 2;

function compare(a, b) {
    a ??= typeof b === 'string' ? '' : typeof b === 'boolean' ? false : 0;
    b ??= typeof a === 'string' ? '' : typeof a === 'boolean' ? false : 0;
    if (rank(a) !== rank(b)) {
        return rank(a) - rank(b);
    }
    if (typeof a === 'string') {
        const [x, y] = [a.toLowerCase(), b.toLowerCase()];
        return x < y ? -1 : x > y ? 1 : 0;
    }
    return Number(a) - Number(b);
}

function operate(operator, a, b) {
    switch (operator) {
        case '+': return number(a) + number(b);
        case '-': return number(a) - number(b);
        case '*': return number(a) * number(b);
        case '/': return number(b) === 0 ? check(ERRORS['#DIV/0!']) : number(a) / number(b);
        case '^': return finite(number(a) ** number(b));
        case '&': return text(a) + text(b);
        case '=': return compare(a, b) === 0;
        case '<>': return compare(a, b) !== 0;
        case '<': return compare(a, b) < 0;
        case '>': return compare(a, b) > 0;
        case '<=': return compare(a, b) <= 0;
        case '>=': return compare(a, b) >= 0;
    }
}

const finite = value => Number.isFinite(value) ? value : check(ERRORS['#NUM!']);

function* each(value) {
    if (!isRange(value)) {
        yield value;
        return;
    }
    for (let row = 0; row < value.height; row++) {
        for (let column = 0; column < value.width; column++) {
            yield value.at(row, column);
        }
    }
}

/** Numbers as aggregates see them: in a range, text, booleans and blanks don't count; given directly, they have to convert. */
function numbers(args) {
    const found = [];
    for (const arg of args) {
        if (isRange(arg)) {
            for (const value of each(arg)) {
                if (typeof check(value) === 'number') {
                    found.push(value);
                }
            }
        } else if (check(arg) !== null) {
            found.push(number(arg));
        }
    }
    return found;
}

/** The same for AND, OR and XOR, where booleans do count. */
function conditions(args) {
    return args.flatMap(arg => isRange(arg) ? [...each(arg)].filter(value => typeof check(value) !== 'string') : [arg]).filter(value => value !== null).map(boolean);
}

const sum = values => values.reduce((total, value) => total + value, 0);
const mean = values => values.length === 0 ? check(ERRORS['#DIV/0!']) : sum(values) / values.length;

function variance(values, sample) {
    const divisor = values.length - (sample ? 1 : 0);
    if (divisor <= 0) {
        check(ERRORS['#DIV/0!']);
    }
    const average = mean(values);
    return sum(values.map(value => (value - average) ** 2)) / divisor;
}

function round(value, digits, how) {
    const factor = 10 ** Math.trunc(digits);
    const scaled = Number((Math.abs(value) * factor).toPrecision(15));
    return Math.sign(value) * how(scaled) / factor;
}

/** SUMIF-style criteria: `">5"`, `"<>x"`, `"ab*"` or a plain value. */
function criterion(value) {
    const criteria = scalar(value);
    if (typeof criteria !== 'string') {
        return candidate => candidate !== null && compare(candidate, criteria) === 0;
    }
    const [, operator = '=', operandText] = /^(<>|<=|>=|=|<|>)?(.*)$/s.exec(criteria);
    const asNumber = operandText.trim() === '' ? NaN : Number(operandText);
    if (!Number.isNaN(asNumber)) {
        return candidate => typeof candidate === 'number' ? operate(operator, candidate, asNumber) : operator === '<>';
    }
    if (operator === '=' || operator === '<>') {
        const matches = wildcard(operandText);
        return candidate => matches(candidate) === (operator === '=');
    }
    return candidate => typeof candidate === 'string' && operate(operator, candidate, operandText);
}

function wildcard(pattern) {
    const source = pattern.replace(/~([*?~])|([*?])|([.+^${}()|[\]\\])/g, (match, escaped, wild, special) => escaped ? `\\${escaped}` : wild ? (wild === '*' ? '[\\s\\S]*' : '[\\s\\S]') : `\\${special}`);
    const expression = new RegExp(`^${source}$`, 'i');
    return value => expression.test(value instanceof FormulaError ? '' : text(value));
}

function where(pairs, height, width) {
    const tests = [];
    for (let i = 0; i < pairs.length; i += 2) {
        if (!isRange(pairs[i]) || pairs[i].height !== height || pairs[i].width !== width) {
            check(ERRORS['#VALUE!']);
        }
        tests.push([pairs[i], criterion(pairs[i + 1])]);
    }
    return (row, column) => tests.every(([range, test]) => test(range.at(row, column)));
}

function matching(values, pairs) {
    const range = isRange(values) ? values : single(values);
    const test = where(pairs, range.height, range.width);
    const found = [];
    for (let row = 0; row < range.height; row++) {
        for (let column = 0; column < range.width; column++) {
            if (test(row, column)) {
                found.push(range.at(row, column));
            }
        }
    }
    return found;
}

const single = value => ({ height: 1, width: 1, at: () => value });
const asRange = value => isRange(value) ? value : single(check(value));
const onlyNumbers = values => values.filter(value => typeof check(value) === 'number');

function line(range, index, byColumn) {
    const length = byColumn ? range.width : range.height;
    return { length, at: i => byColumn ? range.at(index, i) : range.at(i, index) };
}

function find(needle, values, mode) {
    needle = scalar(needle);
    if (mode === 0) {
        const matches = typeof needle === 'string' && /[*?~]/.test(needle) ? value => typeof value === 'string' && wildcard(needle)(value) : value => value !== null && !(value instanceof FormulaError) && rank(value) === rank(needle) && compare(value, needle) === 0;
        for (let i = 0; i < values.length; i++) {
            if (matches(values.at(i))) {
                return i;
            }
        }
        return -1;
    }
    let best = -1;
    for (let i = 0; i < values.length; i++) {
        const value = values.at(i);
        if (value === null || value instanceof FormulaError || rank(value) !== rank(needle)) {
            continue;
        }
        const order = compare(value, needle) * mode;
        if (order > 0) {
            break;
        }
        best = i;
    }
    return best;
}

const notFound = index => index < 0 ? check(ERRORS['#N/A']) : index;

function lookup(needle, table, index, approximate, byColumn) {
    const range = asRange(table);
    const at = Math.trunc(number(index)) - 1;
    if (at < 0 || at >= (byColumn ? range.height : range.width)) {
        check(ERRORS['#REF!']);
    }
    const found = notFound(find(needle, line(range, 0, byColumn), approximate === undefined || boolean(approximate) ? 1 : 0));
    return check(byColumn ? range.at(at, found) : range.at(found, at));
}

// Dates are days since the end of 1899, as in other spreadsheets.
const EPOCH = Date.UTC(1899, 11, 30);
const DAY = 86400000;

export const toSerial = (year, month, day) => (Date.UTC(year, month, day) - EPOCH) / DAY;
export const fromSerial = serial => new Date(EPOCH + Math.floor(serial) * DAY);

function now() {
    const local = new Date();
    return (Date.UTC(local.getFullYear(), local.getMonth(), local.getDate(), local.getHours(), local.getMinutes(), local.getSeconds()) - EPOCH) / DAY;
}

function shiftMonths(serial, months, endOfMonth) {
    const date = fromSerial(number(serial));
    const month = date.getUTCMonth() + Math.trunc(number(months));
    const last = new Date(Date.UTC(date.getUTCFullYear(), month + 1, 0)).getUTCDate();
    return toSerial(date.getUTCFullYear(), month, endOfMonth ? last : Math.min(date.getUTCDate(), last));
}

const LAZY = new Set(['IF', 'IFS', 'IFERROR', 'IFNA', 'ISERROR', 'ISERR', 'ISNA', 'CHOOSE', 'SWITCH', 'SUM', 'COUNT', 'MIN', 'MAX', 'AVERAGE', 'ROW', 'COLUMN']);

/** Evaluates arguments one by one, so a range too large to load can be answered as a total instead. */
function aggregate(name, finish) {
    return (args, env) => {
        const totals = [];
        const values = [];
        for (const arg of args) {
            const total = arg.type === 'range' ? env.total?.(arg) : null;
            if (total) {
                totals.push(total);
            } else {
                values.push(evaluateReference(arg, env));
            }
        }
        const loose = numbers(values);
        return finish({
            sum: sum(loose) + sum(totals.map(total => total.sum)),
            count: loose.length + sum(totals.map(total => total.count)),
            min: Math.min(...extremes(loose, Math.min), ...totals.filter(total => total.count > 0).map(total => total.min)),
            max: Math.max(...extremes(loose, Math.max), ...totals.filter(total => total.count > 0).map(total => total.max)),
        });
    };
}

// A spread of a hundred thousand values overflows the stack.
const extremes = (values, pick) => values.length === 0 ? [] : [values.reduce((a, b) => pick(a, b))];

function attempt(node, env) {
    try {
        return scalar(evaluateNode(node, env));
    } catch (error) {
        if (error instanceof FormulaError) {
            return error;
        }
        throw error;
    }
}

const FUNCTIONS = {
    SUM: aggregate('SUM', ({ sum: total }) => total),
    COUNT: (args, env) => aggregate('COUNT', ({ count }) => count)(args, env),
    AVERAGE: aggregate('AVERAGE', ({ sum: total, count }) => count === 0 ? check(ERRORS['#DIV/0!']) : total / count),
    MIN: aggregate('MIN', ({ min, count }) => count === 0 ? 0 : min),
    MAX: aggregate('MAX', ({ max, count }) => count === 0 ? 0 : max),
    COUNTA: (...args) => args.flatMap(arg => [...each(arg)]).filter(value => value !== null).length,
    COUNTBLANK: range => [...each(range)].filter(value => value === null || value === '').length,
    PRODUCT: (...args) => numbers(args).reduce((total, value) => total * value, 1),
    MEDIAN: (...args) => {
        const values = numbers(args).sort((a, b) => a - b);
        const middle = values.length >> 1;
        return values.length === 0 ? check(ERRORS['#NUM!']) : values.length % 2 ? values[middle] : (values[middle - 1] + values[middle]) / 2;
    },
    'STDEV': (...args) => Math.sqrt(variance(numbers(args), true)),
    'STDEV.S': (...args) => Math.sqrt(variance(numbers(args), true)),
    'STDEV.P': (...args) => Math.sqrt(variance(numbers(args), false)),
    'VAR': (...args) => variance(numbers(args), true),
    'VAR.S': (...args) => variance(numbers(args), true),
    'VAR.P': (...args) => variance(numbers(args), false),
    LARGE: (range, k) => numbers([range]).sort((a, b) => b - a)[number(k) - 1] ?? check(ERRORS['#NUM!']),
    SMALL: (range, k) => numbers([range]).sort((a, b) => a - b)[number(k) - 1] ?? check(ERRORS['#NUM!']),
    RANK: (value, range, ascending = 0) => {
        const values = numbers([range]);
        const target = number(value);
        return values.includes(target) ? values.filter(other => number(ascending) ? other < target : other > target).length + 1 : check(ERRORS['#N/A']);
    },
    SUMPRODUCT: (...ranges) => {
        const [first, ...rest] = ranges.map(asRange);
        if (rest.some(range => range.height !== first.height || range.width !== first.width)) {
            check(ERRORS['#VALUE!']);
        }
        let total = 0;
        for (let row = 0; row < first.height; row++) {
            for (let column = 0; column < first.width; column++) {
                total += [first, ...rest].reduce((product, range) => {
                    const value = check(range.at(row, column));
                    return product * (typeof value === 'number' ? value : 0);
                }, 1);
            }
        }
        return total;
    },

    COUNTIF: (range, criteria) => matching(range, [range, criteria]).length,
    COUNTIFS: (...pairs) => matching(pairs[0], pairs).length,
    SUMIF: (range, criteria, values = range) => sum(onlyNumbers(matching(values, [range, criteria]))),
    SUMIFS: (values, ...pairs) => sum(onlyNumbers(matching(values, pairs))),
    AVERAGEIF: (range, criteria, values = range) => mean(onlyNumbers(matching(values, [range, criteria]))),
    AVERAGEIFS: (values, ...pairs) => mean(onlyNumbers(matching(values, pairs))),

    IF: ([test, yes, no], env) => boolean(evaluateNode(test ?? { type: 'value', value: ERRORS['#VALUE!'] }, env)) ? yes ? evaluateNode(yes, env) : true : no ? evaluateNode(no, env) : false,
    IFS: (args, env) => {
        for (let i = 0; i + 1 < args.length; i += 2) {
            if (boolean(evaluateNode(args[i], env))) {
                return evaluateNode(args[i + 1], env);
            }
        }
        throw ERRORS['#N/A'];
    },
    SWITCH: ([subject, ...cases], env) => {
        const value = scalar(evaluateNode(subject, env));
        for (let i = 0; i + 1 < cases.length; i += 2) {
            if (compare(value, scalar(evaluateNode(cases[i], env))) === 0) {
                return evaluateNode(cases[i + 1], env);
            }
        }
        return cases.length % 2 ? evaluateNode(cases.at(-1), env) : check(ERRORS['#N/A']);
    },
    CHOOSE: ([index, ...choices], env) => {
        const choice = choices[Math.trunc(number(evaluateNode(index, env))) - 1];
        return choice ? evaluateNode(choice, env) : check(ERRORS['#VALUE!']);
    },
    IFERROR: ([value, otherwise], env) => {
        const result = attempt(value, env);
        return result instanceof FormulaError ? otherwise ? evaluateNode(otherwise, env) : null : result;
    },
    IFNA: ([value, otherwise], env) => {
        const result = attempt(value, env);
        return result === ERRORS['#N/A'] ? otherwise ? evaluateNode(otherwise, env) : null : check(result);
    },
    ISERROR: ([value], env) => attempt(value, env) instanceof FormulaError,
    ISERR: ([value], env) => {
        const result = attempt(value, env);
        return result instanceof FormulaError && result !== ERRORS['#N/A'];
    },
    ISNA: ([value], env) => attempt(value, env) === ERRORS['#N/A'],
    AND: (...args) => conditions(args).every(Boolean),
    OR: (...args) => conditions(args).some(Boolean),
    XOR: (...args) => conditions(args).filter(Boolean).length % 2 === 1,
    NOT: value => !boolean(value),
    TRUE: () => true,
    FALSE: () => false,
    NA: () => check(ERRORS['#N/A']),
    ISBLANK: value => scalar(value) === null,
    ISNUMBER: value => typeof scalar(value) === 'number',
    ISTEXT: value => typeof scalar(value) === 'string',
    ISLOGICAL: value => typeof scalar(value) === 'boolean',
    ISEVEN: value => Math.trunc(number(value)) % 2 === 0,
    ISODD: value => Math.trunc(number(value)) % 2 !== 0,

    ABS: value => Math.abs(number(value)),
    SIGN: value => Math.sign(number(value)),
    SQRT: value => finite(Math.sqrt(number(value))),
    POWER: (value, power) => finite(number(value) ** number(power)),
    EXP: value => finite(Math.exp(number(value))),
    LN: value => finite(Math.log(number(value))),
    LOG: (value, base = 10) => finite(Math.log(number(value)) / Math.log(number(base))),
    LOG10: value => finite(Math.log10(number(value))),
    PI: () => Math.PI,
    SIN: value => Math.sin(number(value)),
    COS: value => Math.cos(number(value)),
    TAN: value => Math.tan(number(value)),
    RADIANS: value => number(value) * Math.PI / 180,
    DEGREES: value => number(value) * 180 / Math.PI,
    RAND: () => Math.random(),
    RANDBETWEEN: (low, high) => Math.ceil(number(low)) + Math.floor(Math.random() * (Math.floor(number(high)) - Math.ceil(number(low)) + 1)),
    MOD: (value, divisor) => {
        const by = number(divisor);
        return by === 0 ? check(ERRORS['#DIV/0!']) : number(value) - by * Math.floor(number(value) / by);
    },
    QUOTIENT: (value, divisor) => number(divisor) === 0 ? check(ERRORS['#DIV/0!']) : Math.trunc(number(value) / number(divisor)),
    INT: value => Math.floor(number(value)),
    TRUNC: (value, digits = 0) => round(number(value), number(digits), Math.trunc),
    ROUND: (value, digits = 0) => round(number(value), number(digits), Math.round),
    ROUNDUP: (value, digits = 0) => round(number(value), number(digits), Math.ceil),
    ROUNDDOWN: (value, digits = 0) => round(number(value), number(digits), Math.floor),
    CEILING: (value, step = 1) => number(step) === 0 ? 0 : Math.ceil(Number((number(value) / number(step)).toPrecision(15))) * number(step),
    FLOOR: (value, step = 1) => number(step) === 0 ? check(ERRORS['#DIV/0!']) : Math.floor(Number((number(value) / number(step)).toPrecision(15))) * number(step),

    CONCAT: (...args) => args.flatMap(arg => [...each(arg)]).map(text).join(''),
    CONCATENATE: (...args) => args.map(text).join(''),
    TEXTJOIN: (separator, skipBlank, ...args) => {
        const parts = args.flatMap(arg => [...each(arg)]).map(text);
        return (boolean(skipBlank) ? parts.filter(part => part !== '') : parts).join(text(separator));
    },
    LEFT: (value, count = 1) => [...text(value)].slice(0, Math.max(0, number(count))).join(''),
    RIGHT: (value, count = 1) => number(count) <= 0 ? '' : [...text(value)].slice(-number(count)).join(''),
    MID: (value, start, count) => number(start) < 1 ? check(ERRORS['#VALUE!']) : [...text(value)].slice(number(start) - 1, number(start) - 1 + Math.max(0, number(count))).join(''),
    LEN: value => text(value).length,
    LOWER: value => text(value).toLowerCase(),
    UPPER: value => text(value).toUpperCase(),
    PROPER: value => text(value).toLowerCase().replace(/(^|[^\p{L}])(\p{L})/gu, (match, before, letter) => before + letter.toUpperCase()),
    TRIM: value => text(value).trim().replace(/ +/g, ' '),
    EXACT: (a, b) => text(a) === text(b),
    REPT: (value, count) => text(value).length * number(count) > 32767 ? check(ERRORS['#VALUE!']) : text(value).repeat(Math.max(0, number(count))),
    SUBSTITUTE: (value, search, replacement, occurrence) => {
        const [source, target, next] = [text(value), text(search), text(replacement)];
        if (target === '' || occurrence === undefined) {
            return target === '' ? source : source.replaceAll(target, next);
        }
        let index = -1;
        for (let i = 0; i < number(occurrence); i++) {
            index = source.indexOf(target, index + 1);
            if (index < 0) {
                return source;
            }
        }
        return source.slice(0, index) + next + source.slice(index + target.length);
    },
    FIND: (search, value, start = 1) => {
        const index = text(value).indexOf(text(search), number(start) - 1);
        return index < 0 ? check(ERRORS['#VALUE!']) : index + 1;
    },
    SEARCH: (search, value, start = 1) => {
        const index = text(value).toLowerCase().indexOf(text(search).toLowerCase(), number(start) - 1);
        return index < 0 ? check(ERRORS['#VALUE!']) : index + 1;
    },
    VALUE: value => number(value),

    TODAY: () => Math.floor(now()),
    NOW: now,
    DATE: (year, month, day) => toSerial(number(year) < 1900 ? number(year) + 1900 : number(year), number(month) - 1, number(day)),
    YEAR: value => fromSerial(number(value)).getUTCFullYear(),
    MONTH: value => fromSerial(number(value)).getUTCMonth() + 1,
    DAY: value => fromSerial(number(value)).getUTCDate(),
    WEEKDAY: (value, type = 1) => {
        const day = fromSerial(number(value)).getUTCDay();
        return number(type) === 2 ? (day + 6) % 7 + 1 : number(type) === 3 ? (day + 6) % 7 : day + 1;
    },
    DAYS: (end, start) => Math.floor(number(end)) - Math.floor(number(start)),
    EDATE: (value, months) => shiftMonths(value, months, false),
    EOMONTH: (value, months) => shiftMonths(value, months, true),

    VLOOKUP: (needle, table, index, approximate) => lookup(needle, table, index, approximate, false),
    HLOOKUP: (needle, table, index, approximate) => lookup(needle, table, index, approximate, true),
    MATCH: (needle, range, mode = 1) => {
        const values = asRange(range);
        const how = number(mode);
        return notFound(find(needle, line(values, 0, values.height === 1), how === 0 ? 0 : Math.sign(how))) + 1;
    },
    INDEX: (range, row = 0, column = 0) => {
        const values = asRange(range);
        let [y, x] = [Math.trunc(number(row)), Math.trunc(number(column))];
        if (values.height === 1 && x === 0) {
            [y, x] = [1, y];
        }
        y ||= values.height === 1 ? 1 : 0;
        x ||= values.width === 1 ? 1 : 0;
        return y < 1 || x < 1 || y > values.height || x > values.width ? check(ERRORS['#REF!']) : check(values.at(y - 1, x - 1));
    },
    XLOOKUP: (needle, from, to, otherwise) => {
        const [source, target] = [asRange(from), asRange(to)];
        const byColumn = source.height === 1;
        const found = find(needle, line(source, 0, byColumn), 0);
        return found < 0 ? otherwise === undefined ? check(ERRORS['#N/A']) : scalar(otherwise) : check(byColumn ? target.at(0, found) : target.at(found, 0));
    },
    ROW: ([node], env) => env.position(node).row + 1,
    COLUMN: ([node], env) => env.position(node).column + 1,
    ROWS: range => asRange(range).height,
    COLUMNS: range => asRange(range).width,
};

export const FUNCTION_NAMES = Object.keys(FUNCTIONS);
