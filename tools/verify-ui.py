#!/usr/bin/env python3
"""Source-level UI checks, not a game rendering test."""
from pathlib import Path
import re
root=Path(__file__).resolve().parents[1]
ui=(root/'RetainerTreasureFinder/Plugin.UI.cs').read_text()
theme=(root/'RetainerTreasureFinder/Plugin.Theme.cs').read_text()
assert [part.split(chr(34),2)[1] for part in ui.split("ImGui.BeginTabItem(")[1:]]==["Inventory","History","Settings","Help"]
for p in (root/'RetainerTreasureFinder').glob('*.cs'):
 if p.name=='LegacyCopy.cs':continue # old saved receipts are translated for display only
 assert not re.search('[äöüÄÖÜß]',p.read_text()),p.name
push=theme.split('static void PushProductStyle(){',1)[1].split('static void PopProductStyle()',1)[0]
assert push.count('ImGui.PushStyleColor(')==13 and 'ImGui.PopStyleColor(13)' in theme
assert push.count('ImGui.PushStyleVar(')==5 and 'ImGui.PopStyleVar(5)' in theme
assert ui.count('PopProductStyle();')==2 # collapsed and ordinary window paths
assert ui.index('DrawToolbar();')<ui.index('ImGui.BeginDisabled(Busy);')
assert theme.index('ImGui.EndDisabled();ImGui.EndDisabled();')<theme.index('if(ImGui.Button("STOP"')
assert '38*s' in theme and 'new Vector2(860,600)*UiScale' in ui
assert 'Scan retainers' in theme and 'Update prices' in theme
assert 'Paused — withdraw' in ui and 'StartApprovedPlan(false)' in ui
assert 'SmallButton("All")' in ui and 'inventory-v040' in ui
assert len((root/'README.md').read_text().split())<=280
assert len((root/'docs/CHANGELOG.md').read_text().splitlines())<=25
assert (root/'docs/development/HISTORY.md').is_file()
print('PASS: English copy, tab order, scoped style balance, Stop access, DPI sizing and short docs (not an in-game screenshot)')
