# Retainer Treasure Finder

Browse retainer stock, check estimated values and choose what to withdraw.
No selling or market listings.

## Install
Add this custom repository in /xlsettings → Experimental:

https://raw.githubusercontent.com/Shintaxo/FFXIV-Plugins/main/pluginmaster.json

Install or update through /xlplugins. Open with /rtf.
Already using this feed? Keep it—no second entry needed. Disable any development copy before installing.

## Use
1. Open a Summoning Bell and pause other inventory automation.
2. **Scan retainers**, then **Update prices** if needed.
3. Select items. Enter a quantity or choose **All**.
4. **Review withdrawal**, check the list, then confirm.

**Keep** in an item’s **…** menu protects a minimum quantity across your bags and retainers, NQ and HQ together. Unknown prices appear as **—**; they do not hide items.

Nothing moves until you confirm. Leave game menus alone during a run. **Stop** prevents further actions; it cannot undo a move already sent. If the result is unclear, stop and export diagnostics from **Help** before trying again.

## Limits
One empty bag slot is needed per selected stack. Partial stacks also need an empty retainer slot. Prices are estimates after the configured fee—not guaranteed sales.

Experimental third-party plugin; it may violate FFXIV terms. The new toolbar needs an in-game visual check. [Limitations](docs/KNOWN-LIMITATIONS.md) · [Changes](docs/CHANGELOG.md) · [Developer notes](https://github.com/Shintaxo/RetainerTreasureFinder/blob/main/docs/SOURCE-AUDIT.md)

MIT licensed. Build: .NET 10, Dalamud API 15; set DALAMUD_HOME and run bash tools/build.sh.
