using Dalamud.Game;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;
namespace RetainerTreasureFinder;
public sealed unsafe class GameBridge(IDalamudPluginInterface pi,IPlayerState player,IGameGui gui,IDataManager data) : IGameBridge {
 bool Visible(string name){var addon=gui.GetAddonByName<AtkUnitBase>(name,1);return addon!=null&&addon->IsVisible&&addon->IsReady;}
 public Live Read(){
 if(!player.IsLoaded||player.ContentId==0)throw new InvalidOperationException("Nicht eingeloggt");
 if(!Visible("InventoryRetainer")&&!Visible("InventoryRetainerLarge"))throw new InvalidOperationException("Retainerinventar nicht sichtbar");
 if(Visible("SelectYesno")||Visible("InputNumeric")||Visible("ContextMenu"))throw new InvalidOperationException("Dialog/Kontextmenü offen");
 var rm=RetainerManager.Instance();if(rm==null||!rm->IsReady)throw new InvalidOperationException("Retainerdaten nicht bereit");
 var r=rm->GetActiveRetainer();if(r==null||r->RetainerId==0||r->RetainerId!=rm->LastSelectedRetainerId)throw new InvalidOperationException("Aktiver Retainer unklar");
 var known=new List<ulong>();foreach(var entry in rm->Retainers)if(entry.RetainerId!=0)known.Add(entry.RetainerId);
 var now=DateTimeOffset.UtcNow;var id=player.ContentId;
 return new(new(id,id,"Player inventory",now,ReadContainers(Enumerable.Range(0,4))),new(id,r->RetainerId,r->NameString,now,ReadContainers(Enumerable.Range(10000,7))),known);
 }
 List<StockSlot> ReadContainers(IEnumerable<int> containers){
 var manager=InventoryManager.Instance();if(manager==null)throw new InvalidOperationException("Inventar nicht bereit");var list=new List<StockSlot>();
 var sheet=data.GetExcelSheet<Item>(ClientLanguage.English);
 foreach(var type in containers){var c=manager->GetInventoryContainer((InventoryType)type);if(c==null||!InventoryLayout.ValidContainer(type,c->Size,c->IsLoaded,c->Items!=null))throw new InvalidOperationException("Container nicht vollständig geladen: "+type);
 for(var i=0;i<c->Size;i++){var s=c->GetInventorySlot(i);if(s==null)throw new InvalidOperationException("Slot nicht lesbar");var id=s->ItemId;
 if(id==0){list.Add(new(type,i,0,false,0,false,0,""));continue;}
 if(s->IsSymbolic||s->Quantity<=0)throw new InvalidOperationException("Symbolischer/ungültiger Slot");
 var item=sheet.GetRowOrDefault(id);if(item==null){list.Add(new(type,i,id,s->IsHighQuality(),s->Quantity,false,0,"Unknown item"));continue;}
 var row=item.Value;bool eligible=!row.IsUntradable&&row.ItemSearchCategory.RowId!=0&&s->SpiritbondOrCollectability==0&&!s->IsCollectable()&&((int)s->Flags&~1)==0;
 list.Add(new(type,i,id,s->IsHighQuality(),s->Quantity,eligible,(int)row.StackSize,row.Name.ExtractText()));
 }}return list;
 }
 public bool IsCollision(out string reason){
 // A loaded-but-unresponsive optional automation fails closed. Never alter its settings.
 var installed=pi.InstalledPlugins.Any(p=>p.InternalName=="AutoRetainer"&&p.IsLoaded);
 if(installed)try{
 if(pi.GetIpcSubscriber<bool>("AutoRetainer.PluginState.IsBusy").InvokeFunc()||pi.GetIpcSubscriber<bool>("AutoRetainer.GetMultiModeEnabled").InvokeFunc()){reason="AutoRetainer beschäftigt oder MultiMode aktiv";return true;}
 }catch{reason="AutoRetainer-IPC nicht prüfbar";return true;}
 reason="";return false;
 }
 public void Move(StockSlot source,StockSlot destination){
 if(source.Container<10000||source.Container>10006||destination.Container<0||destination.Container>3||destination.ItemId!=0)throw new InvalidOperationException("Bewegungsbereich verweigert");
 InventoryManager.Instance()->MoveItemSlot((InventoryType)source.Container,(ushort)source.Slot,(InventoryType)destination.Container,(ushort)destination.Slot,false);
 }
 public void Split(StockSlot source,int amount){if(source.Container<10000||source.Container>10006||amount<=0||amount>=source.Quantity)throw new InvalidOperationException("Split verweigert");InventoryManager.Instance()->SplitItem((InventoryType)source.Container,(ushort)source.Slot,amount);}
 public object Diagnostics(){
 try{
 var layouts=new List<object>();var manager=player.IsLoaded?InventoryManager.Instance():null;
 if(manager!=null)foreach(var type in Enumerable.Range(0,4).Concat(Enumerable.Range(10000,7))){var c=manager->GetInventoryContainer((InventoryType)type);layouts.Add(new{container=type,present=c!=null,loaded=c!=null&&c->IsLoaded,size=c!=null?c->Size:0,expected=InventoryLayout.ExpectedSize(type)});}
 var rm=player.IsLoaded?RetainerManager.Instance():null;var r=rm!=null?rm->GetActiveRetainer():null;
 var collision=IsCollision(out var reason);
 return new{playerLoaded=player.IsLoaded,retainerWindow=Visible("InventoryRetainer"),largeWindow=Visible("InventoryRetainerLarge"),blockingDialog=Visible("SelectYesno")||Visible("InputNumeric")||Visible("ContextMenu"),managerReady=rm!=null&&rm->IsReady,activeMatchesSelected=rm!=null&&r!=null&&r->RetainerId!=0&&r->RetainerId==rm->LastSelectedRetainerId,collision,collisionReason=reason,layouts};
 }catch(Exception ex){return new{error=ex.GetType().Name};}
 }
 public string AllaganStatus(){try{return pi.GetIpcSubscriber<bool>("AllaganTools.IsInitialized").InvokeFunc()?"Allagan Tools bereit (Cache nur Hinweis)":"Allagan Tools nicht bereit";}catch{return "Allagan Tools optional/nicht verfügbar";}}
}
