// QB-2: the tailings ponds' warning board. Run: node Tools/Art/build-keep-out-sign.mjs
//
// Writes Assets/_Project/Art/Water/Textures/T_keep_out_sign.png (256 x 128): three weathered planks with "KEEP OUT"
// daubed big in dark tar and "SOFT GROUND" smaller under it, drips and wear knocked out of the paint. Painted with a
// blocky hand-made letter set (below) rather than a font, so it reads as crude and rebuilds the same every time.
import { deflateSync } from 'node:zlib';
import { writeFileSync, mkdirSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = resolve(dirname(fileURLToPath(import.meta.url)), '..', '..');
const OUT = join(ROOT, 'Assets', '_Project', 'Art', 'Water', 'Textures', 'T_keep_out_sign.png');
const W = 256;
const H = 128;

function hash(ix, iy, seed) {
  let h = (ix * 374761393 + iy * 668265263 + seed * 2147483647) | 0;
  h = Math.imul(h ^ (h >>> 13), 1274126177);
  return ((h ^ (h >>> 16)) >>> 0) / 4294967295;
}

function valueNoise(x, y, seed) {
  const ix = Math.floor(x), iy = Math.floor(y);
  const fx = x - ix, fy = y - iy;
  const sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy);
  const a = hash(ix, iy, seed), b = hash(ix + 1, iy, seed), c = hash(ix, iy + 1, seed), d = hash(ix + 1, iy + 1, seed);
  return a + (b - a) * sx + (c - a) * sy + (a - b - c + d) * sx * sy;
}

function fbm(x, y, seed, octaves = 4) {
  let total = 0, amp = 0.5, freq = 1;
  for (let i = 0; i < octaves; i++) { total += valueNoise(x * freq, y * freq, seed + i) * amp; amp *= 0.5; freq *= 2; }
  return total;
}

// A 5 x 7 letter set, only the letters the board needs.
const GLYPHS = {
  K: ['10001', '10010', '10100', '11000', '10100', '10010', '10001'],
  E: ['11111', '10000', '10000', '11110', '10000', '10000', '11111'],
  P: ['11110', '10001', '10001', '11110', '10000', '10000', '10000'],
  O: ['01110', '10001', '10001', '10001', '10001', '10001', '01110'],
  U: ['10001', '10001', '10001', '10001', '10001', '10001', '01110'],
  T: ['11111', '00100', '00100', '00100', '00100', '00100', '00100'],
  S: ['01111', '10000', '10000', '01110', '00001', '00001', '11110'],
  F: ['11111', '10000', '10000', '11110', '10000', '10000', '10000'],
  G: ['01110', '10001', '10000', '10111', '10001', '10001', '01110'],
  R: ['11110', '10001', '10001', '11110', '10100', '10010', '10001'],
  N: ['10001', '11001', '10101', '10011', '10001', '10001', '10001'],
  D: ['11110', '10001', '10001', '10001', '10001', '10001', '11110'],
  ' ': ['00000', '00000', '00000', '00000', '00000', '00000', '00000'],
};

const px = new Float32Array(W * H * 3);
const paint = new Float32Array(W * H); // how much tar covers each pixel

// The planks: three boards, grain along x, dark gaps, a weathered grey-brown.
for (let y = 0; y < H; y++) {
  for (let x = 0; x < W; x++) {
    const board = Math.floor(y / (H / 3));
    const inBoard = (y % (H / 3)) / (H / 3);
    const grain = fbm(x * 0.02 + board * 7, y * 0.35, 11 + board, 4);
    const knots = Math.max(0, 1 - Math.hypot((x - 60 - board * 70) / 7, (inBoard - 0.5) * 42 / 6));
    const weather = fbm(x * 0.05, y * 0.05, 3, 3);
    let v = 0.42 + 0.22 * grain - 0.12 * knots - 0.1 * weather;
    const gap = inBoard < 0.04 || inBoard > 0.96 ? 0.45 : 1;
    const i = (y * W + x) * 3;
    px[i] = v * 0.86 * gap;
    px[i + 1] = v * 0.78 * gap;
    px[i + 2] = v * 0.66 * gap;
  }
}

// Daub a line of text: each glyph cell is a rough blob of tar, the stroke wobbles, and drips run down.
function daub(text, cx, cy, cell, seed) {
  const width = text.length * 6 * cell - cell;
  const x0 = Math.round(cx - width / 2);
  const y0 = Math.round(cy - (7 * cell) / 2);
  for (let c = 0; c < text.length; c++) {
    const glyph = GLYPHS[text[c]];
    const lean = (hash(c, 0, seed) - 0.5) * 0.12;
    const lift = (hash(c, 1, seed) - 0.5) * cell * 0.8;
    for (let gy = 0; gy < 7; gy++) {
      for (let gx = 0; gx < 5; gx++) {
        if (glyph[gy][gx] !== '1') continue;
        const bx = x0 + (c * 6 + gx) * cell + gy * cell * lean;
        const by = y0 + gy * cell + lift;
        const r = cell * 0.78;
        for (let y = Math.floor(by - r); y <= Math.ceil(by + cell + r); y++) {
          for (let x = Math.floor(bx - r); x <= Math.ceil(bx + cell + r); x++) {
            if (x < 0 || y < 0 || x >= W || y >= H) continue;
            const dx = Math.max(0, Math.abs(x - (bx + cell / 2)) - cell / 2);
            const dy = Math.max(0, Math.abs(y - (by + cell / 2)) - cell / 2);
            const d = Math.hypot(dx, dy) + (fbm(x * 0.3, y * 0.3, seed + 5, 2) - 0.5) * cell * 0.45;
            if (d < r * 0.4) paint[y * W + x] = 1;
          }
        }
        // A drip off the bottom of some strokes.
        if ((gy === 6 || glyph[gy + 1]?.[gx] !== '1') && hash(c * 7 + gx, gy, seed + 9) > 0.72) {
          const len = 3 + hash(c, gx + gy, seed + 3) * cell * 3;
          const dx = Math.round(bx + cell * (0.3 + 0.4 * hash(gx, c, seed)));
          for (let k = 0; k < len; k++) {
            const y = Math.round(by + cell + k);
            if (y < H) { paint[y * W + dx] = 1; if (k < len * 0.6 && dx + 1 < W) paint[y * W + dx + 1] = 1; }
          }
        }
      }
    }
  }
}

daub('KEEP OUT', W / 2, 50, 5, 21);
daub('SOFT GROUND', W / 2, 101, 2.4, 37);

// The tar: near-black, thinner where it has worn off the grain, flaked in places.
for (let y = 0; y < H; y++) {
  for (let x = 0; x < W; x++) {
    let t = paint[y * W + x];
    if (t <= 0) continue;
    const wear = fbm(x * 0.12, y * 0.6, 51, 3);
    t *= wear > 0.62 ? 0.35 : 0.92;
    const i = (y * W + x) * 3;
    px[i] = px[i] * (1 - t) + 0.07 * t;
    px[i + 1] = px[i + 1] * (1 - t) + 0.065 * t;
    px[i + 2] = px[i + 2] * (1 - t) + 0.06 * t;
  }
}

// Grime toward the bottom (splash from the mud) and the board's edges.
for (let y = 0; y < H; y++) {
  for (let x = 0; x < W; x++) {
    const edge = Math.min(x, W - 1 - x, y, H - 1 - y);
    const grime = Math.max(0, (y / H - 0.6) * 1.4) * (0.6 + 0.4 * fbm(x * 0.08, y * 0.08, 77, 3)) + Math.max(0, 1 - edge / 6) * 0.35;
    const i = (y * W + x) * 3;
    for (let k = 0; k < 3; k++) px[i + k] *= 1 - 0.45 * Math.min(1, grime);
  }
}

// PNG (RGB, 8 bit).
function crc32(buf) {
  let c, crc = 0xffffffff;
  for (let n = 0; n < buf.length; n++) {
    c = (crc ^ buf[n]) & 0xff;
    for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1;
    crc = (crc >>> 8) ^ c;
  }
  return (crc ^ 0xffffffff) >>> 0;
}

function chunk(type, data) {
  const len = Buffer.alloc(4); len.writeUInt32BE(data.length);
  const td = Buffer.concat([Buffer.from(type, 'ascii'), data]);
  const crc = Buffer.alloc(4); crc.writeUInt32BE(crc32(td));
  return Buffer.concat([len, td, crc]);
}

const raw = Buffer.alloc((W * 3 + 1) * H);
for (let y = 0; y < H; y++) {
  raw[y * (W * 3 + 1)] = 0;
  for (let x = 0; x < W * 3; x++) raw[y * (W * 3 + 1) + 1 + x] = Math.max(0, Math.min(255, Math.round(Math.pow(px[y * W * 3 + x], 1 / 1.0) * 255)));
}

const ihdr = Buffer.alloc(13);
ihdr.writeUInt32BE(W, 0); ihdr.writeUInt32BE(H, 4); ihdr[8] = 8; ihdr[9] = 2; ihdr[10] = 0; ihdr[11] = 0; ihdr[12] = 0;
const png = Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr), chunk('IDAT', deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
mkdirSync(dirname(OUT), { recursive: true });
writeFileSync(OUT, png);
console.log(`wrote ${OUT} (${png.length} bytes)`);
