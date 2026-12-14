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
 readonly ConcurrentQueue<Action> completed=new();readonly Dictionary<(int,int),int> selected=new();
 Dictionary<uint,Market> market=new();List<Pick> confirmation=new();Live? latest;bool open=true,confirmOpen,dry=true,experimental,automationPaused,fetching,disposed;
 readonly CaptureProgress capture=new();
 string message="",filter="";int itemSetting,reserveSetting;DateTimeOffset nextScan,stableSince,nextSave;ulong stableOwner,confirmationCharacter,confirmationOwner;string stableFingerprint="";
 public Plugin(IDalamudPluginInterface pluginInterface,ICommandManager commandManager,IFramework fw,IPlayerState state,IGameGui gameGui,IDataManager data,IPluginLog pluginLog,ITextureProvider textureProvider,IAddonLifecycle addonLifecycle){
 textures=textureProvider;itemData=data;pi=pluginInterface;commands=commandManager;framework=fw;player=state;log=pluginLog;config=pi.GetPluginConfig() as Configuration??new();
 config.MinimumUnit=Math.Max(0,config.MinimumUnit);config.MinimumTotal=Math.Max(0,config.MinimumTotal);config.MaximumQuantity=Math.Clamp(config.MaximumQuantity,1,9999);config.StockMaxAgeMinutes=Math.Clamp(config.StockMaxAgeMinutes,1,120);config.MarketMaxAgeHours=Math.Clamp(config.MarketMaxAgeHours,1,72);config.TaxRate=Math.Clamp(config.TaxRate,0,0.2);
 bridge=new(pi,player,gameGui,data);transfers=new(bridge,config,Remember);lifecycle=addonLifecycle;bellBridge=new BellBridge(player,gameGui,data,framework);bell=new(bellBridge,bridge,transfers,config,Remember);foreach(var e in new[]{AddonEvent.PostSetup,AddonEvent.PreFinalize})lifecycle.RegisterListener(e,new[]{"RetainerList","SelectString","InventoryRetainer","InventoryRetainerLarge","Talk"},bellBridge.Lifecycle);
 transfers.Receipts.AddRange(config.LastReceipts.TakeLast(200));transfers.JournalChanged+=()=>{config.LastReceipts=transfers.Receipts.ToList();config.LastRunState=transfers.Phase+": "+transfers.Status;Save();};
 commands.AddHandler("/rtf",new CommandInfo((_,_)=>open=!open){HelpMessage="Open Retainer Treasure Finder"});pi.UiBuilder.Draw+=Draw;pi.UiBuilder.OpenConfigUi+=Show;pi.UiBuilder.OpenMainUi+=Show;framework.Update+=Update;
 }
 void Show()=>open=true;
 void Save()=>pi.SavePluginConfig(config);
 void Remember(Live live){ if(new[]{live.Player,live.Retainer}.Any(s=>!config.Snapshots.Any(old=>old.Character==s.Character&&old.Owner==s.Owner&&old.Slots.SequenceEqual(s.Slots))))InvalidateRows();
 foreach(var id in live.KnownRetainers)if(!config.Snapshots.Any(s=>s.Character==live.Player.Character&&s.Owner==id))config.Snapshots.Add(new(live.Player.Character,id,"Unopened retainer",DateTimeOffset.MinValue,new()));
 foreach(var s in new[]{live.Player,live.Retainer}){config.Snapshots.RemoveAll(x=>x.Character==s.Character&&x.Owner==s.Owner);config.Snapshots.Add(s);}latest=live;capture.Ready();
 }
 void Update(IFramework _){
 while(completed.TryDequeue(out var action))action();
 if(bell.Running){bell.Tick();return;}
 if(transfers.Running){transfers.Tick();nextScan=DateTimeOffset.UtcNow.AddSeconds(1);return;}
 if(DateTimeOffset.UtcNow<nextScan)return;nextScan=DateTimeOffset.UtcNow.AddMilliseconds(500);
 try{var live=bridge.Read();var fingerprint=string.Join(';',live.Retainer.Slots.Select(s=>$"{s.Container}:{s.Slot}:{s.ItemId}:{s.Hq}:{s.Quantity}"));
 if(stableOwner!=live.Retainer.Owner||fingerprint!=stableFingerprint){selected.Clear();confirmOpen=false;confirmation.Clear();stableOwner=live.Retainer.Owner;stableFingerprint=fingerprint;stableSince=DateTimeOffset.UtcNow;latest=null;capture.Stabilizing();return;}
 if(DateTimeOffset.UtcNow-stableSince<TimeSpan.FromSeconds(2))return;
 Remember(live);if(DateTimeOffset.UtcNow>=nextSave){Save();nextSave=DateTimeOffset.UtcNow.AddSeconds(15);}
 }catch(Exception ex){latest=null;stableOwner=0;selected.Clear();confirmOpen=false;capture.Block(ex.Message);}
 }
 void DrawStock(){
 ImGui.SetNextItemWidth(250);ImGui.InputTextWithHint("Item filtern","Item suchen…",ref filter,100);
 if(latest==null){ImGui.TextDisabled("Retainerinventar im Spiel öffnen oder Bell-Scan verwenden.");return;}
 ImGui.TextUnformatted($"{latest.Retainer.Name} · Mengen 0 = nicht ausgewählt");
 if(ImGui.Button("Auswahl prüfen & Vorschau"))Preview();ImGui.SameLine();if(ImGui.Button("Alle abwählen")){selected.Clear();confirmOpen=false;}
 if(ImGui.BeginTable("stock",6,ImGuiTableFlags.RowBg|ImGuiTableFlags.ScrollY|ImGuiTableFlags.Resizable,new Vector2(0,350))){
 ImGui.TableSetupColumn("Icon",ImGuiTableColumnFlags.WidthFixed,38);ImGui.TableSetupColumn("Item",ImGuiTableColumnFlags.WidthStretch,2);ImGui.TableSetupColumn("Bestand",ImGuiTableColumnFlags.WidthFixed,85);ImGui.TableSetupColumn("Entnehmen",ImGuiTableColumnFlags.WidthFixed,110);ImGui.TableSetupColumn("Reserve",ImGuiTableColumnFlags.WidthFixed,85);ImGui.TableSetupColumn("Sperre",ImGuiTableColumnFlags.WidthFixed,100);ImGui.TableSetupScrollFreeze(0,1);ImGui.TableHeadersRow();
 foreach(var slot in latest.Retainer.Slots.Where(s=>s.ItemId!=0&&s.Name.Contains(filter,StringComparison.OrdinalIgnoreCase))){
 ImGui.PushID(slot.Container*100+slot.Slot);ImGui.TableNextRow(0,32);if(!ImGui.TableNextColumn()){ImGui.PopID();continue;}Icon(new(slot.ItemId,slot.Hq));ImGui.TableNextColumn();ImGui.TextUnformatted(slot.Name+(slot.Hq?" HQ":""));if(!slot.Eligible&&ImGui.IsItemHovered())ImGui.SetTooltip("Nicht handelbar oder gebunden; keine Entnahme.");
 ImGui.TableNextColumn();ImGui.TextUnformatted(slot.Quantity.ToString("N0"));ImGui.TableNextColumn();var n=selected.GetValueOrDefault((slot.Container,slot.Slot));ImGui.BeginDisabled(!slot.Eligible||config.Blacklist.Contains(slot.ItemId));ImGui.SetNextItemWidth(100);if(ImGui.InputInt("##quantity",ref n)){selected[(slot.Container,slot.Slot)]=Math.Clamp(n,0,Math.Min(slot.Quantity,config.MaximumQuantity));confirmOpen=false;}ImGui.EndDisabled();
 ImGui.TableNextColumn();if(ImGui.SmallButton("Reserve…")){itemSetting=(int)slot.ItemId;reserveSetting=config.Reserves.GetValueOrDefault(slot.ItemId);message="Item für Reserven & Einstellungen ausgewählt.";}
 ImGui.TableNextColumn();if(ImGui.SmallButton(config.Blacklist.Contains(slot.ItemId)?"Entsperren":"Sperren")){if(!config.Blacklist.Add(slot.ItemId))config.Blacklist.Remove(slot.ItemId);Save();InvalidateRows();confirmOpen=false;}ImGui.PopID();}
 ImGui.EndTable();}
 }
 void Preview()=>QueueGame(PreviewCore);
 void PreviewCore(){
 if(transfers.Running)return;confirmation.Clear();try{var live=bridge.Read();Remember(live);
 foreach(var (where,qty) in selected.Where(x=>x.Value>0)){var slot=live.Retainer.Slots.Single(s=>s.Container==where.Item1&&s.Slot==where.Item2);var pick=new Pick(slot.Container,slot.Slot,new(slot.ItemId,slot.Hq),qty,slot.Quantity,slot.Name);var reason=Analysis.ValidatePick(pick,live.Retainer,live.Player,config.Snapshots,config,DateTimeOffset.UtcNow);if(reason!="")throw new InvalidOperationException(reason);confirmation.Add(pick);}
 confirmationCharacter=live.Player.Character;confirmationOwner=live.Retainer.Owner;confirmOpen=confirmation.Count>0;message="";
 }catch(Exception ex){confirmation.Clear();confirmOpen=false;message="Vorschau abgelehnt: "+ex.Message;}}
 void DrawSettings(){
 ImGui.TextWrapped("Crafter-Materialien werden nicht pauschal ausgeschlossen. Reserve je Basis-Item über NQ/HQ, Spieler und erfasste eigene Retainer; unbekannte/veraltete Bestände sperren Empfehlungen und Entnahme.");
 bool changed=false;int v=config.MinimumUnit;if(ImGui.InputInt("Mindest-Stückerlös",ref v)){config.MinimumUnit=Math.Max(0,v);changed=true;}v=config.MinimumTotal;if(ImGui.InputInt("Mindest-Gesamterlös",ref v)){config.MinimumTotal=Math.Max(0,v);changed=true;}v=config.MaximumQuantity;if(ImGui.InputInt("Mengenlimit",ref v)){config.MaximumQuantity=Math.Clamp(v,1,9999);changed=true;}v=config.StockMaxAgeMinutes;if(ImGui.InputInt("Bestand maximal Minuten alt",ref v)){config.StockMaxAgeMinutes=Math.Clamp(v,1,120);changed=true;}v=config.MarketMaxAgeHours;if(ImGui.InputInt("Markt maximal Stunden alt",ref v)){config.MarketMaxAgeHours=Math.Clamp(v,1,72);changed=true;}
 float tax=(float)(config.TaxRate*100);if(ImGui.InputFloat("Angenommene Verkaufsgebühr (%)",ref tax)){config.TaxRate=Math.Clamp(tax/100,0,0.2);changed=true;}
 ImGui.InputInt("Basis-Item-ID",ref itemSetting);ImGui.InputInt("Reserve gesamt",ref reserveSetting);
 if(ImGui.Button("Reserve speichern")&&itemSetting>0){config.Reserves[(uint)itemSetting]=Math.Max(0,reserveSetting);changed=true;}
 ImGui.SameLine();if(ImGui.Button("Item sperren/entsperren")&&itemSetting>0){if(!config.Blacklist.Add((uint)itemSetting))config.Blacklist.Remove((uint)itemSetting);changed=true;}
 if(changed){Save();InvalidateRows();confirmOpen=false;basketConfirm=false;}
 foreach(var r in config.Reserves)ImGui.Text($"Item {r.Key}: Reserve {r.Value}");foreach(var id in config.Blacklist)ImGui.Text($"Item {id}: niemals vorschlagen");
 }
 void FetchMarket(){
 if(!player.IsLoaded||player.HomeWorld.RowId==0){message="Heimatwelt unbekannt";return;}
 var world=player.HomeWorld.RowId;var character=player.ContentId;var ids=Analysis.Unique(config.Snapshots,character).SelectMany(s=>s.Slots).Where(s=>s.Eligible).Select(s=>s.ItemId).Distinct().ToArray();fetching=true;
 _=Task.Run(async()=>{try{var result=await api.Fetch(world,ids,lifetime.Token);completed.Enqueue(()=>{if(player.ContentId==character&&player.HomeWorld.RowId==world){market=result;InvalidateRows();message=$"Marktdaten: {result.Count}/{ids.Length} Items; fehlende Daten bleiben unbekannt.";}fetching=false;});}catch(Exception ex){completed.Enqueue(()=>{message="Marktabfrage fehlgeschlagen: "+ex.GetType().Name+" (keine neue Bewertung)";market.Clear();InvalidateRows();fetching=false;});}},lifetime.Token);
 }
 static string Age(DateTimeOffset? t)=>t==null||t==DateTimeOffset.MinValue?"unbekannt":$"{Math.Max(0,(DateTimeOffset.UtcNow-t.Value).TotalMinutes):F0} Min. alt";
 void Export(){try{
 var salt=RandomNumberGenerator.GetBytes(32);string Pseudo(ulong id)=>Convert.ToHexString(SHA256.HashData(salt.Concat(Encoding.UTF8.GetBytes(id.ToString())).ToArray()))[..12];
 var report=new {schema=1,version="0.2.2",inGameValidation="Export is an observation, not native transfer certification",framework=typeof(IDalamudPlugin).Assembly.GetName().Version?.ToString(),bellState=bell.Phase,bellStatus=bell.Status,bellLastFailure=bell.LastFailureStatus,bellHealth=bellBridge.Diagnostics(),state=transfers.Phase,status=transfers.Status,captureMessage=capture.Message,captureState=capture.Phase,notification=message,coverage=InventoryCoverage.Assess(config.Snapshots,player.ContentId,config,DateTimeOffset.UtcNow),filters=new{config.MinimumUnit,config.MinimumTotal,config.MaximumQuantity,config.StockMaxAgeMinutes,config.MarketMaxAgeHours,config.TaxRate},bridgeHealth=bridge.Diagnostics(),dryRun=dry,nativeOptIn=experimental,automationPaused,homeWorld=player.IsLoaded?player.HomeWorld.RowId:0,inventory=config.Snapshots.Select(s=>new{character=Pseudo(s.Character),owner=Pseudo(s.Owner),updated=s.Updated,slots=s.Slots.Select(x=>new{x.Container,x.Slot,x.ItemId,x.Hq,x.Quantity,x.Eligible})}),reserves=config.Reserves,blacklist=config.Blacklist,markets=market.Values.Select(m=>new{m.World,m.ItemId,m.Fetched,m.Uploaded,sales=m.Sales,listings=m.Listings,m.Truncated}),previousRun=config.LastRunState,receipts=transfers.Receipts};
 var path=Path.Combine(pi.GetPluginConfigDirectory(),"rtf-diagnostics-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".json");File.WriteAllText(path,JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));message="Diagnose im Plugin-Konfigurationsordner gespeichert: "+Path.GetFileName(path)+". Keine Namen, Zugangsdaten oder persistenten Charakter-IDs im Export.";
 }catch(Exception ex){log.Error(ex,"RTF diagnostic export failed");message="Diagnoseexport fehlgeschlagen";}}
 public void Dispose(){if(disposed)return;disposed=true;lifetime.Cancel();bell.Stop();transfers.Stop();framework.Update-=Update;pi.UiBuilder.Draw-=Draw;pi.UiBuilder.OpenConfigUi-=Show;pi.UiBuilder.OpenMainUi-=Show;commands.RemoveHandler("/rtf");lifecycle.UnregisterListener(bellBridge.Lifecycle);Save();api.Dispose();lifetime.Dispose();}
}
