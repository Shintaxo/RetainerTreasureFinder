# Public distribution

Repository: https://github.com/Shintaxo/RetainerTreasureFinder

Dalamud custom repository URL:
https://raw.githubusercontent.com/Shintaxo/RetainerTreasureFinder/main/pluginmaster.json

In /xlsettings, add that URL under Experimental → Custom Plugin Repositories. Disable any development-DLL copy first, keep your personal plugin configuration, then open /xlplugins and install Retainer Treasure Finder. Never load both copies. Updates use the same feed. Public availability is not official support or an in-game validation claim.

Version0.1.1 is the public distribution of the0.1.0 pilot with sanitized build metadata, repository links and update delivery. No extraction/gameplay-logic changes. Use this version for the SAME single bundled in-game round; an additional round is not requested. Native movement remains experimental and defaults to disabled/Dry-run.

Maintainer release procedure: bump project AssemblyVersion to a strictly newer version, run tools/build.sh, commit the reviewed public source, run tools/package.py (git archive exact commit), publish audited plugin/source ZIPs as an experimental GitHub prerelease, then update pluginmaster.json download URLs/version only after assets exist. Verify the raw main-branch feed and assets anonymously. Retain prior releases. Never publish personal configuration, diagnostics, internal handoff/capture notes or build-reference DLLs. Source-only changes without a new AssemblyVersion/feed entry do not produce installer upgrades.
