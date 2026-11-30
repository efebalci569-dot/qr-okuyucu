# Tüm yayın dosyalarını dist\ klasörüne üretir:
#   QrOkuyucu-Windows-x64.exe       tek dosya, .NET kurulumu gerekmez
#   qr-okuyucu-linux-x64 / -arm64   tek dosya Linux uygulaması
#   qr-okuyucu-linux-x64.tar.gz     uygulama + install.sh
#   QrOkuyucu-Eklenti.zip           Chrome / Edge eklentisi
# Çalıştır: powershell -File tools\build-release.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $root 'dist'
$tmp = Join-Path $dist '_build'
if (Test-Path $dist) { Remove-Item $dist -Recurse -Force }
New-Item -ItemType Directory -Force $tmp | Out-Null

$single = @('-c', 'Release', '--self-contained', 'true', '-p:PublishSingleFile=true',
            '-p:EnableCompressionInSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true',
            '-p:DebugType=none', '-p:DebugSymbols=false')

Write-Host '== Windows x64' -ForegroundColor Cyan
dotnet publish "$root\windows\QrOkuyucu.csproj" -r win-x64 @single -o "$tmp\win-x64"
if ($LASTEXITCODE) { throw 'Windows derlemesi başarısız' }
Copy-Item "$tmp\win-x64\QrOkuyucu.exe" "$dist\QrOkuyucu-Windows-x64.exe"

foreach ($arch in 'x64', 'arm64') {
    Write-Host "== Linux $arch" -ForegroundColor Cyan
    dotnet publish "$root\linux\QrOkuyucu.Linux.csproj" -r "linux-$arch" @single -o "$tmp\linux-$arch"
    if ($LASTEXITCODE) { throw "Linux $arch derlemesi başarısız" }
    Copy-Item "$tmp\linux-$arch\qr-okuyucu" "$dist\qr-okuyucu-linux-$arch"

    # tar.gz: qr-okuyucu/ { qr-okuyucu (755), install.sh (755) }
    $pkg = Join-Path $tmp "pkg-$arch\qr-okuyucu"
    New-Item -ItemType Directory -Force $pkg | Out-Null
    Copy-Item "$tmp\linux-$arch\qr-okuyucu" $pkg
    Copy-Item "$root\linux\packaging\install.sh" $pkg
    # Windows'un kendi tar'ı (bsdtar) çalıştırma iznini (755) yazamaz → Git'in GNU tar'ı
    $gnuTar = Join-Path $env:ProgramFiles 'Git\usr\bin\tar.exe'
    if (-not (Test-Path $gnuTar)) { throw 'GNU tar bulunamadı (Git for Windows gerekli)' }
    $env:PATH = (Split-Path $gnuTar) + ';' + $env:PATH   # gzip de aynı klasörde
    Push-Location (Join-Path $tmp "pkg-$arch")
    & $gnuTar --force-local --format=gnu --owner=0 --group=0 --mode=755 -czf "../qr-okuyucu-linux-$arch.tar.gz" qr-okuyucu
    $code = $LASTEXITCODE
    Pop-Location
    if ($code) { throw 'tar başarısız' }
    Move-Item (Join-Path $tmp "qr-okuyucu-linux-$arch.tar.gz") $dist
}

Write-Host '== Eklenti' -ForegroundColor Cyan
# Compress-Archive (PS 5.1) yolları "\" ile yazar ve Linux/macOS'ta klasörler bozulur → Windows bsdtar
Push-Location "$root\extension"
& "$env:SystemRoot\System32\tar.exe" -a -cf "$dist\QrOkuyucu-Eklenti.zip" *
$code = $LASTEXITCODE
Pop-Location
if ($code) { throw 'zip başarısız' }

Remove-Item $tmp -Recurse -Force
Get-ChildItem $dist | Select-Object Name, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB, 1) } } | Format-Table -AutoSize
