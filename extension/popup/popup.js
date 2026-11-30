/* QR Okuyucu — popup */
const $ = (id) => document.getElementById(id);
const { svg, accent, iconFor } = QRIcons;
// Uzantı sayfası dışında (önizleme) chrome.* olmayabilir
const ext = typeof chrome !== 'undefined' && chrome.runtime?.id ? chrome : null;

init();

async function init() {
  // data-icon="..." yer tutucularını SVG ile doldur
  document.querySelectorAll('[data-icon]').forEach(el => el.prepend(svg(el.dataset.icon, +(el.dataset.size || 18))));
  $('shortcuts').append(svg('keyboard', 17));

  await showShortcuts();
  ext?.action.setBadgeText({ text: '' });

  // Az önce (ör. chrome:// sayfasında) yapılmış bir tarama varsa göster
  const { lastScan } = await storageGet('lastScan');
  if (lastScan && Date.now() - lastScan.at < 60_000) renderResults(lastScan.results, lastScan.source, lastScan.error);

  renderHistory();

  $('scanPage').onclick = async () => {
    const tab = await activeTab();
    setBusy(true);
    const res = await ext?.runtime.sendMessage({ type: 'scan-tab', tabId: tab.id });
    setBusy(false);
    renderResults(res?.results || [], 'Sayfa', res?.ok ? null : 'Bu sayfa taranamadı.');
    renderHistory();
  };

  $('selectRegion').onclick = async () => {
    const tab = await activeTab();
    ext?.runtime.sendMessage({ type: 'start-region', tabId: tab.id });
    window.close(); // popup açıkken sayfaya tıklanamaz
  };

  $('shortcuts').onclick = () => ext?.tabs.create({ url: 'chrome://extensions/shortcuts' });

  $('clear').onclick = async () => {
    await ext?.storage.local.set({ history: [] });
    renderHistory();
  };

  // Dosya / sürükle-bırak / yapıştır
  $('file').onchange = (e) => e.target.files[0] && decodeFile(e.target.files[0]);
  $('fileTile').addEventListener('keydown', (e) => { if (e.key === 'Enter' || e.key === ' ') $('file').click(); });

  let depth = 0;
  document.addEventListener('dragenter', (e) => { e.preventDefault(); depth++; $('dropOverlay').hidden = false; });
  document.addEventListener('dragleave', () => { if (--depth <= 0) { depth = 0; $('dropOverlay').hidden = true; } });
  document.addEventListener('dragover', (e) => e.preventDefault());
  document.addEventListener('drop', (e) => {
    e.preventDefault(); depth = 0; $('dropOverlay').hidden = true;
    const f = [...e.dataTransfer.files].find(f => f.type.startsWith('image/'));
    f ? decodeFile(f) : snack('Sadece resim dosyaları okunabilir');
  });
  document.addEventListener('paste', (e) => {
    const item = [...e.clipboardData.items].find(i => i.type.startsWith('image/'));
    if (item) { e.preventDefault(); decodeFile(item.getAsFile()); }
  });
}

/** Kullanıcının atadığı gerçek kısayolları göster. */
async function showShortcuts() {
  const cmds = ext ? await ext.commands.getAll() : [];
  const get = (name, fallback) => (cmds.find(c => c.name === name)?.shortcut ?? fallback);
  const region = get('select-region', 'Alt+Shift+Q');
  const keys = $('regionKeys');
  keys.replaceChildren(...(region ? region.split('+').map(k => el('kbd', null, k)) : []));
  $('pageKeys').textContent = get('scan-page', 'Alt+Shift+A') || 'kısayol yok';
}

async function activeTab() {
  const [tab] = await ext.tabs.query({ active: true, currentWindow: true });
  return tab;
}

function setBusy(b) {
  $('scanPage').disabled = b;
  $('scanPage').querySelector('strong').textContent = b ? 'Taranıyor…' : 'Sayfayı tara';
}

async function decodeFile(file) {
  try {
    const bmp = await createImageBitmap(file);
    const results = QRDecode.decodeSource(bmp).map(r => ({ text: r.text, ...QRDecode.parseContent(r.text) }));
    renderResults(results, 'Resim');
    if (results.length) {
      await ext?.runtime.sendMessage({ type: 'save-results', results, source: 'Resim' });
      renderHistory();
    }
  } catch {
    renderResults([], 'Resim', 'Bu dosya resim olarak açılamadı.');
  }
}

function renderResults(results, source, errorText) {
  const box = $('result');
  box.replaceChildren();
  $('resultSection').hidden = false;
  $('resultTitle').textContent = results.length > 1 ? `${results.length} KOD BULUNDU` : results.length ? 'OKUNAN QR' : 'SONUÇ';
  $('resultSource').textContent = source || '';

  if (!results.length) {
    const c = el('div', 'card empty-card');
    const ico = el('div', 'type-ico'); ico.append(svg('alert', 19));
    const body = el('div', 'card-body');
    body.append(el('div', 'type', errorText ? 'Taranamadı' : 'QR kod bulunamadı'),
      el('p', null, errorText || 'QR\'ın etrafına daha sıkı bir kutu çizmeyi dene veya sayfayı yakınlaştır.'));
    body.firstChild.style.color = '#fbbf24';
    c.append(ico, body);
    box.append(c);
    return;
  }

  for (const r of results) box.append(resultCard(r));
}

function resultCard(r) {
  const color = accent(r.type);
  const c = el('div', 'card');
  const ico = el('div', 'type-ico');
  ico.style.background = color + '24'; ico.style.color = color;
  ico.append(svg(iconFor(r.type), 19));

  const body = el('div', 'card-body');
  const type = el('div', 'type', r.label);
  type.style.color = color;
  body.append(type);

  if (r.fields?.length) {
    const dl = el('dl');
    for (const [k, v] of r.fields) dl.append(el('dt', null, k), el('dd', null, v));
    body.append(dl);
  } else {
    body.append(el('div', 'text', r.text));
  }

  const row = el('div', 'row');
  if (r.openUrl) row.append(pill('open', 'Aç', true, () => ext?.tabs.create({ url: r.openUrl })));
  const pass = r.type === 'wifi' && r.fields.find(f => f[0] === 'Şifre');
  if (pass) row.append(copyPill('lock', 'Şifreyi kopyala', pass[1]));
  row.append(copyPill('copy', 'Kopyala', r.text));
  body.append(row);

  c.append(ico, body);
  return c;
}

async function renderHistory() {
  const { history = [] } = await storageGet('history');
  const list = $('historyList');
  list.replaceChildren();
  $('historyEmpty').hidden = history.length > 0;
  $('clear').hidden = history.length === 0;
  $('historyCount').textContent = history.length;

  for (const h of history) {
    const parsed = QRDecode.parseContent(h.text);
    const color = accent(parsed.type);
    const li = el('li');
    li.title = h.text;

    const hi = el('span', 'hi');
    hi.style.background = color + '24'; hi.style.color = color;
    hi.append(svg(iconFor(parsed.type), 14));

    const ht = el('div', 'ht');
    ht.append(el('div', 't', h.text), el('div', 'm', `${h.label || parsed.label} · ${timeAgo(h.at)}`));

    const copyBtn = el('button', 'icon-btn');
    copyBtn.title = 'Kopyala';
    copyBtn.append(svg('copy', 14));
    copyBtn.onclick = async (e) => {
      e.stopPropagation();
      snack(await copy(h.text) ? 'Panoya kopyalandı' : 'Kopyalanamadı');
    };

    li.append(hi, ht, copyBtn);
    li.onclick = () => renderResults([{ text: h.text, ...parsed }], 'Geçmişten');
    list.append(li);
  }
}

function pill(icon, label, primary, onClick) {
  const b = el('button', primary ? 'pill primary' : 'pill');
  b.append(svg(icon, 13, 'currentColor', 2), el('span', null, label));
  b.onclick = onClick;
  return b;
}

function copyPill(icon, label, text) {
  const b = pill(icon, label, false, async () => {
    const ok = await copy(text);
    b.replaceChildren(svg(ok ? 'check' : 'alert', 13, 'currentColor', 2), el('span', null, ok ? 'Kopyalandı' : 'Kopyalanamadı'));
    setTimeout(() => b.replaceChildren(svg(icon, 13, 'currentColor', 2), el('span', null, label)), 1400);
  });
  return b;
}

async function copy(text) {
  try { await navigator.clipboard.writeText(text); return true; } catch { return false; }
}

let snackTimer;
function snack(text) {
  const s = $('snack');
  s.textContent = text;
  s.classList.add('show');
  clearTimeout(snackTimer);
  snackTimer = setTimeout(() => s.classList.remove('show'), 1800);
}

function storageGet(key) {
  return ext ? ext.storage.local.get(key) : Promise.resolve({});
}

function el(tag, cls, text) {
  const e = document.createElement(tag);
  if (cls) e.className = cls;
  if (text != null) e.textContent = text;
  return e;
}

function timeAgo(ts) {
  const s = Math.floor((Date.now() - ts) / 1000);
  if (s < 60) return 'şimdi';
  if (s < 3600) return Math.floor(s / 60) + ' dk önce';
  if (s < 86400) return Math.floor(s / 3600) + ' sa önce';
  return Math.floor(s / 86400) + ' gün önce';
}

// Önizleme yardımcıları (uzantı dışında test için)
window.__qrPopup = { renderResults, resultCard };
