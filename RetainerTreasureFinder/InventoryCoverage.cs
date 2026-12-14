namespace RetainerTreasureFinder;
public sealed record InventoryCoverage(int KnownRetainers,int FreshRetainers,int UnknownRetainers,int StaleRetainers,bool PlayerFresh) {
 public bool Ready=>KnownRetainers>0&&UnknownRetainers==0&&StaleRetainers==0&&PlayerFresh;
 public string Summary=>$"Retainer: {FreshRetainers}/{KnownRetainers} aktuell erfasst; {UnknownRetainers} noch unbekannt, {StaleRetainers} veraltet/ungültig.";
 public string BlockingReason=>KnownRetainers==0?"Noch keine Retainer bekannt. Einen eigenen Retainer und sein Inventar manuell öffnen.":UnknownRetainers>0?$"Vorschläge und Entnahme gesperrt: {UnknownRetainers} von {KnownRetainers} Retainern noch nicht erfasst. Deren Inventare nacheinander öffnen und jeweils kurz warten.":StaleRetainers>0?$"Vorschläge und Entnahme gesperrt: {StaleRetainers} Retainerbestände sind veraltet oder ungültig. Diese Inventare erneut öffnen.":!PlayerFresh?"Spielerinventar fehlt oder ist veraltet. Ein Retainerinventar öffnen, um beide Bestände frisch zu erfassen.":"";
 public static InventoryCoverage Assess(IEnumerable<StockSnapshot> input,ulong character,Configuration c,DateTimeOffset now){
 var stocks=Analysis.Unique(input,character);var retainers=stocks.Where(s=>s.Owner!=character).ToList();
 var unknown=retainers.Count(s=>s.Updated==DateTimeOffset.MinValue||s.Slots.Count==0);
 var fresh=retainers.Count(s=>s.Updated!=DateTimeOffset.MinValue&&s.Slots.Count>0&&Analysis.Fresh(s,now,c.StockMaxAgeMinutes));
 return new(retainers.Count,fresh,unknown,retainers.Count-fresh-unknown,stocks.Any(s=>s.Owner==character&&s.Slots.Count>0&&Analysis.Fresh(s,now,c.StockMaxAgeMinutes)));
 }
}
public sealed class CaptureProgress {
 public string Phase {get;private set;}="idle";
 public string Message {get;private set;}="Retainerinventar noch nicht erfasst. Bitte manuell öffnen; ungeöffnete Retainer werden nicht fernabgefragt.";
 public void Block(string reason){Phase="blocked";Message=reason;}
 public void Stabilizing(){Phase="stabilizing";Message="Retainerinventar wird stabilisiert (2 Sekunden)…";}
 public void Ready(){Phase="ready";Message="Geöffnetes Retainerinventar vollständig erfasst.";}
}
