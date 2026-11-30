#!/usr/bin/env bash
# QR Okuyucu — Linux kurulum
#   curl -fsSL https://raw.githubusercontent.com/efebalci569-dot/qr-okuyucu/main/linux/packaging/install.sh | bash
# Yönetici (sudo) gerekmez: ~/.local/bin ve ~/.local/share altına kurar.
set -euo pipefail

REPO="efebalci569-dot/qr-okuyucu"
BIN_DIR="$HOME/.local/bin"
TARGET="$BIN_DIR/qr-okuyucu"

case "$(uname -m)" in
  x86_64|amd64) ARCH=x64 ;;
  aarch64|arm64) ARCH=arm64 ;;
  *) echo "Desteklenmeyen işlemci mimarisi: $(uname -m)" >&2; exit 1 ;;
esac

mkdir -p "$BIN_DIR"

# Arşivden çalıştırıldıysa yanındaki dosyayı kullan, yoksa son sürümü indir
HERE=""
if [ -n "${BASH_SOURCE[0]:-}" ] && [ -f "${BASH_SOURCE[0]}" ]; then
  HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
fi

if [ -n "$HERE" ] && [ -f "$HERE/qr-okuyucu" ]; then
  cp "$HERE/qr-okuyucu" "$TARGET"
else
  URL="https://github.com/$REPO/releases/latest/download/qr-okuyucu-linux-$ARCH"
  echo "İndiriliyor: $URL"
  curl -fL --progress-bar -o "$TARGET.part" "$URL"
  mv "$TARGET.part" "$TARGET"
fi
chmod +x "$TARGET"

# Menü kaydı, ikon ve araç kontrolü uygulamanın kendisinde
"$TARGET" --install

case ":$PATH:" in
  *":$BIN_DIR:"*) ;;
  *) echo; echo "Not: $BIN_DIR PATH'inde değil. ~/.bashrc dosyana ekle:"; echo "  export PATH=\"\$HOME/.local/bin:\$PATH\"" ;;
esac

echo
echo "Hazır! Uygulama menüsünden 'QR Okuyucu'yu aç veya terminalde: qr-okuyucu"
