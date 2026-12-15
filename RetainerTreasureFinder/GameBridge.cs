using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Dalamud.Game;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;
namespace RetainerTreasureFinder;
public sealed unsafe class GameBridge(IDalamudPluginInterface pi,IPlayerState player,IGameGui gui,IDataManager data,IFramework framework) : IGameBridge {
 bool Visible(string name){var addon=gui.GetAddonByName<AtkUnitBase>(name,1);return addon!=null&&addon->IsVisible&&addon->IsReady;}
 AtkUnitBase* Shown(string name){var addon=gui.GetAddonByName<AtkUnitBase>(name,1);return addon!=null&&addon->IsVisible?addon:null;}
 AtkUnitBase* Inventory()=>Visible("InventoryRetainerLarge")?Shown("InventoryRetainerLarge"):Visible("InventoryRetainer")?Shown("InventoryRetainer"):null;
 public Live Read()=>Read(false);
 public Live ReadWithdrawal(){
 var inv=Inventory();
 if(inv==null||(nint)inv!=inventoryToken||inventoryEpoch!=openInventoryEpoch)throw new InvalidOperationException("Retainer inventory replaced");
 if(Shown("ContextMenu")!=null)throw new InvalidOperationException("Unexpected context menu");
 return Read((withdrawalPhase is 2 or 3)&&withdrawalSource is {} source&&amount<source.Quantity&&numericEpoch==openNumericEpoch+1);
 }
 Live Read(bool allowOwnDialog){
 if(!player.IsLoaded||player.ContentId==0)throw new InvalidOperationException("Not logged in");
 if(!Visible("InventoryRetainer")&&!Visible("InventoryRetainerLarge"))throw new InvalidOperationException("Retainer inventory not visible");
 if(Shown("SelectYesno")!=null||Shown("RetainerTaskSupply")!=null||(!allowOwnDialog&&(Shown("InputNumeric")!=null||Shown("ContextMenu")!=null)))throw new InvalidOperationException("Dialog/context menu open");
 var rm=RetainerManager.Instance();if(rm==null||!rm->IsReady)throw new InvalidOperationException("Retainer data not ready");
 var r=rm->GetActiveRetainer();if(r==null||r->RetainerId==0||r->RetainerId!=rm->LastSelectedRetainerId)throw new InvalidOperationException("Active retainer unclear");
 var known=new List<ulong>();foreach(var entry in rm->Retainers)if(entry.RetainerId!=0)known.Add(entry.RetainerId);
 var now=DateTimeOffset.UtcNow;var id=player.ContentId;
 return new(new(id,id,"Player inventory",now,ReadContainers(Enumerable.Range(0,4))),new(id,r->RetainerId,r->NameString,now,ReadContainers(Enumerable.Range(10000,7))),known);
 }
 List<StockSlot> ReadContainers(IEnumerable<int> containers){
 var manager=InventoryManager.Instance();if(manager==null)throw new InvalidOperationException("Inventory not ready");var list=new List<StockSlot>();
 var sheet=data.GetExcelSheet<Item>(ClientLanguage.English);
 foreach(var type in containers){var c=manager->GetInventoryContainer((InventoryType)type);if(c==null||!InventoryLayout.ValidContainer(type,c->Size,c->IsLoaded,c->Items!=null))throw new InvalidOperationException("Container not fully loaded: "+type);
 for(var i=0;i<c->Size;i++){var s=c->GetInventorySlot(i);if(s==null)throw new InvalidOperationException("Cannot read slot");var id=s->ItemId;
 if(id==0){list.Add(new(type,i,0,false,0,false,0,""));continue;}
 if(s->IsSymbolic||s->Quantity<=0)throw new InvalidOperationException("Invalid slot");
 var item=sheet.GetRowOrDefault(id);if(item==null){list.Add(new(type,i,id,s->IsHighQuality(),s->Quantity,false,0,"Unknown item"));continue;}
 var row=item.Value;bool eligible=!row.IsUntradable&&row.ItemSearchCategory.RowId!=0&&s->SpiritbondOrCollectability==0&&!s->IsCollectable()&&((int)s->Flags&~1)==0;
 list.Add(new(type,i,id,s->IsHighQuality(),s->Quantity,eligible,(int)row.StackSize,row.Name.ExtractText()));
 }}return list;
 }
 public bool IsCollision(out string reason){
 // A loaded-but-unresponsive optional automation fails closed. Never alter its settings.
 var installed=pi.InstalledPlugins.Any(p=>p.InternalName=="AutoRetainer"&&p.IsLoaded);
 if(installed)try{
 if(pi.GetIpcSubscriber<bool>("AutoRetainer.PluginState.IsBusy").InvokeFunc()||pi.GetIpcSubscriber<bool>("AutoRetainer.GetMultiModeEnabled").InvokeFunc()){reason="AutoRetainer busy or MultiMode enabled";return true;}
 }catch{reason="Cannot check AutoRetainer IPC";return true;}
 reason="";return false;
 }
 // The Retainer agent selects the destination. Never write inventory slots directly.
 int withdrawalPhase,amount;
 StockSlot? withdrawalSource;
 nint inventoryToken,agentToken;
 uint ownerAddon;
 ulong withdrawalCharacter,withdrawalOwner;
 long numericEpoch,inventoryEpoch,openNumericEpoch,openInventoryEpoch;
 public void Lifecycle(Dalamud.Game.Addon.Lifecycle.AddonEvent type,Dalamud.Game.Addon.Lifecycle.AddonArgTypes.AddonArgs args){
 if(args.AddonName=="InputNumeric")numericEpoch++;else inventoryEpoch++;
 }
 public void OpenWithdrawal(StockSlot source,int quantity){
 if(!framework.IsInFrameworkUpdateThread||withdrawalPhase!=0||source.Container<10000||source.Container>10006||source.Slot<0||source.Slot>=25||!source.Eligible||quantity<=0||quantity>source.Quantity)throw new InvalidOperationException("Invalid withdrawal request");
 var live=Read();if(IsCollision(out var reason))throw new InvalidOperationException(reason);
 if(!live.Retainer.Slots.Contains(source))throw new InvalidOperationException("Source slot changed");
 var inv=Inventory();var agent=AgentRetainer.Instance();
 if(inv==null||agent==null||!agent->IsAgentActive()||agent->GetAddonId()==0||inv->ShouldIgnoreInputs())throw new InvalidOperationException("Retainer agent unavailable");
 ownerAddon=agent->GetAddonId();agentToken=(nint)agent;inventoryToken=(nint)inv;openInventoryEpoch=inventoryEpoch;
 openNumericEpoch=numericEpoch;
 withdrawalCharacter=live.Player.Character;withdrawalOwner=live.Retainer.Owner;withdrawalSource=source;amount=quantity;withdrawalPhase=1;
 }
 public bool AdvanceWithdrawal(){
 if(!framework.IsInFrameworkUpdateThread||withdrawalSource is not {} source||withdrawalPhase is not (1 or 2))throw new InvalidOperationException("No pending withdrawal");
 var live=ReadWithdrawal();if(IsCollision(out var reason))throw new InvalidOperationException(reason);
 var inv=Inventory();var agent=AgentRetainer.Instance();
 if(inv==null||(nint)inv!=inventoryToken||inventoryEpoch!=openInventoryEpoch||agent==null||(nint)agent!=agentToken||
 !agent->IsAgentActive()||agent->GetAddonId()!=ownerAddon||live.Player.Character!=withdrawalCharacter||
 live.Retainer.Owner!=withdrawalOwner||!live.Retainer.Slots.Contains(source))throw new InvalidOperationException("Withdrawal ownership lost");
 var numeric=Shown("InputNumeric");
 if(withdrawalPhase==1){
 if(numeric!=null||numericEpoch!=openNumericEpoch||inv->ShouldIgnoreInputs())throw new InvalidOperationException("Unexpected withdrawal UI");
 bool partial=amount<source.Quantity;
 withdrawalPhase=partial?2:3;
 // Retainer commands: 0 = Retrieve, 3 = Retrieve Quantity.
 agent->HandleCallback((uint)source.Slot,(InventoryType)source.Container,(InventoryContextFlag)0,partial?3ul:0ul);
 return !partial;
 }
 if(numeric==null||!numeric->IsReady||numeric->ShouldIgnoreInputs())return false;
 if(numericEpoch!=openNumericEpoch+1||(numeric->ParentId!=ownerAddon&&numeric->BlockedParentId!=ownerAddon))
 throw new InvalidOperationException("Quantity dialog ownership lost");
 if(numeric->AtkValues==null||numeric->AtkValuesCount<5||numeric->AtkValues[2].Type!=AtkValueType.UInt||numeric->AtkValues[3].Type!=AtkValueType.UInt||
 numeric->AtkValues[2].UInt!=1||numeric->AtkValues[3].UInt!=source.Quantity)throw new InvalidOperationException("Unexpected withdrawal quantity limits");
 withdrawalPhase=3;
 var quantityArg=new AtkValue{Type=AtkValueType.Int,Int=amount};numeric->FireCallback(1,&quantityArg,true);
 return true;
 }
 public void EndWithdrawal(){withdrawalPhase=0;withdrawalSource=null;}
 public object Diagnostics(){
 try{
 var layouts=new List<object>();var manager=player.IsLoaded?InventoryManager.Instance():null;
 if(manager!=null)foreach(var type in Enumerable.Range(0,4).Concat(Enumerable.Range(10000,7))){var c=manager->GetInventoryContainer((InventoryType)type);layouts.Add(new{container=type,present=c!=null,loaded=c!=null&&c->IsLoaded,size=c!=null?c->Size:0,expected=InventoryLayout.ExpectedSize(type)});}
 var rm=player.IsLoaded?RetainerManager.Instance():null;var r=rm!=null?rm->GetActiveRetainer():null;
 var collision=IsCollision(out var reason);
 return new{playerLoaded=player.IsLoaded,retainerWindow=Visible("InventoryRetainer"),largeWindow=Visible("InventoryRetainerLarge"),blockingDialog=Visible("SelectYesno")||Visible("InputNumeric")||Visible("ContextMenu"),managerReady=rm!=null&&rm->IsReady,activeMatchesSelected=rm!=null&&r!=null&&r->RetainerId!=0&&r->RetainerId==rm->LastSelectedRetainerId,collision,collisionReason=reason,layouts};
 }catch(Exception ex){return new{error=ex.GetType().Name};}
 }
 public string AllaganStatus(){try{return pi.GetIpcSubscriber<bool>("AllaganTools.IsInitialized").InvokeFunc()?"Allagan Tools ready (reference only)":"Allagan Tools not ready";}catch{return "Allagan Tools optional/unavailable";}}
}
