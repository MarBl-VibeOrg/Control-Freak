# Control Freak

Control Freak keeps local audio controls within reach when Remote Desktop covers your main taskbar. Drag the panel to a free monitor or use it on a single display.

![Expanded Control Freak panel showing the output selector, shortcuts and volume bar](docs/screenshots/controls.png)

> **100% vibe coded.** AI wrote all of Control Freak’s application code, build scripts and installer. A human directed the design, tried the builds and gave feedback.

**[Download the latest Windows x64 release](https://github.com/MarBl-VibeOrg/Control-Freak/releases/latest)** or [build from source](#build-from-source). Screenshots use sample devices, apps and volume levels. The latest published release may have fewer features.

## Choose a download

| Package | How to use it |
| --- | --- |
| **Installer** (filename includes `Setup`) | Close Control Freak, run Setup, and choose shortcuts and startup behavior. It installs under `%LOCALAPPDATA%\Programs\Control Freak` for your account without administrator access. |
| **Portable EXE** | Save it in a permanent local folder and run it directly. No installer is required. |

Both versions are unsigned. They share the same per-user layout. Only one instance runs at a time.

## Resize the compact bar

Click the down chevron to collapse the panel. Drag either side edge to change the width, or double-click an edge to restore the default. Control Freak remembers the width across restarts, even if you exit while expanded.

| As you narrow the bar | Preview |
| --- | --- |
| Full volume controls | ![Full bar with the drag handle, speaker, slider, percentage, microphone and expand button](docs/screenshots/compact.png) |
| Shorter volume slider | ![Compact bar with a shorter slider](docs/screenshots/narrow.png) |
| Speaker, microphone and expand | ![Three buttons](docs/screenshots/buttons.png) |
| Speaker and expand | ![Two buttons](docs/screenshots/speaker.png) |
| App icon only | ![Control Freak icon](docs/screenshots/ultra-compact.png) |

Click the chevron or app icon to expand again. To move the panel, drag the title or dotted grip. At narrow widths you can drag a button or the app icon.

## Audio controls

Left-click the speaker to mute or unmute. **Right-click the speaker to switch outputs** without expanding the panel. The microphone button controls the default input. A short chime previews master volume changes and plays through the newly selected output.

In the expanded panel, choose a playback device or open the mixer, Sound, Wi-Fi, Bluetooth or Windows Settings. Hover over a button to see its label.

### App mixer

![Mixer showing Music, a muted Browser and System sounds with separate volume sliders](docs/screenshots/mixer.png)

Drag a slider to adjust an audio session on the selected output. Click the app icon to toggle mute. A slash marks muted sessions. The list depends on which apps have opened audio sessions.

## Control Freak settings

Click the gear beside **×** to open settings. Use the back arrow or **Esc** to return to your controls. The gear in the shortcut row opens Windows Settings.

![Settings with the startup switch](docs/screenshots/settings.png)

**Launch at Windows startup** adds or removes a shortcut in your Windows Startup folder. The installer selects this option and a Start menu shortcut by default. The desktop shortcut is optional. Setup preserves existing shortcuts to a different copy unless you confirm replacement. Silent installs always keep those shortcuts. You can change the startup setting from this panel at any time. If Windows has disabled the entry separately, enable it in **Settings > Apps > Startup**.

For a portable copy, turn startup off before moving or deleting the file. Enable it again from the new location if needed.

## Build from source

Use a local, writable checkout on **Windows 11 x64**. The build uses the .NET Framework C# compiler and WPF assemblies under the Windows directory. [Windows 11 includes .NET Framework 4.8 or later](https://learn.microsoft.com/en-us/dotnet/framework/install/on-windows-10). No Visual Studio, separate .NET SDK, NuGet restore or GitHub credentials are needed to build or run the app after checkout.

Open Windows PowerShell or PowerShell 7 in the repository root and run the following commands.

```powershell
.\build.ps1
& '.\bin\Control Freak.exe'
```

The build writes a standalone, unsigned executable to `bin`. If the compiler or WPF assemblies are missing, the script identifies the missing file. If local policy blocks scripts, use an approved build environment or the compiled release.

### Check audio detection

Run this diagnostic from the repository root. It reads playback devices and enumerates audio sessions without switching outputs or changing your saved layout.

```powershell
& '.\bin\Control Freak.exe' --check | Out-String
$LASTEXITCODE
```

An exit code of zero means the playback checks passed. Zero sessions is a valid result when no apps have opened an audio stream. A nonzero exit code indicates a failed check, such as no available playback device.

## Build both release packages

Install Inno Setup 6.7 (tested with 6.7.3) and run the following command from the repository root.

```powershell
.\package.ps1
```

For a custom compiler location, run `.\package.ps1 -Compiler 'C:\path\to\ISCC.exe'`. The script stages a fresh build, derives the installer version from the compiled app, checks both outputs and prints SHA-256 hashes for the two versioned executables in `bin`.

## First run

- The panel starts on the rightmost display. It saves its position, compact width and panel and mixer states in `%LOCALAPPDATA%\Control Freak\layout.txt` for the current Windows user.
- To upgrade, exit Control Freak and run the new installer. Setup checks existing shortcuts and preserves your layout. Remove an installed copy through **Settings > Apps > Installed apps**. Layout preferences remain available if you reinstall.
- Only one instance runs per Windows session. Starting a second copy of v1.2.1 brings the existing v1.2.1 panel into view, even if the files have different names. Close the running panel with **×** before testing a new build.

## Compatibility

The app detects audio devices and displays at runtime. It does not require a Remote Desktop session. Output switching uses an undocumented Windows audio policy interface that may change with Windows updates. The build targets x64. Native ARM64 builds have not been tested.

## License

Control Freak is available under the [MIT License](LICENSE). Open **Settings → MIT License** in either edition to read it offline. The installer also places `LICENSE.txt` beside the installed app.
