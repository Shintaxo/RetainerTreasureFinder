using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game;
using Dalamud.Interface.Textures;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;
namespace RetainerTreasureFinder;
public sealed partial class Plugin {
 readonly IAddonLifecycle lifecycle;readonly BellBridge bellBridge;bool commandPending;int commandEpoch;
 void QueueGame(System.Action action){if(Busy)return;commandPending=true;int epoch=commandEpoch;completed.Enqueue(()=>{commandPending=false;if(!disposed&&epoch==commandEpoch)action();});}
 readonly ITextureProvider textures;readonly IDataManager itemData;readonly BellController bell;
 readonly Dictionary<(ulong,Key),int> basket=new();WithdrawalPlan? basketPreview;bool basketConfirm,scanConfirm;
 string search="";int quality,sort,retainerFilter;bool descending=true;int minDaily;int maxTotal;
 bool Busy=>commandPending||transfers.Running||bell.Running;
 List<Candidate> cachedRows=new();DateTimeOffset rowsDue;long revision,cachedRevision=-1;string cachedPolicy="";ulong cachedCharacter;uint cachedWorld;
 void InvalidateRows(){revision++;basketConfirm=false;}
 List<Candidate> Rows(){if(!player.IsLoaded)return new();var now=DateTimeOffset.UtcNow;var policy=$"{WithdrawalPlan.PolicyOf(config)}:{config.MinimumUnit}:{config.MinimumTotal}:{config.MarketMaxAgeHours}:{config.TaxRate}";
 if(cachedRevision==revision&&cachedCharacter==player.ContentId&&cachedWorld==player.HomeWorld.RowId&&cachedPolicy==policy&&now<rowsDue)return cachedRows;
 cachedRows=WithdrawalPlan.SharedCandidates(Analysis.Candidates(config.Snapshots,player.ContentId,player.HomeWorld.RowId,market,config,now),config,player.ContentId,now);cachedRevision=revision;cachedCharacter=player.ContentId;cachedWorld=player.HomeWorld.RowId;cachedPolicy=policy;rowsDue=now.AddSeconds(5);return cachedRows;}
 void Icon(Key key){
 var row=itemData.GetExcelSheet<Item>(ClientLanguage.English)?.GetRowOrDefault(key.ItemId);var icon=row?.Icon??0;
 var tex=icon==0?null:textures.GetFromGameIcon(new GameIconLookup((uint)icon,key.Hq)).GetWrapOrDefault();
 if(tex!=null)ImGui.Image(tex.Handle,new Vector2(28,28));else ImGui.Dummy(new Vector2(28,28));
 }
 void Draw(){
 if(!open)return;ImGui.SetNextWindowSize(new Vector2(1120,740),ImGuiCond.FirstUseEver);if(!ImGui.Begin("Retainer Treasure Finder",ref open)){ImGui.End();return;}
 ImGui.TextUnformatted(Busy?(bell.Running?bell.Status:transfers.Status):bell.Status!=""?bell.Status:transfers.Status);
 ImGui.SameLine();if(ImGui.Button("STOP")){commandEpoch++;bell.Stop();transfers.Stop();confirmation.Clear();confirmOpen=false;basketPreview=null;basketConfirm=false;scanConfirm=false;}
 ImGui.Separator();
 ImGui.BeginDisabled(Busy);
 if(ImGui.Checkbox("Simulation",ref dry)){basketConfirm=false;confirmOpen=false;}ImGui.SameLine();
 if(ImGui.Checkbox("Entnahme freigeben",ref experimental)){basketConfirm=false;confirmOpen=false;}
 ImGui.SameLine();ImGui.Checkbox("Andere Automationen pausiert",ref automationPaused);
 if(ImGui.Button("Alle Retainer einlesen")){basketPreview=null;basketConfirm=false;basket.Clear();selected.Clear();confirmOpen=false;var paused=automationPaused;QueueGame(()=>bell.StartScan(paused));}ImGui.SameLine();
 if(ImGui.Button(fetching?"Marktdaten laden…":"Preise aktualisieren")&&!fetching)FetchMarket();
 ImGui.SameLine();if(ImGui.Button("Entnahmeliste prüfen"))PrepareBasket();
 if(player.IsLoaded){var coverage=InventoryCoverage.Assess(config.Snapshots,player.ContentId,config,DateTimeOffset.UtcNow);ImGui.TextDisabled($"Bestände: {coverage.FreshRetainers}/{coverage.KnownRetainers} aktuell | Marktdaten: {market.Count} Items");if(!coverage.Ready)ImGui.TextWrapped(coverage.BlockingReason);}
 if(message!=""){ImGui.TextWrapped(message);ImGui.SameLine();if(ImGui.SmallButton("Ausblenden"))message="";}
 if(scanConfirm){ImGui.Separator();ImGui.TextWrapped("Geöffnete Bell-Liste: alle Retainer nacheinander lesen. Keine Entnahmen. Währenddessen nicht eingreifen.");if(ImGui.Button("Einlesen starten")){basketPreview=null;basketConfirm=false;basket.Clear();selected.Clear();confirmOpen=false;scanConfirm=false;var paused=automationPaused;QueueGame(()=>bell.StartScan(paused));}ImGui.SameLine();if(ImGui.Button("Abbrechen##scan"))scanConfirm=false;}
 if(ImGui.BeginTabBar("tabs")){
 if(ImGui.BeginTabItem("Schätze & Erlös")){DrawCandidates();ImGui.EndTabItem();}
 if(ImGui.BeginTabItem("Geöffneter Retainer")){DrawStock();ImGui.EndTabItem();}
 if(ImGui.BeginTabItem("Reserven & Einstellungen")){DrawSettings();ImGui.EndTabItem();}
 if(ImGui.BeginTabItem("Verlauf")){DrawResults();ImGui.EndTabItem();}
 if(ImGui.BeginTabItem("Diagnose & Hilfe")){ImGui.TextWrapped(capture.Message);ImGui.TextDisabled(bridge.AllaganStatus());if(ImGui.Button("Diagnose exportieren"))QueueGame(Export);ImGui.Separator();ImGui.TextWrapped("Erlöse sind Schätzungen nach Gebühr, keine garantierten Verkäufe. Das Plugin verkauft nichts und erstellt keine Marktangebote. Reserven gelten gemeinsam für NQ/HQ über Spieler und erfasste Retainer. Bei unklarem Ausgang STOP; nicht erneut ausführen.");ImGui.TextWrapped("Drittanbieter-Plugins können gegen die FFXIV-Nutzungsbedingungen verstoßen. Bell-Navigation ist neu und noch nicht ingame abgenommen.");ImGui.EndTabItem();}
 ImGui.EndTabBar();}
 DrawConfirmations();ImGui.EndDisabled();ImGui.End();
 }
 void PrepareBasket(){try{basketPreview=WithdrawalPlan.Create(Rows(),basket,config,player.ContentId,DateTimeOffset.UtcNow);basketConfirm=true;confirmOpen=false;scanConfirm=false;message="";}catch(Exception ex){basketPreview=null;basketConfirm=false;message=ex.Message;}}
 void DrawConfirmations(){
 if(basketConfirm&&basketPreview!=null){ImGui.Separator();ImGui.TextUnformatted($"Entnahmeliste: {basketPreview.Owners.Length} Retainer, {basketPreview.Owners.Sum(o=>o.Picks.Sum(p=>p.Quantity))} Stück");
 ImGui.BeginChild("planpreview",new Vector2(0,130),true);foreach(var o in basketPreview.Owners)foreach(var p in o.Picks)ImGui.TextUnformatted($"{o.Name} · {p.Name} {(p.Key.Hq?"HQ":"NQ")} × {p.Quantity}");ImGui.EndChild();
 ImGui.TextWrapped("Start an der geöffneten Summoning-Bell-Liste. Nur diese Mengen; freie Spielerplätze und bei Teilmengen ein freier Retainerplatz erforderlich.");
 if(ImGui.Button(dry?"Gesamt-Simulation starten":"Bestätigen & alle Retainer abarbeiten")){
 if(!dry&&(!experimental||!automationPaused))message="Entnahme freigeben und andere Automationen pausieren.";
 else {var approved=basketPreview;var simulation=dry;var paused=automationPaused;QueueGame(()=>bell.StartPlan(approved,simulation,paused));basketConfirm=false;basketPreview=null;basket.Clear();}}
 ImGui.SameLine();if(ImGui.Button("Verwerfen##plan")){basketConfirm=false;basketPreview=null;}}
 if(confirmOpen){ImGui.Separator();foreach(var p in confirmation)ImGui.TextUnformatted($"{p.Name} {(p.Key.Hq?"HQ":"NQ")} × {p.Quantity}");
 if(ImGui.Button(dry?"Bestätigen: Dry-run prüfen":"Bestätigen: ausgewählte Mengen entnehmen")){
 if(!dry&&(!experimental||!automationPaused))message="Entnahme freigeben und andere Automationen pausieren.";else{var picks=confirmation.ToArray();var simulation=dry;var character=confirmationCharacter;var owner=confirmationOwner;QueueGame(()=>transfers.Start(picks,true,simulation,character,owner));confirmOpen=false;confirmation.Clear();selected.Clear();}}
 ImGui.SameLine();if(ImGui.Button("Auswahl verwerfen")){confirmation.Clear();confirmOpen=false;}}
 }
 void DrawCandidates(){
 var rows=Rows();ImGui.SetNextItemWidth(240);ImGui.InputTextWithHint("##search","Item suchen…",ref search,100);ImGui.SameLine();ImGui.SetNextItemWidth(100);ImGui.Combo("Qualität",ref quality,"Alle\0NQ\0HQ\0");
 var retainers=rows.Select(r=>r.Stock).DistinctBy(s=>s.Owner).OrderBy(s=>s.Name).ToArray();if(retainerFilter>retainers.Length)retainerFilter=0;ImGui.SetNextItemWidth(210);ImGui.SameLine();ImGui.Combo("Retainer",ref retainerFilter,"Alle\0"+string.Join('\0',retainers.Select(s=>s.Name))+"\0");
 if(ImGui.CollapsingHeader("Preis- & Absatzfilter")){
 int n=config.MinimumUnit;ImGui.SetNextItemWidth(130);if(ImGui.InputInt("Min. Gil / Stück",ref n)){config.MinimumUnit=Math.Max(0,n);Save();basketConfirm=false;}
 n=config.MinimumTotal;ImGui.SetNextItemWidth(130);if(ImGui.InputInt("Min. Gil / Zeile",ref n)){config.MinimumTotal=Math.Max(0,n);Save();basketConfirm=false;}
 ImGui.SetNextItemWidth(130);ImGui.InputInt("Max. Gil / Zeile (0 = alle)",ref maxTotal);maxTotal=Math.Max(0,maxTotal);
 ImGui.SetNextItemWidth(130);ImGui.InputInt("Min. verkaufte Stück / Tag",ref minDaily);minDaily=Math.Max(0,minDaily);
 }
 var visible=rows.Where(r=>r.Name.Contains(search,StringComparison.OrdinalIgnoreCase)&&(quality==0||r.Key.Hq==(quality==2))&&(retainerFilter==0||r.Stock.Owner==retainers[retainerFilter-1].Owner)&&r.Estimate.Daily>=minDaily&&(maxTotal==0||r.Available*r.Estimate.Unit<=maxTotal)).ToList();
 ImGui.SetNextItemWidth(190);ImGui.Combo("Sortieren",ref sort,"Gesamterlös\0Einzelpreis\0Name\0Menge\0Retainer\0");ImGui.SameLine();ImGui.Checkbox("Absteigend",ref descending);
 visible=sort switch{1=>visible.OrderBy(r=>r.Estimate.Unit).ToList(),2=>visible.OrderBy(r=>r.Name).ToList(),3=>visible.OrderBy(r=>r.Available).ToList(),4=>visible.OrderBy(r=>r.Stock.Name).ToList(),_=>visible.OrderBy(r=>r.Available*r.Estimate.Unit).ToList()};if(descending)visible.Reverse();
 decimal total=rows.Sum(r=>r.Estimate.Unit*r.Available);decimal chosen=rows.Sum(r=>r.Estimate.Unit*basket.GetValueOrDefault((r.Stock.Owner,r.Key)));
 ImGui.TextUnformatted($"Potenzial: {total:N0} Gil | Angezeigt: {visible.Sum(r=>r.Estimate.Unit*r.Available):N0} Gil | Auswahl: ≈ {chosen:N0} Gil netto");
 if(ImGui.Button("Angezeigte übernehmen")){foreach(var r in visible)basket[(r.Stock.Owner,r.Key)]=r.Available;basketConfirm=false;}ImGui.SameLine();if(ImGui.Button("Auswahl leeren")){basket.Clear();basketConfirm=false;}
 if(ImGui.BeginTable("treasures",9,ImGuiTableFlags.BordersInnerH|ImGuiTableFlags.RowBg|ImGuiTableFlags.ScrollY|ImGuiTableFlags.Resizable,new Vector2(0,330))){
 ImGui.TableSetupColumn("Icon",ImGuiTableColumnFlags.WidthFixed,38);ImGui.TableSetupColumn("Item",ImGuiTableColumnFlags.WidthStretch,2);ImGui.TableSetupColumn("Retainer",ImGuiTableColumnFlags.WidthStretch);foreach(var label in new[]{"Bestand","Menge","Gil / Stück¹","Gesamt¹"})ImGui.TableSetupColumn(label,ImGuiTableColumnFlags.WidthFixed,90);ImGui.TableSetupColumn("Entnehmen",ImGuiTableColumnFlags.WidthFixed,105);ImGui.TableSetupColumn("Aktion",ImGuiTableColumnFlags.WidthFixed,75);ImGui.TableSetupScrollFreeze(0,1);ImGui.TableHeadersRow();
 foreach(var r in visible){ImGui.PushID($"{r.Stock.Owner}:{r.Key}");ImGui.TableNextRow(0,32);if(!ImGui.TableNextColumn()){ImGui.PopID();continue;}Icon(r.Key);ImGui.TableNextColumn();ImGui.TextUnformatted(r.Name+(r.Key.Hq?" HQ":""));if(ImGui.IsItemHovered())ImGui.SetTooltip($"{r.Estimate.Daily:F1} Stück/Tag · {r.Estimate.Samples} Verkäufe · Sicherheit {r.Estimate.Confidence}\nMarkt: {Age(r.Estimate.Uploaded)} · {r.Estimate.Note}");
 ImGui.TableNextColumn();ImGui.TextUnformatted(r.Stock.Name);ImGui.TableNextColumn();ImGui.TextUnformatted(r.Total.ToString("N0"));ImGui.TableNextColumn();ImGui.TextUnformatted(r.Available.ToString("N0"));ImGui.TableNextColumn();ImGui.TextUnformatted(r.Estimate.Unit.ToString("N0"));ImGui.TableNextColumn();ImGui.TextUnformatted((r.Estimate.Unit*r.Available).ToString("N0"));
 ImGui.TableNextColumn();var n=basket.GetValueOrDefault((r.Stock.Owner,r.Key));ImGui.SetNextItemWidth(95);if(ImGui.InputInt("##amount",ref n)){basket[(r.Stock.Owner,r.Key)]=Math.Clamp(n,0,r.Available);basketConfirm=false;}
 ImGui.TableNextColumn();if(ImGui.SmallButton("Reserve")){itemSetting=(int)r.Key.ItemId;reserveSetting=config.Reserves.GetValueOrDefault(r.Key.ItemId);message="Item für Reserven & Einstellungen ausgewählt.";}ImGui.PopID();}ImGui.EndTable();}
 if(visible.Count==0)ImGui.TextDisabled("Keine passenden Vorschläge. Bestände und Marktdaten aktualisieren oder Filter anpassen.");ImGui.TextDisabled("¹ Geschätzter Nettoerlös nach Gebühr; Menge durch Absatz und Reserven begrenzt.");
 }
 void DrawResults(){
 if(ImGui.BeginTable("history",5,ImGuiTableFlags.RowBg|ImGuiTableFlags.ScrollY|ImGuiTableFlags.Resizable,new Vector2(0,400))){foreach(var label in new[]{"Zeit","Aktion","Item","Menge","Ergebnis"})ImGui.TableSetupColumn(label);ImGui.TableHeadersRow();foreach(var r in transfers.Receipts.AsEnumerable().Reverse().Where(r=>!r.Action.EndsWith("angefordert"))){ImGui.TableNextRow();ImGui.TableNextColumn();ImGui.TextUnformatted(r.Time.LocalDateTime.ToString("HH:mm:ss"));ImGui.TableNextColumn();ImGui.TextUnformatted(r.Action);ImGui.TableNextColumn();var item=itemData.GetExcelSheet<Item>()?.GetRowOrDefault(r.ItemId);ImGui.TextUnformatted((item?.Name.ExtractText()??$"Item {r.ItemId}")+(r.Hq?" HQ":""));ImGui.TableNextColumn();ImGui.TextUnformatted($"{r.Observed}/{r.Requested}");ImGui.TableNextColumn();ImGui.TextWrapped(r.Status);}ImGui.EndTable();}
 if(ImGui.CollapsingHeader("Technischer Ablauf"))foreach(var r in transfers.Receipts.TakeLast(30).Reverse())ImGui.TextWrapped($"{r.Time:HH:mm:ss} {r.Action}: {r.Status}");
 }
}
