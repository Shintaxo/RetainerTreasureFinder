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
 string search="";int quality,sort,retainerFilter;
 bool Busy=>commandPending||transfers.Running||bell.Running;
 Dictionary<uint,int> cachedBudgets=new();List<Candidate> cachedRows=new();DateTimeOffset rowsDue;long revision,cachedRevision=-1;string cachedPolicy="";ulong cachedCharacter;uint cachedWorld;
 void InvalidateRows(){revision++;basketConfirm=false;}
 List<Candidate> Rows(){if(!player.IsLoaded)return new();var now=DateTimeOffset.UtcNow;var policy=$"{WithdrawalPlan.PolicyOf(config)}:{config.MinimumUnit}:{config.MinimumTotal}:{config.MarketMaxAgeHours}:{config.TaxRate}";
 if(cachedRevision==revision&&cachedCharacter==player.ContentId&&cachedWorld==player.HomeWorld.RowId&&cachedPolicy==policy&&now<rowsDue)return cachedRows;
 if(cachedCharacter!=player.ContentId){basket.Clear();basketConfirm=false;}cachedBudgets=InventoryCatalogue.Budgets(config.Snapshots,player.ContentId,config,now);cachedRows=InventoryCatalogue.Rows(config.Snapshots,player.ContentId,player.HomeWorld.RowId,market,config,now);cachedRevision=revision;cachedCharacter=player.ContentId;cachedWorld=player.HomeWorld.RowId;cachedPolicy=policy;rowsDue=now.AddSeconds(5);return cachedRows;}
 void Icon(Key key){
 var row=itemData.GetExcelSheet<Item>(ClientLanguage.English)?.GetRowOrDefault(key.ItemId);var icon=row?.Icon??0;
 var tex=icon==0?null:textures.GetFromGameIcon(new GameIconLookup((uint)icon,key.Hq)).GetWrapOrDefault();
 if(tex!=null)ImGui.Image(tex.Handle,new Vector2(28,28));else ImGui.Dummy(new Vector2(28,28));
 }
 void StopRun(){lastAuthorized=false;commandEpoch++;bell.Stop();transfers.Stop();basketPreview=null;basketConfirm=false;scanConfirm=false;}
 bool testTools;
 static bool PrimaryButton(string label){ImGui.PushStyleColor(ImGuiCol.Button,new Vector4(0.13f,0.36f,0.58f,1));ImGui.PushStyleColor(ImGuiCol.ButtonHovered,new Vector4(0.18f,0.46f,0.72f,1));ImGui.PushStyleColor(ImGuiCol.ButtonActive,new Vector4(0.10f,0.29f,0.48f,1));bool clicked=ImGui.Button(label);ImGui.PopStyleColor(3);return clicked;}

 void Draw(){
 if(!open)return;ImGui.SetNextWindowSizeConstraints(new Vector2(860,540),new Vector2(float.MaxValue,float.MaxValue));ImGui.SetNextWindowSize(new Vector2(1060,700),ImGuiCond.FirstUseEver);if(!ImGui.Begin("Retainer Treasure Finder",ref open)){ImGui.End();return;}
 if(Busy){ImGui.TextUnformatted(bell.Running?bell.Status:transfers.Status);ImGui.SameLine();}
 ImGui.PushStyleColor(ImGuiCol.Button,new Vector4(0.55f,0.16f,0.18f,1));if(ImGui.Button("STOP"))StopRun();ImGui.PopStyleColor();
 ImGui.SameLine();ImGui.BeginDisabled(Busy);
 if(ImGui.Button("Bestände einlesen")){scanConfirm=true;basketConfirm=false;}
 ImGui.SameLine();ImGui.BeginDisabled(fetching);if(ImGui.Button(fetching?"Preise laden…":"Preise aktualisieren"))FetchMarket();ImGui.EndDisabled();
 if(player.IsLoaded){var coverage=InventoryCoverage.Assess(config.Snapshots,player.ContentId,config,DateTimeOffset.UtcNow);ImGui.SameLine();ImGui.TextDisabled($"{coverage.FreshRetainers}/{coverage.KnownRetainers} Retainer aktuell");if(!coverage.Ready)ImGui.TextWrapped(coverage.BlockingReason);}
 if(message!=""){ImGui.TextWrapped(message);ImGui.SameLine();if(ImGui.SmallButton("Schließen##message"))message="";}
 if(!Busy&&bell.Status!="")ImGui.TextDisabled(bell.Status);
 if(scanConfirm){ImGui.Separator();ImGui.TextUnformatted("Alle Retainer an der geöffneten Summoning Bell einlesen");ImGui.TextWrapped("Andere Inventarautomationen vorher pausieren. Währenddessen nicht klicken.");
 if(PrimaryButton("Pausiert – Einlesen starten")){basketPreview=null;basketConfirm=false;basket.Clear();scanConfirm=false;QueueGame(()=>bell.StartScan(true));}ImGui.SameLine();if(ImGui.Button("Abbrechen##scan"))scanConfirm=false;}
 ImGui.Separator();
 if(ImGui.BeginTabBar("tabs")){
 if(ImGui.BeginTabItem("Schätze & Erlös")){DrawCandidates();ImGui.EndTabItem();}
 if(ImGui.BeginTabItem("Einstellungen")){DrawSettings();ImGui.EndTabItem();}
 if(ImGui.BeginTabItem("Verlauf")){DrawResults();ImGui.EndTabItem();}
 if(ImGui.BeginTabItem("Hilfe")){ImGui.TextWrapped("Summoning Bell öffnen, Bestände einlesen, Items auswählen und Entnahme prüfen. Das Plugin verkauft nichts. Erlöse sind Schätzungen nach Gebühr.");if(ImGui.CollapsingHeader("Diagnose")){ImGui.TextWrapped(capture.Message);ImGui.TextDisabled(bridge.AllaganStatus());if(ImGui.Button("Diagnose exportieren"))QueueGame(Export);ImGui.TextWrapped("Bei unklarem Ausgang STOP und Diagnose exportieren; nicht erneut starten. Drittanbieter-Plugins können gegen die FFXIV-Nutzungsbedingungen verstoßen.");}ImGui.EndTabItem();}
 ImGui.EndTabBar();}
 DrawConfirmations();ImGui.EndDisabled();ImGui.End();
 }
 void PrepareBasket(){try{basketPreview=WithdrawalPlan.Create(Rows(),basket,config,player.ContentId,DateTimeOffset.UtcNow);basketConfirm=true;scanConfirm=false;message="";}catch(Exception ex){basketPreview=null;basketConfirm=false;message=ex.Message;}}
 void StartApprovedPlan(bool simulation){if(basketPreview==null)return;var approved=basketPreview;QueueGame(()=>{lastSimulation=simulation;lastAuthorized=!simulation;bell.StartPlan(approved,simulation,true);});basketConfirm=false;basketPreview=null;basket.Clear();}
 void DrawConfirmations(){
 if(!basketConfirm||basketPreview==null)return;
 ImGui.Separator();ImGui.TextUnformatted($"Entnahme bestätigen · {basketPreview.Owners.Sum(o=>o.Picks.Sum(p=>p.Quantity)):N0} Stück · {basketPreview.Owners.Length} Retainer");
 ImGui.BeginChild("planpreview",new Vector2(0,120),true);foreach(var o in basketPreview.Owners)foreach(var p in o.Picks)ImGui.TextUnformatted($"{p.Name}{(p.Key.Hq?" HQ":"")} × {p.Quantity:N0} · {o.Name}");ImGui.EndChild();
 ImGui.TextWrapped("Diese Mengen werden in dein Inventar verschoben. Summoning-Bell-Liste geöffnet lassen und währenddessen nicht klicken.");
 ImGui.TextWrapped("Andere Inventarautomationen vorher pausieren. Mit dem Start bestätigst du, dass sie pausiert sind.");
 if(PrimaryButton("Pausiert – jetzt entnehmen"))StartApprovedPlan(false);
 if(testTools){ImGui.SameLine();if(ImGui.Button("Nur simulieren"))StartApprovedPlan(true);}
 ImGui.SameLine();if(ImGui.Button("Abbrechen##plan")){basketConfirm=false;basketPreview=null;}
 }
 void DrawCandidates(){
 var rows=Rows();ImGui.SetNextItemWidth(250);ImGui.InputTextWithHint("##search","Item suchen…",ref search,100);ImGui.SameLine();ImGui.SetNextItemWidth(110);ImGui.Combo("##quality",ref quality,"Alle Qualitäten\0NQ\0HQ\0");
 var retainers=rows.Select(r=>r.Stock).DistinctBy(s=>s.Owner).OrderBy(s=>s.Name).ToArray();if(retainerFilter>retainers.Length)retainerFilter=0;ImGui.SetNextItemWidth(180);ImGui.SameLine();ImGui.Combo("##retainer",ref retainerFilter,"Alle Retainer\0"+string.Join('\0',retainers.Select(s=>s.Name))+"\0");
 var visible=rows.Where(r=>r.Name.Contains(search,StringComparison.OrdinalIgnoreCase)&&(quality==0||r.Key.Hq==(quality==2))&&(retainerFilter==0||r.Stock.Owner==retainers[retainerFilter-1].Owner)).ToList();
 ImGui.SetNextItemWidth(150);ImGui.SameLine();ImGui.Combo("##sort",ref sort,"Erlös ↓\0Name A–Z\0Menge ↓\0Retainer A–Z\0");
 visible=sort switch{1=>visible.OrderBy(r=>r.Name).ToList(),2=>visible.OrderByDescending(r=>r.Total).ToList(),3=>visible.OrderBy(r=>r.Stock.Name).ThenBy(r=>r.Name).ToList(),_=>visible.OrderByDescending(r=>r.Total*r.Estimate.Unit).ThenBy(r=>r.Name).ToList()};
 if(ImGui.SmallButton("Alle angezeigten auswählen")){InventoryCatalogue.SelectAll(visible,cachedBudgets,basket);basketConfirm=false;}ImGui.SameLine();if(ImGui.SmallButton("Auswahl leeren")){basket.Clear();basketConfirm=false;}
 var height=Math.Max(160,ImGui.GetContentRegionAvail().Y-(basketConfirm?300:65));
 if(ImGui.BeginTable("treasures",7,ImGuiTableFlags.BordersInnerH|ImGuiTableFlags.RowBg|ImGuiTableFlags.ScrollY|ImGuiTableFlags.Resizable,new Vector2(0,height))){
 ImGui.TableSetupColumn("##check",ImGuiTableColumnFlags.WidthFixed,28);ImGui.TableSetupColumn("Item",ImGuiTableColumnFlags.WidthStretch,2);ImGui.TableSetupColumn("Retainer",ImGuiTableColumnFlags.WidthStretch);ImGui.TableSetupColumn("Bestand",ImGuiTableColumnFlags.WidthFixed,65);ImGui.TableSetupColumn("Entnehmen",ImGuiTableColumnFlags.WidthFixed,155);ImGui.TableSetupColumn("Netto ≈",ImGuiTableColumnFlags.WidthFixed,100);ImGui.TableSetupColumn("##more",ImGuiTableColumnFlags.WidthFixed,35);ImGui.TableSetupScrollFreeze(0,1);ImGui.TableHeadersRow();
 foreach(var r in visible){ImGui.PushID($"{r.Stock.Owner}:{r.Key}");ImGui.TableNextRow(0,34);if(!ImGui.TableNextColumn()){ImGui.PopID();continue;}
 var id=(r.Stock.Owner,r.Key);var n=basket.GetValueOrDefault(id);var chosen=n>0;int limit=InventoryCatalogue.Limit(r,cachedBudgets,basket);
 ImGui.BeginDisabled(limit==0&&!chosen);if(ImGui.Checkbox("##select",ref chosen)){basket[id]=chosen?limit:0;basketConfirm=false;n=basket[id];}ImGui.EndDisabled();
 ImGui.TableNextColumn();Icon(r.Key);ImGui.SameLine();ImGui.TextUnformatted(r.Name+(r.Key.Hq?" HQ":""));if(ImGui.IsItemHovered())ImGui.SetTooltip(r.Available==0?InventoryCatalogue.BlockReason(r,config):$"Netto-Schätzung, kein Verkauf. {r.Estimate.Note}\nBehalten: {config.Reserves.GetValueOrDefault(r.Key.ItemId):N0} insgesamt");
 if(r.Available==0)ImGui.TextDisabled(InventoryCatalogue.BlockReason(r,config));
 ImGui.TableNextColumn();ImGui.TextUnformatted(r.Stock.Name);ImGui.TableNextColumn();ImGui.TextUnformatted(r.Total.ToString("N0"));ImGui.TableNextColumn();
 ImGui.BeginDisabled(limit==0&&n==0);ImGui.SetNextItemWidth(85);if(ImGui.InputInt("##amount",ref n,0,0)){basket[id]=Math.Clamp(n,0,limit);basketConfirm=false;}ImGui.SameLine();if(ImGui.SmallButton("Alle")){basket[id]=limit;basketConfirm=false;}ImGui.EndDisabled();if(limit<r.Total&&r.Available>0)ImGui.TextDisabled($"max. {limit:N0}");
 if(r.Available==0&&ImGui.IsItemHovered())ImGui.SetTooltip(InventoryCatalogue.BlockReason(r,config));
 ImGui.TableNextColumn();ImGui.TextUnformatted(r.Estimate.Unit>0?$"{r.Estimate.Unit*(n>0?n:r.Total):N0} Gil":"—");
 ImGui.TableNextColumn();if(ImGui.SmallButton("…"))ImGui.OpenPopup("itemoptions");if(ImGui.BeginPopup("itemoptions")){ImGui.TextUnformatted(r.Name);int keep=config.Reserves.GetValueOrDefault(r.Key.ItemId);ImGui.SetNextItemWidth(140);if(ImGui.InputInt("Behalten",ref keep)){config.Reserves[r.Key.ItemId]=Math.Max(0,keep);Save();InvalidateRows();}if(ImGui.IsItemHovered())ImGui.SetTooltip("Mindestens diese Menge insgesamt behalten. NQ + HQ, Spieler + alle Retainer.");bool locked=config.Blacklist.Contains(r.Key.ItemId);if(ImGui.Checkbox("Vor Entnahme schützen",ref locked)){if(locked)config.Blacklist.Add(r.Key.ItemId);else config.Blacklist.Remove(r.Key.ItemId);Save();InvalidateRows();}ImGui.EndPopup();}ImGui.PopID();}ImGui.EndTable();}
 if(visible.Count==0)ImGui.TextDisabled(rows.Count==0?"Noch keine Items erfasst. Bestände einlesen.":"Keine Treffer.");
 int count=basket.Count(x=>x.Value>0);long quantity=basket.Sum(x=>(long)x.Value);ImGui.TextUnformatted($"{count} ausgewählt · {quantity:N0} Stück");ImGui.SameLine();ImGui.BeginDisabled(count==0);if(PrimaryButton("Entnahme prüfen"))PrepareBasket();ImGui.EndDisabled();
 }
 void DrawResults(){
 if(ImGui.BeginTable("history",5,ImGuiTableFlags.RowBg|ImGuiTableFlags.ScrollY|ImGuiTableFlags.Resizable,new Vector2(0,400))){foreach(var label in new[]{"Zeit","Aktion","Item","Menge","Ergebnis"})ImGui.TableSetupColumn(label);ImGui.TableHeadersRow();foreach(var r in transfers.Receipts.AsEnumerable().Reverse().Where(r=>!r.Action.EndsWith("angefordert"))){ImGui.TableNextRow();ImGui.TableNextColumn();ImGui.TextUnformatted(r.Time.LocalDateTime.ToString("HH:mm:ss"));ImGui.TableNextColumn();ImGui.TextUnformatted(r.Action);ImGui.TableNextColumn();var item=itemData.GetExcelSheet<Item>()?.GetRowOrDefault(r.ItemId);ImGui.TextUnformatted((item?.Name.ExtractText()??$"Item {r.ItemId}")+(r.Hq?" HQ":""));ImGui.TableNextColumn();ImGui.TextUnformatted($"{r.Observed}/{r.Requested}");ImGui.TableNextColumn();ImGui.TextWrapped(r.Status);}ImGui.EndTable();}
 if(ImGui.CollapsingHeader("Technischer Ablauf"))foreach(var r in transfers.Receipts.TakeLast(30).Reverse())ImGui.TextWrapped($"{r.Time:HH:mm:ss} {r.Action}: {r.Status}");
 }
}
