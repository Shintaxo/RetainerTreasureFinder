using System.Collections.Concurrent;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Dalamud.Game.Command;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Bindings.ImGui;
namespace RetainerTreasureFinder;
public sealed class Plugin : IDalamudPlugin {
 readonly IDalamudPluginInterface pi;readonly ICommandManager commands;readonly IFramework framework;readonly IPlayerState player;readonly IPluginLog log;
 readonly Configuration config;readonly GameBridge bridge;readonly TransferController transfers;readonly UniversalisClient api=new();readonly CancellationTokenSource lifetime=new();
 readonly ConcurrentQueue<Action> completed=new();readonly Dictionary<(int,int),int> selected=new();
 Dictionary<uint,Market> market=new();List<Pick> confirmation=new();Live? latest;bool open=true,confirmOpen,dry=true,experimental,automationPaused,fetching,disposed;
 readonly CaptureProgress capture=new();
 string message="",filter="";int itemSetting,reserveSetting;DateTimeOffset nextScan,stableSince,nextSave;ulong stableOwner,confirmationCharacter,confirmationOwner;string stableFingerprint="";
 public Plugin(IDalamudPluginInterface pluginInterface,ICommandManager commandManager,IFramework fw,IPlayerState state,IGameGui gameGui,IDataManager data,IPluginLog pluginLog){
 pi=pluginInterface;commands=commandManager;framework=fw;player=state;log=pluginLog;config=pi.GetPluginConfig() as Configuration??new();
 config.MinimumUnit=Math.Max(0,config.MinimumUnit);config.MinimumTotal=Math.Max(0,config.MinimumTotal);config.MaximumQuantity=Math.Clamp(config.MaximumQuantity,1,9999);config.StockMaxAgeMinutes=Math.Clamp(config.StockMaxAgeMinutes,1,120);config.MarketMaxAgeHours=Math.Clamp(config.MarketMaxAgeHours,1,72);config.TaxRate=Math.Clamp(config.TaxRate,0,0.2);
 bridge=new(pi,player,gameGui,data);transfers=new(bridge,config,Remember);
 transfers.Receipts.AddRange(config.LastReceipts.TakeLast(200));transfers.JournalChanged+=()=>{config.LastReceipts=transfers.Receipts.ToList();config.LastRunState=transfers.Phase+": "+transfers.Status;Save();};
 commands.AddHandler("/rtf",new CommandInfo((_,_)=>open=!open){HelpMessage="Open Retainer Treasure Finder"});pi.UiBuilder.Draw+=Draw;pi.UiBuilder.OpenConfigUi+=Show;pi.UiBuilder.OpenMainUi+=Show;framework.Update+=Update;
 }
 void Show()=>open=true;
 void Save()=>pi.SavePluginConfig(config);
 void Remember(Live live){
 foreach(var id in live.KnownRetainers)if(!config.Snapshots.Any(s=>s.Character==live.Player.Character&&s.Owner==id))config.Snapshots.Add(new(live.Player.Character,id,"Unopened retainer",DateTimeOffset.MinValue,new()));
 foreach(var s in new[]{live.Player,live.Retainer}){config.Snapshots.RemoveAll(x=>x.Character==s.Character&&x.Owner==s.Owner);config.Snapshots.Add(s);}latest=live;capture.Ready();
 }
 void Update(IFramework _){
 while(completed.TryDequeue(out var action))action();
 if(transfers.Running){transfers.Tick();nextScan=DateTimeOffset.UtcNow.AddSeconds(1);return;}
 if(DateTimeOffset.UtcNow<nextScan)return;nextScan=DateTimeOffset.UtcNow.AddMilliseconds(500);
 try{var live=bridge.Read();var fingerprint=string.Join(';',live.Retainer.Slots.Select(s=>$"{s.Container}:{s.Slot}:{s.ItemId}:{s.Hq}:{s.Quantity}"));
 if(stableOwner!=live.Retainer.Owner||fingerprint!=stableFingerprint){selected.Clear();confirmOpen=false;confirmation.Clear();stableOwner=live.Retainer.Owner;stableFingerprint=fingerprint;stableSince=DateTimeOffset.UtcNow;latest=null;capture.Stabilizing();return;}
 if(DateTimeOffset.UtcNow-stableSince<TimeSpan.FromSeconds(2))return;
 Remember(live);if(DateTimeOffset.UtcNow>=nextSave){Save();nextSave=DateTimeOffset.UtcNow.AddSeconds(15);}
 }catch(Exception ex){latest=null;stableOwner=0;selected.Clear();confirmOpen=false;capture.Block(ex.Message);}
 }
 void Draw(){
 if(!open)return;ImGui.SetNextWindowSize(new Vector2(1020,760),ImGuiCond.FirstUseEver);if(!ImGui.Begin("Retainer Treasure Finder — experimental",ref open)){ImGui.End();return;}
 ImGui.TextWrapped("Nur prüfen und ausdrücklich bestätigte Entnahme. Keine Verkäufe/Marktangebote. Drittanbieter-Plugins können gegen die FFXIV-Nutzungsbedingungen verstoßen.");
 ImGui.TextWrapped(transfers.Status);if(ImGui.Button("STOP — keine weiteren Bewegungen")){transfers.Stop();confirmation.Clear();confirmOpen=false;}ImGui.SameLine();if(ImGui.Button("Diagnose exportieren"))Export();
 ImGui.TextWrapped(capture.Message);if(message!="")ImGui.TextWrapped(message);ImGui.TextDisabled(bridge.AllaganStatus());
 ImGui.BeginDisabled(transfers.Running);
 ImGui.Checkbox("Dry-run (keine Itembewegung)",ref dry);
 ImGui.Checkbox("Experimentelle native Entnahme für diesen Test freigeben (nicht ingame validiert)",ref experimental);
 ImGui.Checkbox("Andere Inventar-Automationen sind pausiert; während Entnahme nicht eingreifen",ref automationPaused);
 if(ImGui.BeginTabBar("tabs")){
 if(ImGui.BeginTabItem("Vorschläge")){DrawCandidates();ImGui.EndTabItem();}
 if(ImGui.BeginTabItem("Bestände & Auswahl")){DrawStock();ImGui.EndTabItem();}
 if(ImGui.BeginTabItem("Reserven & Filter")){DrawSettings();ImGui.EndTabItem();}
 if(ImGui.BeginTabItem("Ergebnisse")){foreach(var r in transfers.Receipts.AsEnumerable().Reverse())ImGui.TextWrapped($"{r.Time:HH:mm:ss} {r.Action}: Item {r.ItemId} {(r.Hq?"HQ":"NQ")} angefragt {r.Requested}, bestätigt {r.Observed} — {r.Status}");ImGui.EndTabItem();}
 ImGui.EndTabBar();}
 if(confirmOpen){ImGui.Separator();ImGui.TextWrapped("BESTÄTIGUNG — ausschließlich aktuell geöffneter Retainer. Teilmengen werden ggf. zuerst in einen leeren Retainer-Slot getrennt. Sicherer Modus benötigt leere Spieler-Slots, auch wenn vorhandene Stacks Platz hätten.");foreach(var p in confirmation)ImGui.Text($"{p.Name} {(p.Key.Hq?"HQ":"NQ")} × {p.Quantity}");
 if(ImGui.Button(dry?"Bestätigen: Dry-run prüfen":"Bestätigen: ausgewählte Mengen entnehmen")){
 if(!dry&&(!experimental||!automationPaused))message="Native Entnahme und Pausierung müssen ausdrücklich bestätigt sein";
 else {transfers.Start(confirmation,true,dry,confirmationCharacter,confirmationOwner);confirmOpen=false;confirmation.Clear();selected.Clear();}}
 ImGui.SameLine();if(ImGui.Button("Auswahl verwerfen")){confirmation.Clear();confirmOpen=false;}}
 ImGui.EndDisabled();ImGui.End();
 }
 void DrawCandidates(){
 if(ImGui.Button(fetching?"Marktabfrage läuft…":"Heimatwelt-Marktdaten abrufen")&&!fetching)FetchMarket();
 ImGui.TextWrapped("Geschätzter Erlös nach angenommener Gebühr. 7-Tage-Verkäufe; konservatives 3-Tage-Absatzlimit. NQ/HQ getrennt. Reserven gelten gemeinsam je Basis-Item. Gleiche Items mehrerer Retainer teilen dasselbe Budget, nicht addieren.");
 if(!player.IsLoaded)return;
 var coverage=InventoryCoverage.Assess(config.Snapshots,player.ContentId,config,DateTimeOffset.UtcNow);ImGui.TextWrapped(coverage.Summary);
 if(!coverage.Ready)ImGui.TextWrapped(coverage.BlockingReason);
 var rows=Analysis.Candidates(config.Snapshots,player.ContentId,player.HomeWorld.RowId,market,config,DateTimeOffset.UtcNow);
 if(rows.Count==0&&coverage.Ready)ImGui.TextWrapped(market.Count==0?"Bestände vollständig. Jetzt Heimatwelt-Marktdaten abrufen.":"Bestände vollständig, aber kein Item erfüllt aktuell Preis-, Absatz- und Reservefilter. Keine automatische Entnahmeauswahl.");
 foreach(var c in rows){ImGui.Separator();ImGui.Text($"{c.Name} {(c.Key.Hq?"HQ":"NQ")} — {c.Stock.Name}");ImGui.TextWrapped($"Bestand {c.Total}, max. entnehmbar {c.Available}; geschätzter Erlös {c.Estimate.Unit:N0}/Stück, {c.Estimate.Unit*c.Available:N0} Gil gesamt. {c.Estimate.Daily:F1} Stück/Tag im Sample. Sicherheit {c.Estimate.Confidence}, {c.Estimate.Samples} Verkäufe.");ImGui.TextWrapped($"Bestand {Age(c.Stock.Updated)}, Markt {Age(c.Estimate.Uploaded)}. {c.Estimate.Note}");}
 }
 void DrawStock(){
 var coverage=InventoryCoverage.Assess(config.Snapshots,player.ContentId,config,DateTimeOffset.UtcNow);ImGui.TextWrapped(coverage.Summary);if(!coverage.Ready)ImGui.TextWrapped(coverage.BlockingReason);
 ImGui.InputText("Item filtern",ref filter,100);
 foreach(var s in Analysis.Unique(config.Snapshots,player.ContentId))ImGui.TextWrapped($"{s.Name}: {(s.Owner==s.Character?"Spielerinventar":"Retainer")}, {Age(s.Updated)}{(Analysis.Fresh(s,DateTimeOffset.UtcNow,config.StockMaxAgeMinutes)?"":" — UNBEKANNT/VERALTET")}");
 if(latest==null){ImGui.TextWrapped("Geöffnetes Retainerinventar noch nicht stabil/vollständig verfügbar.");return;}
 ImGui.Text($"Aktuell: {latest.Retainer.Name}. Keine Vorauswahl. Mengen 0 = nicht ausgewählt.");
 if(ImGui.Button("Auswahl prüfen & Vorschau"))Preview();ImGui.SameLine();if(ImGui.Button("Alle abwählen")){selected.Clear();confirmOpen=false;}
 ImGui.BeginChild("stocklist",new Vector2(0,350),true);
 foreach(var slot in latest.Retainer.Slots.Where(s=>s.ItemId!=0&&s.Name.Contains(filter,StringComparison.OrdinalIgnoreCase))){
 ImGui.PushID(slot.Container*100+slot.Slot);var n=selected.GetValueOrDefault((slot.Container,slot.Slot));
 ImGui.SetNextItemWidth(100);if(ImGui.InputInt("##quantity",ref n)){selected[(slot.Container,slot.Slot)]=Math.Clamp(n,0,Math.Min(slot.Quantity,config.MaximumQuantity));confirmOpen=false;}
 ImGui.SameLine();if(ImGui.SmallButton("Reserve…")){itemSetting=(int)slot.ItemId;reserveSetting=config.Reserves.GetValueOrDefault(slot.ItemId);message="Reserven & Filter öffnen: Item ist dort ausgewählt.";}ImGui.SameLine();if(ImGui.SmallButton(config.Blacklist.Contains(slot.ItemId)?"Entsperren":"Sperren")){if(!config.Blacklist.Add(slot.ItemId))config.Blacklist.Remove(slot.ItemId);Save();confirmOpen=false;}ImGui.SameLine();ImGui.TextWrapped($"{slot.Name} {(slot.Hq?"HQ":"NQ")} — {slot.Quantity} Stück{(!slot.Eligible?" — gesperrt: gebunden/nicht marktbrettfähig":"")}{(config.Blacklist.Contains(slot.ItemId)?" — Sperrliste":"")}");ImGui.PopID();}
 ImGui.EndChild();
 }
 void Preview(){
 if(transfers.Running)return;confirmation.Clear();try{var live=bridge.Read();Remember(live);
 foreach(var (where,qty) in selected.Where(x=>x.Value>0)){var slot=live.Retainer.Slots.Single(s=>s.Container==where.Item1&&s.Slot==where.Item2);var pick=new Pick(slot.Container,slot.Slot,new(slot.ItemId,slot.Hq),qty,slot.Quantity,slot.Name);var reason=Analysis.ValidatePick(pick,live.Retainer,live.Player,config.Snapshots,config,DateTimeOffset.UtcNow);if(reason!="")throw new InvalidOperationException(reason);confirmation.Add(pick);}
 confirmationCharacter=live.Player.Character;confirmationOwner=live.Retainer.Owner;confirmOpen=confirmation.Count>0;
 }catch(Exception ex){confirmation.Clear();confirmOpen=false;message="Vorschau abgelehnt: "+ex.Message;}}
 void DrawSettings(){
 ImGui.TextWrapped("Crafter-Materialien werden nicht pauschal ausgeschlossen. Reserve je Basis-Item über NQ/HQ, Spieler und erfasste eigene Retainer; unbekannte/veraltete Bestände sperren Empfehlungen und Entnahme.");
 bool changed=false;int v=config.MinimumUnit;if(ImGui.InputInt("Mindest-Stückerlös",ref v)){config.MinimumUnit=Math.Max(0,v);changed=true;}v=config.MinimumTotal;if(ImGui.InputInt("Mindest-Gesamterlös",ref v)){config.MinimumTotal=Math.Max(0,v);changed=true;}v=config.MaximumQuantity;if(ImGui.InputInt("Mengenlimit",ref v)){config.MaximumQuantity=Math.Clamp(v,1,9999);changed=true;}v=config.StockMaxAgeMinutes;if(ImGui.InputInt("Bestand maximal Minuten alt",ref v)){config.StockMaxAgeMinutes=Math.Clamp(v,1,120);changed=true;}v=config.MarketMaxAgeHours;if(ImGui.InputInt("Markt maximal Stunden alt",ref v)){config.MarketMaxAgeHours=Math.Clamp(v,1,72);changed=true;}
 float tax=(float)(config.TaxRate*100);if(ImGui.InputFloat("Angenommene Verkaufsgebühr (%)",ref tax)){config.TaxRate=Math.Clamp(tax/100,0,0.2);changed=true;}
 ImGui.InputInt("Basis-Item-ID",ref itemSetting);ImGui.InputInt("Reserve gesamt",ref reserveSetting);
 if(ImGui.Button("Reserve speichern")&&itemSetting>0){config.Reserves[(uint)itemSetting]=Math.Max(0,reserveSetting);changed=true;}
 ImGui.SameLine();if(ImGui.Button("Item sperren/entsperren")&&itemSetting>0){if(!config.Blacklist.Add((uint)itemSetting))config.Blacklist.Remove((uint)itemSetting);changed=true;}
 if(changed){Save();confirmOpen=false;}
 foreach(var r in config.Reserves)ImGui.Text($"Item {r.Key}: Reserve {r.Value}");foreach(var id in config.Blacklist)ImGui.Text($"Item {id}: niemals vorschlagen");
 }
 void FetchMarket(){
 if(!player.IsLoaded||player.HomeWorld.RowId==0){message="Heimatwelt unbekannt";return;}
 var world=player.HomeWorld.RowId;var character=player.ContentId;var ids=Analysis.Unique(config.Snapshots,character).SelectMany(s=>s.Slots).Where(s=>s.Eligible).Select(s=>s.ItemId).Distinct().ToArray();fetching=true;
 _=Task.Run(async()=>{try{var result=await api.Fetch(world,ids,lifetime.Token);completed.Enqueue(()=>{if(player.ContentId==character&&player.HomeWorld.RowId==world){market=result;message=$"Marktdaten: {result.Count}/{ids.Length} Items; fehlende Daten bleiben unbekannt.";}fetching=false;});}catch(Exception ex){completed.Enqueue(()=>{message="Marktabfrage fehlgeschlagen: "+ex.GetType().Name+" (keine neue Bewertung)";market.Clear();fetching=false;});}},lifetime.Token);
 }
 static string Age(DateTimeOffset? t)=>t==null||t==DateTimeOffset.MinValue?"unbekannt":$"{Math.Max(0,(DateTimeOffset.UtcNow-t.Value).TotalMinutes):F0} Min. alt";
 void Export(){try{
 var salt=RandomNumberGenerator.GetBytes(32);string Pseudo(ulong id)=>Convert.ToHexString(SHA256.HashData(salt.Concat(Encoding.UTF8.GetBytes(id.ToString())).ToArray()))[..12];
 var report=new {schema=1,version="0.1.2",inGameValidation="Export is an observation, not native transfer certification",framework=typeof(IDalamudPlugin).Assembly.GetName().Version?.ToString(),state=transfers.Phase,status=transfers.Status,captureMessage=capture.Message,captureState=capture.Phase,notification=message,coverage=InventoryCoverage.Assess(config.Snapshots,player.ContentId,config,DateTimeOffset.UtcNow),filters=new{config.MinimumUnit,config.MinimumTotal,config.MaximumQuantity,config.StockMaxAgeMinutes,config.MarketMaxAgeHours,config.TaxRate},bridgeHealth=bridge.Diagnostics(),dryRun=dry,nativeOptIn=experimental,automationPaused,homeWorld=player.IsLoaded?player.HomeWorld.RowId:0,inventory=config.Snapshots.Select(s=>new{character=Pseudo(s.Character),owner=Pseudo(s.Owner),updated=s.Updated,slots=s.Slots.Select(x=>new{x.Container,x.Slot,x.ItemId,x.Hq,x.Quantity,x.Eligible})}),reserves=config.Reserves,blacklist=config.Blacklist,markets=market.Values.Select(m=>new{m.World,m.ItemId,m.Fetched,m.Uploaded,sales=m.Sales,listings=m.Listings,m.Truncated}),previousRun=config.LastRunState,receipts=transfers.Receipts};
 var path=Path.Combine(pi.GetPluginConfigDirectory(),"rtf-diagnostics-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".json");File.WriteAllText(path,JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));message="Diagnose im Plugin-Konfigurationsordner gespeichert: "+Path.GetFileName(path)+". Keine Namen, Zugangsdaten oder persistenten Charakter-IDs im Export.";
 }catch(Exception ex){log.Error(ex,"RTF diagnostic export failed");message="Diagnoseexport fehlgeschlagen";}}
 public void Dispose(){if(disposed)return;disposed=true;lifetime.Cancel();transfers.Stop();framework.Update-=Update;pi.UiBuilder.Draw-=Draw;pi.UiBuilder.OpenConfigUi-=Show;pi.UiBuilder.OpenMainUi-=Show;commands.RemoveHandler("/rtf");Save();api.Dispose();lifetime.Dispose();}
}
