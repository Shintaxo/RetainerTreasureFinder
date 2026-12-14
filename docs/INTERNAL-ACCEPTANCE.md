# Internal acceptance — experimental0.1.2

- Complete plugin Release build against official Dalamud15.0.4.3 / FFXIVClientStructs7.58.1.9564: succeeded,0 warnings,0 errors.
- 69 automated checks passed. Tests link ACTUAL shipped production market/reserve/validation/transfer/API code. Fake game bridge and mock HTTP do not validate native memory layouts or gameplay.
- Independent text review found retainer page-size and history-provenance defects; corrected and regression-tested. See REVIEW.md.
- Live Universalis single/multi listings and history schema observed; home-world and HQ fields verified. No personal buyer/seller data retained. This is API observation, not an in-game test.
- API cancellation,100-ID batching,429 backoff and long Retry-After cooldown tested with mock HTTP. Cache updates staged, unavailable/malformed items remain unknown.
- Forbidden native operation/static range checks and API15 build ZIP verified; no runtime dependency DLLs redistributed. Static checks are not a formal safety proof.
- Exact public binary/source hashes are published with the GitHub prerelease.

## Still not verified
No FFXIV session was accessed by the developer/assistant. A pilot screenshot/export supplies partial read-only UI/capture observations; see INGAME-RESULTS.md. No successful native transfer, retainer split, client unload or full gameplay acceptance has been supplied. Whole-stack and partial-stack native actions are experimental, disabled until explicit test opt-in. Empty bag slots are required; existing-stack merging intentionally unsupported.

## Next gate
Continue the SAME bundled user in-game round using INGAME-TEST.md, cheap explicitly selected items, dry-run first, then whole-stack before partial-stack. Collect diagnostics and observations together; correct defects internally. Another manual round only for a concretely identified otherwise-unobservable client blocker. Overall project acceptance remains OPEN.
