<p align="center">
  <img src="docs/logo.png" width="128" alt="Ördek Live Wallpaper logo">
</p>

<h1 align="center">Ördek Live Wallpaper</h1>

<p align="center">
  Video, web and image wallpapers behind your desktop icons on Windows 10/11, with a glass-style gallery
</p>

<p align="center">
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6?logo=windows&logoColor=white" alt="Platform">
  <img src="https://img.shields.io/badge/.NET%20Framework-4.8-512BD4" alt=".NET Framework 4.8">
  <img src="https://img.shields.io/badge/license-MIT-2ea44f" alt="MIT license">
  <img src="https://img.shields.io/badge/languages-T%C3%BCrk%C3%A7e%20%7C%20English-orange" alt="Türkçe | English">
</p>

<p align="center">
  <b>English</b> · <a href="README.tr.md">🇹🇷 Türkçe</a>
</p>

---

## Screenshots

<p align="center">
  <img src="docs/gallery.png" alt="Live wallpapers"><br>
  <sub>Live wallpapers: every video source in one gallery, with shared categories, search, favorites and a preview panel</sub>
</p>

<p align="center">
  <img src="docs/static.png" alt="Static wallpapers"><br>
  <sub>Static wallpapers from Wallhaven, with quick filters</sub>
</p>

<p align="center">
  <img src="docs/settings.png" width="720" alt="Settings"><br>
  <sub>Settings</sub>
</p>

## Features

**🎬 Playback**
- Videos play through Windows Media Foundation with hardware decoding
- Web wallpapers (HTML, `.webm`, `.gif`) and images run in WebView2, which only starts when one is in use
- Fragmented "DASH" MP4s are converted losslessly if [ffmpeg](https://ffmpeg.org) is installed (`winget install Gyan.FFmpeg`)

**🖼️ Gallery**
- Glass-style window on Windows 11 (Acrylic), a sidebar, a card grid that fits the window, and a preview panel that also shows what is on your desktop
- **Live** tab that mixes several free video sources in one list, with shared categories and one search box (Turkish search words are mapped to English)
- Videos are capped at 1080p
- **Static** tab with high-resolution images from [Wallhaven](https://wallhaven.cc) (safe-for-work only, at least 1920×1080, 16:9 and 16:10) and quick filters such as Anime, Landscape, Space and Cars
- Star any wallpaper to add it to **Favorites**
- Optional: enter your own free Pixabay API key in Settings to add Pixabay videos
- **Downloads** tab; deleting moves files to the Recycle Bin
- **Add from computer…** for your own video, image, GIF or HTML page

**⚙️ Settings**
- Pause in full screen (game mode): the player is unloaded from memory after 4 seconds
- When windows cover the desktop: keep playing, pause when covered, pause when another window is in front, or lower the FPS (web wallpapers)
- Pause on battery
- Scaling: fill, fit, stretch, center
- Wallpaper sound and volume, lower volume in full screen
- Multiple monitors: one selected monitor, a separate wallpaper per monitor, or one spanning all
- Slideshow through your downloads (5 minutes to 1 day, optional shuffle)
- Start with Windows (tray only)
- Optional copy of every download to a "Görsel Arşiv" folder on the desktop

**🧭 Tray menu**: open, pause/resume, mute/unmute, next wallpaper, exit.

**📱 Phone sync with PhoneBox (optional)**: see [below](#phonebox-sync).

## Install

1. Download **`OrdekLiveWallpaper-v1.1.0-win-x64.zip`** from the [latest release](https://github.com/furkan2kilic-debug/ordek-live-wallpaper/releases/latest).
2. Extract it to a folder of your choice (for example `Documents\Ordek Live Wallpaper`). Keep the two WebView2 DLLs next to the exe. Settings and downloaded wallpapers are saved in that folder.
3. Run `OrdekWallpaper.exe`: the gallery opens, pick a wallpaper and press **Download and use**.

Requires Windows 10 or 11 (.NET Framework 4.8 is already part of Windows). The exe isn't code-signed, so Windows SmartScreen may warn on first run: click **More info → Run anyway**.

Web wallpapers need the [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/), which comes with Windows 11.

## Build from source

Written in C# 5 (.NET Framework 4.8, WinForms + WPF) and built with the compiler that ships with Windows (`csc.exe`). No Visual Studio or SDK is needed.

```powershell
git clone https://github.com/furkan2kilic-debug/ordek-live-wallpaper.git
cd ordek-live-wallpaper
# 1. Download Microsoft's WebView2 SDK DLLs from NuGet
powershell -ExecutionPolicy Bypass -File webview2-indir.ps1
# 2. Build OrdekWallpaper.exe into the repo folder
powershell -ExecutionPolicy Bypass -File kaynak\derle.ps1
.\OrdekWallpaper.exe
```

## Usage

- `OrdekWallpaper.exe` starts the player and opens the gallery.
- `OrdekWallpaper.exe --gizli` starts only the player, in the tray (this is what "Start with Windows" uses).
- Pick a wallpaper in the gallery and press **Download and use**.

## PhoneBox sync

Ördek Live Wallpaper works together with **PhoneBox**, the app that turns a phone into an extra screen for the PC. [`phonebox/esle.js`](phonebox/esle.js) sends the current wallpaper to the PhoneBox phone screen, so the phone matches the desktop:

- The first frame is sent right away, then a silent animated WebP loop (up to the first 14 seconds, 960×540, under 4 MB).
- Images and GIFs are sent as they are; for web wallpapers, the current frame is sent as a still image.
- Converted wallpapers are cached, so switching back is instant.
- It talks only to PhoneBox's local API on `127.0.0.1:8765`. Nothing leaves the computer.

It needs [Node.js](https://nodejs.org) and Google Chrome (used headless to decode the video). [Ördek Dock](https://github.com/furkan2kilic-debug/ordek-dock) runs it automatically whenever the wallpaper changes (Settings → PhoneBox). You can also run it yourself:

```powershell
node phonebox\esle.js
```

It reads `ayar.json` from the repo folder; set the `ORDEK_AYAR` environment variable to use another path.

## Language

Turkish and English are built in. Change it under **Settings → Language**; **Automatic** follows the Windows display language. Press **Restart now** to apply it.

UI text is written in Turkish in the source and wrapped in `L.T("...")`. Translations live in [`kaynak/sozluk.tsv`](kaynak/sozluk.tsv), one `Turkish<TAB>English` line per text.

## Privacy

- No telemetry, no account, no ads.
- Network requests go only to the wallpaper sources you browse and download from, and to GitHub's API for the gallery index.
- Your settings, including an optional Pixabay key, stay in `ayar.json` next to the exe.

## Acknowledgements

Thanks to:

- **PhoneBox**, which this app syncs the wallpaper to: the phone side of the setup wouldn't exist without it.
- [Sucrose](https://github.com/Taiizor/Sucrose) and its [wallpaper store](https://github.com/Taiizor/Store), which make up most of the gallery.
- [MoeWalls](https://moewalls.com), [MotionBGs](https://motionbgs.com), [Pixabay](https://pixabay.com) and [Wallhaven](https://wallhaven.cc) for their free wallpapers, videos and images. As Pixabay's API terms require, the gallery shows a **Sources** note.
- Microsoft [WebView2](https://developer.microsoft.com/microsoft-edge/webview2/) and [FFmpeg](https://ffmpeg.org).

## Disclaimer

Ördek Live Wallpaper does not host or redistribute any wallpaper. You download them from third-party sites, and they remain the property of their creators and rights holders; follow each source's terms. This project is not affiliated with any of these sites or with PhoneBox. Adult content is hidden by default.

## License

[MIT](LICENSE)
