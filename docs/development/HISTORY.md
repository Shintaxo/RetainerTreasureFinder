# Changelog

## 0.2.3 — stage-bound farewell completion
- Fix the concrete post-quit stall: greeting and farewell use separate exact prompt contexts. The observed English farewell is permitted only after this run dispatches the verified Quit action.
- New retainer selection resets greeting context; the controller independently enforces greeting in menu phase and farewell in return phase. Context is rechecked in native snapshot validation and exported as a fixed label, never raw dialogue.
- Full greeting→inventory capture→quit→farewell→next retainer fixture, wrong-phase, unchanged-dialogue, STOP and probe regressions added. No generic Talk acceptance, repeated clicks, sales/listings/gil actions or relaxed owner/reserve/capacity guards.
- User0.2.2 evidence supports initial greeting and first capture; corrected farewell path still requires client observation, not fixture-based certification.


## 0.2.2 — dialogue decoding and retained diagnostic evidence
- Decode native text as SeString plain text and include ancestor visibility rather than only local text-node flags. This corrects the observation path; the live abort cause is not yet proven.
- Wait without events for incomplete dialogue text within the existing deadline; wrong active owner still aborts, and only the unchanged full proof permits one event cycle.
- Export latest/first rejected dialogue evidence as counts/booleans/timestamps only, including decode failure count. No raw names, dialogue, IDs or pointers.
- Preserve the original runtime failure across rejected restart attempts. Reset both current/retained probes only when a new actual retainer selection is dispatched.
- No blind event retries, transfer/reserve guard relaxation or extra native actions.


## 0.2.1 — bounded Bell conversation and menu-label hotfix
- Recognize the inventory menu row with the observed English Slots-filled numeric decoration; reject malformed counts and unrelated gil/market entries.
- Handle the recognized, selected-retainer inventory Talk prompt with a single audited UI event cycle, after text/owner/input checks. No generic Talk clicking, no blind retries. Unsupported/unknown prompts fail closed.
- Preserve all transfer, reserve, capacity, STOP and identity checks. Native movement remains opt-in; this correction still requires a bounded client scan check.

## 0.2.0 — compact item UI, performance and experimental Bell workflow
- Icon/item/retainer/stock/quantity/net-unit/net-total table with direct quantity selection, filters, sorting and shared-budget summary totals.
- Move persistent explanations/intent logs to tooltips, help and technical history; retain current blockers and explicit native consent.
- Cache candidate display and aggregate stock/market evaluation once per rebuild, not once per candidate every frame. Skip clipped table rows. Internal benchmark is not an FPS claim.
- Explicit Bell scan and separately previewed/confirmed cross-retainer withdrawal plans; callbacks use audited public UI protocols, exact live localized menu labels, persistent owner checks, one-shot requests, timeouts and lifecycle epochs.
- Deep-copied approvals, global NQ/HQ reserve/demand budgets, aggregate empty-slot capacity, fresh per-action checks and STOP/drain semantics. No sales/listings/gil changes or other-plugin settings.
- Existing 0.1.2 dry-run, NQ transfer and split receipts accepted by the user. New Bell navigation remains experimental and requires a bounded client check.

## 0.1.2 — diagnostic-driven clarity and idle-stop correction
- Show exact fresh/known retainer counts, unopened and stale counts, and the next required capture step instead of a generic empty-results message.
- Keep capture status separate from other notifications; a successful stable capture clears an obsolete dialog/context-menu warning.
- Stop while idle is a no-op, preserving dry-run results and unknown-outcome warnings; active-action stop/reconciliation remains unchanged.
- Empty snapshot objects are never fresh inventory authority; real empty containers still have their full physical slot rows.
- Diagnostic export adds coverage and filter thresholds without names or raw owner IDs.
- No relaxed reserves/freshness guards, no native transfer changes, no automatic retainer switching. Read-only pilot observations supplied; native movement remains unvalidated.

## 0.1.1
Public source/release metadata and sanitized build paths for the0.1.0 pilot. Canonical installer/update location is the existing Shintaxo/FFXIV-Plugins combined feed.

## 0.2.4
Return-only bounded wait while fresh retainer manager data is unavailable after departure. No cached identity/UI authorizes actions; original deadline, character/collision guards, full fresh roster comparison and STOP remain enforced. All other phases remain fail-closed. Live complete multi-retainer return remains unverified.

## 0.2.5
Remove phrase-specific greeting/farewell recognition under explicit user direction. Selected-speaker/body shape, character/manager/active-owner, expected phase, stable ready UI, lifecycle and one-shot checks retained. Body changes reset stabilization. Every synthetic Talk now uses the production probe; all ten owners have distinct arbitrary greetings/farewells. No generic confirmation or sales/listings/gil changes.
