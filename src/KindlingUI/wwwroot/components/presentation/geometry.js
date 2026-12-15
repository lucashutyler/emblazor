export const WIDTH = 960;
export const HEIGHT = 540;

const MIN_SIZE = 8;
const SIDES = { n: [0, -1], ne: [1, -1], e: [1, 0], se: [1, 1], s: [0, 1], sw: [-1, 1], w: [-1, 0], nw: [-1, -1] };

export const HANDLES = Object.keys(SIDES);

export function round(value) {
    return Math.round(value * 100) / 100;
}

/** A box with numbers the server accepts. */
export function tidyBox({ x, y, width, height, rotation = 0 }) {
    const within = (value, min, max) => Math.min(Math.max(round(Number(value)) || 0, min), max);
    const turn = round(((Number(rotation) || 0) % 360 + 360) % 360);
    return { x: within(x, -5000, 5000), y: within(y, -5000, 5000), width: within(width, 1, 5000), height: within(height, 1, 5000), rotation: turn === 360 ? 0 : turn };
}

/** The upright rectangle a turned box fills. */
export function boundsOf({ x, y, width, height, rotation = 0 }) {
    const angle = rotation * Math.PI / 180;
    const cos = Math.abs(Math.cos(angle));
    const sin = Math.abs(Math.sin(angle));
    const w = width * cos + height * sin;
    const h = width * sin + height * cos;
    return { x: x + (width - w) / 2, y: y + (height - h) / 2, width: w, height: h };
}

export function boundsOfAll(boxes) {
    const all = boxes.map(boundsOf);
    const x = Math.min(...all.map(box => box.x));
    const y = Math.min(...all.map(box => box.y));
    return { x, y, width: Math.max(...all.map(box => box.x + box.width)) - x, height: Math.max(...all.map(box => box.y + box.height)) - y };
}

/** Drags a handle by a distance on the slide. The side or corner across from it stays where it is, also when turned. */
export function resize(box, handle, dx, dy, { keepRatio = false } = {}) {
    const [sideX, sideY] = SIDES[handle];
    const angle = (box.rotation ?? 0) * Math.PI / 180;
    const [cos, sin] = [Math.cos(angle), Math.sin(angle)];
    let width = Math.max(MIN_SIZE, box.width + sideX * (dx * cos + dy * sin));
    let height = Math.max(MIN_SIZE, box.height + sideY * (dy * cos - dx * sin));
    if (keepRatio && sideX !== 0 && sideY !== 0) {
        const scale = Math.max(width / box.width, height / box.height);
        width = box.width * scale;
        height = box.height * scale;
    }
    const shiftX = sideX * (width - box.width) / 2;
    const shiftY = sideY * (height - box.height) / 2;
    const centerX = box.x + box.width / 2 + shiftX * cos - shiftY * sin;
    const centerY = box.y + box.height / 2 + shiftX * sin + shiftY * cos;
    return { ...box, x: centerX - width / 2, y: centerY - height / 2, width, height };
}

/** The angle that turns a box's top towards a place, in steps of 15 degrees when asked. */
export function rotationTowards(box, x, y, { steps = false } = {}) {
    const angle = Math.atan2(y - (box.y + box.height / 2), x - (box.x + box.width / 2)) * 180 / Math.PI + 90;
    const turned = (angle + 360) % 360;
    return steps ? Math.round(turned / 15) * 15 % 360 : [0, 90, 180, 270, 360].find(right => Math.abs(right - turned) < 3) % 360 || (turned < 3 || turned > 357 ? 0 : round(turned));
}

/**
 * Pulls a moving rectangle onto the edges and middles of the slide and of other elements when it's close. Returns how
 * much further to move it, and the lines it landed on as `{ x }` or `{ y }`.
 */
export function snap(moving, others, distance = 6) {
    const targets = [{ x: 0, y: 0, width: WIDTH, height: HEIGHT }, ...others];
    const nearest = (position, size) => {
        let best = null;
        for (const target of targets) {
            for (const line of [target[position], target[position] + target[size] / 2, target[position] + target[size]]) {
                for (const own of [moving[position], moving[position] + moving[size] / 2, moving[position] + moving[size]]) {
                    const gap = line - own;
                    if (Math.abs(gap) <= distance && (!best || Math.abs(gap) < Math.abs(best.gap))) {
                        best = { gap, line };
                    }
                }
            }
        }
        return best;
    };
    const x = nearest('x', 'width');
    const y = nearest('y', 'height');
    return { dx: x?.gap ?? 0, dy: y?.gap ?? 0, guides: [...(x ? [{ x: x.line }] : []), ...(y ? [{ y: y.line }] : [])] };
}

/** Shapes as SVG paths in an element's own units. The server's SlideOutline draws the same ones. */
export function outline(shape, { width, height }, strokeWidth = 0) {
    const inset = strokeWidth / 2;
    const [left, top, right, bottom] = [inset, inset, width - inset, height - inset];
    const [centerX, middle] = [width / 2, height / 2];
    switch (shape) {
        case 'rounded': {
            const corner = Math.min(width, height) / 8;
            return `M${left + corner} ${top}H${right - corner}Q${right} ${top} ${right} ${top + corner}V${bottom - corner}Q${right} ${bottom} ${right - corner} ${bottom}H${left + corner}Q${left} ${bottom} ${left} ${bottom - corner}V${top + corner}Q${left} ${top} ${left + corner} ${top}Z`;
        }
        case 'ellipse': {
            const [radiusX, radiusY] = [Math.max(centerX - inset, 0), Math.max(middle - inset, 0)];
            return `M${left} ${middle}A${radiusX} ${radiusY} 0 1 1 ${right} ${middle}A${radiusX} ${radiusY} 0 1 1 ${left} ${middle}Z`;
        }
        case 'triangle': return `M${centerX} ${top}L${right} ${bottom}H${left}Z`;
        case 'line': return `M0 ${middle}H${width}`;
        case 'arrow': {
            const head = Math.min(height / 2, width / 2);
            return `M0 ${middle}H${width - inset}M${width - head} ${middle - head + inset}L${width - inset} ${middle}L${width - head} ${middle + head - inset}`;
        }
        default: return `M${left} ${top}H${right}V${bottom}H${left}Z`;
    }
}
