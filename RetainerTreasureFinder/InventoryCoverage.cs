namespace RetainerTreasureFinder;
public sealed record InventoryCoverage(int KnownRetainers,int FreshRetainers,int UnknownRetainers,int StaleRetainers,bool PlayerFresh) {
 public bool Ready=>KnownRetainers>0&&UnknownRetainers==0&&StaleRetainers==0&&PlayerFresh;
 public string Summary=>$"Retainers: {FreshRetainers}/{KnownRetainers} current; {UnknownRetainers} unknown, {StaleRetainers} outdated.";
 public string BlockingReason=>KnownRetainers==0?"No retainers yet. Open a Summoning Bell and scan.":UnknownRetainers>0?$"{UnknownRetainers} of {KnownRetainers} retainers not scanned. Scan before withdrawing.":StaleRetainers>0?$"{StaleRetainers} retainer inventories outdated. Scan before withdrawing.":!PlayerFresh?"Player inventory outdated. Open a retainer inventory to refresh.":"";
 public static InventoryCoverage Assess(IEnumerable<StockSnapshot> input,ulong character,Configuration c,DateTimeOffset now){
 var stocks=Analysis.Unique(input,character);var retainers=stocks.Where(s=>s.Owner!=character).ToList();
 var unknown=retainers.Count(s=>s.Updated==DateTimeOffset.MinValue||s.Slots.Count==0);
 var fresh=retainers.Count(s=>s.Updated!=DateTimeOffset.MinValue&&s.Slots.Count>0&&Analysis.Fresh(s,now,c.StockMaxAgeMinutes));
 return new(retainers.Count,fresh,unknown,retainers.Count-fresh-unknown,stocks.Any(s=>s.Owner==character&&s.Slots.Count>0&&Analysis.Fresh(s,now,c.StockMaxAgeMinutes)));
 }
}
public sealed class CaptureProgress {
 public string Phase {get;private set;}="idle";
 public string Message {get;private set;}="No stock yet. Scan from a Summoning Bell.";
 public void Block(string reason){Phase="blocked";Message=reason;}
 public void Stabilizing(){Phase="stabilizing";Message="Waiting for stable inventory (2 seconds)…";}
 public void Ready(){Phase="ready";Message="Inventory scanned.";}
}
