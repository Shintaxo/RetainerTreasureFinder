# Independent source review and parent disposition

Developer reviewed actual production Models, Analysis, TransferController, GameBridge and UniversalisClient as text. No game access, files/exec or tests were used by the reviewer; no independent runtime certification is claimed.

1. Blocking retainer-layout defect: player bags require35 slots, seven retainer pages require25. Fixed with shared InventoryLayout.ValidContainer; regression checks140 player/175 retainer shapes and missing/unloaded/invalid containers. Actual loaded layout remains a client test gate.
2. Market provenance: history world and embedded item identifiers were not both checked. Fixed: current AND history must have numeric itemID/worldID matching requested item/home world; contradictory multi-item dictionary contents rejected. Live Universalis single/multi current and single history response shapes were checked, emitting only field names and timestamps, no buyer data.
3. Malformed JSON: numeric/array/object ValueKind checks added. Invalid records stay unknown; staged cache updates are committed only after the fetch completes. Tests cover array root, object history, string price and wrong history world.
4. Transfer review found no additional concrete defect in the supplied guarded executor. Parent added regressions for shared HQ/NQ reserve budgets, changed reserves after first action, unrelated acknowledgement mutation, identity races and persistence failures. This is not a proof of native correctness.
5. Release recommendation after fixes: default Dry-run and disabled native opt-in are reasonable for ONE controlled cheap-item experiment, not final release certification. Whole stack before partial; stop on ambiguity, never retry unknown outcomes.

Prior separate scratch-core output from an earlier developer task was NOT compiled (no compiler in that sandbox) and was NOT integrated into this plugin. Its unexecuted tests are not included in production passing-test counts. Actual fixture tests link the shipped production logic.
