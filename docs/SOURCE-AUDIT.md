# Source audit — 2026-12-14
Public source inspection by sandboxed researcher, no game tests. Original interface facts; no external implementation copied.

## Revisions and licenses
- InventoryTools ad1ff01fede1848dfcd05b76a9ae13b0760d1222 (GPLv3): https://github.com/Critical-Impact/InventoryTools
- CriticalCommonLib 420f6880b16497a6d6356f6dbeda963364e4d5ef: numeric row protocol.
- RetainerPriceHelper b473f42f257168d823a42aeb50f9f6debb08576f: https://github.com/DemonicSiren/RetainerPriceHelper — no LICENSE found; NO reuse. Its AutoRetainer configuration-file reads are not supported IPC.
- PriceInsight 481392ff74aff10bec87d7ff4c4f2f670f5974a0 (MIT): https://github.com/Kouzukii/ffxiv-priceinsight — no public IPC established. No dependency.
- AutoRetainer b16e3bfe5f86dbc128f2e80ee5ab35878e89ea91 (BSD-3-Clause plus README noncommercial guidelines): https://github.com/PunishXIV/AutoRetainer
- AutoRetainerAPI 7935af4cc26f7442323c22c9650f5be9a78b16ef. No code bundled.
- Dalamud ccac3bfac84ca2538148ede23ff390c1bf1197e9, build 15.0.4.3 (root AGPLv3): https://github.com/goatcorp/Dalamud. SDK 15.0.0.
- FFXIVClientStructs 7032db42d8ba803df288fd34d070a035c44abe85 (MIT): https://github.com/aers/FFXIVClientStructs. AutoRetainer pins a different fork; cannot substitute ABI.

## IPC facts
InventoryTools/IPC/IPCService.cs: AllaganTools.IsInitialized () -> bool; CurrentCharacter () -> ulong; GetCharactersOwnedByActive(bool includeOwner) -> HashSet<ulong>; GetCharacterItems(ulong) -> HashSet<ulong[]>; GetCharacterItemsByType(ulong,uint) -> HashSet<ulong[]>.
CriticalCommonLib Models/InventoryItem.cs ToNumeric: require >=25 entries: 0 physical container,1 slot,2 base ID,3 qty,4 spiritbond/collectability,5 condition,6 flags,7..11 materia,12..16 grades,17..18 stains,19 glamour,20 sorted container,21 sorted category,22 sorted slot,23 owner ULONG,24 market price. Cached rows have no verified freshness. Owned IDs are NOT guaranteed retainers; never infer type from ID prefix. No timestamps/name endpoint established. Use only as optional discovery hints, not fresh reserve authority or executable slots.
AutoRetainer.PluginState.IsBusy () -> bool; GetMultiModeEnabled () -> bool; PluginState.IsItemProtected(uint)->bool. Suppression is global, NOT an exclusive lock; do not mutate it. AdditionalTask/postprocess handshake is future work only. No generic withdrawal IPC established.

## Universalis
https://docs.universalis.app/ (JS page; schema found through indexed documentation): GET https://universalis.app/api/v2/{world}/{ids} and /api/v2/history/{world}/{ids}, <=100 IDs. 25 req/s 50 burst, <=8 connections/IP ceilings. Use far lower limits. lastUploadTime milliseconds, sale timestamp seconds; entries hq flag, quantity, pricePerUnit. Current entries default 5; request bounded history separately. Single/multi shapes differ; unresolved items must stay unknown. Separate fetch time/source age. Split HQ locally, use HOME WORLD only. Aggregated fallback upload-now is unsafe. No buyer/retainer/seller identities should be persisted from responses.

## Native safety facts
InventoryManager.GetInventoryContainer(InventoryType); GetInventorySlot(InventoryType,int); MoveItemSlot(InventoryType,ushort,InventoryType,ushort,bool=false)->int; SplitItem(InventoryType,ushort,int)->int. MoveItemSlot has NO quantity parameter. Return semantics not established; reconcile source/player deltas, no retry on timeout. Ordinary bags 0..3, retainer storage 10000..10006 only; exclude equipped/gil/crystals/market. RetainerManager.GetActiveRetainer; LastSelectedRetainerId alone is not proof of open UI. Initial controlled test may enable experimental native movement only by explicit opt-in; no claim of validated ABI. Full requested partial-quantity/stack-merge support requires separate safe implementation and client validation, not invented parameters.

## Decisions
Own live snapshots and timestamps are authoritative. Allagan optional, unavailable gracefully. Direct Universalis. No private plugin fields/config reads. No automatic retainer switching. Exact assembly compatibility checked separately in shipped-api.txt. Initial pilot scope prohibited installation/publication. Subsequent user approval authorizes public repository/release/feed distribution; no in-game installation or acceptance has occurred.

## 0.2.0 Bell navigation interface audit
User explicitly expanded scope to automated retainer switching from an already-open Bell list. Public source facts independently checked at AutoRetainer b16e3bfe5f86dbc128f2e80ee5ab35878e89ea91, ECommons gitlink bd8644afaf4d7d6442a7bddda9ae757a5d1eb9ba (MIT) and the existing FFXIVClientStructs pin 7032db42d8ba803df288fd34d070a035c44abe85 (MIT). No third-party implementation copied.
- RetainerList observed callback: count4, [Int2, UInt zero-based DISPLAYED index, type0/payload0, type0/payload0], final bool true. ECommons UIHelpers/AddonMasterImplementations/RetainerList.cs and AtkReaderImplementations/ReaderRetainerList.cs; entry names at Atk3+10*i, availability at relative8. Display position is NOT a persistent ID or guaranteed AgentRetainerList Index/SortedIndex. The original adapter resolves an expected persistent ID to a unique manager name, then exactly one current displayed name, verifies availability and finally verifies the activated persistent owner before further actions.
- Inventory SelectString entry is localized Addon row2378; quit row2383. Live PopupMenu text, exact unique enabled match; callback one Int current entry index, bool true. AutoRetainer Scheduler/Handlers/RetainerHandlers.cs and ECommons AddonMasterImplementations/SelectString.cs.
- AgentRetainer inherited Hide() closes inventory; wait for recognized retainer menu afterward. No generic Yesno callback implemented: unexpected buyback/other dialog aborts, never auto-confirms.
- Native signatures verified from the actual API15 reference assembly. AutoRetainer pins a different client-structs fork 0769d1f180f859688f47a7a99610e9ce10da946c, so its usage is NOT ABI or client-compatibility certification for this plugin. New navigation remains experimental pending client observation.
