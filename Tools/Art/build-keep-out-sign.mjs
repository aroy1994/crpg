// QB-2: the tailings ponds' warning board. Run: node Tools/Art/build-keep-out-sign.mjs [--preview <folder>]
//
// Writes Assets/_Project/Art/Water/Textures/T_keep_out_sign.png (256 x 128): three weathered planks with "KEEP OUT"
// brushed big in dark tar and "SOFT GROUND" smaller under it. Batch 16: the letters are brush strokes, not a font or a
// pixel grid. Each letter is a few strokes (below) swept with a round brush that swells where it lands, thins and
// goes dry towards the end of the stroke (bristle streaks), wobbles a little, and sometimes drips. It rebuilds the
// same every time. --preview also writes a 4x close-up and a "game distance" view (the board shrunk to the ~150 px it
// covers on a 1080p screen from about 20 m, then blown up) so the lettering can be checked for readability.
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

// ---- The letters: strokes in letter space (x across, y down, the letter is 1 tall), in the order a hand paints them.
// Plain sturdy capitals, the way a miner would letter a board, only the ones this board needs.
function arc(cx, cy, rx, ry, fromDeg, toDeg, steps = 14) {
  const pts = [];
  for (let i = 0; i <= steps; i++) {
    const a = ((fromDeg + ((toDeg - fromDeg) * i) / steps) * Math.PI) / 180;
    pts.push([cx + rx * Math.cos(a), cy - ry * Math.sin(a)]);
  }
  return pts;
}

const LETTERS = {
  K: { w: 0.66, strokes: [[[0.1, 0], [0.1, 1]], [[0.6, 0.01], [0.13, 0.56]], [[0.3, 0.38], [0.64, 1]]] },
  E: { w: 0.58, strokes: [[[0.1, 0], [0.1, 1]], [[0.1, 0.02], [0.56, 0]], [[0.1, 0.49], [0.46, 0.5]], [[0.1, 0.98], [0.58, 1]]] },
  P: { w: 0.6, strokes: [[[0.1, 1], [0.1, 0]], [[0.1, 0.02], [0.36, 0.01], [0.54, 0.1], [0.58, 0.26], [0.52, 0.42], [0.34, 0.52], [0.1, 0.53]]] },
  O: { w: 0.74, strokes: [arc(0.37, 0.5, 0.33, 0.5, 100, 470, 20)] },
  U: { w: 0.68, strokes: [[[0.08, 0], [0.08, 0.62], [0.13, 0.86], [0.34, 1], [0.56, 0.86], [0.61, 0.62], [0.61, 0]]] },
  T: { w: 0.66, strokes: [[[0, 0.03], [0.66, 0]], [[0.33, 0.02], [0.34, 1]]] },
  S: { w: 0.6, strokes: [[[0.56, 0.12], [0.42, 0.01], [0.22, 0.01], [0.08, 0.13], [0.1, 0.32], [0.3, 0.46], [0.5, 0.58], [0.58, 0.76], [0.5, 0.93], [0.3, 1], [0.1, 0.96], [0.02, 0.86]]] },
  F: { w: 0.54, strokes: [[[0.1, 0], [0.1, 1]], [[0.1, 0.02], [0.54, 0]], [[0.1, 0.49], [0.44, 0.5]]] },
  G: { w: 0.72, strokes: [arc(0.37, 0.5, 0.34, 0.5, 40, 340, 18), [[0.4, 0.57], [0.7, 0.57], [0.69, 0.9]]] },
  R: { w: 0.62, strokes: [[[0.1, 1], [0.1, 0]], [[0.1, 0.02], [0.36, 0.01], [0.54, 0.1], [0.58, 0.26], [0.52, 0.42], [0.34, 0.52], [0.1, 0.53]], [[0.32, 0.52], [0.62, 1]]] },
  N: { w: 0.7, strokes: [[[0.1, 1], [0.1, 0]], [[0.11, 0], [0.6, 1]], [[0.61, 1], [0.6, 0]]] },
  D: { w: 0.68, strokes: [[[0.1, 0], [0.1, 1]], [[0.1, 0.02], [0.32, 0.02], [0.54, 0.14], [0.64, 0.5], [0.54, 0.86], [0.32, 0.98], [0.1, 0.98]]] },
  ' ': { w: 0.3, strokes: [] },
};

// Catmull-Rom through the points, so curved letters sweep instead of bending at corners.
function smooth(points, per = 6) {
  if (points.length < 3) return points;
  const out = [];
  for (let i = 0; i < points.length - 1; i++) {
    const p0 = points[Math.max(0, i - 1)], p1 = points[i], p2 = points[i + 1], p3 = points[Math.min(points.length - 1, i + 2)];
    for (let k = 0; k < per; k++) {
      const t = k / per, t2 = t * t, t3 = t2 * t;
      const f = (a, b, c, d) => 0.5 * (2 * b + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (-a + 3 * b - 3 * c + d) * t3);
      out.push([f(p0[0], p1[0], p2[0], p3[0]), f(p0[1], p1[1], p2[1], p3[1])]);
    }
  }
  out.push(points[points.length - 1]);
  return out;
}

// ---- The planks: three boards, grain along x, dark gaps, a weathered grey-brown.
const px = new Float32Array(W * H * 3);
const paint = new Float32Array(W * H); // how much tar covers each pixel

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

// ---- The brush.
// Sweeps a round brush of radius r along a path (pixel coordinates). Each pixel keeps the most paint any dab gave it.
// Across the brush, bristle streaks: near the end of a stroke the brush runs dry and some streaks leave bare wood.
function brush(path, r, seed, dryFrom = 0.7) {
  const pts = [];
  let total = 0;
  for (let i = 0; i < path.length; i++) {
    if (i > 0) total += Math.hypot(path[i][0] - path[i - 1][0], path[i][1] - path[i - 1][1]);
    pts.push({ x: path[i][0], y: path[i][1], at: total });
  }

  if (total < 0.5) return;
  const step = 0.35;
  let seg = 0;
  for (let d = 0; d <= total; d += step) {
    while (seg < pts.length - 2 && pts[seg + 1].at < d) seg++;
    const a = pts[seg], b = pts[seg + 1];
    const t = b.at > a.at ? (d - a.at) / (b.at - a.at) : 0;
    const s = d / total;
    // Tangent and normal, then a slow wobble of the hand across the stroke.
    let tx = b.x - a.x, ty = b.y - a.y;
    const tl = Math.hypot(tx, ty) || 1;
    tx /= tl; ty /= tl;
    const nx = -ty, ny = tx;
    const wobble = (valueNoise(d * 0.08, 0.5, seed) - 0.5) * r * 0.35;
    const cx = a.x + (b.x - a.x) * t + nx * wobble;
    const cy = a.y + (b.y - a.y) * t + ny * wobble;
    // Pressure: the brush lands full, swells a touch, and lifts off thinner.
    const press = (s < 0.08 ? 1.08 : 1) * (1 - 0.25 * Math.max(0, (s - 0.75) / 0.25)) * (0.92 + 0.16 * valueNoise(d * 0.05, 3.5, seed + 1));
    const rr = r * press;
    const dry = Math.max(0, (s - dryFrom) / (1 - dryFrom));
    for (let y = Math.floor(cy - rr - 1); y <= Math.ceil(cy + rr + 1); y++) {
      for (let x = Math.floor(cx - rr - 1); x <= Math.ceil(cx + rr + 1); x++) {
        if (x < 0 || y < 0 || x >= W || y >= H) continue;
        const dx = x + 0.5 - cx, dy = y + 0.5 - cy;
        const ragged = (valueNoise(x * 0.7, y * 0.7, seed + 7) - 0.5) * 0.9; // a rough, not a ruled, edge
        let cov = Math.min(1, Math.max(0, rr - Math.hypot(dx, dy) + 0.5 + ragged));
        if (cov <= 0) continue;
        // Bristle streaks run along the stroke: which streak a pixel is in depends on its place across the brush.
        const across = (dx * nx + dy * ny) / rr;
        const streak = valueNoise(across * 3.2 + 10, d * 0.04, seed + 13);
        if (streak < 0.2 + dry * 0.6) cov *= 0.3 + 0.35 * (1 - dry);
        const i = y * W + x;
        if (cov > paint[i]) paint[i] = cov;
      }
    }
  }
}

// A drip running down from (x, y): a thin line that thickens into a bead at its end.
function drip(x, y, len, r) {
  const path = [];
  for (let k = 0; k <= len; k += 1) path.push([x + Math.sin(k * 0.3) * 0.3, y + k]);
  brush(path, r, 99, 1);
  brush([[x, y + len], [x, y + len + 0.6]], r * 1.5, 98, 1);
}

// Paints a line of text centred at (cx, cy) with letters `size` pixels tall and a brush of radius `r`.
function letter(text, cx, cy, size, r, seed, drips) {
  const gap = 0.13;
  let width = 0;
  for (const ch of text) width += (LETTERS[ch].w + gap) * size;
  width -= gap * size;
  let x = cx - width / 2;
  [...text].forEach((ch, c) => {
    const glyph = LETTERS[ch];
    // A hand doesn't keep a ruler's line: each letter sits a little high or low, leans, and is a touch bigger or smaller.
    const scale = size * (0.96 + 0.08 * hash(c, 2, seed));
    const lift = (hash(c, 1, seed) - 0.5) * size * 0.07;
    const lean = (hash(c, 0, seed) - 0.5) * 0.08;
    const top = cy - scale / 2 + lift;
    glyph.strokes.forEach((stroke, k) => {
      const path = smooth(stroke).map(([u, v]) => [x + (u + (0.5 - v) * lean) * scale, top + v * scale]);
      brush(path, r, seed + c * 31 + k * 7);
      // Some downstrokes that end on the baseline let a drip of tar run.
      const end = stroke[stroke.length - 1];
      if (drips && end[1] > 0.95 && hash(c, k, seed + 5) > 0.72) {
        const [ex, ey] = path[path.length - 1];
        drip(ex + (hash(k, c, seed) - 0.5) * r, ey + r * 0.4, 3 + hash(c, k, seed + 8) * size * 0.22, Math.max(0.9, r * 0.32));
      }
    });
    x += (glyph.w + gap) * scale;
  });
}

letter('KEEP OUT', W / 2, 44, 40, 4.2, 21, true);
letter('SOFT GROUND', W / 2, 104, 25, 2.6, 37, false);

// ---- The tar: near-black, thinner where it has soaked into the grain or flaked off. Kept dark enough to read.
for (let y = 0; y < H; y++) {
  for (let x = 0; x < W; x++) {
    let t = paint[y * W + x];
    if (t <= 0) continue;
    const wear = fbm(x * 0.12, y * 0.6, 51, 3);
    t *= wear > 0.66 ? 0.55 : 0.94;
    const i = (y * W + x) * 3;
    px[i] = px[i] * (1 - t) + 0.07 * t;
    px[i + 1] = px[i + 1] * (1 - t) + 0.062 * t;
    px[i + 2] = px[i + 2] * (1 - t) + 0.055 * t;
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

// ---- PNG (RGB, 8 bit).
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

function encodePng(rgb, w, h) {
  const raw = Buffer.alloc((w * 3 + 1) * h);
  for (let y = 0; y < h; y++) {
    raw[y * (w * 3 + 1)] = 0;
    for (let x = 0; x < w * 3; x++) raw[y * (w * 3 + 1) + 1 + x] = Math.max(0, Math.min(255, Math.round(rgb[y * w * 3 + x] * 255)));
  }

  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr[8] = 8; ihdr[9] = 2; ihdr[10] = 0; ihdr[11] = 0; ihdr[12] = 0;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr), chunk('IDAT', deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}

const png = encodePng(px, W, H);
mkdirSync(dirname(OUT), { recursive: true });
writeFileSync(OUT, png);
console.log(`wrote ${OUT} (${png.length} bytes)`);

// ---- Previews (not part of the game): a close-up, and the board as small as it is on screen in play.
function resample(src, sw, sh, dw, dh) {
  // Box filter going down, nearest going up: the small view averages like a GPU's mip, the big one shows pixels.
  const out = new Float32Array(dw * dh * 3);
  for (let y = 0; y < dh; y++) {
    for (let x = 0; x < dw; x++) {
      const x0 = Math.floor((x * sw) / dw), x1 = Math.max(x0 + 1, Math.floor(((x + 1) * sw) / dw));
      const y0 = Math.floor((y * sh) / dh), y1 = Math.max(y0 + 1, Math.floor(((y + 1) * sh) / dh));
      for (let k = 0; k < 3; k++) {
        let sum = 0;
        for (let yy = y0; yy < y1; yy++) for (let xx = x0; xx < x1; xx++) sum += src[(yy * sw + xx) * 3 + k];
        out[(y * dw + x) * 3 + k] = sum / ((x1 - x0) * (y1 - y0));
      }
    }
  }
  return out;
}

const previewAt = process.argv.indexOf('--preview');
if (previewAt >= 0 && process.argv[previewAt + 1]) {
  const dir = resolve(process.argv[previewAt + 1]);
  mkdirSync(dir, { recursive: true });
  writeFileSync(join(dir, 'keep-out-close.png'), encodePng(resample(px, W, H, W * 4, H * 4), W * 4, H * 4));
  // About 150 x 75 px on a 1080p screen from 20 m with the camera 50 degrees down (foreshortened a little).
  const small = resample(px, W, H, 150, 62);
  writeFileSync(join(dir, 'keep-out-game.png'), encodePng(resample(small, 150, 62, 600, 248), 600, 248));
  console.log(`previews in ${dir}`);
}
