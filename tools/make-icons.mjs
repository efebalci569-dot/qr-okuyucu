// İkonları üretir: extension/icons/*.png + desktop/Assets/app.ico (bağımlılık yok)
// Çalıştır: node tools/make-icons.mjs
import { deflateSync, crc32 } from 'node:zlib';
import { writeFileSync, mkdirSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');

const BG = [15, 118, 110], BG2 = [11, 18, 32], WHITE = [255, 255, 255], SCAN = [94, 234, 212];

function inRoundRect(x, y, x0, y0, x1, y1, r) {
  if (x < x0 || x > x1 || y < y0 || y > y1) return false;
  const cx = Math.min(Math.max(x, x0 + r), x1 - r), cy = Math.min(Math.max(y, y0 + r), y1 - r);
  return (x - cx) ** 2 + (y - cy) ** 2 <= r * r;
}

// Birim karede (0..1) renk döndürür; null = şeffaf
function shade(x, y) {
  if (!inRoundRect(x, y, 0.02, 0.02, 0.98, 0.98, 0.22)) return null;
  let c = BG;
  const finder = (fx, fy) => {
    const s = 0.26;
    if (!inRoundRect(x, y, fx, fy, fx + s, fy + s, 0.05)) return null;
    if (inRoundRect(x, y, fx + 0.075, fy + 0.075, fx + s - 0.075, fy + s - 0.075, 0.02)) return WHITE;
    if (inRoundRect(x, y, fx + 0.045, fy + 0.045, fx + s - 0.045, fy + s - 0.045, 0.03)) return BG;
    return WHITE;
  };
  c = finder(0.14, 0.14) || finder(0.60, 0.14) || finder(0.14, 0.60) || c;
  // sağ alt veri modülleri
  const dots = [[0.62, 0.62], [0.76, 0.62], [0.62, 0.76], [0.76, 0.76]];
  if (dots.some(([dx, dy], i) => i !== 1 && inRoundRect(x, y, dx, dy, dx + 0.1, dy + 0.1, 0.02))) c = WHITE;
  // tarama çizgisi
  if (Math.abs(y - 0.5) < 0.028 && x > 0.08 && x < 0.92) c = SCAN;
  return c;
}

function render(size) {
  const ss = 4, buf = Buffer.alloc(size * size * 4);
  for (let py = 0; py < size; py++) for (let px = 0; px < size; px++) {
    let r = 0, g = 0, b = 0, a = 0;
    for (let sy = 0; sy < ss; sy++) for (let sx = 0; sx < ss; sx++) {
      const c = shade((px + (sx + 0.5) / ss) / size, (py + (sy + 0.5) / ss) / size);
      if (c) { r += c[0]; g += c[1]; b += c[2]; a++; }
    }
    const i = (py * size + px) * 4;
    if (a) { buf[i] = r / a; buf[i + 1] = g / a; buf[i + 2] = b / a; buf[i + 3] = (a / (ss * ss)) * 255; }
  }
  return buf;
}

function png(size) {
  const rgba = render(size);
  const raw = Buffer.alloc((size * 4 + 1) * size);
  for (let y = 0; y < size; y++) rgba.copy(raw, y * (size * 4 + 1) + 1, y * size * 4, (y + 1) * size * 4);
  const chunk = (type, data) => {
    const len = Buffer.alloc(4); len.writeUInt32BE(data.length);
    const td = Buffer.concat([Buffer.from(type), data]);
    const crc = Buffer.alloc(4); crc.writeUInt32BE(crc32(td) >>> 0);
    return Buffer.concat([len, td, crc]);
  };
  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(size, 0); ihdr.writeUInt32BE(size, 4);
  ihdr[8] = 8; ihdr[9] = 6;
  return Buffer.concat([
    Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]),
    chunk('IHDR', ihdr), chunk('IDAT', deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0)),
  ]);
}

function ico(sizes) {
  const pngs = sizes.map(png);
  const head = Buffer.alloc(6 + 16 * sizes.length);
  head.writeUInt16LE(0, 0); head.writeUInt16LE(1, 2); head.writeUInt16LE(sizes.length, 4);
  let offset = head.length;
  sizes.forEach((s, i) => {
    const e = 6 + i * 16;
    head[e] = s >= 256 ? 0 : s; head[e + 1] = s >= 256 ? 0 : s;
    head.writeUInt16LE(1, e + 4); head.writeUInt16LE(32, e + 6);
    head.writeUInt32LE(pngs[i].length, e + 8); head.writeUInt32LE(offset, e + 12);
    offset += pngs[i].length;
  });
  return Buffer.concat([head, ...pngs]);
}

mkdirSync(join(root, 'extension/icons'), { recursive: true });
for (const s of [16, 32, 48, 128]) writeFileSync(join(root, `extension/icons/icon${s}.png`), png(s));
mkdirSync(join(root, 'desktop/Assets'), { recursive: true });
writeFileSync(join(root, 'desktop/Assets/app.ico'), ico([16, 24, 32, 48, 64, 256]));
writeFileSync(join(root, 'desktop/Assets/icon256.png'), png(256));
console.log('İkonlar üretildi.');
