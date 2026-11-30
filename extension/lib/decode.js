/* QR Okuyucu — ortak çözümleme yardımcıları.
 * Service worker (importScripts) ve popup (script etiketi) içinde çalışır.
 * jsQR global olarak yüklenmiş olmalı. */
(function (g) {
  'use strict';

  const MAX_CODES = 12;

  /** Bir piksel tamponunda bulunan tüm QR'ları döndürür.
   *  jsQR tek seferde bir kod bulur; bulunan kodun alanı beyaza boyanıp tekrar taranır. */
  function decodeAll(rgba, width, height) {
    const data = new Uint8ClampedArray(rgba); // kopya: tampon değiştirilecek
    const results = [];
    const seen = new Set();

    for (let i = 0; i < MAX_CODES; i++) {
      const code = g.jsQR(data, width, height, { inversionAttempts: 'attemptBoth' });
      if (!code) break;

      const text = code.data || bytesToText(code.binaryData);
      const loc = code.location;
      const xs = [loc.topLeftCorner.x, loc.topRightCorner.x, loc.bottomLeftCorner.x, loc.bottomRightCorner.x];
      const ys = [loc.topLeftCorner.y, loc.topRightCorner.y, loc.bottomLeftCorner.y, loc.bottomRightCorner.y];
      const box = {
        x: Math.min(...xs), y: Math.min(...ys),
        w: Math.max(...xs) - Math.min(...xs), h: Math.max(...ys) - Math.min(...ys),
      };

      if (!seen.has(text)) {
        seen.add(text);
        results.push({ text, box });
      }

      // Bulunan kodu sil (kenar boşluğu ile) ki bir sonraki tur diğerlerini bulsun.
      const pad = Math.max(box.w, box.h) * 0.12 + 4;
      fillWhite(data, width, height, box.x - pad, box.y - pad, box.w + pad * 2, box.h + pad * 2);
    }
    return results;
  }

  function fillWhite(data, width, height, x, y, w, h) {
    const x0 = Math.max(0, Math.floor(x)), y0 = Math.max(0, Math.floor(y));
    const x1 = Math.min(width, Math.ceil(x + w)), y1 = Math.min(height, Math.ceil(y + h));
    for (let yy = y0; yy < y1; yy++) {
      let p = (yy * width + x0) * 4;
      for (let xx = x0; xx < x1; xx++, p += 4) {
        data[p] = data[p + 1] = data[p + 2] = 255;
        data[p + 3] = 255;
      }
    }
  }

  function bytesToText(bytes) {
    if (!bytes || !bytes.length) return '';
    try { return new TextDecoder('utf-8', { fatal: true }).decode(new Uint8Array(bytes)); }
    catch { return new TextDecoder('iso-8859-1').decode(new Uint8Array(bytes)); }
  }

  function drawToPixels(source, crop, scale) {
    const w = Math.max(1, Math.round(crop.w * scale));
    const h = Math.max(1, Math.round(crop.h * scale));
    const canvas = new OffscreenCanvas(w, h);
    const ctx = canvas.getContext('2d', { willReadFrequently: true });
    ctx.imageSmoothingEnabled = scale < 1; // büyütürken keskin kenar istiyoruz
    ctx.fillStyle = '#fff';
    ctx.fillRect(0, 0, w, h);
    ctx.drawImage(source, crop.x, crop.y, crop.w, crop.h, 0, 0, w, h);
    return { pixels: ctx.getImageData(0, 0, w, h).data, w, h };
  }

  /** source: ImageBitmap / canvas / img. crop: {x,y,w,h} kaynak pikselinde (opsiyonel). */
  function decodeSource(source, crop) {
    const sw = source.width, sh = source.height;
    let c = crop ? clampRect(crop, sw, sh) : { x: 0, y: 0, w: sw, h: sh };
    if (c.w < 4 || c.h < 4) return [];

    const maxDim = Math.max(c.w, c.h);
    const scales = [1];
    if (maxDim < 1400) scales.push(Math.min(3, 1400 / maxDim) >= 2 ? 2 : 1.5); // küçük QR'lar
    if (maxDim > 2200) scales.push(0.5);                                        // dev ekranlar

    for (const s of scales) {
      const { pixels, w, h } = drawToPixels(source, c, s);
      const found = decodeAll(pixels, w, h);
      if (found.length) {
        // kutuları kaynak koordinatına geri çevir
        return found.map(r => ({
          text: r.text,
          box: { x: c.x + r.box.x / s, y: c.y + r.box.y / s, w: r.box.w / s, h: r.box.h / s },
        }));
      }
    }
    return [];
  }

  function clampRect(r, W, H) {
    const x = Math.max(0, Math.round(r.x)), y = Math.max(0, Math.round(r.y));
    const x2 = Math.min(W, Math.round(r.x + r.w)), y2 = Math.min(H, Math.round(r.y + r.h));
    return { x, y, w: Math.max(0, x2 - x), h: Math.max(0, y2 - y) };
  }

  // ---------- İçerik ayrıştırma ----------

  /** QR metnini anlamlı türe çevirir: {type, label, fields: [[ad, değer]], openUrl} */
  function parseContent(text) {
    const t = (text || '').trim();
    const out = { type: 'text', label: 'Metin', fields: [], openUrl: null };

    if (/^https?:\/\/\S+$/i.test(t)) {
      out.type = 'url'; out.label = 'Bağlantı'; out.openUrl = t;
    } else if (/^www\.[^\s]+\.[^\s]+$/i.test(t)) {
      out.type = 'url'; out.label = 'Bağlantı'; out.openUrl = 'https://' + t;
    } else if (/^WIFI:/i.test(t)) {
      const f = parseKeyValues(t.slice(5));
      out.type = 'wifi'; out.label = 'Wi-Fi';
      out.fields.push(['Ağ adı', f.S || '']);
      if (f.P) out.fields.push(['Şifre', f.P]);
      out.fields.push(['Güvenlik', f.T || 'Açık']);
      if (/^true$/i.test(f.H || '')) out.fields.push(['Gizli ağ', 'Evet']);
    } else if (/^mailto:/i.test(t)) {
      out.type = 'email'; out.label = 'E-posta'; out.openUrl = t;
      out.fields.push(['Adres', decodeURIComponent(t.slice(7).split('?')[0])]);
    } else if (/^MATMSG:/i.test(t)) {
      const f = parseKeyValues(t.slice(7));
      out.type = 'email'; out.label = 'E-posta';
      out.fields.push(['Adres', f.TO || '']);
      if (f.SUB) out.fields.push(['Konu', f.SUB]);
      if (f.TO) out.openUrl = 'mailto:' + f.TO + (f.SUB ? '?subject=' + encodeURIComponent(f.SUB) : '');
    } else if (/^tel:/i.test(t)) {
      out.type = 'phone'; out.label = 'Telefon'; out.openUrl = t;
      out.fields.push(['Numara', t.slice(4)]);
    } else if (/^SMSTO:/i.test(t)) {
      const [num, ...msg] = t.slice(6).split(':');
      out.type = 'sms'; out.label = 'SMS';
      out.fields.push(['Numara', num]);
      if (msg.length) out.fields.push(['Mesaj', msg.join(':')]);
    } else if (/^BEGIN:VCARD/i.test(t)) {
      out.type = 'contact'; out.label = 'Kişi kartı';
      for (const line of t.split(/\r?\n/)) {
        const m = line.match(/^(FN|TEL|EMAIL|ORG|TITLE|URL|ADR)[^:]*:(.*)$/i);
        if (m && m[2].trim()) {
          const names = { FN: 'Ad', TEL: 'Telefon', EMAIL: 'E-posta', ORG: 'Kurum', TITLE: 'Unvan', URL: 'Web', ADR: 'Adres' };
          out.fields.push([names[m[1].toUpperCase()], m[2].replace(/;+/g, ' ').trim()]);
        }
      }
    } else if (/^MECARD:/i.test(t)) {
      const f = parseKeyValues(t.slice(7));
      out.type = 'contact'; out.label = 'Kişi kartı';
      if (f.N) out.fields.push(['Ad', f.N.replace(/,/g, ' ')]);
      if (f.TEL) out.fields.push(['Telefon', f.TEL]);
      if (f.EMAIL) out.fields.push(['E-posta', f.EMAIL]);
    } else if (/^geo:/i.test(t)) {
      const [lat, lon] = t.slice(4).split(/[,?]/);
      out.type = 'geo'; out.label = 'Konum';
      out.fields.push(['Koordinat', lat + ', ' + lon]);
      out.openUrl = `https://www.openstreetmap.org/?mlat=${encodeURIComponent(lat)}&mlon=${encodeURIComponent(lon)}#map=17/${encodeURIComponent(lat)}/${encodeURIComponent(lon)}`;
    } else if (/^otpauth:\/\//i.test(t)) {
      out.type = 'otp'; out.label = '2FA anahtarı';
    }
    return out;
  }

  /** "S:Ev\;Ağı;T:WPA;P:1234;;" → {S:'Ev;Ağı', T:'WPA', P:'1234'} (kaçış karakterleri dahil) */
  function parseKeyValues(s) {
    const out = {};
    let key = '', val = '', inVal = false;
    for (let i = 0; i < s.length; i++) {
      const ch = s[i];
      if (ch === '\\' && i + 1 < s.length) { (inVal ? (val += s[++i]) : (key += s[++i])); continue; }
      if (!inVal && ch === ':') { inVal = true; continue; }
      if (ch === ';') {
        if (key) out[key.toUpperCase()] = val;
        key = ''; val = ''; inVal = false; continue;
      }
      inVal ? (val += ch) : (key += ch);
    }
    if (key) out[key.toUpperCase()] = val;
    return out;
  }

  g.QRDecode = { decodeSource, decodeAll, parseContent };
})(typeof self !== 'undefined' ? self : globalThis);
