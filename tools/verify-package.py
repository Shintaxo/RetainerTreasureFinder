#!/usr/bin/env python3
"""Local source/artifact checks; not an in-game or formal safety proof."""
import hashlib,json,re,zipfile
from pathlib import Path
root=Path(__file__).resolve().parents[1]
code='\n'.join(p.read_text() for p in (root/'RetainerTreasureFinder').glob('*.cs'))
for forbidden in ['DiscardItem(', 'MoveToRetainerMarket(', 'SetRetainerMarketPrice(', 'SetTradeGilAmount(', 'MoveFromRetainerMarket', 'SetSuppressed', 'DefaultConfig.json', 'BindingFlags.NonPublic']:
 assert forbidden not in code,forbidden
bridge=(root/'RetainerTreasureFinder/GameBridge.cs').read_text()
assert 'source.Container<10000||source.Container>10006' in bridge
assert 'MoveItemSlot' not in code and 'SplitItem(' not in code
assert 'OpenForItemSlot' not in bridge and 'partial?3ul:0ul' in bridge
assert bridge.count('agent->HandleCallback(')==1 and 'live.Retainer.Slots.Contains(source)' in bridge
plugin=(root/'RetainerTreasureFinder/Plugin.cs').read_text()
assert 'bool lastSimulation=true,lastAuthorized;' in plugin
assert 'RandomNumberGenerator.GetBytes(32)' in plugin
nav=(root/'RetainerTreasureFinder/BellBridge.cs').read_text()
flow=(root/'RetainerTreasureFinder/BellController.cs').read_text()
ui=(root/'RetainerTreasureFinder/Plugin.UI.cs').read_text()
assert 'IsInFrameworkUpdateThread' in nav and 'GetItemDisabledState' in nav
assert 'AtkValueType.Bool' in nav and '2378' in nav and '2383' in nav
assert 'if(!expected.RetainerDataReady||!now.RetainerDataReady' in nav
assert 'if(!view.RetainerDataReady||view.Stage!=BellStage.Talk' in nav
assert nav.index('Ready("SelectYesno")')<nav.index('return BellView.Unavailable')
assert 'Epoch' in nav and 'Epoch' in flow
assert 'Picks=o.Picks.ToArray()' in flow and 'reconcile' in flow
assert 'owners.Sum' not in flow # capacity is over actual approved picks, not owner count
assert 'rowsDue=now.AddSeconds(5)' in ui and 'cachedRevision==revision' in ui
assert 'if(!ImGui.TableNextColumn())' in ui
assert 'ImGui.Checkbox("Simulation"' not in ui and 'Entnahme freigeben' not in ui
assert 'Paused — withdraw' in ui and 'bell.StartPlan(approved,simulation,true)' in ui
assert 'StartApprovedPlan(false)' in ui and 'lastAuthorized=!simulation' in ui

out=root/'RetainerTreasureFinder/bin/Release'
manifest=json.loads((out/'RetainerTreasureFinder.json').read_text())
assert manifest['DalamudApiLevel']==15
assert manifest['InternalName']=='RetainerTreasureFinder'
assert (out/'RetainerTreasureFinder.dll').read_bytes()[:2]==b'MZ'
with zipfile.ZipFile(out/'RetainerTreasureFinder/latest.zip') as archive:
 assert archive.testzip() is None
 names=archive.namelist()
 assert any(n.endswith('RetainerTreasureFinder.dll') for n in names)
 assert not any(n.endswith(('Dalamud.dll','FFXIVClientStructs.dll','Lumina.dll')) for n in names)
print('PASS: forbidden native operations absent; storage-range guards, safe defaults, privacy RNG, API15 manifest and build ZIP verified')
print('DLL SHA256:',hashlib.sha256((out/'RetainerTreasureFinder.dll').read_bytes()).hexdigest())
