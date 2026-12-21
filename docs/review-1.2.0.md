# Control Freak 1.2.0 candidate review

**Recommendation: hold publication.** A separate AI reviewer examined the full working tree in a fresh, read-only session. It found three high-priority issues. The implementing session then tested the installer and packaging findings independently. No fixes to application behavior are included in this review.

The candidate contains local changes beyond Git commit `5540736`. For reproducibility, the reviewed Git blob IDs are listed below. The README and release instructions were updated during the review.

| File | Git blob |
| --- | --- |
| ControlFreak.cs | `fc9eb164ccab62b3c3512444975b53e884d9bdf7` |
| ControlFreak.iss | `87d332d22a271afd4d890f6fb1f3e076d8d12750` |
| package.ps1 | `848aa84f07074bcb82a8eff766f9322cd365bbc0` |
| build.ps1 | `09c317ca0db4f9e48e65400e445dc6063a159405` |

## Release blockers

### 1. Setup can replace a portable startup shortcut — High, reproduced

[ControlFreak.iss](../ControlFreak.iss), lines 47–48 and 95–130. On a first install, Setup skips task restoration if the installed executable does not yet exist. The startup task defaults on and writes to the same shortcut path as the portable app.

**Evidence.** In a smoke-test build with redirected shortcuts, a pre-existing link to a portable executable changed to the installed executable after default setup. Uninstall then removed the link. The test never touched the real Startup folder.

**Fix and verify.** Check the target before writing on first install and upgrade. Preserve unrelated targets by default and during unattended installs. Require explicit consent for replacement. Test the absent, same-target, different-target and repointed-before-uninstall cases.

### 2. Mixer controls can target the previous device — High, code inspection

[ControlFreak.cs](../ControlFreak.cs), lines 325–329, 597–608, 623–630, 666–674 and 851. After selecting an output, the app refreshes master controls immediately. Existing mixer buttons still hold the old session objects until the next 850 ms refresh. A Windows-initiated change can leave the selector out of sync for four ticks, roughly 3.4 seconds.

**Fix and verify.** Clear or disable stale rows when a change starts. Confirm the active endpoint and refresh the selector, master controls and mixer against that endpoint. Reconcile both default roles after a partial failure. With audio playing on two endpoints, test immediate mute and volume changes, external switches and unplugging a device mid-switch.

### 3. An exiting process can interrupt mixer polling — High, code inspection

[ControlFreak.cs](../ControlFreak.cs), lines 635–648 and 851. A process can exit between lookup and reading its name. The lookup catches only `ArgumentException`. An [InvalidOperationException from ProcessName](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.process.processname?view=netframework-4.8.1) can escape the UI timer and terminate the panel.

**Fix and verify.** Handle the process-exit race locally and skip just that session. Repeatedly start and stop short-lived audio processes with the mixer open. Other controls should stay responsive.

## Additional findings

| Priority | Location | Impact and recommended verification |
| --- | --- | --- |
| Medium, reproduced | [package.ps1](../package.ps1) 13–23 | In a disposable copy, leave the 1.2.0 installer in `bin`, change only the installer version to 1.2.1 and repackage. The command succeeded and returned the stale 1.2.0 installer hash. Build in an empty staging directory, use a single version source and fail on mismatched output. |
| Medium | ControlFreak.cs 861–863 | The single-instance mutex spans different filenames, but activation searches by process name. A second launch under another filename can fail to surface the running window. Use an instance-specific activation signal and test both launch orders. |
| Medium | ControlFreak.cs 588–609, 641–643 | A failed session volume write disables a row that subsequent successful reads never re-enable. Re-enable or rebuild the row after recovery and simulate a transient write failure. |
| Medium | ControlFreak.cs 102–119, 129–141 | Slider previews use SoundPlayer while output previews address a specific endpoint. A Windows per-app routing override can send them to different devices. Use the verified endpoint for both and test with an override. |
| Low | ControlFreak.cs 151–171, 394–402, 848 | Moving to a smaller display can overwrite the preferred compact width. Interrupted direct writes can truncate the layout. Keep preferred and effective widths separate and replace the file atomically. Test a monitor disconnect and reconnect. |
| Low | ControlFreak.cs 623–624, 854–858 | The diagnostic command can skip enumeration when the saved layout is collapsed and still report zero sessions. Force enumeration in memory, distinguish failure from zero results and return an appropriate exit code. |

## Verification and remaining coverage

- A clean copy of the candidate produced both x64 executables with version 1.2.0.0. All eight README screenshots matched the local application captures.
- The two failure cases marked reproduced used disposable copies. The other findings are static review conclusions. No live audio routing or startup settings were changed.
- Before release, also test mixed-DPI monitor changes, Windows-disabled startup entries, unavailable shortcut automation, locked links, audio service restarts, upgrades from an earlier installed build and the intended downgrade policy. The installer currently uses `ignoreversion`.
- After changes, repeat the independent review on the final candidate and verify the actual release installer payload against the portable build.
