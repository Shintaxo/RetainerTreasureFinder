# Retainer Treasure Finder — experimental build 0.2.3

**The 0.1.2 pilot supplied successful dry-run and native NQ transfer/split receipts plus user acceptance. New 0.2.0 Bell navigation is NOT yet validated in-game.** Third-party plugins can violate the FFXIV Terms of Service; no safe or official support is promised.

## Install and update through Dalamud
Add https://raw.githubusercontent.com/Shintaxo/FFXIV-Plugins/main/pluginmaster.json in /xlsettings → Experimental → Custom Plugin Repositories. Disable any development-DLL copy first, preserve your personal configuration, then install via /xlplugins. The same feed delivers future versioned releases. No in-game install has been performed by the assistant.

## Alternatively load the developer test package manually
1. Use XIVLauncher/Dalamud API 15. Extract the test ZIP to a permanent folder. It contains the plugin DLL and its manifest, not your personal configuration.
2. In /xlsettings → Experimental → Dev Plugin Locations, add the full path to RetainerTreasureFinder.dll. Load the developer plugin; never load duplicate copies. This is a local test build, not a published plugin feed.
3. Open with /rtf. Dry-run is ON, native movement is OFF, and selections are empty on every plugin load. Optional Allagan Tools/AutoRetainer are not required. No settings of other plugins are edited.
4. Open a Summoning Bell manually and leave its RetainerList open. Pause other inventory automation (AutoRetainer MultiMode OFF), acknowledge that in /rtf, then press **Alle Retainer einlesen**. This explicitly starts menu navigation, not item movement. The plugin selects each known retainer, opens inventory, checks all expected containers and a stable sample, then returns to the list. Do not interact during a run. STOP sends no further navigation and performs no cleanup clicks.
5. Press **Preise aktualisieren**. **Schätze & Erlös** shows icons, English names, retainer, stock, recommended quantity, estimated net unit/total proceeds and an editable withdrawal amount directly in the same row. Search, NQ/HQ, retainer, minimum unit/row proceeds, maximum row proceeds and minimum daily volume filters are available. Sort by estimated total, unit price, name, quantity or retainer. Tooltips contain market age/sample detail. Displayed potential and selection totals share demand/reserve budgets across retainers, not multiplied alternatives.
6. Select amounts (initially zero) or explicitly adopt displayed rows. Press **Entnahmeliste prüfen**, inspect the owner/item/quality/quantity list, then start the combined simulation. Return to the Bell list first. Simulation navigates menus but emits no split/move callbacks. After checking that result, native execution requires **Simulation OFF**, **Entnahme freigeben ON**, paused automation acknowledgement and a new explicit confirmation. The plan then visits only selected retainers and reconciles each approved move before proceeding. No sales or listings.
7. **Geöffneter Retainer** retains direct quantity selection for low-value manual tests. **Verlauf** shows terminal results; intent details and diagnostics are separate. Reserves/filter changes or fresh inventory changes invalidate previews. Unknown results must not be blindly repeated.

## Performance
Candidate evaluation used to rescan all stock once per candidate on every draw frame. It now aggregates stock once and evaluates each item-quality market once per rebuild. UI rows are cached for up to five seconds and invalidated by meaningful stock/market/policy/character/world changes; off-screen rows skip item/icon controls. Execution never treats this display cache as authority: fresh live validation remains mandatory. Internal synthetic benchmarks are not game FPS measurements; the reported 144→40 FPS drop must be re-observed on the updated client.

## What the estimate means
Estimated proceeds, not guaranteed profit. Actual seven-day sales are isolated by quality and home world. At least three plausible sale events are required; no sales in the last two days means no estimate. An event median rejects prices outside 1/4–4× the median. Lower current listings cap the price. Default assumed seller fee is 5%, configurable; acquisition costs and exact taxes are unknown. This is not a profit calculation.

Quantity limit: at most 25% of observed average daily unit volume over three days, reduced by one quarter of visible competing units at/below the estimate, and capped by holdings/reserves/user limit. This heuristic does not guarantee a sale or a queue position. Limited history is treated as an observed lower bound; low samples and outliers are labelled. Current listings are capped at 100 and history at 500 entries/item; market depth is therefore partial. Do not sum alternative per-retainer/HQ rows as independent demand budgets. Final selected quantities share a per-base-item reserve budget.

## Inventory safety
Reserves pool ordinary player bags and seven storage pages per captured own retainer. Duplicate owner snapshots are replaced, physical duplicate slots invalidate a snapshot. Reserve is shared across NQ/HQ, not applied independently. Unopened/stale/malformed snapshots block recommendations and transfers. Excludes crystals, equipped storage, market listings, gil, armory/chocobo/shared storage; excluded stores are NOT silently counted as reserves. Tradability is checked from English game-sheet data plus live item flags/spiritbond. Crafter materials are not categorically excluded.

Manual mode uses only the opened retainer. The explicitly started Bell controller can navigate between retainers from an already-open Bell list; it never opens or approaches a Bell. Explicit selection → preview → identity-bound confirmation → one native action at a time → source AND destination reconciliation. Quantity changes, reserve changes, UI closure, retainer/character change, AutoRetainer busy/MultiMode, a full bag, timeout or unknown result stop further actions. Native return codes do not count as completion and are never blindly retried.

The conservative adapter always uses an EMPTY ordinary player-bag slot, even if an existing stack has capacity. Partial quantities first need an empty retainer slot and are split; only an exactly observed split is moved. Stop cannot undo a request already sent to the game: it forbids subsequent requests and tries to observe the outstanding result. A stopped split can remain as two retainer stacks. On unknown outcome, inspect both inventories before explicitly creating a new plan.

Other arbitrary plugins cannot be atomically locked. Pause other inventory automation and do not manually manipulate inventory during a transfer. AutoRetainer public read-only IPC is checked every execution tick; if installed but unresponsive, execution is blocked. No global suppression setting is changed. Allagan Tools readiness is shown only as optional status; its cached slots are never used as transfer authority.

## In-game acceptance
The original bundled 0.1.2 round is closed by user acceptance and confirmed dry-run/transfer/split receipts. This does not certify every HQ, reserve, stop or full-capacity path. New Bell callback/navigation compatibility and the UI FPS outcome cannot be established by fixtures; only those newly added client paths need a bounded check, not a repeat of the old round. See docs/INGAME-TEST.md.

## Diagnostics and data
Local configuration contains character/retainer IDs, names and captured stock to support your own account. No credentials. Universalis requests transmit only home-world and item IDs, not character identity. Data is fetched on explicit button press, one request at a time, <=1 request/sec, batches <=100, 10-minute memory cache, four bounded attempts for 429/5xx and Retry-After (waits above120sec stop the fetch and retain the full cooldown; no early retry), cancellation and response-size bound.

Diagnostic export is explicit and stays in the plugin configuration directory. It contains item IDs/quality/quantities/slots, timestamps, price/volume samples, filters, state and confirmed receipts. Character/retainer identities use a new random per-export pseudonym salt (salt is not exported); no names, account IDs, buyer/seller data, credentials or whole logs. Send only the diagnostic JSON, not the personal plugin configuration. You may inspect/redact item holdings first. Remove the developer-plugin entry to unload; preserve any desired local configuration.

## Build and verification
.NET10 SDK and Dalamud.NET.Sdk15.0.0; set DALAMUD_HOME to official API15 build reference DLL directory. Run dotnet build RetainerTreasureFinder -c Release and dotnet run --project Tests -c Release. Tests link the ACTUAL plugin analysis, reserve, planner/executor and HTTP source files, with fake game IO and a tiny configuration-interface stub. Fixture success is NOT evidence of native gameplay compatibility. See docs/SOURCE-AUDIT.md, docs/INTERNAL-ACCEPTANCE.md and docs/KNOWN-LIMITATIONS.md.

Original implementation is MIT (LICENSE). No code copied from the audited plugins; no third-party binaries redistributed in the test ZIP. Runtime Dalamud/FFXIVClientStructs/Lumina dependencies are supplied by the user's Dalamud installation, not by this package. Source audit documents upstream licenses; no legal guarantee about every possible derivative integration.

### Bell hotfix0.2.1
The observed English inventory Talk prompt is advanced only for the selected retainer after independent visible-text and input checks. Dynamic English Slots-filled counts are matched with a strict0..175 bound. Unknown conversations/localized decorations abort instead of guessing. No generic Talk/Yesno confirmation. The new fix is fixture/build tested, not yet observed in-game.

### Dialogue observation0.2.2
Native text is now decoded as SeString plain text with effective ancestor visibility. Original failures and count-only guard probes survive rejected restarts, so a client export can identify the failing condition without revealing names/dialogue. Incomplete text may settle within the existing timeout without dispatch. This is not a claim that the remaining live ownership rejection is fixed.

### Farewell context0.2.3
Greeting and the observed English farewell have separate exact contexts. Farewell is permitted only after the run dispatched Quit, never while opening a retainer. Selection resets greeting. Owner/character/text uniqueness, readiness, lifecycle and single-event limits remain unchanged. No general dialogue clicking or unknown farewell fallback.

## 0.2.5 — sentence-independent retainer Talk
Explicitly user-authorized: personality/localized greeting and farewell sentences are not an allowlist. Advance only for the run-selected retainer, matching speaker/character/manager/active owner and expected phase, with exactly one nonempty body and stable ready UI. Unknown phase, wrong speaker/owner, extra text or other dialogs remain blocked. Ten-retainer fixtures are not live-game validation.
