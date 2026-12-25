# TopNotch: requirements and plan

Status: approved and built. See README.md for how to run it.

## Confirmed requirements

- Runs on this laptop with nothing extra to install.
- A small black notch at the top centre of the screen. Hover expands it. Moving away collapses it.
- The small notch shows the time in the middle and robot eyes on the left.
- The robot blinks, looks around, follows the pointer, and sometimes walks to the middle to play.
- The robot never makes the notch grow. Only an alert or the user's hover does.
- It hides while a full-screen app is running.
- Separate sections that slide sideways: Home, Music, Timer, Clipboard, AI sessions, Calls.
- Home holds up to three widgets that the user chooses.
- Clicking an alert opens the matching section.
- Clipboard keeps the last 50 items in memory only.
- AI sessions covers Claude Code, Codex, Gemini CLI and GitHub Copilot CLI.
- Calls shows which app is using the microphone or camera. There is no calendar.

"Meeting starting soon" needs a calendar, and the chosen source is "call indicator only".
The plan therefore uses a "Call started" alert instead.

## Technology

C# with WPF on .NET Framework 4.8, which is part of Windows 11.

| Option | Result on this laptop |
|---|---|
| .NET Framework 4.8 + WPF | Built with no package source, ran, and reached the Windows media API. Test exe: 8 KB. |
| .NET 10 + WPF | Built and ran, but the media API needs a package download. |
| Electron | Node is present, but Electron itself must be downloaded. |
| Tauri | Rust is not installed. |

The .NET SDK already on this laptop is needed to build the app, not to run it.

## Where each section gets its data

| Section | Source | Notes |
|---|---|---|
| Music | Windows media sessions | Covers players that report to Windows. Title, artist, art, position and controls. |
| Timer | Inside the app | Presets, pause, reset. |
| Clipboard | Windows clipboard notifications | Text, links and images. Skips items marked private by password managers. |
| Claude Code | `~/.claude/sessions/*.json` | Has project folder, start time and status. Seen so far: `busy`, `idle`. |
| Codex | `~/.codex/sessions/**/*.jsonl` | Has task started and task complete events. |
| Copilot CLI | `~/.copilot/session-state/*/events.jsonl` | Has turn and permission events. |
| Gemini CLI | `~/.gemini/tmp` | No Gemini CLI or session files found here, so this cannot be tested yet. |
| Calls | Windows microphone and camera usage records in the registry | App name, start time, on or off. |

Session files are read only. Nothing is sent over the network. These file formats are
internal to each tool, so an update to a tool can break its reader. One broken reader must
not affect the others.

## Robot

- Small notch: only the eyes show. They wear headphones while music plays.
- Every 1 to 3 minutes the robot walks to the middle, inside the small notch at its normal size,
  and does one act for about 4 seconds: wave, throw a ball at the clock, dance, jump or nap. The time moves right and
  stays visible.
- Alerts: the notch grows and the full robot reacts. It waves when an AI session needs you and jumps when one finishes.
- Open notch: the robot's head sits in the top bar, and Home has an optional Robot widget.
  Clicking either makes it play.
- It never comes out during full-screen apps, alerts, or while the notch is open. A setting turns
  this off, and it respects the Windows "Animation effects" switch.
- Drawn as vector shapes in WPF, so there are no image files or downloads. Animation runs only
  when something moves, to save battery.

## Structure

    src/TopNotch/
      Shell/      notch window, expand and slide animation, full-screen check, alerts
      Robot/      robot drawing, moods, acts and the scheduler that picks them
      Sections/   one view per section, reading the services directly (no separate view models)
      Services/   Media, Timer, Clipboard, Calls, Settings
      Services/Ai one reader per AI tool, all returning the same AiSession type
    tests/        console test runner for the readers, timer, clipboard rules and alert routing

Settings go in one JSON file beside the exe. "Start with Windows" uses the normal per-user Run list.

## Build order

1. Notch window, clock, robot, hover, sliding sections, full-screen hiding.
2. Timer, Music, Home widgets.
3. Clipboard and Calls.
4. AI session readers and alerts.
5. Settings, start with Windows, tests, and a check on the real desktop.

## Risks

- Claude Code's "needs you" status comes from its session file (`waiting`, confirmed in a live test).
- Music players that do not report to Windows will not appear.
- The notch covers a small part of the top of maximised windows, such as browser tabs.

## Done means

- The exe starts with no install and uses little CPU while collapsed.
- Every section works with real data, except Gemini CLI, which has none on this laptop.
- Every alert opens its own section.
- Clipboard history is gone after a restart and is never written to disk.

## Added later: work tools

- **Jump to session:** Claude desktop chats open through `claude://claude.ai/epitaxy/<id>`. This link is not
  documented, so a Claude update can break it. Other tools: walk up the parent programs to a window, then look for a
  terminal or editor with the project name in its title.
- **Git:** `git status` for the folders of the AI sessions, every 10 seconds while the notch is open.
- **Servers:** listening ports below 49152 that belong to known development programs. The command line is read from the
  process itself, because WMI hung for over a minute in testing. The full command is never shown.
- **File tray:** paths only. Drag out allows copy or link, never move.
- **Focus:** four rounds on top of the normal timer. Only the timer may alert during a round.

## Added later: themes and settings

- Colors have names (`Ink`, `Text`, `Main` and so on). `Shell/Themes.cs` fills them in. XAML must use `DynamicResource`
  and code must use `SetResourceReference`, or that part will not follow a theme change.
- A test checks text contrast (at least 4.5 to 1) for every theme and accent. Add new themes to that test.
- An old `settings.json` still loads. Unknown values become the normal ones.
- If the chosen screen is not connected, the notch goes to the main screen and returns later.

## Added later: controls

- **Microphone and volume:** Windows Core Audio. Mute covers every active microphone, because a call app may use another
  one than the default.
- **No camera switch**, decided by the user on 25 Dec 2026. The stored `webcam` privacy value did not stop a desktop
  program: it still received pictures. Disabling the device needs an administrator login each time.
- **Brightness:** asks the display driver (`\\.\LCD`) directly, because WMI hung in testing. Built-in screen only.
- **Wi-Fi and Bluetooth:** the Windows radio API.
- Devices are read away from the drawing thread. Tests press the real buttons against a sample PC (`ISystemControls`),
  so they never mute, disconnect or lock anything.
- Chosen by the user: no keyboard shortcut for mute, only the icon.

## Added later: one-file install

- The app is its own installer (`Services/Installer.cs`), so there is no second program to build or trust.
- Per user, without administrator rights. A real install, update and uninstall was run on 25 Dec 2026.
- Uninstall deletes only files the app made. It asks first and also removes the settings.
- The file is not signed, so Windows still warns. Only a code signing certificate changes that.
