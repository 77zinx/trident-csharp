# Trident Macro 1.0.4

Windows x64 · C# edition

Trident automates casting and fishing in Fisch on Roblox. This repository contains the C# desktop client and its WebView2 interface. Hosted key and payment services are separate.

[Download Trident](https://trident-macro.pages.dev/) | [License](LICENSE) | [OpenMacro XTernal credits](NOTICE)

## Contributing

On Windows x64 with .NET Framework 4.8, extract the [1.0.4 release ZIP](https://trident-macro.pages.dev/Trident-CSharp.zip) separately. Verify the version before copying the following files into your checkout.

- Copy the four DLLs from Resources/runtime into the same directory here.
- Copy Resources/release.sig and trident-csharp.exe into their matching locations. These are signed update test fixtures.

Run `Test-Source.cmd` in the repository root. It compiles the C# files into an unsigned test assembly and runs offline checks in Windows PowerShell. The update tests need the original signed frontend assets. Run them on a clean checkout before editing those assets. Official builds require the maintainer's signing key.

For bugs, include the version, steps to reproduce and expected result. Remove keys, personal paths and account details. For pull requests, describe the change and include test results. This project includes OpenMacro XTernal by @anorexc under AGPL-3.0-only. Preserve the notices and identify modifications.

## Getting started with the release



1. Extract the complete ZIP into a new folder. Keep `trident-csharp.exe` beside `Resources`. Install the Microsoft Edge WebView2 Runtime if needed.
2. Open Fisch and launch Trident. Choose **Settings > Advanced > Check Roblox** to see the running build and required JSON filename. The check verifies the core game tree and game ID. It cannot confirm every gameplay feature.
3. Choose **Passive** for a manual first cast or **Active** for automatic casting. Close chat and inventory, focus Roblox and press **F1**. Press **F1** again to stop. The Start button gives you ten seconds to focus Roblox. Losing focus stops the session.

Trident detects rod changes automatically. Use **F3** to reattach after a session change. **F2** stops monitoring and **F4** stops and reloads the interface. Change shortcuts in Settings.

## Offsets and connection checks

While idle, Trident checks for a running Roblox client and refreshes the connection when the build changes. The sidebar shows the connection state. Expand **Settings > Advanced** for details and manual controls.

Trident requires an exact match for the running Roblox build. Import the matching JSON in **Settings > Advanced** or select a secondary local folder. Trident checks local files first and saves a secondary match only after validating the connection. Disconnecting the folder leaves imported files in `Resources/settings/offsets`.

Optional OpenMacro lookup sends the build ID to the public service or its fallback when a local match is missing. It rejects mismatched versions and preserves existing local files. Recheck after changing sessions or JSON files.

## Profiles and add-ons

- **Settings** lets you save named profiles in `Resources/settings/csharp-profiles`, edit colours and import C# profiles, AHK tuning JSON or `Tide.ini`. The INI import merges aquarium timing and totem choices. Save the result as a new profile. Enable add-ons separately.
- **Auto totems > Check hotbar** shows totem slots. Keep the rod and selected totems in visible numbered slots. Active add-ons can consume in-game items. Select one weather totem and any local or limited events. Sundial, Smokescreen, Tempest, Clearcast and Aurora use automatic effect checks. The other totems get at most one click each per run. Unverified effects do not count towards the session total. Older profiles with multiple weather selections keep the first in list order when loaded.
- **Aquarium** remembers the last check across restarts, scrolls in both directions and resets the list before and after feeding. Optional restocking spends in-game C$.
- **Recharge** requires an owned Enchant Anywhere pass and the selected unmutated relic. Appraisal remains manual.
- **Discord** sends selected active-session statistics after configuration. Webhook URLs are session-only and excluded from profile imports.
- The floating island shows the rod, session totals, status, uptime and reel progress. Uptime includes pauses. Closing Trident resets session totals.

## Troubleshooting

Check `Resources/Fishing.last-stop.txt` for the last handled stop, its time and the preceding activity. A forced shutdown may leave an older entry. Review `Resources/Fishing.log` and `Resources/Fishing.previous.log` for context. Logs rotate at 512 KiB.

## Updating and restoring

Close the installed copy. Extract a trusted C# release into a separate folder, launch that copy and choose **Settings → Install this version**. Select the older folder containing `trident-csharp.exe`. The updater verifies copied files and saves a backup in `Resources/release-backups`. Settings, profiles, offsets and logs stay in place. To undo an update, use **Restore backup** from the separate copy. Close it before reopening the installed app.

The desktop app no longer checks a release URL on startup. Local installation and rollback remain available.

