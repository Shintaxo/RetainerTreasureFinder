# Retainer Treasure Finder — experimental test build 0.1.2

**Partial read-only pilot observations have been supplied; native withdrawal has not been validated. Not a finished validated release.** Third-party plugins can violate the FFXIV Terms of Service; no safe or official support is promised.

## Install and update through Dalamud
Add https://raw.githubusercontent.com/Shintaxo/FFXIV-Plugins/main/pluginmaster.json in /xlsettings → Experimental → Custom Plugin Repositories. Disable any development-DLL copy first, preserve your personal configuration, then install via /xlplugins. The same feed delivers future versioned releases. No in-game install has been performed by the assistant.

## Alternatively load the developer test package manually
1. Use XIVLauncher/Dalamud API 15. Extract the test ZIP to a permanent folder. It contains the plugin DLL and its manifest, not your personal configuration.
2. In /xlsettings → Experimental → Dev Plugin Locations, add the full path to RetainerTreasureFinder.dll. Load the developer plugin; never load duplicate copies. This is a local test build, not a published plugin feed.
3. Open with /rtf. Dry-run is ON, native movement is OFF, and selections are empty on every plugin load. Optional Allagan Tools/AutoRetainer are not required. No settings of other plugins are edited.
4. Manually open each own retainer at a Summoning Bell. Wait for the inventory window to be fully loaded and stable for two seconds. Snapshots are marked by character, retainer and capture time. Unopened known retainers are explicitly unknown; nothing is remotely queried. Refresh all known retainers within the configured freshness interval before recommendations/withdrawal.
5. Fetch home-world market data on the Suggestions tab. Set reserves and blacklist entries using base item IDs (visible in diagnostic data; FFXIV names are English). Stock & Selection lets you explicitly select quantities including low-value test items. Preview, check item/quality/quantity and retainer, then separately confirm.

## What the estimate means
Estimated proceeds, not guaranteed profit. Actual seven-day sales are isolated by quality and home world. At least three plausible sale events are required; no sales in the last two days means no estimate. An event median rejects prices outside 1/4–4× the median. Lower current listings cap the price. Default assumed seller fee is 5%, configurable; acquisition costs and exact taxes are unknown. This is not a profit calculation.

Quantity limit: at most 25% of observed average daily unit volume over three days, reduced by one quarter of visible competing units at/below the estimate, and capped by holdings/reserves/user limit. This heuristic does not guarantee a sale or a queue position. Limited history is treated as an observed lower bound; low samples and outliers are labelled. Current listings are capped at 100 and history at 500 entries/item; market depth is therefore partial. Do not sum alternative per-retainer/HQ rows as independent demand budgets. Final selected quantities share a per-base-item reserve budget.

## Inventory safety
Reserves pool ordinary player bags and seven storage pages per captured own retainer. Duplicate owner snapshots are replaced, physical duplicate slots invalidate a snapshot. Reserve is shared across NQ/HQ, not applied independently. Unopened/stale/malformed snapshots block recommendations and transfers. Excludes crystals, equipped storage, market listings, gil, armory/chocobo/shared storage; excluded stores are NOT silently counted as reserves. Tradability is checked from English game-sheet data plus live item flags/spiritbond. Crafter materials are not categorically excluded.

Only the currently opened retainer can be used. No bell opening or retainer switching. Explicit selection → preview → identity-bound confirmation → one native action at a time → source AND destination reconciliation. Quantity changes, reserve changes, UI closure, retainer/character change, AutoRetainer busy/MultiMode, a full bag, timeout or unknown result stop further actions. Native return codes do not count as completion and are never blindly retried.

The conservative adapter always uses an EMPTY ordinary player-bag slot, even if an existing stack has capacity. Partial quantities first need an empty retainer slot and are split; only an exactly observed split is moved. Stop cannot undo a request already sent to the game: it forbids subsequent requests and tries to observe the outstanding result. A stopped split can remain as two retainer stacks. On unknown outcome, inspect both inventories before explicitly creating a new plan.

Other arbitrary plugins cannot be atomically locked. Pause other inventory automation and do not manually manipulate inventory during a transfer. AutoRetainer public read-only IPC is checked every execution tick; if installed but unresponsive, execution is blocked. No global suppression setting is changed. Allagan Tools readiness is shown only as optional status; its cached slots are never used as transfer authority.

## One bundled in-game test
See docs/INGAME-TEST.md. Perform one round with cheap items you explicitly choose, then return the generated diagnostic JSON and observations together. Do not conduct repeated speculative retries. Corrections can be reproduced against exported, pseudonymized inventory/price/receipt data; only a specifically identified unobservable client blocker should require another manual round.

## Diagnostics and data
Local configuration contains character/retainer IDs, names and captured stock to support your own account. No credentials. Universalis requests transmit only home-world and item IDs, not character identity. Data is fetched on explicit button press, one request at a time, <=1 request/sec, batches <=100, 10-minute memory cache, four bounded attempts for 429/5xx and Retry-After (waits above120sec stop the fetch and retain the full cooldown; no early retry), cancellation and response-size bound.

Diagnostic export is explicit and stays in the plugin configuration directory. It contains item IDs/quality/quantities/slots, timestamps, price/volume samples, filters, state and confirmed receipts. Character/retainer identities use a new random per-export pseudonym salt (salt is not exported); no names, account IDs, buyer/seller data, credentials or whole logs. Send only the diagnostic JSON, not the personal plugin configuration. You may inspect/redact item holdings first. Remove the developer-plugin entry to unload; preserve any desired local configuration.

## Build and verification
.NET10 SDK and Dalamud.NET.Sdk15.0.0; set DALAMUD_HOME to official API15 build reference DLL directory. Run dotnet build RetainerTreasureFinder -c Release and dotnet run --project Tests -c Release. Tests link the ACTUAL plugin analysis, reserve, planner/executor and HTTP source files, with fake game IO and a tiny configuration-interface stub. Fixture success is NOT evidence of native gameplay compatibility. See docs/SOURCE-AUDIT.md, docs/INTERNAL-ACCEPTANCE.md and docs/KNOWN-LIMITATIONS.md.

Original implementation is MIT (LICENSE). No code copied from the audited plugins; no third-party binaries redistributed in the test ZIP. Runtime Dalamud/FFXIVClientStructs/Lumina dependencies are supplied by the user's Dalamud installation, not by this package. Source audit documents upstream licenses; no legal guarantee about every possible derivative integration.
