/* QR Okuyucu — service worker */
importScripts('lib/jsQR.js', 'lib/decode.js');

const HISTORY_MAX = 100;

// ---------- Menüler ----------
chrome.runtime.onInstalled.addListener(() => {
  chrome.contextMenus.removeAll(() => {
    chrome.contextMenus.create({ id: 'qr-image', title: "Bu resimdeki QR'ı oku", contexts: ['image'] });
    chrome.contextMenus.create({ id: 'qr-page', title: "Sayfadaki QR'ları tara", contexts: ['all'] });
    chrome.contextMenus.create({ id: 'qr-region', title: 'Alan seçerek QR oku', contexts: ['all'] });
  });
});

chrome.contextMenus.onClicked.addListener((info, tab) => {
  if (!tab) return;
  if (info.menuItemId === 'qr-image') scanImage(tab, info.srcUrl, info.frameId);
  else if (info.menuItemId === 'qr-page') scanTab(tab);
  else if (info.menuItemId === 'qr-region') startRegion(tab);
});

chrome.commands.onCommand.addListener(async (command, tab) => {
  tab = tab || (await chrome.tabs.query({ active: true, currentWindow: true }))[0];
  if (!tab) return;
  if (command === 'select-region') startRegion(tab);
  else if (command === 'scan-page') scanTab(tab);
});

// ---------- Mesajlar (popup + içerik betikleri) ----------
chrome.runtime.onMessage.addListener((msg, sender, sendResponse) => {
  (async () => {
    switch (msg.type) {
      case 'region-selected': {
        const tab = sender.tab;
        // Katman kaldırıldıktan sonra sayfanın yeniden çizilmesi için kısa bekleme
        await sleep(60);
        const bmp = await captureTab(tab.windowId);
        const scale = bmp.width / msg.viewportWidth;
        const crop = msg.rect ? {
          x: msg.rect.x * scale, y: msg.rect.y * scale,
          w: msg.rect.w * scale, h: msg.rect.h * scale,
        } : null;
        const results = QRDecode.decodeSource(bmp, crop);
        await deliver(tab, results, crop ? 'Seçili alan' : 'Sayfa');
        sendResponse({ ok: true });
        break;
      }
      case 'scan-tab': {
        const tab = await chrome.tabs.get(msg.tabId);
        sendResponse({ ok: true, results: await scanTab(tab) });
        break;
      }
      case 'start-region': {
        const tab = await chrome.tabs.get(msg.tabId);
        sendResponse({ ok: await startRegion(tab) });
        break;
      }
      case 'save-results': {
        await saveHistory(msg.results, msg.source || 'Resim');
        sendResponse({ ok: true });
        break;
      }
      default:
        sendResponse({ ok: false });
    }
  })().catch(err => {
    console.error(err);
    sendResponse({ ok: false, error: String(err && err.message || err) });
  });
  return true; // async yanıt
});

// ---------- Tarama işlemleri ----------
async function captureTab(windowId) {
  const dataUrl = await chrome.tabs.captureVisibleTab(windowId, { format: 'png' });
  const blob = await (await fetch(dataUrl)).blob();
  return createImageBitmap(blob);
}

async function scanTab(tab) {
  try {
    const bmp = await captureTab(tab.windowId);
    const results = QRDecode.decodeSource(bmp);
    return await deliver(tab, results, 'Sayfa');
  } catch (err) {
    await deliver(tab, [], 'Sayfa', 'Bu sayfanın görüntüsü alınamadı.');
    return [];
  }
}

async function startRegion(tab) {
  try {
    await chrome.scripting.executeScript({ target: { tabId: tab.id }, files: ['content/select.js'] });
    return true;
  } catch {
    // chrome://, Web Mağazası vb. sayfalara betik eklenemez → tüm görünür alanı tara
    await scanTab(tab);
    return false;
  }
}

async function scanImage(tab, srcUrl, frameId) {
  // 1) Resmi doğrudan indirip çöz (en net sonuç)
  if (srcUrl && !srcUrl.startsWith('blob:')) {
    try {
      const res = await fetch(srcUrl, { credentials: 'include' });
      const bmp = await createImageBitmap(await res.blob());
      const results = QRDecode.decodeSource(bmp);
      if (results.length) return deliver(tab, results, 'Resim');
    } catch { /* ekran görüntüsü yöntemine geç */ }
  }

  // 2) Resmi görünür alana getir, ekran görüntüsünden kırp
  try {
    const [{ result: rect }] = await chrome.scripting.executeScript({
      target: { tabId: tab.id, frameIds: [frameId || 0] },
      args: [srcUrl],
      func: (src) => {
        const imgs = [...document.querySelectorAll('img, image, canvas, video')];
        const el = imgs.find(i => i.currentSrc === src || i.src === src || i.href?.baseVal === src);
        if (!el) return null;
        el.scrollIntoView({ block: 'center', inline: 'center' });
        const r = el.getBoundingClientRect();
        return { x: r.left, y: r.top, w: r.width, h: r.height, vw: window.innerWidth, top: window === window.top };
      },
    });
    if (rect && rect.top) {
      await sleep(250);
      const bmp = await captureTab(tab.windowId);
      const s = bmp.width / rect.vw;
      const results = QRDecode.decodeSource(bmp, { x: rect.x * s, y: rect.y * s, w: rect.w * s, h: rect.h * s });
      return deliver(tab, results, 'Resim');
    }
  } catch { /* aşağıya düş */ }

  // 3) Son çare: görünen sayfanın tamamı
  return scanTab(tab);
}

// ---------- Sonuçları göster + kaydet ----------
async function deliver(tab, rawResults, source, errorText) {
  const results = rawResults.map(r => ({ text: r.text, ...QRDecode.parseContent(r.text) }));
  if (results.length) await saveHistory(results, source, tab);

  await chrome.storage.local.set({ lastScan: { results, source, at: Date.now(), error: errorText || null } });

  try {
    await chrome.scripting.executeScript({ target: { tabId: tab.id }, files: ['lib/icons.js', 'content/toast.js'] });
    await chrome.scripting.executeScript({
      target: { tabId: tab.id },
      args: [results, errorText || null],
      func: (res, err) => window.__qrOkuyucuToast(res, err),
    });
  } catch {
    // Sayfaya yazılamıyorsa rozetle haber ver; sonuçlar popup'ta duruyor
    await chrome.action.setBadgeBackgroundColor({ color: results.length ? '#0f766e' : '#b91c1c' });
    await chrome.action.setBadgeText({ text: results.length ? String(results.length) : '0' });
    try { await chrome.action.openPopup(); } catch { /* kullanıcı hareketi yoksa açılmaz */ }
  }
  return results;
}

async function saveHistory(results, source, tab) {
  const { history = [] } = await chrome.storage.local.get('history');
  const now = Date.now();
  for (const r of results) {
    const idx = history.findIndex(h => h.text === r.text);
    if (idx >= 0) history.splice(idx, 1); // tekrar okunursa en üste taşı
    history.unshift({
      text: r.text, type: r.type, label: r.label, at: now, source,
      page: tab ? (tab.title || tab.url || '') : '',
    });
  }
  await chrome.storage.local.set({ history: history.slice(0, HISTORY_MAX) });
}

function sleep(ms) { return new Promise(r => setTimeout(r, ms)); }
