/* QR Okuyucu — popup */
const $ = (id) => document.getElementById(id);

init();

async function init() {
  chrome.action.setBadgeText({ text: '' });

  // Az önce (ör. chrome:// sayfasında) yapılmış bir tarama varsa göster
  const { lastScan } = await chrome.storage.local.get('lastScan');
  if (lastScan && Date.now() - lastScan.at < 60_000) renderResults(lastScan.results, lastScan.error);

  renderHistory();

  $('scanPage').onclick = async () => {
    const tab = await activeTab();
    setBusy(true);
    const res = await chrome.runtime.sendMessage({ type: 'scan-tab', tabId: tab.id });
    setBusy(false);
    renderResults(res?.results || [], res?.ok ? null : 'Bu sayfa taranamadı.');
    renderHistory();
  };

  $('selectRegion').onclick = async () => {
    const tab = await activeTab();
    chrome.runtime.sendMessage({ type: 'start-region', tabId: tab.id });
    window.close(); // popup açıkken sayfaya tıklanamaz
  };

  $('clear').onclick = async () => {
    await chrome.storage.local.set({ history: [] });
    renderHistory();
  };

  // Dosya / sürükle-bırak / yapıştır
  $('file').onchange = (e) => e.target.files[0] && decodeFile(e.target.files[0]);
  const drop = $('drop');
  drop.addEventListener('dragover', (e) => { e.preventDefault(); drop.classList.add('over'); });
  drop.addEventListener('dragleave', () => drop.classList.remove('over'));
  drop.addEventListener('drop', (e) => {
    e.preventDefault(); drop.classList.remove('over');
    const f = [...e.dataTransfer.files].find(f => f.type.startsWith('image/'));
    if (f) decodeFile(f);
  });
  drop.addEventListener('keydown', (e) => { if (e.key === 'Enter' || e.key === ' ') $('file').click(); });
  document.addEventListener('paste', (e) => {
    const item = [...e.clipboardData.items].find(i => i.type.startsWith('image/'));
    if (item) { e.preventDefault(); decodeFile(item.getAsFile()); }
  });
}

async function activeTab() {
  const [tab] = await chrome.tabs.query({ active: true, currentWindow: true });
  return tab;
}

function setBusy(b) {
  $('scanPage').disabled = b;
  $('scanPage').querySelector('span').textContent = b ? 'Taranıyor…' : 'Sayfayı tara';
}

async function decodeFile(file) {
  try {
    const bmp = await createImageBitmap(file);
    const results = QRDecode.decodeSource(bmp).map(r => ({ text: r.text, ...QRDecode.parseContent(r.text) }));
    renderResults(results);
    if (results.length) {
      await chrome.runtime.sendMessage({ type: 'save-results', results, source: 'Resim' });
      renderHistory();
    }
  } catch {
    renderResults([], 'Bu dosya resim olarak açılamadı.');
  }
}

function renderResults(results, errorText) {
  const box = $('result');
  box.replaceChildren();
  box.hidden = false;

  if (!results.length) {
    box.append(el('div', 'res empty', errorText || 'QR bulunamadı. Alan seçerek QR\'a daha yakın bir kutu çizmeyi deneyin.'));
    return;
  }

  for (const r of results) {
    const d = el('div', 'res');
    d.append(el('span', 'chip', r.label));
    if (r.fields?.length) {
      const dl = el('dl');
      for (const [k, v] of r.fields) dl.append(el('dt', null, k), el('dd', null, v));
      d.append(dl);
    } else {
      d.append(el('div', 'text', r.text));
    }
    const row = el('div', 'row');
    if (r.openUrl) row.append(button('Aç', true, () => chrome.tabs.create({ url: r.openUrl })));
    const pass = r.type === 'wifi' && r.fields.find(f => f[0] === 'Şifre');
    if (pass) row.append(copyButton('Şifreyi kopyala', pass[1], true));
    row.append(copyButton('Kopyala', r.text, !r.openUrl && !pass));
    d.append(row);
    box.append(d);
  }
}

async function renderHistory() {
  const { history = [] } = await chrome.storage.local.get('history');
  const list = $('historyList');
  list.replaceChildren();
  $('historyEmpty').hidden = history.length > 0;

  for (const h of history) {
    const li = el('li');
    li.title = 'Tıkla: sonucu göster\n' + h.text;
    li.append(el('span', 'k', h.label || 'Metin'), el('span', 't', h.text), el('span', 'd', timeAgo(h.at)));
    li.onclick = () => renderResults([{ text: h.text, ...QRDecode.parseContent(h.text) }]);
    list.append(li);
  }
}

function copyButton(label, text, primary) {
  const b = button(label, primary, async () => {
    try { await navigator.clipboard.writeText(text); b.textContent = 'Kopyalandı ✓'; }
    catch { b.textContent = 'Kopyalanamadı'; }
    setTimeout(() => (b.textContent = label), 1400);
  });
  return b;
}

function button(label, primary, onClick) {
  const b = el('button', primary ? 'btn p' : 'btn', label);
  b.onclick = onClick;
  return b;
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
  if (s < 3600) return Math.floor(s / 60) + ' dk';
  if (s < 86400) return Math.floor(s / 3600) + ' sa';
  return Math.floor(s / 86400) + ' g';
}
