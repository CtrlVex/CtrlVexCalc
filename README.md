<p align="center">
  <img src="CtrlVexCalc/app.ico" width="96" alt="CtrlVex Calc">
</p>

<h1 align="center">CtrlVex Calc</h1>

<p align="center">
  Windows için modern, temalı hesap makinesi<br>
  <i>A modern, themeable calculator for Windows</i>
</p>

<p align="center">
  <a href="https://github.com/CtrlVex/CtrlVexCalc/releases/latest"><img src="https://img.shields.io/github/v/release/CtrlVex/CtrlVexCalc?label=s%C3%BCr%C3%BCm" alt="Sürüm"></a>
  <img src="https://img.shields.io/badge/platform-Windows-0078D6" alt="Windows">
  <img src="https://img.shields.io/badge/.NET-9.0-512BD4" alt=".NET 9">
  <a href="https://www.youtube.com/@CtrlVex"><img src="https://img.shields.io/badge/YouTube-CtrlVex-FF0000" alt="YouTube"></a>
</p>

<p align="center">
  <img src="screenshot.png" width="340" alt="CtrlVex Calc ekran görüntüsü">
</p>

<p align="center">
  <a href="https://github.com/CtrlVex/CtrlVexCalc/releases/latest"><b>⬇ İndir / Download</b></a>
</p>

---

## 🇹🇷 Türkçe

### Özellikler

- **Canlı sonuç önizlemesi:** Eşittire basmadan, sayıyı yazarken sonucu görürsün.
- **İşlem geçmişi:** Tüm işlemler listelenir; bir kayda çift tıklayınca sonuç ekrana geri gelir.
- **Ayarlanabilir düzen:** Geçmiş ile sonuç ekranı arasındaki çizgiyi sürükleyerek alanları boyutlandırabilirsin.
- **Bilimsel mod:** Üstteki anahtarla açılır; √, x², xʸ, 1/x, sin, cos, tan, log, ln, n!, π ve e. Derece/radyan desteği.
- **Renk temaları:** Turuncu, mavi, yeşil, mor, kırmızı, pembe, turkuaz, sarı ya da istediğin özel renk.
- **Yazı boyutu ayarı:** Küçük, orta, büyük ve çok büyük.
- **Türkçe sayı biçimi:** Binlik ayırıcı nokta, ondalık virgül (ör. `1.250.000,75`).
- **Modern tuşlar:** Yuvarlak köşeler, gölge, üzerine gelme ve dalga efektleri.
- Ayarlar otomatik kaydedilir, program aynı görünümle açılır.

### Kurulum

1. [Releases](https://github.com/CtrlVex/CtrlVexCalc/releases/latest) sayfasından `CtrlVexCalc.exe` dosyasını indir.
2. Çift tıklayıp çalıştır. Kurulum gerekmez.

> **Not:** Program dijital olarak imzalı olmadığı için Windows ilk açılışta "Windows bilgisayarınızı korudu" uyarısı gösterebilir. **Ek bilgi → Yine de çalıştır** ile açabilirsin.

### Klavye kısayolları

| Tuş | İşlev |
|---|---|
| `0`–`9` | Rakam |
| `,` veya `.` | Ondalık virgül |
| `+` `-` `*` `/` | Dört işlem |
| `^` | Üs alma (xʸ) |
| `(` `)` | Parantez |
| `%` | Yüzde |
| `Ctrl+C` / `Ctrl+V` | Sonucu kopyala / sayı yapıştır |
| `Enter` veya `=` | Sonuç |
| `Backspace` | Adım adım sil (rakam, işlem, önceki sayı) |
| `Delete` | Temizle |

### Kaynaktan derleme

Gereksinim: Visual Studio 2022 veya üstü ya da .NET 9 SDK.

```powershell
git clone https://github.com/CtrlVex/CtrlVexCalc.git
cd CtrlVexCalc/CtrlVexCalc
dotnet run
```

Tek dosyalık .exe üretmek için:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true
```

---

## 🇬🇧 English

### Features

- **Live result preview:** See the result while typing, before pressing equals.
- **Calculation history:** Double-click any entry to bring its result back.
- **Resizable layout:** Drag the divider between history and display.
- **Scientific mode:** Toggle from the top bar; √, x², xʸ, 1/x, sin, cos, tan, log, ln, n!, π, e. Degrees/radians.
- **Color themes:** Eight presets plus any custom color.
- **Adjustable font size** for the display.
- **Modern buttons** with rounded corners, shadows, hover and ripple effects.
- Settings are saved automatically.

### Installation

Download `CtrlVexCalc.exe` from [Releases](https://github.com/CtrlVex/CtrlVexCalc/releases/latest) and run it. No installation required.

> **Note:** The app is not code-signed, so Windows SmartScreen may show a warning on first launch. Click **More info → Run anyway**.

### Build from source

Requires Visual Studio 2022+ or the .NET 9 SDK.

```powershell
git clone https://github.com/CtrlVex/CtrlVexCalc.git
cd CtrlVexCalc/CtrlVexCalc
dotnet run
```

---

<p align="center">
  Made by <a href="https://www.youtube.com/@CtrlVex">CtrlVex</a>
</p>
