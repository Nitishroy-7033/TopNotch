<img src="website/public/logo.svg" width="72" alt="TopNotch logo">

# TopNotch

A notch for Windows 11 with a small robot, music, timer and focus sessions, clipboard, AI coding
sessions, Git status, local servers, a file tray, calls and quick controls for the PC.

## Run

Double-click `app\TopNotch.exe`. Nothing needs to be installed. To close it, open the notch and
choose Settings (gear), then "Quit TopNotch".

- Hover the notch to open it. Move away to close it.
- Change section with the icons, by dragging sideways, or with the mouse wheel. On Clipboard,
  AI sessions, Calls and Settings the wheel scrolls the list.
- On Home, the pencil adds and removes widgets (up to three).
- **AI sessions:** click one to go to it. Claude desktop chats open exactly. Other tools bring their
  terminal or editor window to the front when it can be found.
- **Git:** branch and changes for the projects of your AI sessions. Click to open the folder. Read only.
- **Servers:** local development servers with Open and Stop. Stop asks once more before it ends the program.
- **File tray:** drop files on the notch, then drag them into another app. It keeps only the paths. Your files stay where they are.
- **Focus** (in Timer): four rounds of 25 minutes with 5-minute breaks, unless you change them. Other alerts wait until the break.
  Change the lengths and rounds in Settings, Timer.
- **Controls:** one press each. There is also a Controls widget for Home.
  - Microphone mutes every microphone in Windows. A red icon stays in the small notch while it is muted. A call app may still show you as unmuted.
  - Keep awake stops sleep until you turn it off or quit the notch. The screen may still turn off, and closing the lid still works as usual.
  - Wi-Fi and Bluetooth ask once more before they turn off. Bluetooth off also cuts a Bluetooth mouse, keyboard or headset.
  - Volume, brightness of the built-in screen, Lock and Screen off.
  - Mute stays as it is when the notch closes. Turn it off again here or in Windows Settings.
- **Settings** (gear): every choice works at once.
  - Look: theme, accent color, size, clear background, robot color, clock and date.
  - Place: position (top, bottom, left or right edge, and the four screen corners), screen, how round the corners are
    and which ones. The notch opens away from its edge. At the bottom it sits on the taskbar.
  - Behavior: open with hover or click, hover time, robot, auto-hide, and full-screen apps (thin line, hide, or keep showing).
    The thin line becomes the notch again when the mouse comes to it.
  - Tabs: hide sections you do not use. Alerts: which ones, how long, sound. Timer: focus lengths and rounds.
  - System: start with Windows, reset, quit.
- Settings are saved in `settings.json` beside the exe. Errors go to `errors.log` there, without content.

## Build and test

`build.ps1` creates `app\TopNotch.exe`. It needs the .NET SDK but downloads nothing.

    dotnet build tests -c Release
    tests\bin\Release\net48\TopNotch.Tests.exe
    tests\bin\Release\net48\TopNotch.Tests.exe --shots C:\some\folder

The last command opens the real window with sample data, checks every alert, and saves pictures.

## Privacy

- Clipboard history stays in memory, up to 50 items, and is gone when the app closes.
- AI session files are only read. Prompts and replies are not shown or kept.
- The app makes no network calls. The Wi-Fi switch only turns the adapter on or off.

## Showcase page and download

The website is a React app in `website\` (Vite, Framer Motion and Lenis for smooth scrolling). Start it with `npm install` once, then `npm start` inside `website\`. It opens at http://localhost:5173.
After each new build, run `package.ps1` to refresh the download, its version, size and checksum.
The download is one file, `TopNotch-Setup.exe`. It is the app itself: with "setup" in its file name it installs to
`%LOCALAPPDATA%\Programs\TopNotch`, adds a Start menu shortcut and an entry in Windows Settings, Apps. It needs no
administrator permission. Opening a newer one updates the app and keeps the settings. `TopNotch.exe` still runs from any folder.
To put it online, run `npm run build` inside `website\` and upload everything in `website\dist\` to any web host.
The old plain HTML pages are kept in `website-old\` as a backup.
