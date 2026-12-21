# Control Freak

Control Freak puts local audio controls on the screen you can still reach when Remote Desktop covers your main taskbar. It also works on a single display. Drag the title or dotted grip to move the panel, then use the chevron to expand or collapse it.

**[Download the Windows x64 release](https://github.com/MarBl-VibeOrg/Control-Freak/releases/latest)** or [build from source](#build-from-source).

## Compact bar

![Compact bar with speaker, volume, microphone and expand controls](docs/screenshots/compact.png)

Left-click the speaker to mute or unmute. **Right-click the speaker to switch outputs** without expanding the panel. The microphone button controls the default input. A short chime previews master volume changes and plays through the newly selected output.

## Expanded controls

![Output selector and shortcuts to the mixer and Windows settings](docs/screenshots/controls.png)

Choose a playback device or open the mixer, Sound, Wi-Fi, Bluetooth or Windows Settings. Hover over a button to see its label.

## App mixer

![App mixer showing a muted app and a separate system sounds slider](docs/screenshots/mixer.png)

Drag a slider to adjust an audio session on the selected output. Click the app icon to toggle mute. A slash marks muted sessions. Your list depends on which apps have opened audio sessions.

## Build from source

Use a local, writable checkout on **Windows 11 x64**. The build uses the .NET Framework C# compiler and WPF assemblies under the Windows directory. [Windows 11 includes .NET Framework 4.8 or later](https://learn.microsoft.com/en-us/dotnet/framework/install/on-windows-10). No Visual Studio, separate .NET SDK, NuGet restore or GitHub credentials are needed to build or run the app after checkout.

Open Windows PowerShell or PowerShell 7 in the repository root and run the following commands.

```powershell
.\build.ps1
& '.\bin\Control Freak.exe'
```

The build writes a standalone, unsigned executable to `bin`. If the compiler or WPF assemblies are missing, the script identifies the missing file. If local policy blocks scripts, use an approved build environment or the compiled release.

## First run

- The panel starts on the rightmost display. It saves its position and expanded states in `%LOCALAPPDATA%\Control Freak\layout.txt` for the current Windows user.
- To start at sign-in, press **Win + R**, enter `shell:startup`, and place a shortcut to the executable in that folder.
- Only one instance runs per Windows session. Close the running panel with **×** before testing a new build.

## Compatibility

The app detects audio devices and displays at runtime. It does not require a Remote Desktop session. Output switching uses an undocumented Windows audio policy interface that may change with Windows updates. The build targets x64. Native ARM64 builds have not been tested.
