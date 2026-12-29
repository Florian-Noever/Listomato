import { mkdir, readFile, rm, writeFile } from 'node:fs/promises';
import { createRequire } from 'node:module';
import { parse } from 'svg-parser';
import svgpath from 'svgpath';

const require = createRequire(import.meta.url);
const articlesUrl = new URL('../../catalog/articles.json', import.meta.url);
const achievementsUrl = new URL('../../catalog/achievements.json', import.meta.url);
const outputUrl = new URL('../../Listomato/Assets/Icons/', import.meta.url);

const inheritedAttributes = ['fill', 'fill-rule', 'stroke', 'stroke-width', 'stroke-linecap', 'stroke-linejoin'];
const containers = new Set(['svg', 'g']);
const definitionsOnly = new Set(['defs', 'clipPath', 'linearGradient', 'radialGradient']);

const articles = JSON.parse(await readFile(articlesUrl, 'utf8'));
const achievements = JSON.parse(await readFile(achievementsUrl, 'utf8'));
const noto = JSON.parse(await readFile(require.resolve('@iconify-json/noto/icons.json'), 'utf8'));
const names = [...new Set([...Object.values(articles), ...achievements].map(entry => entry.icon))].sort();

await rm(outputUrl, { recursive: true, force: true });
await mkdir(outputUrl);
for (const name of names) await writeFile(new URL(`${name}.json`, outputUrl), `${JSON.stringify(convertIcon(name))}\n`);
console.log(`Converted ${names.length} icons.`);

function convertIcon(name) {
    const source = noto.icons[name];
    if (!source) throw new Error(`Noto Emoji has no icon named '${name}'.`);

    const root = parse(`<svg>${source.body}</svg>`).children[0];
    const definitions = new Map();
    indexDefinitions(root, definitions);
    return collectLayers(root, { opacity: 1, transform: '' }, definitions);
}

function indexDefinitions(element, definitions) {
    if (element.properties?.id) definitions.set(element.properties.id, element);
    for (const child of element.children ?? []) indexDefinitions(child, definitions);
}

function collectLayers(element, inherited, definitions) {
    if (definitionsOnly.has(element.tagName)) return [];

    const style = inheritStyle(inherited, element.properties, definitions);
    if (element.tagName === 'use') return collectLayers(resolveReference(element, definitions), style, definitions);

    return containers.has(element.tagName)
        ? element.children.flatMap(child => collectLayers(child, style, definitions))
        : [createLayer(element, style, definitions)];
}

function inheritStyle(inherited, properties, definitions) {
    const style = { ...inherited };
    for (const attribute of inheritedAttributes)
        if (properties[attribute] !== undefined) style[attribute] = properties[attribute];

    style.opacity = inherited.opacity * (properties.opacity ?? 1);
    style.transform = `${inherited.transform} ${properties.transform ?? ''}`.trim();
    if (properties['clip-path']) {
        if (inherited.clip) throw new Error('Clip paths within clip paths are not supported.');
        style.clip = createClip(resolveUrl(properties['clip-path'], definitions), style.transform, definitions);
    }
    return style;
}

function createLayer(element, style, definitions) {
    const layer = { path: toPath(element, style.transform) };
    if (style['fill-rule'] === 'evenodd') layer.isEvenOdd = true;

    const fill = style.fill ?? '#000';
    if (fill.startsWith?.('url(')) layer.gradient = createGradient(resolveGradient(resolveUrl(fill, definitions), definitions), style.transform);
    else if (fill !== 'none') layer.fill = fill;

    if (style.stroke && style.stroke !== 'none')
        layer.stroke = { color: style.stroke, width: style['stroke-width'] ?? 1, isRound: style['stroke-linecap'] === 'round' || style['stroke-linejoin'] === 'round' };
    if (style.opacity < 1) layer.opacity = round(style.opacity);
    if (style.clip) layer.clip = style.clip;
    return layer;
}

/** A gradient may take its stops and missing attributes from another one it refers to. */
function resolveGradient(element, definitions) {
    if (!element.properties.href) return element;

    const base = resolveGradient(definitions.get(element.properties.href.slice(1)), definitions);
    return { ...element, properties: { ...base.properties, ...element.properties }, children: element.children.length > 0 ? element.children : base.children };
}

function createGradient(element, shapeTransform) {
    const p = element.properties;
    if (p.gradientUnits !== 'userSpaceOnUse') throw new Error('Only gradients in user space are supported.');

    const gradient = element.tagName === 'radialGradient'
        ? { center: [p.cx, p.cy], focus: [p.fx ?? p.cx, p.fy ?? p.cy], radius: p.r }
        : { start: [p.x1 ?? 0, p.y1 ?? 0], end: [p.x2 ?? 0, p.y2 ?? 0] };
    gradient.stops = element.children.map(({ properties: stop }) => ({ offset: stop.offset ?? 0, color: toArgb(stop['stop-color'] ?? '#000', stop['stop-opacity'] ?? 1) }));

    const transform = `${shapeTransform} ${p.gradientTransform ?? ''}`.trim();
    if (transform) gradient.transform = toMatrix(transform);
    return gradient;
}

function createClip(clipPath, transform, definitions) {
    let shape = clipPath.children[0];
    while (shape.tagName === 'use') shape = resolveReference(shape, definitions);
    return toPath(shape, transform);
}

function resolveReference(element, definitions) {
    if (element.properties.x || element.properties.y) throw new Error('Moved references are not supported.');
    return definitions.get(element.properties.href.slice(1));
}

function resolveUrl(url, definitions) {
    const definition = definitions.get(url.slice('url(#'.length, -1));
    if (!definition) throw new Error(`Unknown reference ${url}.`);
    return definition;
}

/** Writes absolute M, L, H, V, C, Q and Z commands only, as Avalonia misreads the shortened arcs and curves of the source. */
function toPath(element, transform) {
    return svgpath(toPathData(element)).transform(transform).abs().unshort().unarc().round(2).toString();
}

function toPathData({ tagName, properties: p }) {
    if (tagName === 'path') return p.d;
    if (tagName === 'circle') return ellipsePath(p.cx ?? 0, p.cy ?? 0, p.r, p.r);
    if (tagName === 'ellipse') return ellipsePath(p.cx ?? 0, p.cy ?? 0, p.rx, p.ry);
    throw new Error(`Unsupported element <${tagName}>.`);
}

function ellipsePath(cx, cy, rx, ry) {
    return `M${cx - rx},${cy}A${rx},${ry} 0 1 0 ${cx + rx},${cy}A${rx},${ry} 0 1 0 ${cx - rx},${cy}Z`;
}

/** Reads a transform list off the images of the origin and of the two unit vectors. */
function toMatrix(transform) {
    const [[, e, f], [, ae, bf], [, ce, df]] = svgpath('M0 0L1 0L0 1').transform(transform).round(5).segments;
    return [ae - e, bf - f, ce - e, df - f, e, f].map(round);
}

function toArgb(color, opacity) {
    if (!color.startsWith('#')) {
        if (opacity < 1) throw new Error(`The named color '${color}' cannot be transparent.`);
        return color;
    }

    const hex = color.length === 4 ? [...color.slice(1)].map(digit => digit + digit).join('') : color.slice(1);
    return opacity < 1 ? `#${Math.round(opacity * 255).toString(16).padStart(2, '0')}${hex}` : `#${hex}`;
}

function round(value) {
    return Number(value.toFixed(4));
}
