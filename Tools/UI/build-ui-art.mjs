// QB-8 (UI art pass): the painted frames, rules and placeholder icons for the UI, made by script so they can be
// rebuilt or retuned. Plain Node (no packages): `node Tools/UI/build-ui-art.mjs` from the repo root.
//
// Writes PNGs to Assets/_Project/UI/Skin/Painted/ (and Painted/Icons/), a .meta beside each new file (fixed GUIDs, so a
// rebuild never breaks the stylesheet's references), and a contact sheet to docs/art/ui/placeholder-sheet.png for review.
// The USS (UI/Styles/crpg.uss, the "QB-8" section) decides where each piece is used and its 9-slice sizes; the slice
// sizes here and there must match (see SLICES below).
//
// The look: hand-painted, soft value shifts, warm dark wood and parchment with worn brass, lit from the top left. The
// icons are inked brass stamps, the same style as UiSkinBuilder.cs's V-3 set, so old and new sit together. These are
// placeholders until Graphic Design delivers docs/art/ui/ (see docs/art/ui/needs.md).

import { deflateSync } from 'node:zlib';
import { writeFileSync, existsSync, mkdirSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { dirname, join, resolve, relative } from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = resolve(dirname(fileURLToPath(import.meta.url)), '..', '..');
const OUT = join(ROOT, 'Assets', '_Project', 'UI', 'Skin', 'Painted');
const ICONS = join(OUT, 'Icons');
const SHEET = join(ROOT, 'docs', 'art', 'ui', 'placeholder-sheet.png');

// The 9-slice border of each frame in texture pixels: crpg.uss uses the same numbers.
export const SLICES = { frame_wood: 36, frame_parchment: 36, frame_dark: 20, frame_tip: 14, icon_frame: 12, header_band: 24, divider: 64 };

// ---------- small maths ----------

const clamp01 = (v) => (v < 0 ? 0 : v > 1 ? 1 : v);
const lerp = (a, b, t) => a + ((b - a) * t);
const mix = (c1, c2, t) => [lerp(c1[0], c2[0], t), lerp(c1[1], c2[1], t), lerp(c1[2], c2[2], t)];
const scale = (c, k) => [c[0] * k, c[1] * k, c[2] * k];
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

/** Layered noise in 0..1: the soft, uneven value shifts of a painted surface. */
function fbm(x, y, seed, octaves = 4) {
    let sum = 0; let amp = 0.5; let norm = 0; let f = 1;
    for (let i = 0; i < octaves; i++) {
        sum += valueNoise(x * f, y * f, seed + (i * 17)) * amp;
        norm += amp; amp *= 0.5; f *= 2.03;
    }
    return sum / norm;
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

/** An RGBA image, rows top to bottom, channels 0..1. */
class Image {
    constructor(w, h) { this.w = w; this.h = h; this.px = new Float32Array(w * h * 4); }
    set(x, y, rgb, a = 1) { const i = ((y * this.w) + x) * 4; this.px[i] = rgb[0]; this.px[i + 1] = rgb[1]; this.px[i + 2] = rgb[2]; this.px[i + 3] = a; }
    get(x, y) { const i = ((y * this.w) + x) * 4; return [this.px[i], this.px[i + 1], this.px[i + 2], this.px[i + 3]]; }
    toPng() {
        const stride = (this.w * 4) + 1;
        const raw = Buffer.alloc(stride * this.h);
        for (let y = 0; y < this.h; y++) {
            raw[y * stride] = 0;
            for (let x = 0; x < this.w * 4; x++) raw[(y * stride) + 1 + x] = Math.round(clamp01(this.px[(y * this.w * 4) + x]) * 255);
        }
        const ihdr = Buffer.alloc(13);
        ihdr.writeUInt32BE(this.w, 0); ihdr.writeUInt32BE(this.h, 4);
        ihdr[8] = 8; ihdr[9] = 6; ihdr[10] = 0; ihdr[11] = 0; ihdr[12] = 0;
        return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr), chunk('IDAT', deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
    }
}

// ---------- palette ----------

const WOOD_DARK = [0.07, 0.05, 0.038];
const WOOD_LIGHT = [0.235, 0.165, 0.11];
const PARCH_DARK = [0.70, 0.60, 0.43];
const PARCH_LIGHT = [0.91, 0.84, 0.68];
const BRASS_DARK = [0.26, 0.18, 0.08];
const BRASS_MID = [0.60, 0.45, 0.23];
const BRASS_LIGHT = [0.94, 0.80, 0.50];
const IRON_DARK = [0.10, 0.095, 0.10];
const IRON_LIGHT = [0.40, 0.38, 0.37];
const INK = [0.06, 0.045, 0.035];

// ---------- surfaces ----------

/** Dark oiled wood: long soft grain along x, broad painterly value shifts, a few darker streaks. */
function wood(x, y, seed) {
    const grain = fbm(x * 0.012, y * 0.11, seed, 4);
    const broad = fbm(x * 0.006, y * 0.006, seed + 5, 3);
    const streak = Math.pow(Math.abs(Math.sin((y * 0.09) + (grain * 9))), 10) * 0.22;
    return mix(WOOD_DARK, WOOD_LIGHT, clamp01((grain * 0.75) + ((broad - 0.5) * 0.5) - streak + 0.08));
}

/** Old parchment: warm blotches, faint fibres, foxing specks. */
function parchment(x, y, seed) {
    const blot = fbm(x * 0.012, y * 0.012, seed, 4);
    const fibre = fbm(x * 0.25, y * 0.02, seed + 3, 2) * 0.06;
    const fox = Math.max(0, fbm(x * 0.08, y * 0.08, seed + 9, 2) - 0.72) * 1.4;
    return mix(PARCH_DARK, PARCH_LIGHT, clamp01((blot * 1.1) - 0.05 + fibre - fox));
}

// ---------- frames ----------

/**
 * Metal band shading: depth 0 at the outer edge to 1 at the inner, side says which edge (light comes from the top
 * left, so top and left bands are brighter), along runs the length of the band for brush wear.
 */
function metal(depth, side, along, seed, dark, mid, light, groove = false) {
    const bevel = Math.sin(clamp01(depth) * Math.PI) * (groove ? 1 - (0.55 * Math.exp(-Math.pow((depth - 0.5) / 0.09, 2))) : 1);
    const lit = side === 'top' || side === 'left' ? 0.18 : -0.14;
    const wear = (fbm(along * 0.09, depth * 2.5, seed, 3) - 0.5) * 0.45;
    const t = clamp01((bevel * 0.85) + lit + wear);
    return t < 0.5 ? mix(scale(dark, 0.7), mid, t * 2) : mix(mid, light, (t - 0.5) * 2);
}

/** Signed distance to a diamond (lozenge) of half-diagonal r. */
const diamond = (x, y, cx, cy, r) => (Math.abs(x - cx) + Math.abs(y - cy) - r) / Math.SQRT2;

/** A raised brass stud: shaded from the top left, dark outline. Returns null outside it. */
function stud(d, nx, ny, dark, mid, light) {
    if (d > 1.2) return null;
    if (d > 0) return { c: INK, a: clamp01(1.2 - d) };
    const lit = clamp01(0.55 - ((nx + ny) * 0.45));
    return { c: lit < 0.5 ? mix(dark, mid, lit * 2) : mix(mid, light, (lit - 0.5) * 2), a: 1 };
}

/**
 * A square 9-slice panel: an outer dark lip, a metal band, a dark inner line, the surface with a soft shadow under the
 * frame, and a lozenge stud on each corner (all inside the slice border, so nothing stretches but the plain bands).
 */
function panel({ size, slice, lip, band, surface, seed, metalColors, cornerR, rounded = 3, innerShadow = 1, shadowFloor = 0.5 }) {
    const img = new Image(size, size);
    const [dark, mid, light] = metalColors;
    for (let y = 0; y < size; y++) {
        for (let x = 0; x < size; x++) {
            const dl = x; const dt = y; const dr = size - 1 - x; const db = size - 1 - y;
            const e = Math.min(dl, dt, dr, db) + 0.5;
            const side = e === dt + 0.5 ? 'top' : e === dl + 0.5 ? 'left' : e === db + 0.5 ? 'bottom' : 'right';
            const along = side === 'top' || side === 'bottom' ? x : y;
            let c; let a = 1;

            // Rounded outer corners.
            const cx = Math.min(dl, dr); const cy = Math.min(dt, db);
            if (cx < rounded && cy < rounded) {
                const dd = Math.hypot(rounded - cx - 0.5, rounded - cy - 0.5);
                if (dd > rounded) { img.set(x, y, [0, 0, 0], 0); continue; }
                a = clamp01(rounded - dd + 0.5);
            }

            if (e < lip) {
                c = scale(WOOD_DARK, 0.6);
            } else if (e < lip + band) {
                c = metal((e - lip) / band, side, along, seed, dark, mid, light, band >= 8);
            } else if (e < lip + band + 1) {
                c = INK;
            } else {
                const shade = smooth(0, (slice - lip - band) * innerShadow, e - lip - band);
                c = scale(surface(x, y, seed), lerp(shadowFloor, 1, shade));
            }

            // The corner studs.
            if (cornerR > 0) {
                const sx = dl < dr ? lip + (band / 2) : size - 1 - lip - (band / 2);
                const sy = dt < db ? lip + (band / 2) : size - 1 - lip - (band / 2);
                const d = diamond(x + 0.5, y + 0.5, sx + 0.5, sy + 0.5, cornerR);
                const s = stud(d, (x - sx) / cornerR, (y - sy) / cornerR, dark, mid, light);
                if (s) c = mix(c, s.c, s.a);
            }

            img.set(x, y, c, a);
        }
    }
    return img;
}

/** A header band: dark wood fading in from the top, a brass rule along the bottom, ends that taper away. */
function headerBand(w, h, seed) {
    const img = new Image(w, h);
    for (let y = 0; y < h; y++) {
        for (let x = 0; x < w; x++) {
            const end = Math.min(x, w - 1 - x);
            const taper = smooth(0, SLICES.header_band, end);
            const ruleTop = h - 6;
            let c; let a;
            if (y >= ruleTop && y < h - 2) {
                c = metal((y - ruleTop) / 4, 'top', x, seed, BRASS_DARK, BRASS_MID, BRASS_LIGHT);
                a = taper;
            } else if (y >= h - 2) {
                c = INK; a = taper * 0.8;
            } else {
                c = scale(wood(x * 2, y * 2, seed), 0.8);
                a = smooth(0, h * 0.55, y) * 0.75 * taper;
            }
            img.set(x, y, c, a);
        }
    }
    return img;
}

/** A thin brass rule that fades out at both ends. */
function divider(w, h, seed) {
    const img = new Image(w, h);
    const mid = (h - 1) / 2;
    for (let y = 0; y < h; y++) {
        for (let x = 0; x < w; x++) {
            const end = Math.min(x, w - 1 - x);
            const fade = smooth(0, SLICES.divider, end);
            const dy = Math.abs(y - mid);
            let c = BRASS_MID; let a = 0;
            if (dy < 1.5) { c = metal(clamp01((y - mid + 1.5) / 3), 'top', x, seed, BRASS_DARK, BRASS_MID, BRASS_LIGHT); a = fade; }
            else if (dy < 2.5) { c = INK; a = fade * 0.6; }
            img.set(x, y, c, a);
        }
    }
    return img;
}

// ---------- icons (signed distance shapes in a 64x64 box, y down; negative inside) ----------

const Disc = (cx, cy, r) => (x, y) => Math.hypot(x - cx, y - cy) - r;
const Ring = (cx, cy, r, w) => (x, y) => Math.abs(Math.hypot(x - cx, y - cy) - r) - (w / 2);
const Line = (x1, y1, x2, y2, w) => (x, y) => {
    const abx = x2 - x1; const aby = y2 - y1;
    const t = clamp01((((x - x1) * abx) + ((y - y1) * aby)) / ((abx * abx) + (aby * aby)));
    return Math.hypot(x - (x1 + (abx * t)), y - (y1 + (aby * t))) - (w / 2);
};
const Box = (bx, by, w, h) => (x, y) => {
    const dx = Math.abs(x - (bx + (w / 2))) - (w / 2);
    const dy = Math.abs(y - (by + (h / 2))) - (h / 2);
    return Math.hypot(Math.max(dx, 0), Math.max(dy, 0)) + Math.min(Math.max(dx, dy), 0);
};
const Poly = (...pts) => (x, y) => {
    const n = pts.length / 2; let d = Infinity; let inside = false;
    for (let i = 0, j = n - 1; i < n; j = i++) {
        const ax = pts[i * 2]; const ay = pts[(i * 2) + 1]; const bx = pts[j * 2]; const by = pts[(j * 2) + 1];
        d = Math.min(d, Line(ax, ay, bx, by, 0)(x, y));
        if ((ay > y) !== (by > y) && x < (((bx - ax) * (y - ay)) / (by - ay)) + ax) inside = !inside;
    }
    return inside ? -d : d;
};
const Union = (...s) => (x, y) => Math.min(...s.map((f) => f(x, y)));
const Cut = (shape, ...holes) => (x, y) => Math.max(shape(x, y), -Math.min(...holes.map((h) => h(x, y))));
const Both = (a, b) => (x, y) => Math.max(a(x, y), b(x, y));

function cog() {
    const teeth = [];
    for (let i = 0; i < 8; i++) {
        const a = (i / 8) * Math.PI * 2;
        teeth.push(Line(32 + (Math.cos(a) * 15), 32 + (Math.sin(a) * 15), 32 + (Math.cos(a) * 25), 32 + (Math.sin(a) * 25), 8));
    }
    return Cut(Union(Disc(32, 32, 17), ...teeth), Disc(32, 32, 7));
}

const book = () => Union(Cut(Box(14, 9, 36, 44), Line(21, 9, 21, 53, 2.5), Box(27, 18, 17, 3)), Poly(38, 52, 45, 52, 45, 61, 41.5, 57, 38, 61));

/** The placeholder set: names are what the USS refers to (ui-icon--<name>). */
const GLYPHS = [
    ['character', Union(Cut(Union(Disc(32, 28, 18), Box(14, 28, 36, 22)), Box(18, 29, 28, 5)), Line(32, 31, 32, 47, 4))],
    ['inventory', Union(Cut(Box(11, 24, 42, 30), Line(11, 35, 53, 35, 2.5)), Ring(32, 22, 10, 4.5), Disc(32, 37, 3.5))],
    ['loot', Cut(Union(Box(10, 28, 44, 24), Both(Disc(32, 34, 23), Box(10, 10, 44, 18))), Line(10, 29, 54, 29, 2.5), Box(29, 31, 6, 8))],
    ['journal', book()],
    ['quests', Union(Cut(Box(16, 12, 30, 40), Line(22, 22, 40, 22, 2.5), Line(22, 30, 40, 30, 2.5), Line(22, 38, 34, 38, 2.5)), Disc(16, 12, 5), Disc(46, 52, 5))],
    ['completed', Union(Line(13, 34, 26, 47, 8), Line(26, 47, 51, 17, 8))],
    ['failed', Union(Line(16, 16, 48, 48, 8), Line(48, 16, 16, 48, 8))],
    ['errands', Union(Line(32, 8, 32, 58, 5), Poly(12, 13, 46, 13, 54, 20.5, 46, 28, 12, 28), Poly(52, 33, 18, 33, 10, 40.5, 18, 48, 52, 48))],
    ['library', Union(Box(9, 43, 46, 11), Box(13, 30, 39, 11), Box(18, 17, 30, 11))],
    ['people', Union(Disc(23, 21, 8.5), Both(Disc(23, 52, 15), Box(0, 0, 64, 57)), Disc(43, 24, 7), Both(Disc(43, 52, 12.5), Box(0, 0, 64, 57)))],
    ['encyclopedia', Union(Poly(5, 18, 30, 13, 31, 51, 7, 55), Poly(59, 18, 34, 13, 33, 51, 57, 55))],
    ['hints', Union(Box(26, 30, 12, 23), Box(19, 53, 26, 5), Disc(32, 21, 5.5), Poly(32, 6, 37.5, 20, 26.5, 20))],
    ['controls', Cut(Union(Disc(32, 42, 16), Box(16, 24, 32, 18), Disc(32, 24, 16)), Line(32, 6, 32, 26, 2.5), Line(16, 27, 48, 27, 2.5))],
    ['map', Cut(Poly(7, 14, 23, 8, 41, 14, 57, 8, 57, 50, 41, 56, 23, 50, 7, 56), Line(23, 8, 23, 50, 2.5), Line(41, 14, 41, 56, 2.5))],
    ['options', cog()],
    ['save', Union(Poly(50, 5, 58, 10, 31, 44, 24, 47, 26, 40), Line(26, 43, 14, 58, 3))],
    ['spells', Union(Poly(30, 8, 35, 27, 54, 32, 35, 37, 30, 56, 25, 37, 6, 32, 25, 27), Poly(50, 6, 52, 12, 58, 14, 52, 16, 50, 22, 48, 16, 42, 14, 48, 12))],
    ['camp', Union(Disc(32, 29, 8.5), Poly(32, 6, 40.5, 27, 23.5, 27), Line(13, 50, 51, 41, 6), Line(13, 41, 51, 50, 6))],
];

/** A glyph painted like an inked brass stamp: warm light-to-dark fill, a dark outline, a little wear (as V-3's set). */
function icon(shape) {
    const size = 64;
    const img = new Image(size, size);
    for (let y = 0; y < size; y++) {
        for (let x = 0; x < size; x++) {
            const d = shape(x + 0.5, y + 0.5);
            const fill = clamp01(0.5 - d);
            const outline = clamp01(0.5 - (d - 2.5));
            const wear = (fbm(x * 0.15, y * 0.15, 5, 2) - 0.5) * 0.22;
            const inner = mix([0.98, 0.9, 0.7], [0.72, 0.55, 0.3], clamp01((y / size) + wear));
            img.set(x, y, mix([0.1, 0.07, 0.05], inner, fill), outline);
        }
    }
    return img;
}

// ---------- output ----------

const META = (guid) => `fileFormatVersion: 2
guid: ${guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 0
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {x: 0.5, y: 0.5}
  spritePixelsToUnits: 100
  spriteBorder: {x: 0, y: 0, z: 0, w: 0}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationMethod: 0
  spriteTessellationDetail: -1
  spriteGeometrySubdivision: -1
  textureType: 0
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData:
    physicsShape: []
    bones: []
    spriteID:
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {}
  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData:
  assetBundleName:
  assetBundleVariant:
`;

const FOLDER_META = (guid) => `fileFormatVersion: 2
guid: ${guid}
folderAsset: yes
DefaultImporter:
  externalObjects: {}
  userData:
  assetBundleName:
  assetBundleVariant:
`;

/** A GUID from the asset's path, so a rebuild (or a fresh clone) always gives the same one. */
const guidFor = (path) => createHash('md5').update('crpg-qb8:' + relative(ROOT, path).replace(/\\/g, '/')).digest('hex');

function writeMetaOnce(path, text) {
    if (!existsSync(path)) writeFileSync(path, text);
}

function ensureFolder(path) {
    if (!existsSync(path)) mkdirSync(path, { recursive: true });
    writeMetaOnce(path + '.meta', FOLDER_META(guidFor(path)));
}

const written = [];
function save(folder, name, img) {
    const path = join(folder, name + '.png');
    writeFileSync(path, img.toPng());
    writeMetaOnce(path + '.meta', META(guidFor(path)));
    written.push({ name, img });
}

ensureFolder(OUT);
ensureFolder(ICONS);

const BRASS = [BRASS_DARK, BRASS_MID, BRASS_LIGHT];
save(OUT, 'frame_wood', panel({ size: 256, slice: SLICES.frame_wood, lip: 3, band: 10, surface: wood, seed: 11, metalColors: BRASS, cornerR: 9 }));
save(OUT, 'frame_parchment', panel({ size: 256, slice: SLICES.frame_parchment, lip: 4, band: 8, surface: parchment, seed: 23, metalColors: [scale(WOOD_DARK, 0.8), WOOD_LIGHT, [0.45, 0.33, 0.2]], cornerR: 8, innerShadow: 0.6, shadowFloor: 0.62 }));
save(OUT, 'frame_dark', panel({ size: 128, slice: SLICES.frame_dark, lip: 2, band: 5, surface: (x, y, s) => scale(wood(x, y, s), 0.72), seed: 31, metalColors: [IRON_DARK, mix(IRON_LIGHT, BRASS_MID, 0.4), mix(IRON_LIGHT, BRASS_LIGHT, 0.5)], cornerR: 4 }));
save(OUT, 'frame_tip', panel({ size: 64, slice: SLICES.frame_tip, lip: 1, band: 3, surface: (x, y, s) => scale(wood(x * 0.5, y * 0.5, s), 0.55), seed: 41, metalColors: BRASS, cornerR: 3, rounded: 2, innerShadow: 0.6 }));
save(OUT, 'icon_frame', panel({ size: 48, slice: SLICES.icon_frame, lip: 1, band: 3, surface: (x, y, s) => scale(wood(x, y, s), 0.45 + (0.25 * (1 - (Math.hypot(x - 24, y - 24) / 34)))), seed: 53, metalColors: BRASS, cornerR: 0, rounded: 4, innerShadow: 0.5 }));
save(OUT, 'header_band', headerBand(256, 40, 61));
save(OUT, 'divider', divider(256, 12, 71));
for (const [name, shape] of GLYPHS) save(ICONS, 'ui-' + name, icon(shape));

// The contact sheet: every piece on a mid-dark ground, frames at a typical stretched size, for review (not used in game).
{
    const cell = 140; const cols = 8;
    const icons = written.filter((w) => w.name.startsWith('ui-'));
    const rows = 3 + Math.ceil(icons.length / cols);
    const sheet = new Image(cols * cell, rows * cell);
    for (let y = 0; y < sheet.h; y++) for (let x = 0; x < sheet.w; x++) sheet.set(x, y, [0.16, 0.14, 0.12], 1);
    const blit = (img, ox, oy, w, h, slice) => {
        // A 9-slice blit (nearest sampling) so the frames show as they will on screen.
        const map = (v, size, src) => (v < slice ? v : v >= size - slice ? src - (size - v) : slice + Math.floor(((v - slice) / (size - (2 * slice))) * (src - (2 * slice))));
        for (let y = 0; y < h; y++) {
            for (let x = 0; x < w; x++) {
                const sx = slice ? map(x, w, img.w) : Math.floor((x / w) * img.w);
                const sy = slice ? map(y, h, img.h) : Math.floor((y / h) * img.h);
                const [r, g, b, a] = img.get(Math.min(img.w - 1, sx), Math.min(img.h - 1, sy));
                const [br, bg, bb] = sheet.get(ox + x, oy + y);
                sheet.set(ox + x, oy + y, [lerp(br, r, a), lerp(bg, g, a), lerp(bb, b, a)], 1);
            }
        }
    };
    const byName = (n) => written.find((w) => w.name === n).img;
    ['frame_wood', 'frame_parchment', 'frame_dark', 'frame_tip'].forEach((n, i) => blit(byName(n), (i * cell * 2) + 10, 10, (cell * 2) - 20, (cell * 2) - 20, SLICES[n]));
    blit(byName('icon_frame'), 30, (2 * cell) + 20, 96, 96, SLICES.icon_frame);
    blit(byName('header_band'), 180, (2 * cell) + 30, 600, 40, SLICES.header_band);
    blit(byName('divider'), 180, (2 * cell) + 100, 600, 12, SLICES.divider);
    icons.forEach((ic, i) => {
        const ox = ((i % cols) * cell) + 30; const oy = (3 * cell) + (Math.floor(i / cols) * cell) + 20;
        blit(written.find((w) => w.name === 'icon_frame').img, ox, oy, 80, 80, 12);
        blit(ic.img, ox + 8, oy + 8, 64, 64, 0);
    });
    mkdirSync(dirname(SHEET), { recursive: true });
    writeFileSync(SHEET, sheet.toPng());
}

console.log(`QB-8 UI art: ${written.length} textures in ${relative(ROOT, OUT)}, sheet at ${relative(ROOT, SHEET)}`);
