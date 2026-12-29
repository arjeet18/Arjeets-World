https://github.com/user-attachments/assets/35ba8add-0ecb-40ec-bd60-b55ef5db87b1

# Arjeet’s World 7.0 · Living Time

A glass desktop for **Windows 11 x64** built in C# and WPF. Drag the clock back to a workspace you remember, preview its windows and press **Resume** to put them back in place.

[**Download for Windows x64 · 11.0 MiB**](https://github.com/arjeet18/Arjeets-World/releases/download/v7.0.0/ArjeetsWorld-7.0-win-x64.zip) · [Release notes](https://github.com/arjeet18/Arjeets-World/releases/tag/v7.0.0) · [User guide](Guide.txt) · [Memory measurements](docs/PERFORMANCE.md) · [MIT license](LICENSE)

![Living Time showing a saved arrangement of Visual Studio Code, Edge and File Explorer above the timeline](Previews/LivingTime.png)

## Try it

1. Download **ArjeetsWorld-7.0-win-x64.zip** from Releases. Extract the whole folder somewhere you plan to keep it. The separate GitHub source archives are for building the app.
2. Start **ArjeetsWorld.exe** as your normal Windows user. The executable is unsigned. The app uses the primary display and auto-hides the Windows taskbar by default. Windows Explorer keeps running.
3. Open a few windows, leave them in place for a moment and return Home with **Ctrl + Alt + Down**. Click the clock. Gold dots appear as Living Time records layouts. Select one, then choose **Resume** or press **Esc** to cancel.
4. To start at sign-in, open Studio with **Ctrl + Alt + W** and enable **Restore → Open Arjeet’s World at sign-in**. This creates a shortcut to the current executable. Disable it before moving the app.

**Ctrl + Alt + Q** exits and brings back the Windows taskbar. If it stays hidden after a crash, close the app and run `.\ArjeetsWorld.exe --restore` in PowerShell from the extracted folder. You can also change taskbar behavior in Windows Settings.

Open `Tour.html` locally for a guided tour with twelve sample screens. The welcome panel uses the original greeting “Welcome back, Arjeet” for everyone in this version.

## A tour of the desktop

| Home | Floating bar |
| --- | --- |
| [![Home with clock, widgets and dock](Previews/Desktop.png)](Previews/Desktop.png) | [![Floating panel with media, weather, reminders, timer and notes](Previews/Floating-Bar.png)](Previews/Floating-Bar.png) |
| **Control Centre** | **Modes & Spaces** |
| [![Light theme with icon tiles and sliders](Previews/Control-Centre-Light.png)](Previews/Control-Centre-Light.png) | [![Study, Cinema, Privacy and saved layouts](Previews/Modes.png)](Previews/Modes.png) |

- **Living Time** blends the scene through six lighting stages over the day. Scrubbing previews another time of day without changing the system clock. Resume first looks for matching windows, then tries to reopen supported apps and local folders.
- **Dock and top bar** stay visible on Home. In an app, touch the very last row of pixels at the bottom to reveal the dock, or the top edge to reveal the menu and floating bar. Running apps use icons from Windows. Hover to preview a window or right-click for options.
- **Floating bar** opens when you hover over the top-center pill. Pin it or use Ctrl + 1 through 8 while focused to switch between Home, Music, Calendar, Shelf, Clipboard, Controls, Apps and Activity. Drag a recent download from Activity or keep a shortcut on the Shelf.
- **Control Centre** has reorderable icon tiles, compact and large layouts, sound and supported brightness controls. Some tiles open Windows settings. The Start menu includes real power actions, so save your work before confirming one.
- **Modes & Spaces** includes a 25-minute Study timer with notes, Cinema for hiding overlays, Privacy for hiding sensitive widgets and pausing history, and saved layouts for groups of open windows.
- **Glass Files and search** support folder tabs, favorites, Space for Quick Look, app and window search, and calculations.
- **Studio** offers eight scenes, glass tint, clock and date typography, adjustable widgets, floating bar position and delays, Eco mode and reduced motion.

## Shortcuts

| Keys | Action |
| --- | --- |
| Ctrl + Alt + Space | Find an app, file or window, or calculate |
| Ctrl + Alt + I | Open the floating bar |
| Ctrl + Alt + J | Open Modes & Spaces |
| Ctrl + Alt + W | Open Studio |
| Ctrl + Alt + Up | See open windows in Overview |
| Ctrl + Alt + Down | Return Home and leave Cinema |
| Ctrl + Alt + Q | Quit and restore the taskbar |

On supported precision touchpads, assign the Overview and Home shortcuts to three-finger up and down under **Windows Settings → Bluetooth & devices → Touchpad → Advanced gestures**. Windows manages those mappings. They persist after exit.

## Memory and CPU

On one 1360 × 768 Windows 11 laptop in Eco mode, the desktop and recovery helper averaged **80.4 MiB private resident RAM** and **0.59% CPU** over six samples in two short runs. The highest sampled private RAM was 86.9 MiB. The combined working sets averaged 199.9 MiB including shared pages, which can be counted twice. Your usage will vary.

[See all six samples, the separate 100-open preview test and how to measure your own setup.](docs/PERFORMANCE.md)

## Local data and privacy

Living Time is enabled by default. It records up to eight windows per moment on the primary display, retaining up to 96 moments over seven days. Stored details can include app names, executable paths, window identifiers, positions and local File Explorer folders. History uses Windows protection for the current account in `%LOCALAPPDATA%\ArjeetsWorld\LivingTime.dat`. Living Time saves no screenshots and uploads no history.

- In **Studio → Living Time**, pause recording, exclude apps, disable folder paths or clear past entries. Browser addresses are opt-in. Private browsing detection can be incomplete, so exclude sensitive apps or use Privacy mode.
- Clipboard history is opt-in. Configured weather uses [Open-Meteo](https://open-meteo.com/). Web searches open in the browser. A linked calendar reads a local `.ics` file.
- Settings live in `%LOCALAPPDATA%\ArjeetsWorld\glass70.xml`. Removing the program folder leaves personal data behind. Back up notes and settings before clearing this directory.

Resume cannot recover unsaved edits, every browser tab or playback position. Multiple windows of one app can be hard to distinguish. Elevated windows, exclusive full-screen apps, additional monitors and hardware-specific controls may behave differently. Windows still handles security prompts, virtual desktops and the lock screen.

## How it works

| Component | Implementation |
| --- | --- |
| Desktop and recovery | [World.cs](Source/World.cs) builds the WPF interface. [Desktop.cs](Source/Desktop.cs) manages the desktop windows, single-instance behavior and a recovery helper for the taskbar. |
| Dock and controls | [Dock.cs](Source/Dock.cs) tracks apps and icons with Windows events and a fallback scan. [Island.cs](Source/Island.cs) builds the floating panel. [ControlCentre.cs](Source/ControlCentre.cs) manages tiles. |
| Timeline | [Living.cs](Source/Living.cs) checks for changes every 12 seconds in Eco or 6 seconds otherwise, combines nearby changes and protects saved layouts. [TimeView.cs](Source/TimeView.cs) renders the clock and timeline. |
| Scenes | [build.ps1](Source/build.ps1) embeds the eight [JPEG scenes](Scenes) into the executable. The desktop runs locally without a separate wallpaper engine. |

## Build and test

Use Windows 11 x64 with the .NET Framework 4.x WPF compiler and Windows metadata installed. The build script uses the compiler under `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319`. No package restore is needed. From the repository root in PowerShell, run

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Source\build.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Validation\TestDesktop.ps1
```

The first command builds `ArjeetsWorld.exe`. The second builds a small test fixture, opens two temporary windows and runs a preview in a fresh temporary folder. It prints the folder path and check count. Power requests are intercepted in preview mode. The [207 passing checks](Checks.txt) cover the tested configuration, including actual placement of the two fixture windows. A physical reboot, every driver and every app were outside this test.

To contribute, include the Windows version, display scaling and steps to reproduce the behavior. Run the checks before submitting a change. Keep personal settings, history and raw local reports out of pull requests.

## License

[MIT](LICENSE) © 2026 Arjeet. You can use, modify and redistribute the project, including commercially, while keeping the copyright and license notice. App icons and product names shown in the previews belong to their respective owners.
