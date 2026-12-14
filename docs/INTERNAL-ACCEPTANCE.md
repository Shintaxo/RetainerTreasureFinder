# Internal acceptance — experimental 0.2.0

- Complete Release build against official Dalamud 15.0.4.3 / FFXIVClientStructs 7.58.1.9564: successful, zero warnings/errors.
- 99 automated production-linked checks passed in the reviewed local run. These exercise market/reserve/coverage/transfer/HTTP logic plus immutable aggregate planning and the Bell orchestration state machine through fake IO. They do not execute native game callbacks.
- Additional guard regressions cover double start, wrong owner, roster/character changes, callback timeout without retries, aggregate destination overflow, same-pointer lifecycle replacement, manual inventory closure, STOP/drain of an outstanding transfer, deep-copy protection and cumulative cross-owner reserves.
- Independent text design/implementation reviews identified in-flight drain, inventory lease, aggregate dry-run capacity, mutable-array approval and callback-value type issues. Parent implemented the fixes and regression cases; see REVIEW.md.
- Candidate computation aggregates holdings once and estimates once per item-quality. A synthetic ten-retainer/175-item benchmark measured about 5.5 ms/full rebuild in one local run. UI uses cached rows, invalidates on meaningful changes and skips off-screen row/icon work. Not a game FPS measurement or guarantee.
- Actual 0.1.2 user screenshots/final diagnostic show successful dry-run and reconciled native NQ transfer/split. User explicitly accepted that bundled round. First receipt does not preserve original stack quantity, so standalone whole-stack classification is not inferred solely from it.
- Static forbidden-action/privacy/build ZIP checks remain required before distribution; release checksums bind the actual assets to committed source.

## Open client-only gate
New 0.2.0 Bell navigation protocols, combined-owner live execution, visual layout and updated client FPS are unobserved. See INGAME-TEST.md for a bounded check of only the new paths. Do not repeat the closed 0.1.2 round or claim exhaustive game certification from fixtures.
