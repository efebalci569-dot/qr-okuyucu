/* QR Okuyucu — alan seçme katmanı (sayfaya enjekte edilir) */
(() => {
  if (window.__qrOkuyucuSelecting) return;
  window.__qrOkuyucuSelecting = true;

  const host = document.createElement('div');
  host.style.cssText = 'position:fixed;inset:0;z-index:2147483647;';
  const shadow = host.attachShadow({ mode: 'closed' });
  shadow.innerHTML = `
    <style>
      :host { all: initial; }
      .root { position: fixed; inset: 0; cursor: crosshair; user-select: none; background: rgba(5,9,18,.5);
        font: 13px/1.3 "Inter","Segoe UI Variable Text","Segoe UI",system-ui,sans-serif; }
      .root.dragging { background: transparent; }
      .gh, .gv { position: fixed; pointer-events: none; }
      .gh { left: 0; right: 0; height: 0; border-top: 1px dashed rgba(45,212,191,.45); }
      .gv { top: 0; bottom: 0; width: 0; border-left: 1px dashed rgba(45,212,191,.45); }
      .box { position: fixed; display: none; pointer-events: none; border-radius: 6px;
        background: rgba(45,212,191,.06); outline: 1px solid rgba(45,212,191,.5);
        box-shadow: 0 0 0 99999px rgba(5,9,18,.55); }
      .c { position: absolute; width: 18px; height: 18px; border: 3px solid #2dd4bf; filter: drop-shadow(0 0 6px rgba(45,212,191,.8)); }
      .tl { left: -2px; top: -2px; border-right: 0; border-bottom: 0; border-top-left-radius: 7px; }
      .tr { right: -2px; top: -2px; border-left: 0; border-bottom: 0; border-top-right-radius: 7px; }
      .bl { left: -2px; bottom: -2px; border-right: 0; border-top: 0; border-bottom-left-radius: 7px; }
      .br { right: -2px; bottom: -2px; border-left: 0; border-top: 0; border-bottom-right-radius: 7px; }
      .size { position: absolute; left: 0; top: -28px; padding: 3px 8px; border-radius: 6px; white-space: nowrap;
        background: rgba(8,12,23,.94); border: 1px solid #2a3a5c; color: #5eead4; font: 11px ui-monospace, Consolas, monospace; }
      .hint { position: fixed; left: 50%; top: 18px; transform: translateX(-50%); display: flex; align-items: center; gap: 8px;
        padding: 9px 14px; border-radius: 14px; pointer-events: none; color: #8a97ae; white-space: nowrap;
        background: rgba(16,24,40,.95); border: 1px solid #2a3a5c; box-shadow: 0 12px 32px rgba(0,0,0,.5);
        animation: drop .3s cubic-bezier(.2,.9,.25,1.15); }
      @keyframes drop { from { opacity: 0; transform: translate(-50%, -10px); } }
      .hint b { color: #fff; margin-right: 8px; }
      kbd { font: 600 11px/1 inherit; padding: 3px 7px 2px; border-radius: 5px; background: #243049; color: #e8eef8; border-bottom: 2px solid #0b1120; }
    </style>
    <div class="root">
      <div class="gh"></div><div class="gv"></div>
      <div class="box"><i class="c tl"></i><i class="c tr"></i><i class="c bl"></i><i class="c br"></i><span class="size"></span></div>
      <div class="hint"><b>QR'ın etrafına kutu çiz</b><kbd>Tıkla</kbd> tüm sayfa <kbd>Esc</kbd> iptal</div>
    </div>`;
  document.documentElement.appendChild(host);

  const root = shadow.querySelector('.root');
  const box = shadow.querySelector('.box');
  const size = shadow.querySelector('.size');
  const gh = shadow.querySelector('.gh');
  const gv = shadow.querySelector('.gv');
  const dpr = window.devicePixelRatio || 1;
  let start = null;

  const onDown = (e) => {
    if (e.button !== 0) return;
    e.preventDefault(); e.stopPropagation();
    start = { x: e.clientX, y: e.clientY };
    root.classList.add('dragging');
    box.style.display = 'block';
    place(rectFrom(start, e));
  };

  const onMove = (e) => {
    gh.style.top = e.clientY + 'px';
    gv.style.left = e.clientX + 'px';
    if (start) place(rectFrom(start, e));
  };

  const onUp = (e) => {
    if (!start) return;
    e.preventDefault(); e.stopPropagation();
    const r = rectFrom(start, e);
    finish(r.w < 8 || r.h < 8 ? null : r); // tıklama → tüm sayfa
  };

  const onKey = (e) => { if (e.key === 'Escape') { e.preventDefault(); cleanup(); } };

  function place(r) {
    Object.assign(box.style, { left: r.x + 'px', top: r.y + 'px', width: r.w + 'px', height: r.h + 'px' });
    size.textContent = `${Math.round(r.w * dpr)} × ${Math.round(r.h * dpr)}`;
    size.style.top = r.y < 34 ? `${r.h + 6}px` : '-28px';
  }

  function rectFrom(a, e) {
    return {
      x: Math.min(a.x, e.clientX), y: Math.min(a.y, e.clientY),
      w: Math.abs(e.clientX - a.x), h: Math.abs(e.clientY - a.y),
    };
  }

  function cleanup() {
    host.remove();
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
