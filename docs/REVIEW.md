# Independent source review and parent disposition

Developer reviewed actual production Models, Analysis, TransferController, GameBridge and UniversalisClient as text. No game access, files/exec or tests were used by the reviewer; no independent runtime certification is claimed.

1. Blocking retainer-layout defect: player bags require35 slots, seven retainer pages require25. Fixed with shared InventoryLayout.ValidContainer; regression checks140 player/175 retainer shapes and missing/unloaded/invalid containers. Actual loaded layout remains a client test gate.
2. Market provenance: history world and embedded item identifiers were not both checked. Fixed: current AND history must have numeric itemID/worldID matching requested item/home world; contradictory multi-item dictionary contents rejected. Live Universalis single/multi current and single history response shapes were checked, emitting only field names and timestamps, no buyer data.
3. Malformed JSON: numeric/array/object ValueKind checks added. Invalid records stay unknown; staged cache updates are committed only after the fetch completes. Tests cover array root, object history, string price and wrong history world.
4. Transfer review found no additional concrete defect in the supplied guarded executor. Parent added regressions for shared HQ/NQ reserve budgets, changed reserves after first action, unrelated acknowledgement mutation, identity races and persistence failures. This is not a proof of native correctness.
5. Release recommendation after fixes: default Dry-run and disabled native opt-in are reasonable for ONE controlled cheap-item experiment, not final release certification. Whole stack before partial; stop on ambiguity, never retry unknown outcomes.

Prior separate scratch-core output from an earlier developer task was NOT compiled (no compiler in that sandbox) and was NOT integrated into this plugin. Its unexecuted tests are not included in production passing-test counts. Actual fixture tests link the shipped production logic.

## 0.1.2 diagnostic-driven review
Read-only review of the actual new coverage/capture helpers found no definite correctness blocker. Parent checked integration edge cases against production source: coverage and reserve availability both use Analysis.Unique filtered by active character/latest owner snapshot; bridge.Read failure resets stableOwner to0, forcing a new two-second stabilization baseline before successful scanning. Running remains true during an outstanding native request/reconciliation; the idle-stop guard cannot restart or retry it.69 actual production-linked fixtures pass, including one-of-four unknown coverage, empty/stale snapshots, capture recovery messages, idle Stop, completed dry-run preservation and unknown-outcome warning preservation. Reviewer did not execute tests and did not certify native gameplay.

## 0.2.0 Bell and UI review disposition
Independent text-only design and implementation reviews were used; no reviewer executed game callbacks. Findings and implemented dispositions:
- Exclusive Bell/transfer ownership, expected character/roster/active owner and exact enabled localized menu match; no ID/index interchangeability or fallback index.
- Pin inventory instance plus addon lifecycle epoch during capture/execution; close only the run-selected owner. Unexpected closure/replacement invalidates navigation.
- Abort/STOP drains an already-issued transfer without issuing subsequent navigation or cleanup; unknown outcomes never trigger repeat callbacks.
- Deep-copy approved owner/pick arrays; bind approval to character, owners, slots, quantities, quality, policy and ten-minute maximum age. Fresh checks can reject, never enlarge or substitute.
- Validate aggregate empty player slots even for dry-run, then per-action capacity/split checks; maintain aggregate reserve/demand budgets over all retainers and NQ/HQ, including completed planned quantities.
- Verify AtkValue string/availability types and dispatch navigation on framework thread. Lifecycle listeners are unregistered on dispose.
- UI caches evaluations, draws row controls/icons only for visible table rows, and retains actionable blockers/consent while moving explanation/intent detail out of the main view.
Parent added concrete production-linked regressions for these invariants. Remaining limitation: no universal atomic lock against external plugins or every possible manual interaction, and no new native Bell/gameplay certification.

## 0.2.1 dialogue/menu correction review
Independent text review found two gaps: a stale known prompt plus extra unknown visible text could authorize a Talk advance, and ignored-input time was counted toward stabilization. Corrected: exactly two nonempty visible texts (unique expected name and unique recognized prompt), no extra text; reset the stabilization clock while inputs are ignored. Added regressions for duplicates/extra unknown prompt. Character/selected owner, token/epoch and ownership are re-read between each event. Talk lifecycle setup/finalize registration is included. This review did not execute native callbacks or establish animation completion.

## 0.2.2 observation/evidence review
Independent text review found no action-guard relaxation, but identified mixed selection evidence and stale diagnostics after decode exceptions. Both addressed: clear latest and retained probes at a new actual selection, and record a count-only decode failure that prevents ownership proof. Parent also keeps the original controller runtime failure across rejected starts, and permits incomplete text to settle without any event only until the existing deadline. Native event dispatch itself is unchanged.

## 0.2.3 stage-bound farewell proof
A known farewell is not globally allowed. BellBridge changes the expected prompt only after its verified Quit callback returns, and resets greeting on actual Select. BellController separately requires Greeting in menu and Farewell in return; unchanged one-shot, owner, token/epoch, readiness and STOP guards remain. Probe context is a fixed enum/label, not source dialogue. Unknown farewell/localized text still blocks. End-to-end fake IO covers two complete greeting/capture/quit/farewell round trips and no item events.

Independent text review found no blocking phase escalation. Parent additionally checks context between every UI sub-event and labels diagnostic context explicitly ExpectedContext/ExpectedPromptContext (not an inferred recognized classification). Tests cover wrong-phase text in both directions, persistent Talk one-cycle only, replacement epoch, timeout and STOP without further navigation. Reviewer did not execute fixtures or game callbacks.

## 0.2.4 return-only reload review
Independent text-only review found no inherent design blocker; explicit native readiness denial, immutable original roster and exact timeout boundary incorporated. Character/collision checks precede wait; fresh unavailable sentinel has no trusted roster/owner/token. Additional regression coverage: flapping/deadline, malformed observations, restored roster changes and unexpected dialog. Native race/subevent readiness gates also source-audited; fixtures are not live UI proof.

## 0.2.5 authorized sentence-independent Talk review
Independent design review accepts sentence-independent matching under explicit new user scope. Ordered text snapshots replace concatenated stabilization keys; production-linked999ms/body-change/order/pointer/epoch/input/owner tests added. Dispatch is consumed before native entry; actual subsequent UI transition is required for progress. Mid-event gates include readiness/owner/context/token/epoch and fail closed. Native behavior remains source-audited, not game-certified.
