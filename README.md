<div align="center">

<img src="windows/Assets/icon256.png" width="88" alt="">

# QR Okuyucu

**Ekrandaki QR kodları telefon gerekmeden okur.**
Bilgisayarda gördüğün bir QR için telefonu çıkarıp ekranı çekmene gerek yok: kutu çiz, sonuç anında gelsin.
Her şey cihazında çalışır, görüntüler hiçbir yere gönderilmez.

[Windows](#-windows) · [Linux](#-linux) · [Tarayıcı eklentisi](#-tarayıcı-eklentisi) · [Nasıl çalışır](PLAN.md)

</div>

| Windows | Linux | Eklenti |
|:---:|:---:|:---:|
| <img src="docs/windows.png" width="270"> | <img src="docs/linux.png" width="270"> | <img src="docs/eklenti.jpg" width="230"> |

---

## ⊞ Windows

### ⬇ [QrOkuyucu-Windows-x64.exe indir](https://github.com/efebalci569-dot/qr-okuyucu/releases/latest/download/QrOkuyucu-Windows-x64.exe)

Tek dosya. Kurulum yok, .NET gerekmez: indir ve çift tıkla.
İlk açılışta Windows SmartScreen "tanınmayan uygulama" diyebilir → **Ek bilgi → Yine de çalıştır**.

| Kısayol | Ne yapar |
|---|---|
| **Win + Shift + Q** | Ekran donar → QR'ın etrafına kutu çiz (tıklarsan tüm ekran, Esc iptal) |
| **Win + Shift + A** | Bütün monitörlerdeki bütün QR'ları bulur |
| **Ctrl + V** (pencerede) | Panodaki resmi okur (ör. Win+Shift+S ile alınmış ekran görüntüsü) |
| Sürükle-bırak / Birlikte aç | Resim dosyasındaki QR'ı okur |

- Kısayol başka bir uygulamada kayıtlıysa sıradaki yedek denenir; hangisi atandıysa pencerede o yazar.
- Pencereyi kapatınca saatin yanındaki tepside çalışmaya devam eder (çıkmak için: tepsi ikonuna sağ tık → Çıkış).
- `QrOkuyucu.exe --select` doğrudan alan seçmeyi açar, `--tray` pencereyi göstermeden başlatır.

## 🐧 Linux

Terminale yapıştır (sudo gerekmez, `~/.local` altına kurar ve uygulama menüsüne ekler):

```bash
curl -fsSL https://raw.githubusercontent.com/efebalci569-dot/qr-okuyucu/main/linux/packaging/install.sh | bash
```

veya elle: [x64 indir](https://github.com/efebalci569-dot/qr-okuyucu/releases/latest/download/qr-okuyucu-linux-x64) ·
[ARM64 indir](https://github.com/efebalci569-dot/qr-okuyucu/releases/latest/download/qr-okuyucu-linux-arm64), sonra:
```bash
chmod +x qr-okuyucu-linux-x64 && ./qr-okuyucu-linux-x64 --install
```

**Klavye kısayolu:** Sistem Ayarları → Klavye → Özel kısayollar → komut: `qr-okuyucu --select`
(Linux'ta genel kısayolları masaüstü yönetir; uygulama açıksa sonuç aynı pencerede görünür.)

Ekran görüntüsü için masaüstünün kendi aracı kullanılır (Wayland uygulamaların ekranı doğrudan okumasına izin vermez):

| Masaüstü | Araç | Çoğu dağıtımda |
|---|---|---|
| GNOME, Cinnamon, Budgie | `gnome-screenshot` | `sudo apt install gnome-screenshot` |
| KDE Plasma | `spectacle` | genelde kurulu |
| Sway, Hyprland | `grim` + `slurp` | `sudo apt install grim slurp` |
| Diğer X11 | `maim` veya `flameshot` | `sudo apt install maim` |

Panodan okumak için: `wl-clipboard` (Wayland) veya `xclip` (X11).

## 🧩 Tarayıcı eklentisi

Chrome, Edge, Brave, Opera, Vivaldi.

1. ⬇ [QrOkuyucu-Eklenti.zip indir](https://github.com/efebalci569-dot/qr-okuyucu/releases/latest/download/QrOkuyucu-Eklenti.zip) ve bir klasöre çıkar
2. `chrome://extensions` (Edge: `edge://extensions`) aç → sağ üstten **Geliştirici modu**nu aç
3. **Paketlenmemiş öğe yükle** → çıkardığın klasörü seç

**Kullanım:** resme sağ tık → *Bu resimdeki QR'ı oku* · sayfada sağ tık → *Sayfadaki QR'ları tara* / *Alan seçerek QR oku* ·
**Alt+Shift+Q** alan seç · **Alt+Shift+A** sayfayı tara · araç çubuğu ikonu: resim yapıştır (Ctrl+V), sürükle-bırak, geçmiş.

---

## Okuduğu içerikler

QR, Data Matrix, Aztec, PDF417. İçerik türüne göre: **bağlantı** (Aç), **Wi-Fi** (ağ adı + şifreyi ayrı kopyala),
e-posta, telefon, SMS, kişi kartı (vCard/MeCard), konum, 2FA anahtarı, düz metin.
Geçmiş: Windows `%AppData%\QROkuyucu`, Linux `~/.config/QROkuyucu`, eklenti tarayıcı deposu.

## Geliştirme

```
core/        Ortak çekirdek (.NET 10): ZXing çözümleyici, içerik ayrıştırma, geçmiş
windows/     WPF uygulaması (tepsi, genel kısayollar, çoklu monitör / DPI)
linux/       Avalonia uygulaması (ekran araçları, tek örnek soketi, menü kaydı)
extension/   Manifest V3 eklenti — jsQR (Apache-2.0)
tools/       build-release.ps1 (tüm yayın dosyaları) · make-icons.mjs
```

```powershell
dotnet run --project windows -c Release
```
```powershell
powershell -File tools\build-release.ps1
```
