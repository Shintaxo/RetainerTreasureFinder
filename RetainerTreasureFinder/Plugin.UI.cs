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
 if(!open)return;PushProductStyle();ImGui.SetNextWindowSizeConstraints(new Vector2(860,600)*UiScale,new Vector2(float.MaxValue,float.MaxValue));ImGui.SetNextWindowSize(new Vector2(1060,700),ImGuiCond.FirstUseEver);if(!ImGui.Begin("Retainer Treasure Finder",ref open)){ImGui.End();PopProductStyle();return;}
 DrawToolbar();
 ImGui.BeginDisabled(Busy);
 if(Busy)ImGui.TextUnformatted(bell.Running?bell.Status:transfers.Status);
 if(message!=""){ImGui.TextWrapped(message);ImGui.SameLine();if(ImGui.SmallButton("Dismiss##message"))message="";}
 if(!Busy&&bell.Status!="")ImGui.TextDisabled(bell.Status);
 if(scanConfirm){ImGui.Separator();ImGui.TextUnformatted("Scan all retainers at the open Summoning Bell.");ImGui.TextWrapped("Pause other inventory automation. Leave the game menus alone during the scan.");
 if(PrimaryButton("Paused — start scan")){basketPreview=null;basketConfirm=false;basket.Clear();scanConfirm=false;QueueGame(()=>bell.StartScan(true));}ImGui.SameLine();if(ImGui.Button("Cancel##scan"))scanConfirm=false;}
 ImGui.Separator();
 if(ImGui.BeginTabBar("tabs")){
 if(ImGui.BeginTabItem("Inventory")){DrawCandidates();ImGui.EndTabItem();}
 if(ImGui.BeginTabItem("History")){DrawResults();ImGui.EndTabItem();}
 if(ImGui.BeginTabItem("Settings")){DrawSettings();ImGui.EndTabItem();}
 if(ImGui.BeginTabItem("Help")){ImGui.TextWrapped("Open a Summoning Bell, scan your retainers, select items and review the withdrawal. Nothing is sold.");if(ImGui.CollapsingHeader("Diagnostics")){ImGui.TextWrapped(capture.Message);ImGui.TextDisabled(bridge.AllaganStatus());if(ImGui.Button("Export diagnostics"))QueueGame(Export);ImGui.TextWrapped("Unsure what happened? Stop and export diagnostics before retrying. Third-party plugins may violate FFXIV terms.");}ImGui.EndTabItem();}
 ImGui.EndTabBar();}
 DrawConfirmations();ImGui.EndDisabled();ImGui.End();PopProductStyle();
 }
 void PrepareBasket(){try{basketPreview=WithdrawalPlan.Create(Rows(),basket,config,player.ContentId,DateTimeOffset.UtcNow);basketConfirm=true;scanConfirm=false;message="";}catch(Exception ex){basketPreview=null;basketConfirm=false;message=ex.Message;}}
 void StartApprovedPlan(bool simulation){if(basketPreview==null)return;var approved=basketPreview;QueueGame(()=>{lastSimulation=simulation;lastAuthorized=!simulation;bell.StartPlan(approved,simulation,true);});basketConfirm=false;basketPreview=null;basket.Clear();}
 void DrawConfirmations(){
 if(!basketConfirm||basketPreview==null)return;
 ImGui.Separator();ImGui.TextUnformatted($"Review withdrawal · {basketPreview.Owners.Sum(o=>o.Picks.Sum(p=>p.Quantity)):N0} items · {basketPreview.Owners.Length} retainers");
 ImGui.BeginChild("planpreview",new Vector2(0,120),true);foreach(var o in basketPreview.Owners)foreach(var p in o.Picks)ImGui.TextUnformatted($"{p.Name}{(p.Key.Hq?" HQ":"")} × {p.Quantity:N0} · {o.Name}");ImGui.EndChild();
 ImGui.TextWrapped("Moves these items to your inventory. Keep the Summoning Bell list open.");
 ImGui.TextWrapped("Pause other inventory automation before confirming. Do not click game menus during withdrawal.");
 if(PrimaryButton("Paused — withdraw"))StartApprovedPlan(false);
 if(testTools){ImGui.SameLine();if(ImGui.Button("Simulate only"))StartApprovedPlan(true);}
 ImGui.SameLine();if(ImGui.Button("Cancel##plan")){basketConfirm=false;basketPreview=null;}
 }
 void DrawCandidates(){
 var rows=Rows();ImGui.SetNextItemWidth(Math.Max(160,ImGui.GetContentRegionAvail().X-490*UiScale));ImGui.InputTextWithHint("##search","Search items…",ref search,100);ImGui.SameLine();ImGui.SetNextItemWidth(130*UiScale);ImGui.Combo("##quality",ref quality,"All qualities\0NQ\0HQ\0");
 var retainers=rows.Select(r=>r.Stock).DistinctBy(s=>s.Owner).OrderBy(s=>s.Name).ToArray();if(retainerFilter>retainers.Length)retainerFilter=0;ImGui.SetNextItemWidth(150*UiScale);ImGui.SameLine();ImGui.Combo("##retainer",ref retainerFilter,"All retainers\0"+string.Join('\0',retainers.Select(s=>s.Name))+"\0");
 var visible=rows.Where(r=>r.Name.Contains(search,StringComparison.OrdinalIgnoreCase)&&(quality==0||r.Key.Hq==(quality==2))&&(retainerFilter==0||r.Stock.Owner==retainers[retainerFilter-1].Owner)).ToList();
 ImGui.SameLine();ImGui.SetNextItemWidth(150*UiScale);ImGui.Combo("##sort",ref sort,"Value ↓\0Name A–Z\0Quantity ↓\0Retainer A–Z\0Unit price ↓\0");
 visible=sort switch{1=>visible.OrderBy(r=>r.Name).ToList(),2=>visible.OrderByDescending(r=>r.Total).ToList(),3=>visible.OrderBy(r=>r.Stock.Name).ThenBy(r=>r.Name).ToList(),4=>visible.OrderByDescending(r=>r.Estimate.Unit).ThenBy(r=>r.Name).ToList(),_=>visible.OrderByDescending(r=>r.Total*r.Estimate.Unit).ThenBy(r=>r.Name).ToList()};
 if(ImGui.SmallButton("Select shown")){InventoryCatalogue.SelectAll(visible,cachedBudgets,basket);basketConfirm=false;}ImGui.SameLine();if(ImGui.SmallButton("Clear selection")){basket.Clear();basketConfirm=false;}
 var height=Math.Max(160,ImGui.GetContentRegionAvail().Y-(basketConfirm?325:90));
 if(ImGui.BeginTable("inventory-v040",7,ImGuiTableFlags.BordersInnerH|ImGuiTableFlags.RowBg|ImGuiTableFlags.ScrollY|ImGuiTableFlags.Resizable,new Vector2(0,height))){
 ImGui.TableSetupColumn("##check",ImGuiTableColumnFlags.WidthFixed,28);ImGui.TableSetupColumn("Item",ImGuiTableColumnFlags.WidthStretch,2);ImGui.TableSetupColumn("Retainer",ImGuiTableColumnFlags.WidthStretch);ImGui.TableSetupColumn("Stock",ImGuiTableColumnFlags.WidthFixed,65);ImGui.TableSetupColumn("Withdraw",ImGuiTableColumnFlags.WidthFixed,170*UiScale);ImGui.TableSetupColumn("Value",ImGuiTableColumnFlags.WidthFixed,100);ImGui.TableSetupColumn("##more",ImGuiTableColumnFlags.WidthFixed,35);ImGui.TableSetupScrollFreeze(0,1);ImGui.TableHeadersRow();
 foreach(var r in visible){ImGui.PushID($"{r.Stock.Owner}:{r.Key}");ImGui.TableNextRow(0,34);if(!ImGui.TableNextColumn()){ImGui.PopID();continue;}
 var id=(r.Stock.Owner,r.Key);var n=basket.GetValueOrDefault(id);var chosen=n>0;int limit=InventoryCatalogue.Limit(r,cachedBudgets,basket);
 ImGui.BeginDisabled(limit==0&&!chosen);if(ImGui.Checkbox("##select",ref chosen)){basket[id]=chosen?limit:0;basketConfirm=false;n=basket[id];}ImGui.EndDisabled();
 ImGui.TableNextColumn();Icon(r.Key);ImGui.SameLine();ImGui.TextUnformatted(r.Name+(r.Key.Hq?" HQ":""));if(ImGui.IsItemHovered())ImGui.SetTooltip(r.Available==0?InventoryCatalogue.BlockReason(r,config):$"Estimated net value, not a sale. {r.Estimate.Note}\nKeep: {config.Reserves.GetValueOrDefault(r.Key.ItemId):N0} total");
 if(r.Available==0)ImGui.TextDisabled(InventoryCatalogue.BlockReason(r,config));
 ImGui.TableNextColumn();ImGui.TextUnformatted(r.Stock.Name);ImGui.TableNextColumn();ImGui.TextUnformatted(r.Total.ToString("N0"));ImGui.TableNextColumn();
 ImGui.BeginDisabled(limit==0&&n==0);ImGui.SetNextItemWidth(85*UiScale);if(ImGui.InputInt("##amount",ref n,0,0)){basket[id]=Math.Clamp(n,0,limit);basketConfirm=false;}ImGui.SameLine();if(ImGui.SmallButton("All")){basket[id]=limit;basketConfirm=false;}ImGui.EndDisabled();if(limit<r.Total&&r.Available>0)ImGui.TextDisabled($"max. {limit:N0}");
 if(r.Available==0&&ImGui.IsItemHovered())ImGui.SetTooltip(InventoryCatalogue.BlockReason(r,config));
 ImGui.TableNextColumn();ImGui.TextUnformatted(r.Estimate.Unit>0?$"{r.Estimate.Unit*(n>0?n:r.Total):N0} Gil":"—");
 ImGui.TableNextColumn();if(ImGui.SmallButton("…"))ImGui.OpenPopup("itemoptions");if(ImGui.BeginPopup("itemoptions")){ImGui.TextUnformatted(r.Name);int keep=config.Reserves.GetValueOrDefault(r.Key.ItemId);ImGui.SetNextItemWidth(140);if(ImGui.InputInt("Keep",ref keep)){config.Reserves[r.Key.ItemId]=Math.Max(0,keep);Save();InvalidateRows();}if(ImGui.IsItemHovered())ImGui.SetTooltip("Keep this many across your bags and all retainers. NQ and HQ share the limit.");bool locked=config.Blacklist.Contains(r.Key.ItemId);if(ImGui.Checkbox("Protect item",ref locked)){if(locked)config.Blacklist.Add(r.Key.ItemId);else config.Blacklist.Remove(r.Key.ItemId);Save();InvalidateRows();}ImGui.EndPopup();}ImGui.PopID();}ImGui.EndTable();}
 if(visible.Count==0)ImGui.TextDisabled(rows.Count==0?"No stock yet. Scan your retainers.":"No matches.");
 var (stockValue,selectedValue,unpricedStock,unpricedSelected)=InventoryCatalogue.Values(rows,basket);
 ImGui.TextUnformatted($"All scanned retainers: ~{stockValue:N0} Gil{(unpricedStock?" (some unpriced)":"")} · Selected: ~{selectedValue:N0} Gil{(unpricedSelected?" (some unpriced)":"")}");
 int count=basket.Count(x=>x.Value>0);long quantity=basket.Sum(x=>(long)x.Value);ImGui.TextUnformatted($"{count} selected · {quantity:N0} items");ImGui.SameLine();ImGui.BeginDisabled(count==0);if(PrimaryButton("Review withdrawal"))PrepareBasket();ImGui.EndDisabled();
 }
 readonly Dictionary<string,string> historyCopy=new();
 string HistoryText(string value){if(historyCopy.TryGetValue(value,out var text))return text;if(historyCopy.Count>600)historyCopy.Clear();return historyCopy[value]=LegacyCopy.Translate(value);}
 void DrawResults(){
 if(ImGui.BeginTable("history",5,ImGuiTableFlags.RowBg|ImGuiTableFlags.ScrollY|ImGuiTableFlags.Resizable,new Vector2(0,400))){foreach(var label in new[]{"Time","Action","Item","Quantity","Result"})ImGui.TableSetupColumn(label);ImGui.TableHeadersRow();foreach(var r in transfers.Receipts.AsEnumerable().Reverse().Where(r=>!HistoryText(r.Action).EndsWith("requested"))){ImGui.TableNextRow();ImGui.TableNextColumn();ImGui.TextUnformatted(r.Time.LocalDateTime.ToString("HH:mm:ss"));ImGui.TableNextColumn();ImGui.TextUnformatted(HistoryText(r.Action));ImGui.TableNextColumn();var item=itemData.GetExcelSheet<Item>(ClientLanguage.English)?.GetRowOrDefault(r.ItemId);ImGui.TextUnformatted((item?.Name.ExtractText()??$"Item {r.ItemId}")+(r.Hq?" HQ":""));ImGui.TableNextColumn();ImGui.TextUnformatted($"{r.Observed}/{r.Requested}");ImGui.TableNextColumn();ImGui.TextWrapped(HistoryText(r.Status));}ImGui.EndTable();}
 if(ImGui.CollapsingHeader("Technical log"))foreach(var r in transfers.Receipts.TakeLast(30).Reverse())ImGui.TextWrapped($"{r.Time:HH:mm:ss} {HistoryText(r.Action)}: {HistoryText(r.Status)}");
 }
}
