# QR Okuyucu — Plan

**Sorun:** Bilgisayar ekranındaki (web sayfası, resim, PDF, oyun, video, Discord mesajı…) bir QR kodu okumak için
şu an telefon çıkarıp ekranı çekmek gerekiyor. Bu proje QR'ı **doğrudan ekrandan** okur — ikinci cihaz yok.

İki parça var, ikisi de tamamen çevrimdışı çalışır (hiçbir görsel bir sunucuya gönderilmez):

| Parça | Ne zaman kullanılır | Teknoloji |
|---|---|---|
| **Masaüstü uygulaması** | Ekranın *herhangi bir yerindeki* QR (her uygulama, her monitör) | WPF / .NET 10 + ZXing.Net |
| **Tarayıcı eklentisi** | Tarayıcıdaki QR (sayfa, resim, sağ tık) | Chrome/Edge Manifest V3 + jsQR |

---

## 1. Masaüstü uygulaması (`desktop/`)

### Kullanıcı akışı
1. Uygulama açılır, sistem tepsisine (saatin yanı) yerleşir, arka planda bekler.
2. **Win+Shift+Q** → ekran donar ve kararır, fareyle QR'ın etrafına kutu çizilir → sonuç penceresi.
3. **Win+Shift+A** → tüm monitörler taranır, bulunan *bütün* QR'lar listelenir (kutu çizmeye bile gerek yok).
4. Ana pencerede: **Panodan oku** (Win+Shift+S ile alınmış ekran görüntüsü), **Dosya aç**, dosya sürükle-bırak.
5. Sonuç: içerik türü (Bağlantı / Wi-Fi / E-posta / Telefon / Metin…), **Kopyala**, **Aç** düğmeleri.
   Wi-Fi QR'larında ağ adı ve şifre ayrı ayrı gösterilir.

### Mimari
```
App (tepsi ikonu, tek örnek kilidi, kısayollar)
 ├─ HotkeyManager      RegisterHotKey ile genel kısayollar
 ├─ ScreenCapture      Tüm sanal ekranın fiziksel piksel görüntüsü (Per-Monitor DPI V2)
 ├─ SelectionOverlay   Dondurulmuş ekran + sürükleyerek alan seçme
 ├─ QrDecoder          ZXing: çoklu QR, TryHarder, ters renk, küçük QR için 2x büyütme
 ├─ ContentParser      URL / WIFI: / MAILTO / TEL / SMSTO / BEGIN:VCARD / geo: ayrıştırma
 ├─ HistoryStore       %AppData%\QROkuyucu\history.json (son 100 sonuç)
 └─ MainWindow         Sonuçlar + geçmiş + ayarlar (otomatik kopyala, Windows ile başlat)
```

### Teknik kararlar
- **DPI:** Uygulama Per-Monitor V2; ekran görüntüsü fiziksel piksel. Seçim kutusu `PointToScreen` ile fiziksel
  koordinata çevrilir → farklı ölçekli çoklu monitörde de doğru kırpma.
- **Çözümleme sırası:** önce olduğu gibi → bulunamazsa 2x büyütülmüş → ters renk. Küçük/ince QR'lar da okunur.
- **Kısayollar:** Win+Shift ailesi seçildi (Ctrl+Alt Türkçe klavyede AltGr demek, Ctrl+Shift+Q bazı tarayıcılarda "çık"). Kayıtlı ise yedek tuşlar denenir.
- **Güvenlik:** Bağlantılar otomatik açılmaz; kullanıcı "Aç"a basar. Sadece http/https/mailto/tel açılır.

---

## 2. Tarayıcı eklentisi (`extension/`)

### Kullanıcı akışı
- **Resme sağ tık → "Bu resimdeki QR'ı oku"**
- **Sayfada sağ tık → "Sayfadaki QR'ları tara"** veya **"Alan seçerek QR oku"**
- **Alt+Shift+Q** → alan seçme modu
- **Araç çubuğu ikonu (popup):** Sayfayı tara · Alan seç · Resim yapıştır (Ctrl+V) / dosya bırak · Geçmiş
- Sonuç sayfanın sağ üstünde küçük bir kartta çıkar (Kopyala / Aç), ayrıca popup geçmişine kaydedilir.

### Mimari
```
background.js (service worker)
 ├─ captureVisibleTab → OffscreenCanvas → kırp → decode
 ├─ sağ tık menüleri, Alt+Shift+Q komutu
 └─ geçmiş (chrome.storage.local)
lib/jsQR.js        QR çözümleyici (Apache-2.0)
lib/decode.js      Ortak: çoklu QR (bulunanı boyayıp yeniden tara), 2x büyütme, içerik ayrıştırma
content/select.js  Sayfa üstü alan seçme katmanı (enjekte edilir)
content/toast.js   Sonuç kartı (Shadow DOM — sayfanın CSS'i bozamaz)
popup/             Araç çubuğu penceresi
```

### Teknik kararlar
- **Resim okuma:** önce resim URL'si service worker'da indirilip çözülür; olmazsa (blob:, korumalı resim)
  resim görünür alana kaydırılıp ekran görüntüsünden kırpılır.
- **Ölçek:** kırpma ölçeği `ekranGörüntüsüGenişliği / innerWidth` — tarayıcı yakınlaştırması ve DPI dahil doğru.
- **chrome:// sayfaları** içerik enjeksiyonuna izin vermez → sonuç rozet + popup geçmişinde gösterilir.

---

## 3. Yol haritası
- [x] v0.1 — İkisinin de çekirdek özellikleri (bu sürüm)
- [ ] v0.2 — Masaüstü: QR **oluşturma** (metin/Wi-Fi → QR), sonuçtan Wi-Fi'ye tek tıkla bağlanma (`netsh`)
- [ ] v0.3 — Eklenti: Firefox paketi; video karesinden okuma kısayolu
- [ ] v0.4 — Kurulum paketi (tek .exe, self-contained) + Chrome Web Store / Edge Add-ons yayını
