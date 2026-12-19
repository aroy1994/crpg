// QB-1 (ground and terrain): the ground decal atlas, painted by script so it can be rebuilt or retuned. Plain Node (no
// packages): `node Tools/Art/build-ground-decals.mjs` from the repo root.
//
// Writes Assets/_Project/Art/Generated/Decals/T_GroundDecals.png: a 4 x 4 atlas of 256 px cells, colour plus alpha
// (straight, not premultiplied). GroundDecalPlacer.cs lays the cells on the ground; its Slot list must match SLOTS
// here. Also writes a review sheet (each cell over a grass and a mud swatch) to Tools/Art/Previews/ground-decals.png.
//
// The look: hand-painted, soft value shifts and ragged edges, no photo detail; read from the game camera at 15-30 m,
// so every mark is broad and simple. No blood anywhere (the brief): stains are mud, oil, ash and water.

import { deflateSync } from 'node:zlib';
import { writeFileSync, mkdirSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = resolve(dirname(fileURLToPath(import.meta.url)), '..', '..');
const OUT = join(ROOT, 'Assets', '_Project', 'Art', 'Generated', 'Decals', 'T_GroundDecals.png');
const SHEET = join(ROOT, 'Tools', 'Art', 'Previews', 'ground-decals.png');

const CELL = 256;
const GRID = 4;

// The cells, in order (GroundDecalPlacer.Slot uses the same numbers).
export const SLOTS = ['puddle', 'ruts', 'grain', 'ash', 'oil', 'footprints', 'foot', 'trampled', 'straw', 'leaves'];

// ---------- small maths ----------

const clamp01 = (v) => (v < 0 ? 0 : v > 1 ? 1 : v);
const lerp = (a, b, t) => a + ((b - a) * t);
const mix = (c1, c2, t) => [lerp(c1[0], c2[0], t), lerp(c1[1], c2[1], t), lerp(c1[2], c2[2], t)];
const smooth = (e0, e1, x) => { const t = clamp01((x - e0) / (e1 - e0)); return t * t * (3 - (2 * t)); };

function hash(ix, iy, seed) {
    let h = (ix * 374761393) + (iy * 668265263) + (seed * 2147483647);
    h = (h ^ (h >>> 13)) * 1274126177;
    h = h ^ (h >>> 16);
    return ((h >>> 0) % 100000) / 100000;
}

function valueNoise(x, y, seed) {
    const ix = Math.floor(x); const iy = Math.floor(y);
    const fx = x - ix; const fy = y - iy;
    const sx = fx * fx * (3 - (2 * fx)); const sy = fy * fy * (3 - (2 * fy));
    const a = hash(ix, iy, seed); const b = hash(ix + 1, iy, seed);
    const c = hash(ix, iy + 1, seed); const d = hash(ix + 1, iy + 1, seed);
    return lerp(lerp(a, b, sx), lerp(c, d, sx), sy);
}

function fbm(x, y, seed, octaves = 4) {
    let sum = 0; let amp = 0.5; let norm = 0; let f = 1;
    for (let i = 0; i < octaves; i++) {
        sum += valueNoise(x * f, y * f, seed + (i * 17)) * amp;
        norm += amp; amp *= 0.5; f *= 2.03;
    }
    return sum / norm;
}

/** A seeded random stream (the same atlas every run). */
function rng(seed) {
    let s = seed >>> 0;
    return () => { s = (s * 1664525 + 1013904223) >>> 0; return s / 4294967296; };
}

// ---------- PNG ----------

const CRC = new Uint32Array(256).map((_, n) => {
    let c = n;
    for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1;
    return c >>> 0;
});

function crc32(buf) {
    let c = 0xffffffff;
    for (const b of buf) c = CRC[(c ^ b) & 0xff] ^ (c >>> 8);
    return (c ^ 0xffffffff) >>> 0;
}

function chunk(type, data) {
    const len = Buffer.alloc(4); len.writeUInt32BE(data.length);
    const body = Buffer.concat([Buffer.from(type, 'ascii'), data]);
    const crc = Buffer.alloc(4); crc.writeUInt32BE(crc32(body));
    return Buffer.concat([len, body, crc]);
}

class Image {
    constructor(w, h) { this.w = w; this.h = h; this.px = new Float32Array(w * h * 4); }
    get(x, y) { const i = ((y * this.w) + x) * 4; return [this.px[i], this.px[i + 1], this.px[i + 2], this.px[i + 3]]; }
    set(x, y, rgb, a) { const i = ((y * this.w) + x) * 4; this.px[i] = rgb[0]; this.px[i + 1] = rgb[1]; this.px[i + 2] = rgb[2]; this.px[i + 3] = a; }

    /** Paints colour over what is there ("over" in straight alpha). */
    over(x, y, rgb, a) {
        if (x < 0 || y < 0 || x >= this.w || y >= this.h || a <= 0) return;
        const [r, g, b, da] = this.get(x, y);
        const oa = a + (da * (1 - a));
        if (oa <= 0) return;
        const k = a / oa;
        this.set(x, y, [lerp(r, rgb[0], k), lerp(g, rgb[1], k), lerp(b, rgb[2], k)], oa);
    }

    toPng() {
        const stride = (this.w * 4) + 1;
        const raw = Buffer.alloc(stride * this.h);
        for (let y = 0; y < this.h; y++) {
            raw[y * stride] = 0;
            for (let x = 0; x < this.w * 4; x++) raw[(y * stride) + 1 + x] = Math.round(clamp01(this.px[(y * this.w * 4) + x]) * 255);
        }
        const ihdr = Buffer.alloc(13);
        ihdr.writeUInt32BE(this.w, 0); ihdr.writeUInt32BE(this.h, 4);
        ihdr[8] = 8; ihdr[9] = 6;
        return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr), chunk('IDAT', deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
    }
}

// ---------- painting helpers (cell space: u, v in 0..1, v up) ----------

/** Runs paint(u, v) -> [rgb, alpha] | null over one cell. */
function cell(img, slot, paint) {
    const cx = (slot % GRID) * CELL;
    // Row 0 at the top of the image is v = 1 of the top row of cells: Unity reads textures bottom-up.
    const cy = (GRID - 1 - Math.floor(slot / GRID)) * CELL;
    for (let y = 0; y < CELL; y++) {
        for (let x = 0; x < CELL; x++) {
            const u = (x + 0.5) / CELL;
            const v = 1 - ((y + 0.5) / CELL);
            const p = paint(u, v);
            if (p) img.over(cx + x, cy + y, p[0], p[1]);
        }
    }
}

/** A soft round mark whose edge is broken by noise: 1 inside, 0 outside. */
function blob(u, v, cu, cv, r, seed, rough = 0.35, soft = 0.12) {
    const d = Math.hypot(u - cu, v - cv) / r;
    const edge = 1 - (rough * (fbm((u * 7) + seed, (v * 7) - seed, seed, 3) - 0.5) * 2);
    return 1 - smooth(edge - soft, edge, d);
}

/** Every cell fades out before its border, so no square edge ever shows. */
const border = (u, v) => smooth(0, 0.08, Math.min(u, v, 1 - u, 1 - v));

// ---------- the marks ----------

const MUD_DARK = [0.16, 0.12, 0.085];
const MUD = [0.27, 0.205, 0.145];
const MUD_LIGHT = [0.38, 0.30, 0.21];
// Round 3: a little lighter and browner (silty water), so mine puddles aren't black holes.
const WATER = [0.17, 0.175, 0.18];
const SKY = [0.42, 0.46, 0.52];
const GRAIN = [0.80, 0.66, 0.36];
const HUSK = [0.62, 0.50, 0.28];
// Round 3: ash a warm dark grey, never paler than the road, so its edge doesn't read as a pale halo.
const ASH = [0.27, 0.25, 0.23];
const SOOT = [0.075, 0.068, 0.065];
const OIL = [0.075, 0.06, 0.045];
const STRAW = [0.78, 0.64, 0.33];
const LEAVES = [[0.55, 0.27, 0.11], [0.66, 0.43, 0.15], [0.47, 0.35, 0.16], [0.40, 0.19, 0.09]];

function puddle(u, v) {
    const water = blob(u, v, 0.5, 0.5, 0.34, 3, 0.4, 0.06);
    const rim = blob(u, v, 0.5, 0.5, 0.44, 3, 0.45, 0.18);
    if (rim <= 0) return null;
    const shade = fbm(u * 5, v * 5, 8, 3);
    // A pale streak where the sky catches the water (painted, not reflected).
    const streak = Math.pow(clamp01(1 - (Math.abs((u - (v * 0.5)) - 0.18) * 9)), 2) * smooth(0.45, 0.75, fbm(u * 3, v * 3, 41, 2));
    // Round 3 (owner: a pale halo read as a sticker): the rim is darker wet mud, never lighter than the ground, and
    // faint; the sky streak stays well inside the water.
    const col = water > 0.5 ? mix(mix(WATER, SKY, streak * 0.4 * smooth(0.7, 0.95, water)), MUD_DARK, (1 - water) * 0.7) : mix([0.11, 0.085, 0.06], MUD_DARK, shade * 0.5);
    const a = Math.max(water * 0.86, rim * 0.35 * (0.7 + (shade * 0.3)));
    return [col, a * border(u, v)];
}

function ruts(u, v) {
    // Round 3 (owner: round 2's read as rails or paint): two soft brown wheel tracks, a shade darker than the road,
    // wavering, changing width and depth along their length, broken by gaps where the ground was harder, and fading at
    // both ends so overlapping pieces join without seams.
    const wander = (fbm(v * 2.5, 3, 12, 2) - 0.5) * 0.08;
    let a = 0; let col = MUD;
    for (const [i, centre] of [[0, 0.27], [1, 0.73]]) {
        const own = (fbm(v * 3.1, 7 + (i * 5), 14 + i, 2) - 0.5) * 0.03;  // each track wavers a little on its own
        const width = 0.045 + (fbm(v * 4, 11 + (i * 3), 18 + i, 2) * 0.05);  // and swells and narrows
        const depth = 0.25 + (0.75 * smooth(0.3, 0.55, fbm(v * 3.4, 2 + (i * 9), 27 + i, 3))); // and comes and goes
        const d = Math.abs(u - centre - wander - own) + ((fbm(u * 14, v * 14, 5, 2) - 0.5) * 0.03);
        const groove = (1 - smooth(width * 0.3, width * 1.6, d)) * depth;
        if (groove > a) { a = groove; col = mix(MUD, MUD_DARK, 0.45 + (0.25 * depth)); }
    }
    const ends = smooth(0, 0.3, v) * smooth(0, 0.3, 1 - v);
    const sides = smooth(0, 0.05, u) * smooth(0, 0.05, 1 - u);
    const shade = fbm(u * 6, v * 9, 23, 3);
    return [mix(col, MUD_LIGHT, (shade - 0.5) * 0.2), a * 0.72 * ends * sides];
}

function ash(u, v) {
    const patch = blob(u, v, 0.5, 0.5, 0.42, 17, 0.5, 0.2);
    if (patch <= 0) return null;
    const burnt = blob(u, v, 0.5, 0.5, 0.2, 19, 0.5, 0.15);
    const fleck = smooth(0.62, 0.7, fbm(u * 22, v * 22, 31, 2));
    let col = mix(ASH, SOOT, (burnt * 0.75) + ((fbm(u * 5, v * 5, 29, 3) - 0.5) * 0.4));
    col = mix(col, [0.36, 0.34, 0.31], fleck * (1 - burnt) * 0.5);
    return [col, patch * (0.35 + (0.45 * burnt)) * border(u, v)];
}

function oil(u, v) {
    const stain = blob(u, v, 0.5, 0.5, 0.33, 37, 0.55, 0.1);
    const drip = blob(u, v, 0.66, 0.36, 0.12, 39, 0.4, 0.08);
    const a = Math.max(stain, drip);
    if (a <= 0) return null;
    const ring = smooth(0.55, 0.95, Math.hypot(u - 0.5, v - 0.5) / 0.33) * 0.35;
    return [mix(OIL, [0.20, 0.15, 0.09], ring + ((fbm(u * 6, v * 6, 43, 2) - 0.5) * 0.2)), a * 0.55 * border(u, v)];
}

function footBlob(u, v) {
    const d = Math.hypot(u - 0.5, v - 0.5) / 0.5;
    const edge = 0.82 + ((fbm(u * 6, v * 6, 51, 3) - 0.5) * 0.35);
    // Round 2: a contact shadow of damp earth, not a black stain.
    const a = (1 - smooth(0.1, edge, d)) * 0.42;
    if (a <= 0) return null;
    return [mix([0.2, 0.15, 0.1], MUD, smooth(0.2, 0.9, d) * 0.7), a];
}

function trampled(u, v) {
    // Round 2 (owner): a quiet change in the ground, not a blotch: warm trodden earth a shade darker than the path,
    // a broad soft edge, a little texture of boot-scuffed lighter and darker patches, low alpha.
    const patch = blob(u, v, 0.5, 0.5, 0.4, 61, 0.45, 0.45);
    if (patch <= 0) return null;
    const scuff = fbm(u * 7, v * 7, 63, 3);
    const col = mix([0.30, 0.23, 0.16], [0.36, 0.28, 0.19], scuff);
    return [col, patch * (0.26 + (scuff * 0.12)) * border(u, v)];
}

// Marks made of many small pieces (grain, straw, leaves, footprints) are painted piece by piece.

function stamp(img, slot, cu, cv, rx, ry, angle, rgb, alpha, seed, rough = 0.25) {
    const cx = (slot % GRID) * CELL;
    const cy = (GRID - 1 - Math.floor(slot / GRID)) * CELL;
    const reach = Math.ceil(Math.max(rx, ry) * CELL) + 2;
    const px = cu * CELL; const py = (1 - cv) * CELL;
    const cos = Math.cos(angle); const sin = Math.sin(angle);
    for (let y = Math.floor(py - reach); y <= py + reach; y++) {
        for (let x = Math.floor(px - reach); x <= px + reach; x++) {
            if (x < 0 || y < 0 || x >= CELL || y >= CELL) continue;
            const dx = (x + 0.5 - px) / CELL; const dy = -((y + 0.5 - py) / CELL);
            const lx = ((dx * cos) + (dy * sin)) / rx; const ly = ((-dx * sin) + (dy * cos)) / ry;
            const d = Math.hypot(lx, ly);
            const edge = 1 - (rough * (fbm(lx * 2 + seed, ly * 2, seed, 2) - 0.5));
            const a = (1 - smooth(edge - 0.25, edge, d)) * alpha;
            const u = (x + 0.5) / CELL; const v = 1 - ((y + 0.5) / CELL);
            if (a > 0) img.over(cx + x, cy + y, rgb, a * border(u, v));
        }
    }
}

function scatterGrain(img, slot) {
    const r = rng(101);
    // A soft dusty patch first, so the grains sit on something.
    cell(img, slot, (u, v) => {
        const a = blob(u, v, 0.5, 0.5, 0.3, 71, 0.5, 0.25) * 0.35;
        return a > 0 ? [mix(HUSK, GRAIN, 0.3), a * border(u, v)] : null;
    });
    for (let i = 0; i < 520; i++) {
        const ang = r() * Math.PI * 2;
        const dist = Math.pow(r(), 1.6) * 0.42;
        const cu = 0.5 + (Math.cos(ang) * dist); const cv = 0.5 + (Math.sin(ang) * dist * 0.85);
        const c = mix(GRAIN, HUSK, r() * 0.6);
        stamp(img, slot, cu, cv, 0.011, 0.006, r() * Math.PI, mix(c, [1, 0.92, 0.7], r() * 0.25), 0.95, i);
    }
}

function scatterStraw(img, slot) {
    const r = rng(202);
    for (let i = 0; i < 150; i++) {
        const ang = r() * Math.PI * 2;
        const dist = Math.pow(r(), 1.1) * 0.4;
        const cu = 0.5 + (Math.cos(ang) * dist); const cv = 0.5 + (Math.sin(ang) * dist);
        stamp(img, slot, cu, cv, 0.06 + (r() * 0.05), 0.0045, r() * Math.PI, mix(STRAW, HUSK, r() * 0.7), 0.9, i, 0.1);
    }
}

function scatterLeaves(img, slot) {
    const r = rng(303);
    for (let i = 0; i < 110; i++) {
        const ang = r() * Math.PI * 2;
        const dist = Math.pow(r(), 0.9) * 0.4;
        const cu = 0.5 + (Math.cos(ang) * dist); const cv = 0.5 + (Math.sin(ang) * dist);
        const base = LEAVES[Math.floor(r() * LEAVES.length)];
        const a = r() * Math.PI;
        stamp(img, slot, cu, cv, 0.03 + (r() * 0.012), 0.016, a, mix(base, MUD_DARK, r() * 0.3), 0.92, i, 0.35);
        // The midrib, a shade darker.
        stamp(img, slot, cu, cv, 0.026, 0.0025, a, mix(base, MUD_DARK, 0.5), 0.6, i + 500, 0.05);
    }
}

function footprints(img, slot) {
    // Four boot prints walking up the cell (v), left and right in turn, with a little trodden mud under them.
    cell(img, slot, (u, v) => {
        const a = (1 - smooth(0.06, 0.2, Math.abs(u - 0.5))) * smooth(0, 0.15, v) * smooth(0, 0.15, 1 - v) * 0.18;
        return a > 0 ? [MUD, a] : null;
    });
    const r = rng(404);
    for (let i = 0; i < 4; i++) {
        const side = i % 2 === 0 ? -1 : 1;
        const cu = 0.5 + (side * 0.075) + ((r() - 0.5) * 0.02);
        const cv = 0.15 + (i * 0.23);
        const turn = (side * 0.1) + ((r() - 0.5) * 0.1);
        stamp(img, slot, cu, cv + 0.025, 0.04, 0.062, turn, MUD_DARK, 0.75, i * 7, 0.3);           // the sole
        stamp(img, slot, cu - (Math.sin(turn) * 0.08), cv - 0.065, 0.034, 0.036, turn, MUD_DARK, 0.75, i * 7 + 3, 0.3); // the heel
    }
}

// ---------- build ----------

const atlas = new Image(CELL * GRID, CELL * GRID);
cell(atlas, 0, puddle);
cell(atlas, 1, ruts);
scatterGrain(atlas, 2);
cell(atlas, 3, ash);
cell(atlas, 4, oil);
footprints(atlas, 5);
cell(atlas, 6, footBlob);
cell(atlas, 7, trampled);
scatterStraw(atlas, 8);
scatterLeaves(atlas, 9);

// Fully clear pixels take the colour of their cell's mud, so mipmaps never bleed white or black round a mark's edge.
for (let i = 0; i < atlas.px.length; i += 4) {
    if (atlas.px[i + 3] <= 0.001) { atlas.px[i] = MUD[0]; atlas.px[i + 1] = MUD[1]; atlas.px[i + 2] = MUD[2]; }
}

mkdirSync(dirname(OUT), { recursive: true });
writeFileSync(OUT, atlas.toPng());

// Review sheet: the atlas over grass (left) and mud (right).
const sheet = new Image(atlas.w * 2, atlas.h);
for (let y = 0; y < atlas.h; y++) {
    for (let x = 0; x < atlas.w * 2; x++) {
        const ground = x < atlas.w ? mix([0.25, 0.31, 0.17], [0.34, 0.38, 0.21], fbm(x * 0.02, y * 0.02, 5, 3)) : mix([0.30, 0.24, 0.17], [0.40, 0.33, 0.24], fbm(x * 0.02, y * 0.02, 6, 3));
        const [r, g, b, a] = atlas.get(x % atlas.w, y);
        sheet.set(x, y, mix(ground, [r, g, b], a), 1);
    }
}
mkdirSync(dirname(SHEET), { recursive: true });
writeFileSync(SHEET, sheet.toPng());
console.log(`wrote ${OUT}\nwrote ${SHEET}`);
