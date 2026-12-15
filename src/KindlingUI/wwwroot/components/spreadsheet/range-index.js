const BUCKET = 32;
const MAX_BUCKETS = 256;

/**
 * Finds the ranges a cell lies in without looking at all of them. A range is filed under every stretch of rows it
 * covers in each of its columns, a tall one only under its columns, and one that is large both ways under nothing.
 */
export class RangeIndex {
    #filed = new Map();
    #tall = new Map();
    #large = new Set();

    /** `bounds` holds `top`, `bottom`, `left` and `right`, all inclusive. */
    add(entry, bounds) {
        const filed = { entry, bounds };
        this.#places(bounds, (map, key) => {
            if (!map.has(key)) {
                map.set(key, new Set());
            }
            map.get(key).add(filed);
        }, () => this.#large.add(filed));
        return filed;
    }

    remove(filed) {
        this.#places(filed.bounds, (map, key) => map.get(key)?.delete(filed), () => this.#large.delete(filed));
    }

    #places({ top, bottom, left, right }, each, otherwise) {
        const [first, last] = [Math.floor(top / BUCKET), Math.floor(bottom / BUCKET)];
        const width = right - left + 1;
        if ((last - first + 1) * width <= MAX_BUCKETS) {
            for (let column = left; column <= right; column++) {
                for (let bucket = first; bucket <= last; bucket++) {
                    each(this.#filed, `${column}:${bucket}`);
                }
            }
        } else if (width <= MAX_BUCKETS) {
            for (let column = left; column <= right; column++) {
                each(this.#tall, column);
            }
        } else {
            otherwise();
        }
    }

    *at(row, column) {
        for (const group of [this.#filed.get(`${column}:${Math.floor(row / BUCKET)}`), this.#tall.get(column), this.#large]) {
            for (const { entry, bounds } of group ?? []) {
                if (row >= bounds.top && row <= bounds.bottom && column >= bounds.left && column <= bounds.right) {
                    yield entry;
                }
            }
        }
    }
}
