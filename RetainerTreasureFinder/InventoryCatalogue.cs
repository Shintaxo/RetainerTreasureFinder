namespace RetainerTreasureFinder;
// Display is independent of market recommendations. Authority remains fresh stock + explicit plan.
public static class InventoryCatalogue {
 public static List<Candidate> Rows(IEnumerable<StockSnapshot> input,ulong character,uint world,Dictionary<uint,Market> market,Configuration c,DateTimeOffset now){
 var stocks=Analysis.Unique(input,character);var ready=InventoryCoverage.Assess(stocks,character,c,now).Ready;
 var budgets=Budgets(stocks,character,c,now);var rows=new List<Candidate>();var estimates=new Dictionary<Key,Estimate>();
 foreach(var stock in stocks.Where(s=>s.Owner!=character))foreach(var g in stock.Slots.Where(s=>s.ItemId!=0&&s.Quantity>0).GroupBy(s=>new Key(s.ItemId,s.Hq))){
 if(!estimates.TryGetValue(g.Key,out var estimate)){estimate=market.TryGetValue(g.Key.ItemId,out var m)&&m.World==world?Analysis.Evaluate(g.Key,m,c,now):new(g.Key,0,0,0,0,"Unknown","No reliable prices",null);estimates[g.Key]=estimate;}
 int total=(int)Math.Min(int.MaxValue,g.Sum(s=>(long)s.Quantity));
 int eligible=(int)Math.Min(int.MaxValue,g.Where(s=>s.Eligible).Sum(s=>(long)Math.Min(s.Quantity,c.MaximumQuantity)));
 int available=ready?Math.Min(eligible,budgets.GetValueOrDefault(g.Key.ItemId)):0;
 rows.Add(new(stock,g.Key,g.First().Name,total,available,estimate));
 }
 return rows;
 }
 public static Dictionary<uint,int> Budgets(IEnumerable<StockSnapshot> input,ulong character,Configuration c,DateTimeOffset now){
 var stocks=Analysis.Unique(input,character);if(!InventoryCoverage.Assess(stocks,character,c,now).Ready)return new();
 return stocks.SelectMany(s=>s.Slots).Where(s=>s.Eligible&&!c.Blacklist.Contains(s.ItemId)).GroupBy(s=>s.ItemId).ToDictionary(g=>g.Key,g=>(int)Math.Clamp(g.Sum(s=>(long)s.Quantity)-Math.Max(0,c.Reserves.GetValueOrDefault(g.Key)),0,int.MaxValue));
 }
 public static (decimal Stock,decimal Selected,bool UnpricedStock,bool UnpricedSelected) Values(IEnumerable<Candidate> rows,Dictionary<(ulong,Key),int> selected){
 decimal stock=0,pickup=0;bool unpricedStock=false,unpricedSelected=false;
 foreach(var row in rows){
 var quantity=selected.GetValueOrDefault((row.Stock.Owner,row.Key));
 if(row.Estimate.Unit<=0){unpricedStock=true;unpricedSelected|=quantity>0;continue;}
 stock+=(decimal)row.Estimate.Unit*row.Total;
 pickup+=(decimal)row.Estimate.Unit*quantity;
 }
 return (stock,pickup,unpricedStock,unpricedSelected);
 }
 public static int Limit(Candidate row,Dictionary<uint,int> budgets,Dictionary<(ulong,Key),int> selected){
 long other=selected.Where(x=>x.Key.Item2.ItemId==row.Key.ItemId&&x.Key!=(row.Stock.Owner,row.Key)).Sum(x=>(long)Math.Max(0,x.Value));
 return (int)Math.Max(0,Math.Min(row.Available,budgets.GetValueOrDefault(row.Key.ItemId)-other));
 }
 public static void SelectAll(IEnumerable<Candidate> visible,Dictionary<uint,int> budgets,Dictionary<(ulong,Key),int> selected){
 foreach(var r in visible)selected[(r.Stock.Owner,r.Key)]=Limit(r,budgets,selected);
 }
 public static string BlockReason(Candidate r,Configuration c)=>c.Blacklist.Contains(r.Key.ItemId)?"Protected":!r.Stock.Slots.Any(s=>s.ItemId==r.Key.ItemId&&s.Hq==r.Key.Hq&&s.Eligible)?"Cannot withdraw":c.Reserves.GetValueOrDefault(r.Key.ItemId)>0?"Protected amount; keep stock up to date":"Rescan stock";
}
