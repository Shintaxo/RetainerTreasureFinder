# Remaining limitations — 0.3.0

- The original 0.1.2 pilot has user-accepted read/capture, dry-run and native NQ move/split observations. This is not exhaustive certification of HQ, every reserve/STOP/capacity branch or future client builds.
- New Bell selection/menu/return callbacks, combined-owner execution and compact UI rendering have not been tested in-game. Source-audited protocols and a clean API15 build do not establish native/server compatibility. No Yesno acknowledgement, venture handling, selling or market operations are implemented. An unexpected dialog stops the run and requires manual inspection.
- Bell automation begins only at an already-open RetainerList. It never approaches or opens a Bell. It does not configure or suppress other plugins. Pause other inventory automation and do not manually manipulate game menus during a run. Native operations cannot be atomically locked against all third-party plugins or every between-frame user action.
- Navigation uses current character/roster/owner identity, unique name-to-live-row resolution, exact localized menu matches, enabled-state checks, framework-thread dispatch and addon lifecycle epochs. Ambiguous names, missing/localized labels, replaced inventories, roster changes and timeouts fail closed. No callback is blindly retried and STOP sends no menu cleanup callbacks.
- Destinations require one empty ordinary player slot per planned stack, including aggregate simulation. No merging into existing player stacks. Partial quantities additionally require an empty retainer slot. Earlier capacity is not a reservation: each move rechecks.
- The display cache may be up to five seconds old and is not execution authority. Fresh live slot/quantity/HQ/reserve checks still apply. The actual 144→40 FPS report cannot be resolved by a synthetic CPU benchmark alone; client FPS remains to be observed.
- Reserve math includes ordinary bags and seven storage pages per known captured own retainer, pooled over NQ/HQ. Crystals, equipment, armory/chocobo/FC/shared stores, market listings and gil are excluded. Unknown/stale data blocks planning.
- Universalis is community-supplied and potentially incomplete. Estimates are net proceeds after an assumed fee, not guaranteed profit/sales. Unknown values stay visible as —. Manual quantity selection is independent of market demand; every selected owner and NQ/HQ variant shares one protected-quantity budget.
- Allagan IPC is optional readiness only, not executable slot authority. No private-field reflection or other-plugin configuration writes.
- Public experimental distribution is not official support. Third-party plugins can violate the FFXIV Terms of Service. No live installation has been performed by the assistant.

## 0.2.1 narrow conversation support
The observed English inventory Talk prompt is the only independently recognized Talk text in this hotfix. Exact selected-name plus exact prompt must be the only nonempty visible Talk text; inputs must remain enabled for one second. Unknown/farewell/localized prompts and unexpected extra visible text abort rather than guessing. Stable text/input is not a native animation-completion flag. Corrected Talk/menu behavior still needs a bounded client scan observation.

## 0.2.2 unresolved client gate
The user still observed a0.2.1 ownership rejection. The supplied export confirms0.2.1, nativeOFF and consistent manager selection, but lacks Talk guard evidence and contains a later rejected-start status.0.2.2 corrects SeString decoding/effective visibility and retains count-only guard evidence; it does not establish which live guard failed or certify the navigation fixed. A single simulation-only observation/export is required if the updated decoder still blocks. No repeated blind tests or guard bypass.

## 0.2.3 farewell scope
The observed exact English farewell is now supported only after the run-owned Quit transition and only in return phase. This supersedes older blanket farewell-exclusion notes for that one recognized prompt. Other unknown/localized/personality variants remain blocked until independently verified. Prior first-retainer capture is observed; corrected full multi-retainer return/navigation remains unverified in-game.

## 0.2.4 return transition
Manager readiness may disappear during departure. Only the return phase waits, with no callbacks or cached identity, within the original timeout. Ready data must match original roster. A complete live multi-retainer scan remains unverified.

## 0.2.5 scope of sentence-independent Talk
Sentence meaning is intentionally not an authorization guard (explicit user request). Exact run-selected speaker and character/manager/active owner plus expected phase, complete two-text shape, ready/stable UI and lifecycle are still required. This does not auto-confirm YesNo, purchases, unexpected windows or arbitrary NPC conversations. A complete multi-retainer live scan remains unverified.

## 0.3.0 current interface and authority
Nico reports that 0.2.5 works; this is a broad user observation, not exhaustive path certification. The redesigned 0.3.0 interface, rendering, large quantities and its client FPS remain unobserved by the assistant. Older version-specific notes above describe historical gates, not the current phrase policy.

Complete captured stock is shown even if stale, ineligible, protected or without price estimates; only eligible fresh stock can authorize a plan. Alle means the currently allowable quantity, not bypassing protection or a custom per-stack cap. The old default 99 cap migrates to 9999; different custom caps remain. Existing reservations/protected amounts and personal stock stay intact.

No persistent simulation/native checkbox exists in the ordinary UI. Every real movement requires a complete exact preview and the explicit Pausiert – jetzt entnehmen action, which also acknowledges paused competing automation. Optional simulation is an explicitly labeled separate action under advanced test tools. Startup selections stay empty and startup performs no native movement. All fresh validation, empty-slot constraints, one-shot reconciliation, STOP and no-sale rules remain.
