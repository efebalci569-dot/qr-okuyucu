/* QR Okuyucu — sayfa içi sonuç kartı (Shadow DOM; sayfanın CSS'i etkileyemez).
 * Önce lib/icons.js enjekte edilir. */
(() => {
  if (window.__qrOkuyucuToast) return;
  const { svg, accent, iconFor } = window.QRIcons;

  const CSS = `
    :host { all: initial; }
    * { box-sizing: border-box; }
    .wrap {
      position: fixed; top: 16px; right: 16px; z-index: 2147483647; width: 372px; max-height: calc(100vh - 32px);
      display: flex; flex-direction: column; overflow: hidden;
      font: 13px/1.45 "Inter", "Segoe UI Variable Text", "Segoe UI", system-ui, -apple-system, sans-serif;
      color: #e8eef8; -webkit-font-smoothing: antialiased;
      background: rgba(10, 15, 28, .88); backdrop-filter: blur(18px) saturate(1.4); -webkit-backdrop-filter: blur(18px) saturate(1.4);
      border: 1px solid rgba(94, 234, 212, .18); border-radius: 16px;
      box-shadow: 0 24px 60px -12px rgba(0,0,0,.6), 0 0 0 1px rgba(0,0,0,.3), inset 0 1px 0 rgba(255,255,255,.04);
      animation: in .32s cubic-bezier(.2,.9,.25,1.15);
    }
    .wrap.out { animation: out .2s ease-in forwards; }
    @keyframes in { from { opacity: 0; transform: translateX(24px) scale(.97); } }
    @keyframes out { to { opacity: 0; transform: translateX(24px) scale(.97); } }
    header { display: flex; align-items: center; gap: 10px; padding: 12px 12px 10px 14px; }
    .logo { display: grid; place-items: center; width: 28px; height: 28px; border-radius: 8px; color: #fff;
      background: linear-gradient(135deg, #14b8a6, #0891b2); box-shadow: 0 4px 14px -4px rgba(45,212,191,.7); }
    .title { flex: 1; display: flex; flex-direction: column; }
    .title b { font-size: 13.5px; font-weight: 700; color: #fff; }
    .title span { font-size: 11px; color: #5a6780; }
    .x { all: unset; display: grid; place-items: center; width: 28px; height: 28px; border-radius: 8px; color: #8a97ae; cursor: pointer; }
    .x:hover { background: rgba(255,255,255,.08); color: #fff; }
    .list { overflow: auto; padding: 0 10px 10px; }
    .card { display: flex; gap: 11px; padding: 12px; margin-top: 6px; border-radius: 12px;
      background: rgba(21, 30, 50, .7); border: 1px solid rgba(42, 58, 92, .6); animation: card .3s ease-out both; }
    .card:nth-child(2) { animation-delay: .05s; } .card:nth-child(3) { animation-delay: .1s; }
    @keyframes card { from { opacity: 0; transform: translateY(6px); } }
    .ico { display: grid; place-items: center; flex: none; width: 36px; height: 36px; border-radius: 10px; }
    .body { flex: 1; min-width: 0; }
    .type { font-size: 11.5px; font-weight: 700; }
    .text { margin-top: 2px; color: #fff; word-break: break-word; white-space: pre-wrap; max-height: 120px; overflow: auto; font-size: 13px; }
    dl { margin: 4px 0 0; display: grid; grid-template-columns: 66px 1fr; gap: 2px 10px; }
    dt { color: #8a97ae; } dd { margin: 0; color: #fff; font-weight: 600; word-break: break-all; }
    .row { display: flex; flex-wrap: wrap; gap: 6px; margin-top: 10px; }
    button.b { all: unset; display: inline-flex; align-items: center; gap: 6px; padding: 5px 10px; border-radius: 8px;
      font-size: 12px; font-weight: 600; cursor: pointer; color: #e8eef8; background: rgba(30, 41, 66, .9); border: 1px solid #24324f; }
    button.b:hover { background: #26345a; }
    button.p { color: #fff; background: linear-gradient(135deg, #14b8a6, #0891b2); border-color: transparent; }
    button.p:hover { background: linear-gradient(135deg, #2dd4bf, #06b6d4); }
    .empty p { margin: 2px 0 0; color: #8a97ae; font-size: 12.5px; }
    kbd { font: 600 10.5px/1 inherit; padding: 2px 5px; border-radius: 4px; background: #243049; color: #e8eef8; border-bottom: 2px solid #0b1120; }
    .bar { height: 2px; background: linear-gradient(90deg, #2dd4bf, #22d3ee); transform-origin: left; flex: none; }
    .wrap:hover .bar { animation-play-state: paused !important; }
    @keyframes shrink { to { transform: scaleX(0); } }
  `;

  let host = null;

  window.__qrOkuyucuToast = (results, errorText) => {
    host?.remove();

    host = document.createElement('div');
    const shadow = host.attachShadow({ mode: 'closed' });
    const style = document.createElement('style');
    style.textContent = CSS;
    const wrap = el('div', 'wrap');
    shadow.append(style, wrap);

    // Başlık
    const header = el('header');
    const logo = el('div', 'logo'); logo.append(svg('scan', 16, '#fff', 2.2));
    const title = el('div', 'title');
    title.append(
      el('b', null, results.length ? (results.length === 1 ? 'QR okundu' : `${results.length} QR bulundu`) : 'QR bulunamadı'),
      el('span', null, 'QR Okuyucu'));
    const close = el('button', 'x'); close.title = 'Kapat'; close.append(svg('close', 15));
    close.onclick = dismiss;
    header.append(logo, title, close);
    wrap.append(header);

    const list = el('div', 'list');
    if (!results.length) {
      const c = el('div', 'card empty');
      const ico = el('div', 'ico'); ico.style.background = '#f59e0b24'; ico.style.color = '#fbbf24';
      ico.append(svg('alert', 18));
      const body = el('div', 'body');
      const t = el('div', 'type', errorText ? 'Taranamadı' : 'Görüntüde okunabilir QR yok'); t.style.color = '#fbbf24';
      const p = el('p', null, errorText || 'QR\'ın etrafına daha sıkı bir kutu çiz: ');
      if (!errorText) p.append(el('kbd', null, 'Alt'), ' ', el('kbd', null, 'Shift'), ' ', el('kbd', null, 'Q'));
      body.append(t, p);
      c.append(ico, body);
      list.append(c);
    }

    for (const r of results) list.append(card(r));
    wrap.append(list);

    // Otomatik kapanma çubuğu (fare üstündeyken durur)
    const ms = results.length ? 25000 : 7000;
    const bar = el('div', 'bar');
    bar.style.animation = `shrink ${ms}ms linear forwards`;
    bar.addEventListener('animationend', dismiss);
    wrap.append(bar);

    document.documentElement.appendChild(host);

    function dismiss() {
      const h = host;
      if (!h) return;
      wrap.classList.add('out');
      setTimeout(() => { h.remove(); if (host === h) host = null; }, 200);
    }
  };

  function card(r) {
    const color = accent(r.type);
    const c = el('div', 'card');
    const ico = el('div', 'ico');
    ico.style.background = color + '24'; ico.style.color = color;
    ico.append(svg(iconFor(r.type), 18));

    const body = el('div', 'body');
    const type = el('div', 'type', r.label); type.style.color = color;
    body.append(type);
    if (r.fields && r.fields.length) {
      const dl = el('dl');
      for (const [k, v] of r.fields) dl.append(el('dt', null, k), el('dd', null, v));
      body.append(dl);
    } else {
      body.append(el('div', 'text', r.text));
    }

    const row = el('div', 'row');
    if (r.openUrl) {
      const open = btn('open', 'Aç', true);
      open.onclick = () => window.open(r.openUrl, '_blank', 'noopener,noreferrer');
      row.append(open);
    }
    const wifiPass = r.type === 'wifi' && r.fields.find(f => f[0] === 'Şifre');
    if (wifiPass) row.append(copyBtn('lock', 'Şifreyi kopyala', wifiPass[1]));
    row.append(copyBtn('copy', 'Kopyala', r.text));
    body.append(row);

    c.append(ico, body);
    return c;
  }

  function btn(icon, label, primary) {
    const b = el('button', primary ? 'b p' : 'b');
    b.append(svg(icon, 13, 'currentColor', 2), el('span', null, label));
    return b;
  }

  function copyBtn(icon, label, text) {
    const b = btn(icon, label, false);
    b.onclick = async () => {
      const ok = await copy(text);
      b.replaceChildren(svg(ok ? 'check' : 'alert', 13, 'currentColor', 2), el('span', null, ok ? 'Kopyalandı' : 'Kopyalanamadı'));
      setTimeout(() => b.replaceChildren(svg(icon, 13, 'currentColor', 2), el('span', null, label)), 1400);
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
