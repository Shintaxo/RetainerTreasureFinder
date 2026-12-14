using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;
namespace RetainerTreasureFinder;
// Original implementation of source-audited public UI protocols. No retry or Yesno callbacks.
public sealed unsafe class BellBridge(IPlayerState player,IGameGui gui,IDataManager data,IFramework framework):IBellBridge {
 ulong selectedCharacter,selectedOwner;nint inventoryToken;readonly Dictionary<string,long> epochs=new();
 public void Lifecycle(AddonEvent type,AddonArgs args){epochs[args.AddonName]=epochs.GetValueOrDefault(args.AddonName)+1;}
 long Epoch(AtkUnitBase* unit)=>unit==null?0:epochs.GetValueOrDefault(unit->NameString);
 AtkUnitBase* Ready(string name){var a=gui.GetAddonByName<AtkUnitBase>(name,1);return a!=null&&a->IsVisible&&a->IsReady?a:null;}
 public BellView Observe(){
 if(!framework.IsInFrameworkUpdateThread)throw new InvalidOperationException("Bell-Zugriff nur auf Framework-Thread");
 if(!player.IsLoaded||player.ContentId==0)throw new InvalidOperationException("Nicht eingeloggt");
 if(Ready("SelectYesno")!=null||Ready("InputNumeric")!=null||Ready("ContextMenu")!=null||Ready("RetainerTaskSupply")!=null)throw new InvalidOperationException("Unerwarteter Dialog; manuell prüfen");
 var rm=RetainerManager.Instance();if(rm==null||!rm->IsReady)throw new InvalidOperationException("Retainerdaten nicht bereit");
 var roster=new List<ulong>();foreach(var r in rm->Retainers)if(r.RetainerId!=0)roster.Add(r.RetainerId);
 var active=rm->GetActiveRetainer();ulong id=active!=null&&active->RetainerId==rm->LastSelectedRetainerId?active->RetainerId:0;
 var inv=Ready("InventoryRetainerLarge");if(inv==null)inv=Ready("InventoryRetainer");
 if(inv!=null)return new(player.ContentId,roster.ToArray(),id,BellStage.Inventory,(nint)inv,Epoch(inv));
 var menu=Ready("SelectString");if(menu!=null){RequireMenu(menu);return new(player.ContentId,roster.ToArray(),id,BellStage.Menu,(nint)menu,Epoch(menu));}
 var list=Ready("RetainerList");return new(player.ContentId,roster.ToArray(),id,list!=null?BellStage.List:BellStage.Transition,(nint)list,Epoch(list));
 }
 void Check(BellView expected){var now=Observe();if(now.Character!=expected.Character||now.Stage!=expected.Stage||now.Token!=expected.Token||now.Epoch!=expected.Epoch||now.Active!=expected.Active||!now.Roster.SequenceEqual(expected.Roster))throw new InvalidOperationException("UI während Prüfung geändert");}
 void Own(BellView expected){Check(expected);if(expected.Character!=selectedCharacter||expected.Active!=selectedOwner)throw new InvalidOperationException("Menü gehört nicht zu diesem Lauf");}
 public void Select(BellView expected,ulong owner){
 Check(expected);if(expected.Stage!=BellStage.List)throw new InvalidOperationException("Retainerliste erforderlich");
 var rm=RetainerManager.Instance();string name="";int owners=0;foreach(var r in rm->Retainers)if(r.RetainerId==owner){name=r.NameString;owners++;}
 if(owners!=1||name.Length==0)throw new InvalidOperationException("Retaineridentität unbekannt");
 int same=0;foreach(var r in rm->Retainers)if(r.RetainerId!=0&&r.NameString==name)same++;if(same!=1)throw new InvalidOperationException("Retainername nicht eindeutig");
 var addon=(AtkUnitBase*)expected.Token;if(addon->AtkValues==null||addon->AtkValuesCount<13)throw new InvalidOperationException("Retainerliste unvollständig");
 int found=-1;for(int i=0;i<10;i++){int offset=3+i*10;if(offset+8>=addon->AtkValuesCount)break;var value=addon->AtkValues[offset];if(((int)value.Type&0xF)!=(int)AtkValueType.String||value.String.Value==null)continue;var text=SeString.Parse(value.String.Value).TextValue;if(text!=name)continue;if(found>=0)throw new InvalidOperationException("Doppelter Listeneintrag");if(addon->AtkValues[offset+8].Type!=AtkValueType.Bool||!addon->AtkValues[offset+8].Bool)throw new InvalidOperationException("Retainer nicht verfügbar");found=i;}
 if(found<0)throw new InvalidOperationException("Retainer nicht in angezeigter Liste");
 Check(expected);selectedCharacter=expected.Character;selectedOwner=owner;inventoryToken=0;
 var args=stackalloc AtkValue[4];args[0]=new(){Type=AtkValueType.Int,Int=2};args[1]=new(){Type=AtkValueType.UInt,UInt=(uint)found};args[2]=default;args[3]=default;addon->FireCallback(4,args,true);
 }
 int Entry(AtkUnitBase* unit,uint row){
 var addon=(AddonSelectString*)unit;var menu=addon->PopupMenu.PopupMenu;
 string text=data.GetExcelSheet<Addon>().GetRow(row).Text.ExtractText();if(text.Length==0||menu.EntryCount<1||menu.EntryCount>30||menu.EntryNames==null||menu.List==null)throw new InvalidOperationException("Menü nicht vollständig");
 int found=-1;for(int i=0;i<menu.EntryCount;i++){if(menu.EntryNames[i].Value==null)throw new InvalidOperationException("Menüeintrag nicht lesbar");if(SeString.Parse(menu.EntryNames[i].Value).TextValue.Trim()!=text.Trim())continue;if(found>=0)throw new InvalidOperationException("Menüeintrag nicht eindeutig");if(menu.List->GetItemDisabledState(i))throw new InvalidOperationException("Menüeintrag deaktiviert");found=i;}if(found<0)throw new InvalidOperationException("Erwarteter Menüeintrag fehlt");return found;
 }
 void RequireMenu(AtkUnitBase* menu){Entry(menu,2378);Entry(menu,2383);}
 void Choose(BellView expected,uint row){Own(expected);if(expected.Stage!=BellStage.Menu)throw new InvalidOperationException("Retainermenü erforderlich");var unit=(AtkUnitBase*)expected.Token;int i=Entry(unit,row);Own(expected);var arg=stackalloc AtkValue[1];arg[0]=new(){Type=AtkValueType.Int,Int=i};unit->FireCallback(1,arg,true);}
 public void OpenInventory(BellView expected){Choose(expected,2378);}
 public void CloseInventory(BellView expected){Own(expected);if(expected.Stage!=BellStage.Inventory)throw new InvalidOperationException("Inventar erforderlich");if(inventoryToken!=0&&inventoryToken!=expected.Token)throw new InvalidOperationException("Inventar ersetzt");inventoryToken=expected.Token;var agent=AgentRetainer.Instance();if(agent==null||!agent->IsAgentActive())throw new InvalidOperationException("Retaineragent nicht aktiv");Own(expected);agent->Hide();}
 public void LeaveRetainer(BellView expected){Choose(expected,2383);inventoryToken=0;}
}
