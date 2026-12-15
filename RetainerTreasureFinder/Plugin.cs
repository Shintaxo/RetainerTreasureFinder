using System.Collections.Concurrent;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Dalamud.Game.Command;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Bindings.ImGui;
namespace RetainerTreasureFinder;
public sealed partial class Plugin : IDalamudPlugin {
 readonly IDalamudPluginInterface pi;readonly ICommandManager commands;readonly IFramework framework;readonly IPlayerState player;readonly IPluginLog log;
 readonly Configuration config;readonly GameBridge bridge;readonly TransferController transfers;readonly UniversalisClient api=new();readonly CancellationTokenSource lifetime=new();
 readonly ConcurrentQueue<Action> completed=new();
 Dictionary<uint,Market> market=new();bool open=true,fetching,disposed;bool lastSimulation=true,lastAuthorized;
 readonly CaptureProgress capture=new();
 string message="";DateTimeOffset nextScan,stableSince,nextSave;ulong stableOwner;string stableFingerprint="";
 public Plugin(IDalamudPluginInterface pluginInterface,ICommandManager commandManager,IFramework fw,IPlayerState state,IGameGui gameGui,IDataManager data,IPluginLog pluginLog,ITextureProvider textureProvider,IAddonLifecycle addonLifecycle){
 textures=textureProvider;itemData=data;pi=pluginInterface;commands=commandManager;framework=fw;player=state;log=pluginLog;config=pi.GetPluginConfig() as Configuration??new();
 if(config.Version<2){if(config.MaximumQuantity==99)config.MaximumQuantity=9999;config.Version=2;}
 config.MinimumUnit=Math.Max(0,config.MinimumUnit);config.MinimumTotal=Math.Max(0,config.MinimumTotal);config.MaximumQuantity=Math.Clamp(config.MaximumQuantity,1,9999);config.StockMaxAgeMinutes=Math.Clamp(config.StockMaxAgeMinutes,1,120);config.MarketMaxAgeHours=Math.Clamp(config.MarketMaxAgeHours,1,72);config.TaxRate=Math.Clamp(config.TaxRate,0,0.2);
 bridge=new(pi,player,gameGui,data,framework);transfers=new(bridge,config,Remember);lifecycle=addonLifecycle;bellBridge=new BellBridge(player,gameGui,data,framework);bell=new(bellBridge,bridge,transfers,config,Remember);foreach(var e in new[]{AddonEvent.PostSetup,AddonEvent.PreFinalize}){lifecycle.RegisterListener(e,new[]{"RetainerList","SelectString","InventoryRetainer","InventoryRetainerLarge","Talk"},bellBridge.Lifecycle);lifecycle.RegisterListener(e,new[]{"ContextMenu","InputNumeric","InventoryRetainer","InventoryRetainerLarge"},bridge.Lifecycle);}
 transfers.Receipts.AddRange(config.LastReceipts.TakeLast(200));transfers.JournalChanged+=()=>{config.LastReceipts=transfers.Receipts.ToList();config.LastRunState=transfers.Phase+": "+transfers.Status;Save();};
 commands.AddHandler("/rtf",new CommandInfo((_,_)=>open=!open){HelpMessage="Open Retainer Treasure Finder"});pi.UiBuilder.Draw+=Draw;pi.UiBuilder.OpenConfigUi+=Show;pi.UiBuilder.OpenMainUi+=Show;framework.Update+=Update;
 }
 void Show()=>open=true;
 void Save()=>pi.SavePluginConfig(config);
 void Remember(Live live){ if(new[]{live.Player,live.Retainer}.Any(s=>!config.Snapshots.Any(old=>old.Character==s.Character&&old.Owner==s.Owner&&old.Slots.SequenceEqual(s.Slots))))InvalidateRows();
 foreach(var id in live.KnownRetainers)if(!config.Snapshots.Any(s=>s.Character==live.Player.Character&&s.Owner==id))config.Snapshots.Add(new(live.Player.Character,id,"Unopened retainer",DateTimeOffset.MinValue,new()));
 foreach(var s in new[]{live.Player,live.Retainer}){config.Snapshots.RemoveAll(x=>x.Character==s.Character&&x.Owner==s.Owner);config.Snapshots.Add(s);}capture.Ready();
 }
 void Update(IFramework _){
 while(completed.TryDequeue(out var action))action();
 if(bell.Running){bell.Tick();return;}
 if(transfers.Running){transfers.Tick();nextScan=DateTimeOffset.UtcNow.AddSeconds(1);return;}
 if(DateTimeOffset.UtcNow<nextScan)return;nextScan=DateTimeOffset.UtcNow.AddMilliseconds(500);
 try{var live=bridge.Read();var fingerprint=string.Join(';',live.Retainer.Slots.Select(s=>$"{s.Container}:{s.Slot}:{s.ItemId}:{s.Hq}:{s.Quantity}"));
 if(stableOwner!=live.Retainer.Owner||fingerprint!=stableFingerprint){stableOwner=live.Retainer.Owner;stableFingerprint=fingerprint;stableSince=DateTimeOffset.UtcNow;capture.Stabilizing();return;}
 if(DateTimeOffset.UtcNow-stableSince<TimeSpan.FromSeconds(2))return;
 Remember(live);if(DateTimeOffset.UtcNow>=nextSave){Save();nextSave=DateTimeOffset.UtcNow.AddSeconds(15);}
 }catch(Exception ex){stableOwner=0;capture.Block(ex.Message);}
 }
 void DrawSettings(){
 ImGui.TextUnformatted("Protected amounts");ImGui.TextWrapped("Use an item’s … menu to set how much to keep. NQ and HQ share one limit across bags and retainers.");
 foreach(var r in config.Reserves.Where(r=>r.Value>0).ToArray()){var item=itemData.GetExcelSheet<Lumina.Excel.Sheets.Item>(Dalamud.Game.ClientLanguage.English)?.GetRowOrDefault(r.Key);ImGui.PushID((int)r.Key);ImGui.TextUnformatted(item?.Name.ExtractText()??$"Item {r.Key}");ImGui.SameLine();int keep=r.Value;ImGui.SetNextItemWidth(130);if(ImGui.InputInt("Keep",ref keep)){config.Reserves[r.Key]=Math.Max(0,keep);Save();InvalidateRows();}ImGui.PopID();}
 if(config.Reserves.All(r=>r.Value==0))ImGui.TextDisabled("No protected amounts.");
 if(ImGui.CollapsingHeader("Advanced")){
 bool changed=false;int v=config.MaximumQuantity;if(ImGui.InputInt("Per-stack limit",ref v)){config.MaximumQuantity=Math.Clamp(v,1,9999);changed=true;}v=config.StockMaxAgeMinutes;if(ImGui.InputInt("Stock age (minutes)",ref v)){config.StockMaxAgeMinutes=Math.Clamp(v,1,120);changed=true;}v=config.MarketMaxAgeHours;if(ImGui.InputInt("Price age (hours)",ref v)){config.MarketMaxAgeHours=Math.Clamp(v,1,72);changed=true;}
 float tax=(float)(config.TaxRate*100);if(ImGui.InputFloat("Sale fee (%)",ref tax)){config.TaxRate=Math.Clamp(tax/100,0,0.2);changed=true;}
 ImGui.Checkbox("Show test tools",ref testTools);if(testTools)ImGui.TextWrapped("Adds a simulation option. No items are moved.");
 if(changed){Save();InvalidateRows();}
 }
 }
 void FetchMarket(){
 if(!player.IsLoaded||player.HomeWorld.RowId==0){message="Home World unavailable.";return;}
 var world=player.HomeWorld.RowId;var character=player.ContentId;var ids=Analysis.Unique(config.Snapshots,character).SelectMany(s=>s.Slots).Where(s=>s.Eligible).Select(s=>s.ItemId).Distinct().ToArray();fetching=true;
 _=Task.Run(async()=>{try{var result=await api.Fetch(world,ids,lifetime.Token);completed.Enqueue(()=>{if(player.ContentId==character&&player.HomeWorld.RowId==world){market=result;InvalidateRows();message=$"Prices updated: {result.Count}/{ids.Length} items.";}fetching=false;});}catch(Exception ex){completed.Enqueue(()=>{message="Price update failed: "+ex.GetType().Name+" (no new estimate)";market.Clear();InvalidateRows();fetching=false;});}},lifetime.Token);
 }
 static string Age(DateTimeOffset? t)=>t==null||t==DateTimeOffset.MinValue?"unknown":$"{Math.Max(0,(DateTimeOffset.UtcNow-t.Value).TotalMinutes):F0} min ago";
 void Export(){try{
 var salt=RandomNumberGenerator.GetBytes(32);string Pseudo(ulong id)=>Convert.ToHexString(SHA256.HashData(salt.Concat(Encoding.UTF8.GetBytes(id.ToString())).ToArray()))[..12];
 var report=new {schema=1,version=typeof(Plugin).Assembly.GetName().Version?.ToString(),withdrawalAuthorization="Explicit per-plan confirmation; no persistent native enable",inGameValidation="Export is an observation, not native transfer certification",framework=typeof(IDalamudPlugin).Assembly.GetName().Version?.ToString(),bellState=bell.Phase,bellStatus=bell.Status,bellLastFailure=bell.LastFailureStatus,bellHealth=bellBridge.Diagnostics(),state=transfers.Phase,status=transfers.Status,captureMessage=capture.Message,captureState=capture.Phase,notification=message,coverage=InventoryCoverage.Assess(config.Snapshots,player.ContentId,config,DateTimeOffset.UtcNow),filters=new{config.MinimumUnit,config.MinimumTotal,config.MaximumQuantity,config.StockMaxAgeMinutes,config.MarketMaxAgeHours,config.TaxRate},bridgeHealth=bridge.Diagnostics(),withdrawalMenu=bridge.WithdrawalMenuDiagnostics,dryRun=lastSimulation,nativeOptIn=lastAuthorized,homeWorld=player.IsLoaded?player.HomeWorld.RowId:0,inventory=config.Snapshots.Select(s=>new{character=Pseudo(s.Character),owner=Pseudo(s.Owner),updated=s.Updated,slots=s.Slots.Select(x=>new{x.Container,x.Slot,x.ItemId,x.Hq,x.Quantity,x.Eligible})}),reserves=config.Reserves,blacklist=config.Blacklist,markets=market.Values.Select(m=>new{m.World,m.ItemId,m.Fetched,m.Uploaded,sales=m.Sales,listings=m.Listings,m.Truncated}),previousRun=config.LastRunState,receipts=transfers.Receipts};
 var path=Path.Combine(pi.GetPluginConfigDirectory(),"rtf-diagnostics-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".json");File.WriteAllText(path,JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));message="Saved in the plugin config folder: "+Path.GetFileName(path)+". Review item holdings before sharing.";
 }catch(Exception ex){log.Error(ex,"RTF diagnostic export failed");message="Could not export diagnostics.";}}
 public void Dispose(){if(disposed)return;disposed=true;lifetime.Cancel();bell.Stop();transfers.Stop();framework.Update-=Update;pi.UiBuilder.Draw-=Draw;pi.UiBuilder.OpenConfigUi-=Show;pi.UiBuilder.OpenMainUi-=Show;commands.RemoveHandler("/rtf");lifecycle.UnregisterListener(bellBridge.Lifecycle);lifecycle.UnregisterListener(bridge.Lifecycle);Save();api.Dispose();lifetime.Dispose();}
}
