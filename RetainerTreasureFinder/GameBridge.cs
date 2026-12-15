using Dalamud.Game.Text.SeStringHandling;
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
 return Read(withdrawalPhase is 1 or 2 || withdrawalPhase==3&&
 (Shown("ContextMenu")==null||contextEpoch==openMenuEpoch+1)&&
 (Shown("InputNumeric")==null||numericEpoch==openNumericEpoch+1&&amount<withdrawalSource!.Quantity));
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
 // The game's context menu selects the destination; never write or split inventory slots directly.
 int withdrawalPhase,amount;
 StockSlot? withdrawalSource;
 nint inventoryToken;
 uint ownerAddon;
 ulong withdrawalCharacter,withdrawalOwner;
 long contextEpoch,numericEpoch,inventoryEpoch,openMenuEpoch,openNumericEpoch,openInventoryEpoch;
 long contextSetups,contextFinalizations,numericSetups,numericFinalizations;
 long startContextSetups,startContextFinalizations,startNumericSetups,startNumericFinalizations;
 object? lastMenuLifecycleFailure;
 public object? WithdrawalMenuDiagnostics => lastMenuLifecycleFailure;
 public void Lifecycle(Dalamud.Game.Addon.Lifecycle.AddonEvent type,Dalamud.Game.Addon.Lifecycle.AddonArgTypes.AddonArgs args){
 bool setup=type==Dalamud.Game.Addon.Lifecycle.AddonEvent.PostSetup;
 if(args.AddonName=="ContextMenu"){if(setup)contextSetups++;else contextFinalizations++;}
 if(args.AddonName=="InputNumeric"){if(setup)numericSetups++;else numericFinalizations++;}
 switch(args.AddonName){case "ContextMenu":contextEpoch++;break;case "InputNumeric":numericEpoch++;break;default:inventoryEpoch++;break;}
 }
 public void OpenWithdrawal(StockSlot source,int quantity){
 if(!framework.IsInFrameworkUpdateThread||withdrawalPhase!=0||source.Container<10000||source.Container>10006||source.Slot<0||source.Slot>=25||quantity<=0||quantity>source.Quantity)throw new InvalidOperationException("Invalid withdrawal request");
 var live=Read();if(IsCollision(out var reason))throw new InvalidOperationException(reason);
 if(!live.Retainer.Slots.Contains(source))throw new InvalidOperationException("Source slot changed");
 var inv=Inventory();var agent=AgentRetainer.Instance();var context=AgentInventoryContext.Instance();
 if(inv==null||agent==null||context==null||agent->GetAddonId()==0||inv->ShouldIgnoreInputs())throw new InvalidOperationException("Retainer menu unavailable");
 ownerAddon=agent->GetAddonId();inventoryToken=(nint)inv;openInventoryEpoch=inventoryEpoch;
 lastMenuLifecycleFailure=null;
 startContextSetups=contextSetups;startContextFinalizations=contextFinalizations;
 startNumericSetups=numericSetups;startNumericFinalizations=numericFinalizations;
 openMenuEpoch=contextEpoch;openNumericEpoch=numericEpoch;
 withdrawalCharacter=live.Player.Character;withdrawalOwner=live.Retainer.Owner;withdrawalSource=source;amount=quantity;withdrawalPhase=1;
 context->OpenForItemSlot((InventoryType)source.Container,source.Slot,0,ownerAddon);
 }
 public bool AdvanceWithdrawal(){
 if(!framework.IsInFrameworkUpdateThread||withdrawalSource is not {} source||withdrawalPhase is not (1 or 2))throw new InvalidOperationException("No owned withdrawal menu");
 var live=ReadWithdrawal();if(IsCollision(out var reason))throw new InvalidOperationException(reason);
 var inv=Inventory();var context=AgentInventoryContext.Instance();var agent=AgentRetainer.Instance();
 if(inv==null||(nint)inv!=inventoryToken||inventoryEpoch!=openInventoryEpoch||agent==null||agent->GetAddonId()!=ownerAddon||context==null||
 context->OwnerAddonId!=ownerAddon||context->TargetInventoryId!=(InventoryType)source.Container||context->TargetInventorySlotId!=source.Slot||
 (live.Player.Character!=withdrawalCharacter||live.Retainer.Owner!=withdrawalOwner||!live.Retainer.Slots.Contains(source)))throw new InvalidOperationException("Withdrawal menu ownership lost");
 var menu=Shown("ContextMenu");var numeric=Shown("InputNumeric");
 if(withdrawalPhase==1){
 if(numeric!=null)throw new InvalidOperationException("Unexpected quantity dialog");
 if(menu==null||!menu->IsReady||menu->ShouldIgnoreInputs())return false;
 if(contextEpoch!=openMenuEpoch+1||numericEpoch!=openNumericEpoch){
 lastMenuLifecycleFailure=new{contextSetups=contextSetups-startContextSetups,contextFinalizations=contextFinalizations-startContextFinalizations,
 numericSetups=numericSetups-startNumericSetups,numericFinalizations=numericFinalizations-startNumericFinalizations};
 throw new InvalidOperationException("Withdrawal menu replaced");
 }
 bool partial=amount<source.Quantity;
 uint row=partial?773u:98u;
 string label=data.GetExcelSheet<Addon>().GetRow(row).Text.ExtractText();
 int index=-1,count=0;
 foreach(var entry in context->EventParams){
 if(entry.Type!=AtkValueType.String)continue;
 if(entry.String.Value==null||count>=32)throw new InvalidOperationException("Invalid withdrawal menu entries");
 if(SeString.Parse(entry.String).TextValue==label){if(index>=0||label.Length==0)throw new InvalidOperationException("Ambiguous withdrawal entry");index=count;}
 count++;
 }
 if(index<0||context->IsContextItemDisabled(index)||context->ContextCallbackInfos==null)throw new InvalidOperationException("Withdrawal entry unavailable");
 var entryInfo=context->ContextCallbackInfos[index];
 if(entryInfo.LabelId!=row||entryInfo.Handler!=&agent->InventoryContextEvent||entryInfo.CallbackParam!=(partial?3ul:0ul))throw new InvalidOperationException("Unexpected withdrawal action");
 withdrawalPhase=partial?2:3;
 var args=stackalloc AtkValue[5];for(int i=0;i<5;i++)args[i]=new(){Type=AtkValueType.Int,Int=i==1?index:0};
 menu->FireCallback(5,args,true);
 return !partial;
 }
 if(numeric==null||!numeric->IsReady||numeric->ShouldIgnoreInputs())return false;
 if(menu!=null||numericEpoch!=openNumericEpoch+1||(numeric->ParentId!=ownerAddon&&numeric->BlockedParentId!=ownerAddon))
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
