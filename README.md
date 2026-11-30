# QR Okuyucu

Ekrandaki QR kodları **telefon gerekmeden** okur. İki parçadan oluşur: masaüstünde her yeri tarayan bir
uygulama ve tarayıcıdaki resimleri/sayfaları tarayan bir eklenti. Her şey cihazın üzerinde çalışır,
görüntüler hiçbir sunucuya gönderilmez.

Tasarım ve mimari: [PLAN.md](PLAN.md)

## Masaüstü uygulaması (`desktop/`)

| Kısayol | İş |
|---|---|
| **Win+Shift+Q** | Ekran donar → QR'ın etrafına kutu çiz (tıklarsan tüm ekran taranır, Esc iptal) |
| **Win+Shift+A** | Bütün monitörlerdeki bütün QR'ları bul |
| Ctrl+V (pencerede) | Panodaki resmi oku (ör. Win+Shift+S ile alınmış ekran görüntüsü) |
| Sürükle-bırak | Resim dosyasını oku |

Kısayol başka bir uygulamada kayıtlıysa sırayla yedekleri denenir (Win+Alt+Q / Ctrl+Shift+F8,
Win+Alt+A / Win+Shift+W / Ctrl+Shift+F9); hangisi atandıysa pencerede o yazar.
Pencereyi kapatınca uygulama tepside çalışmaya devam eder; çıkmak için tepsi ikonuna sağ tık → Çıkış.

`QrOkuyucu.exe --select` doğrudan alan seçmeyi açar (masaüstü kısayoluna bağlamak için),
`--tray` pencereyi açmadan tepside başlatır ("Windows ile başlat" bunu kullanır).

Okunan türler: QR, Data Matrix, Aztec, PDF417. İçerik ayrıştırma: bağlantı, Wi-Fi (ağ adı + şifre),
e-posta, telefon, SMS, kişi kartı (vCard/MeCard), konum, 2FA.

**Çalıştırma**
```powershell
cd desktop
dotnet run -c Release
```
**Tek dosya .exe üretme** (.NET kurulu olmayan bilgisayarlarda da çalışır)
```powershell
dotnet publish desktop -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o dist
```

Geçmiş ve ayarlar: `%AppData%\QROkuyucu\`

## Tarayıcı eklentisi (`extension/`) — Chrome / Edge / Brave / Opera

**Kurulum (geliştirici modu)**
1. `chrome://extensions` (Edge'de `edge://extensions`) aç
2. Sağ üstten **Geliştirici modu**nu aç
3. **Paketlenmemiş öğe yükle** → `extension` klasörünü seç

**Kullanım**
- Resme sağ tık → **Bu resimdeki QR'ı oku**
- Sayfada sağ tık → **Sayfadaki QR'ları tara** / **Alan seçerek QR oku**
- **Alt+Shift+Q** alan seç, **Alt+Shift+A** görünen sayfayı tara
- Araç çubuğu ikonu: tarama düğmeleri, resim yapıştırma (Ctrl+V) / sürükle-bırak, geçmiş

Sonuç sayfanın sağ üstünde bir kartta çıkar (Aç / Kopyala / Wi-Fi şifresini kopyala).
`chrome://` gibi korumalı sayfalarda sonuç ikon üzerindeki rozette ve popup'ta görünür.

## Klasörler
```
desktop/     WPF (.NET 10) uygulaması — ZXing.Net
extension/   Manifest V3 eklenti — jsQR (Apache-2.0, extension/lib/jsQR.LICENSE.txt)
tools/       make-icons.mjs — ikonları üretir (node tools/make-icons.mjs)
```
