/* QR Okuyucu — sayfa içi sonuç kartı (Shadow DOM) */
(() => {
  if (window.__qrOkuyucuToast) return;

  const CSS = `
    :host { all: initial; }
    .wrap { position: fixed; top: 16px; right: 16px; z-index: 2147483647; width: 360px; max-height: 80vh;
      overflow: auto; font: 13px/1.45 system-ui, -apple-system, "Segoe UI", sans-serif; color: #e2e8f0;
      background: #0b1220; border: 1px solid #1e293b; border-radius: 12px;
      box-shadow: 0 12px 40px rgba(0,0,0,.45); animation: in .16s ease-out; }
    @keyframes in { from { opacity: 0; transform: translateY(-6px); } }
    header { display: flex; align-items: center; gap: 8px; padding: 10px 12px; border-bottom: 1px solid #1e293b;
      position: sticky; top: 0; background: #0b1220; }
    header b { flex: 1; font-size: 13px; }
    .x { all: unset; cursor: pointer; padding: 2px 8px; border-radius: 6px; color: #94a3b8; font-size: 16px; }
    .x:hover { background: #1e293b; color: #fff; }
    .item { padding: 10px 12px; border-bottom: 1px solid #1e293b; }
    .item:last-child { border-bottom: 0; }
    .chip { display: inline-block; font-size: 11px; font-weight: 600; padding: 1px 8px; border-radius: 999px;
      background: #134e4a; color: #5eead4; margin-bottom: 6px; }
    .text { word-break: break-all; white-space: pre-wrap; max-height: 140px; overflow: auto; color: #f8fafc;
      font-family: ui-monospace, Consolas, monospace; font-size: 12px; }
    dl { margin: 6px 0 0; display: grid; grid-template-columns: auto 1fr; gap: 2px 10px; }
    dt { color: #94a3b8; } dd { margin: 0; word-break: break-all; font-weight: 600; }
    .row { display: flex; gap: 6px; margin-top: 8px; }
    button.b { all: unset; cursor: pointer; padding: 5px 12px; border-radius: 7px; background: #1e293b;
      color: #e2e8f0; font-weight: 600; font-size: 12px; }
    button.b:hover { background: #334155; }
    button.p { background: #0f766e; color: #fff; } button.p:hover { background: #14b8a6; }
    .empty { padding: 14px 12px; color: #cbd5e1; }
    .empty small { display: block; color: #94a3b8; margin-top: 4px; }
  `;

  let host = null, hideTimer = null;

  window.__qrOkuyucuToast = (results, errorText) => {
    host?.remove();
    clearTimeout(hideTimer);

    host = document.createElement('div');
    const shadow = host.attachShadow({ mode: 'closed' });
    const style = document.createElement('style');
    style.textContent = CSS;
    const wrap = el('div', 'wrap');
    shadow.append(style, wrap);

    const header = el('header');
    header.append(el('b', null, results.length
      ? (results.length === 1 ? 'QR okundu' : `${results.length} QR bulundu`)
      : 'QR bulunamadı'));
    const close = el('button', 'x', '×');
    close.title = 'Kapat';
    close.onclick = () => host.remove();
    header.append(close);
    wrap.append(header);

    if (!results.length) {
      const e = el('div', 'empty', errorText || 'Görüntüde okunabilir bir QR kod yok.');
      e.append(el('small', null, 'İpucu: Alt+Shift+Q ile QR\'ın etrafına daha sıkı bir kutu çizin veya sayfayı yakınlaştırın.'));
      wrap.append(e);
    }

    for (const r of results) {
      const item = el('div', 'item');
      item.append(el('span', 'chip', r.label));
      if (r.fields && r.fields.length) {
        const dl = el('dl');
        for (const [k, v] of r.fields) dl.append(el('dt', null, k), el('dd', null, v));
        item.append(dl);
      } else {
        item.append(el('div', 'text', r.text));
      }

      const row = el('div', 'row');
      if (r.openUrl) {
        const open = el('button', 'b p', 'Aç');
        open.onclick = () => window.open(r.openUrl, '_blank', 'noopener,noreferrer');
        row.append(open);
      }
      const wifiPass = r.type === 'wifi' && r.fields.find(f => f[0] === 'Şifre');
      if (wifiPass) row.append(copyBtn('Şifreyi kopyala', wifiPass[1], true));
      row.append(copyBtn(r.type === 'wifi' ? 'Tümünü kopyala' : 'Kopyala', r.text, !r.openUrl && !wifiPass));
      item.append(row);
      wrap.append(item);
    }

    document.documentElement.appendChild(host);
    const scheduleHide = () => { hideTimer = setTimeout(() => host?.remove(), results.length ? 25000 : 6000); };
    wrap.addEventListener('mouseenter', () => clearTimeout(hideTimer));
    wrap.addEventListener('mouseleave', scheduleHide);
    scheduleHide();
  };

  function copyBtn(label, text, primary) {
    const b = el('button', primary ? 'b p' : 'b', label);
    b.onclick = async () => {
      const ok = await copy(text);
      b.textContent = ok ? 'Kopyalandı ✓' : 'Kopyalanamadı';
      setTimeout(() => (b.textContent = label), 1400);
    };
    return b;
  }

  async function copy(text) {
    try { await navigator.clipboard.writeText(text); return true; } catch { /* eski yöntem */ }
    const ta = document.createElement('textarea');
    ta.value = text;
    ta.style.cssText = 'position:fixed;left:-9999px;top:0;';
    document.body.appendChild(ta);
    ta.select();
    const ok = document.execCommand('copy');
    ta.remove();
    return ok;
  }

  function el(tag, cls, text) {
    const e = document.createElement(tag);
    if (cls) e.className = cls;
    if (text != null) e.textContent = text;
    return e;
  }
})();
