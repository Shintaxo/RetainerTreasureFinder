namespace RetainerTreasureFinder;
public static class Analysis {
 public static bool Fresh(StockSnapshot s,DateTimeOffset now,int minutes)=>s.Character!=0&&s.Owner!=0&&s.Slots.Count>0&&s.Slots.All(x=>x.Quantity>=0&&x.Quantity<=9999&&(x.ItemId==0?x.Quantity==0:x.Quantity>0))&&s.Updated<=now.AddSeconds(5)&&now-s.Updated<TimeSpan.FromMinutes(minutes)&&s.Slots.GroupBy(x=>(x.Container,x.Slot)).All(x=>x.Count()==1);
 public static List<StockSnapshot> Unique(IEnumerable<StockSnapshot> input,ulong character)=>input.Where(x=>x.Character==character).GroupBy(x=>x.Owner).Select(g=>g.OrderByDescending(x=>x.Updated).First()).ToList();
 public static int Available(IEnumerable<StockSnapshot> input,ulong character,uint id,Configuration c,DateTimeOffset now){
 var stocks=Unique(input,character);if(stocks.Count==0||stocks.Any(s=>!Fresh(s,now,c.StockMaxAgeMinutes))||c.Blacklist.Contains(id))return 0;
 long total=stocks.Sum(s=>s.Slots.Where(x=>x.ItemId==id&&x.Eligible).Sum(x=>(long)x.Quantity));
 return (int)Math.Clamp(total-Math.Max(0,c.Reserves.GetValueOrDefault(id)),0,int.MaxValue);
 }
 public static Estimate Evaluate(Key key,Market m,Configuration c,DateTimeOffset now){
 Estimate Empty(string note)=>new(key,0,0,0,0,"Nicht ausreichend",note,m.Uploaded);
 if(m.Fetched>now.AddMinutes(5)||m.ItemId!=key.ItemId||m.Uploaded==null||m.Uploaded>now.AddMinutes(5)||now-m.Uploaded>TimeSpan.FromHours(c.MarketMaxAgeHours)||now-m.Fetched>TimeSpan.FromHours(c.MarketMaxAgeHours))return Empty("Marktdaten unbekannt/veraltet");
 var sales=m.Sales.Where(s=>s.Hq==key.Hq&&s.Time>=now.AddDays(-7)&&s.Time<=now&&s.Price>0&&s.Price<=999999999&&s.Quantity>0&&s.Quantity<=9999).ToList();
 if(sales.Count>0&&sales.Max(s=>s.Time)<now.AddDays(-2))return Empty("Keine jüngeren tatsächlichen Verkäufe");
 if(sales.Count<3)return Empty("Weniger als drei tatsächliche Verkäufe in 7 Tagen");
 // Event median resists single very large stacks; reject >4x or <1/4 median.
 var ordered=sales.Select(s=>s.Price).Order().ToArray();var median=ordered[ordered.Length/2];
 var robust=sales.Where(s=>s.Price>=median/4m&&s.Price<=median*4m).ToList();
 if(robust.Count<3)return Empty("Zu wenige plausible Verkäufe");
 ordered=robust.Select(s=>s.Price).Order().ToArray();decimal price=ordered[ordered.Length/2];
 var listings=m.Listings.Where(l=>l.Hq==key.Hq&&l.Price>0&&l.Quantity>0).ToList();
 if(listings.Count>0)price=Math.Min(price,listings.Min(l=>(decimal)l.Price));
 double daily=robust.Sum(s=>(long)s.Quantity)/7d;
 // Only 25% of observed seven-day average daily demand over a 3-day horizon.
 // Competing units priced at/below estimate reduce this conservative share.
 long competition=listings.Where(l=>l.Price<=price).Sum(l=>(long)l.Quantity);
 int horizon=(int)Math.Clamp(Math.Floor(daily*3*0.25),0,int.MaxValue);
 int sellable=Math.Min(Math.Max(0,c.MaximumQuantity),Math.Max(0,horizon-(int)Math.Min(competition/4,int.MaxValue)));
 var note=$"7-Tage-Sample; 3 Tage, 25% Absatzanteil; Konkurrenz {competition}; {sales.Count-robust.Count} Ausreißer"+(m.Truncated?"; Markt-Sample begrenzt (konservative Absatzannahme)":"");
 return new(key,Math.Floor(price*(decimal)(1-Math.Clamp(c.TaxRate,0,0.2))),sellable,daily,robust.Count,robust.Count>=20&&!m.Truncated?"Mittel":"Gering",note,m.Uploaded);
 }
 public static List<Candidate> Candidates(IEnumerable<StockSnapshot> input,ulong character,uint world,Dictionary<uint,Market> market,Configuration c,DateTimeOffset now){
 var stocks=Unique(input,character);var rows=new List<Candidate>();
 if(stocks.Count==0||stocks.Any(s=>!Fresh(s,now,c.StockMaxAgeMinutes)))return rows;
 var totals=stocks.SelectMany(s=>s.Slots).Where(s=>s.Eligible).GroupBy(s=>s.ItemId).ToDictionary(g=>g.Key,g=>(int)Math.Clamp(g.Sum(s=>(long)s.Quantity)-Math.Max(0,c.Reserves.GetValueOrDefault(g.Key)),0,int.MaxValue));
 var estimates=new Dictionary<Key,Estimate>();
 foreach(var stock in stocks.Where(s=>s.Owner!=character))foreach(var group in stock.Slots.Where(x=>x.Eligible&&!c.Blacklist.Contains(x.ItemId)).GroupBy(x=>new Key(x.ItemId,x.Hq))){
 if(!market.TryGetValue(group.Key.ItemId,out var m)||m.World!=world)continue;
 if(!estimates.TryGetValue(group.Key,out var estimate)){estimate=Evaluate(group.Key,m,c,now);estimates[group.Key]=estimate;}
 int amount=Math.Min(group.Sum(x=>x.Quantity),Math.Min(totals.GetValueOrDefault(group.Key.ItemId),estimate.Sellable));
 if(amount<=0||estimate.Unit<c.MinimumUnit||estimate.Unit*amount<c.MinimumTotal)continue;
 rows.Add(new(stock,group.Key,group.First().Name,group.Sum(x=>x.Quantity),amount,estimate));
 }
 return rows.OrderByDescending(r=>r.Available*r.Estimate.Unit).ToList();
 }
 public static string ValidatePick(Pick pick,StockSnapshot source,StockSnapshot player,IEnumerable<StockSnapshot> all,Configuration c,DateTimeOffset now){
 if(!Fresh(source,now,c.StockMaxAgeMinutes)||!Fresh(player,now,c.StockMaxAgeMinutes)||source.Character!=player.Character||source.Owner==player.Owner)return "Bestand/Identität unsicher";
 var slot=source.Slots.SingleOrDefault(x=>x.Container==pick.Container&&x.Slot==pick.Slot);
 if(slot==null||!slot.Eligible||slot.ItemId!=pick.Key.ItemId||slot.Hq!=pick.Key.Hq||slot.Quantity!=pick.SourceQuantity||pick.Quantity<=0||pick.Quantity>slot.Quantity||pick.Quantity>c.MaximumQuantity)return "Slot, Menge oder Filter geändert";
 if(Available(all,source.Character,pick.Key.ItemId,c,now)<pick.Quantity)return "Reserve/Bestände nicht sicher";
 if(player.Slots.Count(x=>x.ItemId!=0)>=140)return "Spielerinventar voll (sicherer Modus benötigt leeren Slot)";
 return "";
 }
}
