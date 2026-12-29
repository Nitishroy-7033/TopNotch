<div align="center">

<img src="website/public/logo.svg" width="96" alt="TopNotch logo">

# TopNotch

**A smart notch for Windows 11 and Ubuntu.**
Music, timers, clipboard, AI coding sessions, Git, a file tray and quick PC controls, all hiding at the top of your screen.

[![Download for Windows](https://img.shields.io/badge/Download-Windows%2010%20%2F%2011-0078D4?style=for-the-badge&logo=windows&logoColor=white)](https://github.com/Nitishroy-7033/TopNotch/releases/latest/download/TopNotch-Setup.exe)
[![Download for Ubuntu](https://img.shields.io/badge/Download-Ubuntu%20GNOME-E95420?style=for-the-badge&logo=ubuntu&logoColor=white)](https://github.com/Nitishroy-7033/TopNotch/releases/latest/download/TopNotch-Linux.deb)

**[🌐 Website](https://nitishroy-7033.github.io/TopNotch/)** · **[📦 All releases](https://github.com/Nitishroy-7033/TopNotch/releases)**

![Version](https://img.shields.io/badge/version-1.1.0-blue)
![Size](https://img.shields.io/badge/size-222%20KB-green)
![No admin](https://img.shields.io/badge/admin-not%20needed-success)
![Offline](https://img.shields.io/badge/network-none-lightgrey)

<img src="docs/screenshots/open-Home.png" width="720" alt="TopNotch home screen">

</div>

---

## Download

### Windows

1. Download **[TopNotch-Setup.exe](https://github.com/Nitishroy-7033/TopNotch/releases/latest/download/TopNotch-Setup.exe)** (222 KB).
2. Open it and choose **Yes**.
3. Move your mouse to the top middle of the screen.

No administrator permission is needed. TopNotch appears in your Start menu.
Opening a newer setup file updates the app and keeps your settings.
To remove it, go to **Windows Settings > Apps** and uninstall TopNotch.

> Windows SmartScreen may warn you because the file is not signed. Choose **More info > Run anyway**.

### Ubuntu

Download and install with one command:

```bash
wget -O /tmp/TopNotch-Linux.deb https://github.com/Nitishroy-7033/TopNotch/releases/latest/download/TopNotch-Linux.deb && sudo apt install /tmp/TopNotch-Linux.deb
```

Or by hand:

1. Download **[TopNotch-Linux.deb](https://github.com/Nitishroy-7033/TopNotch/releases/latest/download/TopNotch-Linux.deb)**.
2. In the download folder, run `sudo apt install ./TopNotch-Linux.deb`.
3. Start **TopNotch** from the app list.

It needs Ubuntu 22.04 or newer with GNOME on a 64-bit Intel or AMD computer. See [what is different on Linux](linux/README.md#differences-from-windows).

---

## Showcase

When you aren't using it, the notch is a small pill with a friendly robot:

<p align="center"><img src="docs/screenshots/small.png" width="360" alt="Closed notch"></p>

Hover over it to open it.

| | |
|:---:|:---:|
| **AI sessions**: see which coding agent needs you | **Music**: control what's playing |
| <img src="docs/screenshots/open-Ai.png" alt="AI sessions"> | <img src="docs/screenshots/open-Music.png" alt="Music"> |
| **Timer and focus**: 25/5 rounds, quiet alerts | **Clipboard**: recent copies, in memory only |
| <img src="docs/screenshots/open-Timer.png" alt="Timer"> | <img src="docs/screenshots/open-Clipboard.png" alt="Clipboard"> |
| **File tray**: drop files in, drag them out | **Git**: branch and changes for your projects |
| <img src="docs/screenshots/open-Tray.png" alt="File tray"> | <img src="docs/screenshots/open-Git.png" alt="Git"> |
| **Controls**: mic, Wi-Fi, Bluetooth, keep awake | **Calls**: mic and camera state in calls |
| <img src="docs/screenshots/open-Controls.png" alt="Controls"> | <img src="docs/screenshots/open-Calls.png" alt="Calls"> |
| **Alerts**: short messages from the notch | **Settings**: every change applies at once |
| <img src="docs/screenshots/alert.png" alt="Alert"> | <img src="docs/screenshots/open-Settings.png" alt="Settings"> |

---

## Features

- **Hover to open.** Switch sections with the icons, by dragging sideways, or with the mouse wheel.
- **Home widgets.** Choose up to three with the pencil.
- **AI sessions.** Claude Code, GitHub Copilot, Codex and more. Click one to jump to its window.
- **Git.** Branch and changed files for the projects your AI sessions work in. Read only.
- **Local servers.** See your dev servers, then open or stop them.
- **File tray.** Keeps only file paths. Your files stay where they are.
- **Focus mode.** Four rounds of 25 minutes with 5-minute breaks by default. Other alerts wait until the break.
- **Quick controls.** Mute every microphone, keep awake, Wi-Fi, Bluetooth, volume, brightness, lock and screen off.
- **Make it yours:**
  - **Look:** theme, accent color, size, clear background, robot color, clock and date.
  - **Place:** top, bottom, left or right edge, or any corner. Pick the screen, how round the corners are, and which corners.
  - **Behavior:** open on hover or click, auto-hide, and full-screen apps (thin line, hide, or keep showing).
  - **Start with Windows.**

## Privacy

- **No network calls.** The app never connects to the internet.
- **Clipboard history stays in memory** (up to 50 items) and is gone when the app closes. Items that password managers mark as private are skipped.
- **AI session files are only read.** Prompts and replies are never shown or kept.
- Your settings stay on your PC.

## Need help?

Found a problem or have an idea? [Open an issue](https://github.com/Nitishroy-7033/TopNotch/issues).
