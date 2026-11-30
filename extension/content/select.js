/* QR Okuyucu — alan seçme katmanı (sayfaya enjekte edilir) */
(() => {
  if (window.__qrOkuyucuSelecting) return;
  window.__qrOkuyucuSelecting = true;

  const Z = 2147483647;
  const root = document.createElement('div');
  root.style.cssText = `position:fixed;inset:0;z-index:${Z};cursor:crosshair;background:rgba(8,12,20,.38);user-select:none;`;

  const box = document.createElement('div');
  box.style.cssText = 'position:fixed;display:none;border:2px solid #2dd4bf;border-radius:4px;' +
    'box-shadow:0 0 0 99999px rgba(8,12,20,.45);background:transparent;pointer-events:none;';

  const hint = document.createElement('div');
  hint.textContent = "QR'ın etrafına kutu çizin  ·  tıklayın = tüm sayfa  ·  Esc = iptal";
  hint.style.cssText = 'position:fixed;top:16px;left:50%;transform:translateX(-50%);padding:8px 14px;' +
    'border-radius:999px;background:#0b1220;color:#e2e8f0;font:500 13px/1.2 system-ui,sans-serif;' +
    'box-shadow:0 4px 18px rgba(0,0,0,.35);pointer-events:none;';

  root.append(box, hint);
  document.documentElement.appendChild(root);

  let start = null;

  const onDown = (e) => {
    if (e.button !== 0) return;
    e.preventDefault(); e.stopPropagation();
    start = { x: e.clientX, y: e.clientY };
    root.style.background = 'transparent'; // karartmayı kutunun gölgesi üstlensin
    Object.assign(box.style, { display: 'block', left: start.x + 'px', top: start.y + 'px', width: '0px', height: '0px' });
  };

  const onMove = (e) => {
    if (!start) return;
    const r = rectFrom(start, e);
    Object.assign(box.style, { left: r.x + 'px', top: r.y + 'px', width: r.w + 'px', height: r.h + 'px' });
  };

  const onUp = (e) => {
    if (!start) return;
    e.preventDefault(); e.stopPropagation();
    const r = rectFrom(start, e);
    finish(r.w < 8 || r.h < 8 ? null : r); // tıklama → tüm sayfa
  };

  const onKey = (e) => {
    if (e.key === 'Escape') { e.preventDefault(); cleanup(); }
  };

  function rectFrom(a, e) {
    return {
      x: Math.min(a.x, e.clientX), y: Math.min(a.y, e.clientY),
      w: Math.abs(e.clientX - a.x), h: Math.abs(e.clientY - a.y),
    };
  }

  function cleanup() {
    root.remove();
    window.removeEventListener('keydown', onKey, true);
    window.__qrOkuyucuSelecting = false;
  }

  function finish(rect) {
    cleanup();
    // Katmanın ekrandan tamamen kalkması için iki kare bekle, sonra görüntü alınsın
    requestAnimationFrame(() => requestAnimationFrame(() => {
      chrome.runtime.sendMessage({ type: 'region-selected', rect, viewportWidth: window.innerWidth });
    }));
  }

  root.addEventListener('mousedown', onDown, true);
  root.addEventListener('mousemove', onMove, true);
  root.addEventListener('mouseup', onUp, true);
  window.addEventListener('keydown', onKey, true);
})();
