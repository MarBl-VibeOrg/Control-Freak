# Control Freak

## Independent review before every release

Before publishing any release, including a prerelease or patch, start a separate, read-only review session with fresh context. Use a reviewer that did not implement the changes. Give it the exact candidate revision and the full project, including any pending changes that will ship.

1. Review the entire application, including unchanged code. Cover audio and device switching, UI and resizing, saved state, startup shortcuts, installation, upgrades, uninstall, build and packaging scripts, and documentation.
2. Ask the reviewer to report findings by severity with file and line references, reproduction steps or evidence, user impact, recommended fixes, missing tests and a release recommendation.
3. Record the revision, findings, test results and any unresolved risks. Share them with the user before publishing. Resolve release blockers and have the independent reviewer verify the fixes. If the candidate changes, have the reviewer check the final revision before publishing.
4. Build the installer and portable executable from the reviewed revision. Verify the version, checksums and release assets against that build.

If an independent session is unavailable or the review is incomplete, pause publication and explain what remains. A self-review does not satisfy this requirement. Review does not authorize a push or release. Publish only when the user explicitly requests it.
