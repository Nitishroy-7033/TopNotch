# TopNotch for Linux

The TopNotch notch for Ubuntu with GNOME, built with Avalonia. It has the same sections and settings as the Windows app. The Windows app in `src/` does not use this folder.

## Install

```bash
wget -O /tmp/TopNotch-Linux.deb https://github.com/Nitishroy-7033/TopNotch/releases/latest/download/TopNotch-Linux.deb && sudo apt install /tmp/TopNotch-Linux.deb
```

Or download [TopNotch-Linux.deb](https://github.com/Nitishroy-7033/TopNotch/releases/latest/download/TopNotch-Linux.deb), then in the download folder:

```bash
sudo apt install ./TopNotch-Linux.deb
```

Start **TopNotch** from the app list. Installing a newer file updates the app and keeps your settings. To remove it: `sudo apt remove topnotch`.

It needs a 64-bit Intel or AMD computer with Ubuntu 22.04 or newer. It is made for GNOME; other desktops are not tested.

## Differences from Windows

- **Top bar.** At the top middle the notch covers the GNOME clock, so the mouse cannot open the calendar there. `Super+V` still opens it. You can also move the notch in Settings, Place.
- **Eyes.** On Wayland the robot follows the mouse only while it is over the notch or over an app that uses X11.
- **AI sessions.** Wayland does not let one app bring another one to the front. A click on a session works for VS Code, Cursor and Windsurf, and for apps that use X11. For other terminals the row says that it cannot open the window.
- **Brightness** works for built-in screens only.
- **Album pictures** show only when the player offers them as a file. TopNotch never uses the network.

## Build

On Windows or Linux with the .NET 10 SDK:

```powershell
.\linux\build.ps1
```

This makes `linux/app`, which needs no .NET on the Linux computer. On Ubuntu, `bash linux/package.sh` then makes `TopNotch-Linux.deb`.

To publish, push a tag such as `linux-v1.1.0`. The workflow `linux.yml` builds the package, checks that it starts and adds it to release `v1.1.0`. Then put the new size and SHA-256 in `website/src/release-linux.json`.

## How it works

- **Shared code.** The timer, focus mode, AI readers, Git, tray, alerts and settings are the files of the Windows app, linked by the project file. `Services/Json.cs` stands in for the JSON class of .NET Framework.
- **XWayland.** Wayland does not let an app choose its own place on the screen. TopNotch uses X11, which GNOME runs through XWayland.
- **No window manager.** `Shell/X11.cs` marks the window as "override-redirect", so GNOME does not move it, put it below other windows or give it the keyboard. Only the visible notch takes the mouse.
- **Full-screen apps.** GNOME puts a dock below normal windows while something is full screen. Two invisible windows of 1 pixel, a dock and a normal one, show this by their order.
- **System parts.** Music comes from MPRIS, sound and microphones from `pactl`, Wi-Fi from NetworkManager, Bluetooth from BlueZ, servers and camera use from `/proc`.
- **Files.** Settings are in `~/.config/topnotch`, the error log in `~/.local/state/topnotch`.
