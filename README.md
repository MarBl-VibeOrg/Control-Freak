# Control Freak

A compact, always-on-top Windows audio panel for the local screen you keep free during Remote Desktop sessions.

## Build and run

On 64-bit Windows 11 with the .NET Framework 4.8 runtime and its C# compiler, run these commands in PowerShell from the repository root.

```powershell
.\build.ps1
& '.\bin\Control Freak.exe'
```

The build uses WPF and Windows Core Audio. It requires no NuGet packages. To launch at sign-in, place a shortcut to the built executable in the folder opened by running `shell:startup`.

## Controls

- Drag the title or dotted grip to position the panel. The chevron expands or collapses it.
- Left-click the speaker to mute. Right-click to select an output in either layout.
- Adjust master volume or switch outputs to hear a short preview.
- Open the mixer to change individual audio sessions. Click an app icon to mute or unmute it.
- The microphone button controls the default input device.
- Open Sound, Wi-Fi, Bluetooth or Windows Settings from the expanded toolbar.

Control Freak saves the panel position and both expansion states in `%LOCALAPPDATA%\Control Freak\layout.txt`. Output switching uses an undocumented Windows audio policy interface and may be affected by Windows updates.
