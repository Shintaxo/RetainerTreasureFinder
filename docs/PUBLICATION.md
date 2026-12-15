# Public distribution

Repository: https://github.com/Shintaxo/RetainerTreasureFinder

Dalamud custom repository URL:
https://raw.githubusercontent.com/Shintaxo/FFXIV-Plugins/main/pluginmaster.json

In /xlsettings, add that URL under Experimental → Custom Plugin Repositories. Disable any development-DLL copy first, keep your personal plugin configuration, then open /xlplugins and install Retainer Treasure Finder. Never load both copies. Updates use the same feed. Public availability is not official support or an in-game validation claim.

Version0.1.1 was the initial public distribution of the0.1.0 pilot. Version0.1.2 adds coverage/blocker clarity, current capture status and an idle-stop display correction, with stricter rejection of empty snapshot objects. It does not relax reserves or alter native transfer calls. Continue the SAME single bundled in-game round; an additional round is not requested. Native movement remains experimental and defaults to disabled/Dry-run.

Use the existing Shintaxo/FFXIV-Plugins combined feed as canonical. Do not add a second Retainer-only feed. If that duplicate URL was already configured, disable/remove it while retaining the combined URL. The separate RetainerTreasureFinder repository hosts source and release assets; it does not require another installer entry. Keep the existing Retainer-only feed reachable for compatibility, but maintain the combined feed for future releases without changing other plugins.

Maintainer release procedure: bump project AssemblyVersion to a strictly newer version, run tools/build.sh, commit the reviewed public source, run tools/package.py (git archive exact commit), publish audited plugin/source ZIPs as an experimental GitHub prerelease, then update only the RetainerTreasureFinder entry in Shintaxo/FFXIV-Plugins/pluginmaster.json after assets exist, preserving every unrelated entry, identity, version and URL. Verify the raw main-branch feed and assets anonymously. Retain prior releases. Never publish personal configuration, diagnostics, internal handoff/capture notes or build-reference DLLs. Source-only changes without a new AssemblyVersion/feed entry do not produce installer upgrades.

## 0.2.0 scope and delivery
The original 0.1.2 user round is accepted, with observed dry-run and NQ transfer/split receipts. 0.2.0 is a new experimental UI/performance/Bell-navigation build, not a claim that the new callbacks are game-tested. Default Simulation remains ON, native consent OFF. Use only the existing combined feed; preserve unrelated plugin entries and previous releases. New client check is limited to the added navigation/UI/FPS path. Corresponding source, hashes and safety limitations accompany the release.

## 0.3.0 UI authority update
User requested all-stock checkboxes, quantities/All, no visible simulation/native checkboxes and product-like simplification. Empty startup selection and no native action before a fresh exact per-plan real-transfer confirmation remain. The normal confirmation replaces persistent native-enable flags; advanced opt-in test tools expose a separate simulation action. Pause acknowledgement is part of the labeled start action, not an always-visible checkbox. Shared reserves, eligibility, freshness, character/owner/slot checks, reconciliation, STOP and no-sale rules remain. Only the legacy default 99-per-stack cap migrates to 9999 for explicit All selection; other custom caps stay. Nico reports 0.2.5 works, not comprehensive certification; 0.3.0 visuals/live quantities are unverified.
