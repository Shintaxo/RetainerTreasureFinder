namespace RetainerTreasureFinder;
public sealed record OwnerPlan(ulong Owner,string Name,Pick[] Picks);
public sealed record WithdrawalPlan(ulong Character,DateTimeOffset Created,string Policy,OwnerPlan[] Owners) {
 public static string PolicyOf(Configuration c)=>$"{c.MaximumQuantity}:{c.StockMaxAgeMinutes}:{c.MinimumUnit}:{c.MinimumTotal}:{c.MarketMaxAgeHours}:{c.TaxRate}:"+string.Join(';',c.Reserves.OrderBy(x=>x.Key).Select(x=>$"{x.Key}:{x.Value}"))+"/"+string.Join(',',c.Blacklist.Order());
 public void Validate(Configuration c,DateTimeOffset now){
 if(Character==0||Owners.Length==0||Created>now.AddSeconds(5)||now-Created>TimeSpan.FromMinutes(10)||Policy!=PolicyOf(c))throw new InvalidOperationException("Plan abgelaufen oder Reserven/Filter geändert; neue Vorschau erstellen");
 if(Owners.Any(o=>o.Owner==0||o.Owner==Character||o.Picks.Length==0)||Owners.Select(o=>o.Owner).Distinct().Count()!=Owners.Length)throw new InvalidOperationException("Planidentität ungültig");
 foreach(var g in Owners.SelectMany(o=>o.Picks).GroupBy(p=>p.Key.ItemId))if(g.Sum(p=>(long)p.Quantity)>Analysis.Available(c.Snapshots,Character,g.Key,c,now))throw new InvalidOperationException("Gesamtauswahl überschreitet Reserve");
 foreach(var o in Owners){var stock=Analysis.Unique(c.Snapshots,Character).SingleOrDefault(s=>s.Owner==o.Owner)??throw new InvalidOperationException("Retainer unbekannt");
 if(!Analysis.Fresh(stock,now,c.StockMaxAgeMinutes)||o.Picks.Select(p=>(p.Container,p.Slot)).Distinct().Count()!=o.Picks.Length)throw new InvalidOperationException("Bestand veraltet oder Slot doppelt");
 foreach(var p in o.Picks){var s=stock.Slots.SingleOrDefault(s=>s.Container==p.Container&&s.Slot==p.Slot);if(s==null||!s.Eligible||s.ItemId!=p.Key.ItemId||s.Hq!=p.Key.Hq||s.Quantity!=p.SourceQuantity||p.Quantity<=0||p.Quantity>s.Quantity||p.Quantity>c.MaximumQuantity||c.Blacklist.Contains(p.Key.ItemId))throw new InvalidOperationException("Bestätigter Slot/Menge geändert");}}
 }
 public static WithdrawalPlan Create(IEnumerable<Candidate> candidates,Dictionary<(ulong,Key),int> amounts,Configuration c,ulong character,DateTimeOffset now){
 var owners=new List<OwnerPlan>();
 foreach(var group in candidates.Where(r=>amounts.GetValueOrDefault((r.Stock.Owner,r.Key))>0).GroupBy(r=>r.Stock.Owner)){
 var picks=new List<Pick>();foreach(var row in group){var remaining=amounts[(row.Stock.Owner,row.Key)];if(remaining>row.Available)throw new InvalidOperationException("Auswahl überschreitet verfügbare Menge");foreach(var s in row.Stock.Slots.Where(s=>s.Eligible&&s.ItemId==row.Key.ItemId&&s.Hq==row.Key.Hq)) {int n=Math.Min(remaining,Math.Min(s.Quantity,c.MaximumQuantity));if(n>0)picks.Add(new(s.Container,s.Slot,row.Key,n,s.Quantity,s.Name));remaining-=n;if(remaining==0)break;}if(remaining!=0)throw new InvalidOperationException("Menge nicht verfügbar");}owners.Add(new(group.Key,group.First().Stock.Name,picks.ToArray()));
 }
 if(amounts.Any(a=>a.Value>0&&!candidates.Any(r=>r.Stock.Owner==a.Key.Item1&&r.Key==a.Key.Item2)))throw new InvalidOperationException("Ausgewählter Vorschlag nicht mehr gültig");
 var plan=new WithdrawalPlan(character,now,PolicyOf(c),owners.ToArray());plan.Validate(c,now);return plan;
 }
 // A demand budget belongs to an item variant, not separately to every retainer.
 public static List<Candidate> SharedCandidates(IEnumerable<Candidate> input,Configuration c,ulong character,DateTimeOffset now){
 var stocks=Analysis.Unique(c.Snapshots,character);if(stocks.Any(s=>!Analysis.Fresh(s,now,c.StockMaxAgeMinutes)))return new(); var basis=stocks.SelectMany(s=>s.Slots).Where(s=>s.Eligible&&!c.Blacklist.Contains(s.ItemId)).GroupBy(s=>s.ItemId).ToDictionary(g=>g.Key,g=>(int)Math.Clamp(g.Sum(s=>(long)s.Quantity)-Math.Max(0,c.Reserves.GetValueOrDefault(g.Key)),0,int.MaxValue));var demand=new Dictionary<Key,int>();var rows=new List<Candidate>();
 foreach(var row in input.OrderByDescending(r=>r.Estimate.Unit).ThenBy(r=>r.Stock.Owner)){
 if(!basis.ContainsKey(row.Key.ItemId))continue;
 if(!demand.ContainsKey(row.Key))demand[row.Key]=row.Estimate.Sellable;
 int n=Math.Min(row.Available,Math.Min(basis[row.Key.ItemId],demand[row.Key]));if(n<=0||row.Estimate.Unit*n<c.MinimumTotal)continue;basis[row.Key.ItemId]-=n;demand[row.Key]-=n;rows.Add(row with{Available=n});}
 return rows;
 }
}
