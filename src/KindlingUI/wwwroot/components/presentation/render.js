import { classList } from '../../core/dom.js';
import { numberLists, renderBlock } from '../../core/text/render.js';
import { isImage } from '../../core/text/url.js';
import { HEIGHT, outline, WIDTH } from './geometry.js';

const SVG = 'http://www.w3.org/2000/svg';

/** Tells the slides in an element how large they are shown. Returns a function that stops. */
export function keepScale(element, widthOf = () => element.clientWidth) {
    const fit = () => element.style.setProperty('--k-deck-scale', widthOf() / WIDTH);
    const observer = new ResizeObserver(fit);
    observer.observe(element);
    fit();
    return () => observer.disconnect();
}

/** A slide at whatever width its place gives it. Everything on it is sized relative to that width. */
export function renderSlide(slide, classes) {
    const root = document.createElement('div');
    root.className = classList(classes.slide).join(' ');
    root.dataset.kSlide = '';
    root.style.background = slide.background ?? '';
    root.append(...slide.elements.map(renderElement));
    return root;
}

export function renderElement(element) {
    const root = document.createElement('div');
    root.dataset.kElement = element.id;
    root.dataset.kind = element.kind;
    place(root, element.box);
    if (element.kind === 'image') {
        const image = document.createElement('img');
        if (isImage(element.image?.source)) {
            image.src = element.image.source;
        }
        image.alt = element.image?.alt ?? '';
        image.draggable = false;
        root.append(image);
        return root;
    }
    if (element.kind === 'shape') {
        root.append(renderShape(element.box, element.style ?? {}));
    }
    const text = document.createElement('div');
    text.dataset.kElementText = '';
    dress(text, element.style ?? {});
    const content = document.createElement('div');
    const blocks = element.text ?? [];
    const drawn = blocks.map(block => renderBlock(block, {}));
    content.append(...drawn);
    numberLists(blocks, drawn);
    text.append(content);
    root.append(text);
    return root;
}

export function place(node, { x, y, width, height, rotation = 0 }) {
    const percent = (value, of) => `${Math.round(value / of * 1e6) / 1e4}%`;
    node.style.left = percent(x, WIDTH);
    node.style.top = percent(y, HEIGHT);
    node.style.width = percent(width, WIDTH);
    node.style.height = percent(height, HEIGHT);
    node.style.rotate = `${rotation}deg`;
}

export function dress(node, { fontSize, color, align, vertical }) {
    node.style.fontSize = fontSize ? `${Math.round(fontSize / WIDTH * 1e6) / 1e4}cqw` : '';
    node.style.color = color ?? '';
    node.style.textAlign = align ?? '';
    if (vertical) {
        node.dataset.vertical = vertical;
    } else {
        delete node.dataset.vertical;
    }
}

export function renderShape(box, { shape = 'rectangle', fill, stroke, strokeWidth = 0 }) {
    const svg = document.createElementNS(SVG, 'svg');
    svg.setAttribute('viewBox', `0 0 ${box.width} ${box.height}`);
    svg.setAttribute('preserveAspectRatio', 'none');
    svg.setAttribute('aria-hidden', 'true');
    const path = document.createElementNS(SVG, 'path');
    path.setAttribute('d', outline(shape, box, strokeWidth));
    path.setAttribute('fill', shape === 'line' || shape === 'arrow' ? 'none' : fill ?? 'none');
    path.setAttribute('stroke', stroke ?? 'none');
    path.setAttribute('stroke-width', strokeWidth);
    path.setAttribute('stroke-linejoin', 'round');
    svg.append(path);
    return svg;
}
