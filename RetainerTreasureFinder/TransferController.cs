namespace RetainerTreasureFinder;
// Client-independent serial executor; native requests are never treated as acknowledgements.
public sealed class TransferController(IGameBridge bridge,Configuration config,Action<Live> remember,Func<DateTimeOffset>? clock=null) {
 DateTimeOffset Now => clock?.Invoke()??DateTimeOffset.UtcNow;
 readonly Queue<Pick> queue=new(); readonly Dictionary<uint,int> spent=new();
 Live? before; Pick? current; StockSlot? moving; StockSlot? destination;
 ulong character,owner; DateTimeOffset deadline; bool stopping;
 public bool Running {get;private set;}
 public string Status {get;private set;}="Bereit — nichts ausgewählt";
 public List<Receipt> Receipts {get;}=new();
 public event Action? JournalChanged;
 public string Phase {get;private set;}="idle";
 public bool Start(IEnumerable<Pick> picks,bool confirmed,bool dryRun,ulong expectedCharacter,ulong expectedOwner){
 if(Running||!confirmed)return false;
 var selected=picks.ToArray();if(selected.Length==0){Status="Keine Auswahl";return false;}
 try{var live=bridge.Read();if(live.Player.Character!=expectedCharacter||live.Retainer.Owner!=expectedOwner)throw new InvalidOperationException("Bestätigter Charakter/Retainer nicht mehr geöffnet");remember(live);if(bridge.IsCollision(out var reason))throw new InvalidOperationException(reason);
 foreach(var g in selected.GroupBy(p=>p.Key.ItemId))if(g.Sum(p=>(long)p.Quantity)>Analysis.Available(config.Snapshots,live.Player.Character,g.Key,config,Now))throw new InvalidOperationException("Auswahl überschreitet Reserve");
 if(selected.Select(p=>(p.Container,p.Slot)).Distinct().Count()!=selected.Length)throw new InvalidOperationException("Slot doppelt ausgewählt");
 foreach(var p in selected){reason=Analysis.ValidatePick(p,live.Retainer,live.Player,config.Snapshots,config,Now);if(reason!="")throw new InvalidOperationException(reason);}
 if(live.Player.Slots.Count(s=>s.ItemId==0)<selected.Length)throw new InvalidOperationException("Sicherer Modus: ein leerer Spieler-Slot pro ausgewähltem Stack erforderlich");
 if(dryRun){foreach(var p in selected)Log(p,"Dry-run",0,"Geprüft; keine Itembewegung");Status="Dry-run bestanden — keine Bewegung";return true;}
 character=live.Player.Character;owner=live.Retainer.Owner;queue.Clear();spent.Clear();foreach(var p in selected)queue.Enqueue(p);stopping=false;Running=true;Phase="ready";Status="Bestätigt; serielle Entnahme";return true;
 }catch(Exception ex){Status="Abgelehnt: "+ex.Message;return false;}}
 public void Stop(){if(!Running)return;stopping=true;queue.Clear();if(Phase=="ready")Finish("Gestoppt");else Status="Stopp angefordert — laufende Aktion nur noch abgleichen";}
 public void Tick(){if(!Running)return;try{
 var live=bridge.Read();remember(live);
 if(live.Player.Character!=character||live.Retainer.Owner!=owner)throw new InvalidOperationException("Charakter/Retainer gewechselt; keine weitere Aktion");
 if(bridge.IsCollision(out var reason))throw new InvalidOperationException(reason);
 if(Phase=="ready"){
 if(stopping||queue.Count==0){Finish(stopping?"Gestoppt":"Entnahme abgeschlossen");return;}
 current=queue.Dequeue();reason=Analysis.ValidatePick(current,live.Retainer,live.Player,config.Snapshots,config,Now);if(reason!="")throw new InvalidOperationException(reason);
 if(current.Quantity+spent.GetValueOrDefault(current.Key.ItemId)>Analysis.Available(config.Snapshots,character,current.Key.ItemId,config,Now))throw new InvalidOperationException("Reservebudget geändert");
 moving=live.Retainer.Slots.Single(s=>s.Container==current.Container&&s.Slot==current.Slot);
 destination=live.Player.Slots.FirstOrDefault(s=>s.ItemId==0)??throw new InvalidOperationException("Spielerinventar voll");
 before=live;deadline=Now.AddSeconds(8);
 if(current.Quantity<moving.Quantity){if(!live.Retainer.Slots.Any(s=>s.ItemId==0))throw new InvalidOperationException("Teilmenge benötigt einen leeren Retainer-Slot");Phase="split";Status="Teilmenge abtrennen; Ergebnis abwarten";Log(current,"Split angefordert",0,"Intent vor nativem Aufruf; Ausgang noch unbestätigt");bridge.Split(moving,current.Quantity);}
 else {Phase="move";Status="Übertragung angefordert; Bestände abgleichen";Log(current,"Transfer angefordert",0,"Intent vor nativem Aufruf; Ausgang noch unbestätigt");bridge.Move(moving,destination);}
 return;
 }
 if(before==null||current==null||moving==null||destination==null)throw new InvalidOperationException("Interner Ablaufzustand ungültig");
 int playerDelta=Count(live.Player,current.Key)-Count(before.Player,current.Key);
 int retainerDelta=Count(before.Retainer,current.Key)-Count(live.Retainer,current.Key);
 if(Phase=="split"){
 var old=live.Retainer.Slots.Single(s=>s.Container==moving.Container&&s.Slot==moving.Slot);
 var newly=live.Retainer.Slots.Where(s=>s.ItemId==current.Key.ItemId&&s.Hq==current.Key.Hq&&s.Quantity==current.Quantity&&before.Retainer.Slots.Any(b=>b.Container==s.Container&&b.Slot==s.Slot&&b.ItemId==0)).ToArray();
 if(old.Quantity==moving.Quantity-current.Quantity&&old.ItemId==moving.ItemId&&old.Hq==moving.Hq&&newly.Length==1&&playerDelta==0&&retainerDelta==0){
 if(!OnlySplitChanged(before,live,moving,newly[0]))throw new InvalidOperationException("Unerwartete Bestandsänderung beim Split");
 if(stopping){Log(current,"Split",0,"Gestoppt nach Abtrennung; kein Transfer");Finish("Gestoppt; Teilstack bleibt beim Retainer");return;}
 // Recheck identity, reserves, destination and eligibility after split, on fresh snapshot.
 moving=newly[0];var p=new Pick(moving.Container,moving.Slot,current.Key,current.Quantity,moving.Quantity,current.Name);
 reason=Analysis.ValidatePick(p,live.Retainer,live.Player,config.Snapshots,config,Now);if(reason!="")throw new InvalidOperationException(reason);
 if(current.Quantity+spent.GetValueOrDefault(current.Key.ItemId)>Analysis.Available(config.Snapshots,character,current.Key.ItemId,config,Now))throw new InvalidOperationException("Reservebudget nach Split geändert");
 destination=live.Player.Slots.FirstOrDefault(s=>s.ItemId==0)??throw new InvalidOperationException("Kein leerer Zielslot");
 before=live;deadline=Now.AddSeconds(8);Phase="move";Log(current,"Transfer angefordert",0,"Intent vor nativem Aufruf; Ausgang noch unbestätigt");bridge.Move(moving,destination);return;
 }
 }else if(Phase=="move"){
 var target=live.Player.Slots.Single(s=>s.Container==destination.Container&&s.Slot==destination.Slot);
 var source=live.Retainer.Slots.Single(s=>s.Container==moving.Container&&s.Slot==moving.Slot);
 if(playerDelta==current.Quantity&&retainerDelta==current.Quantity&&target.ItemId==current.Key.ItemId&&target.Hq==current.Key.Hq&&target.Quantity==current.Quantity&&source.ItemId==0){
 if(!OnlyMoveChanged(before,live,moving,destination))throw new InvalidOperationException("Zusätzliche Bestandsänderung; Abgleich erforderlich");
 Log(current,"Transfer",current.Quantity,"Durch Quell- und Zielbestand bestätigt");spent[current.Key.ItemId]=spent.GetValueOrDefault(current.Key.ItemId)+current.Quantity;Phase="ready";before=null;current=null;Status="Übertragung bestätigt";return;
 }
 if(playerDelta!=0||retainerDelta!=0){Log(current,"Transfer",Math.Max(0,Math.Min(playerDelta,retainerDelta)),"Teilweise/unklar; gestoppt ohne Wiederholung");current=null;throw new InvalidOperationException("Teilübertragung/unerwartete Änderung");}
 }
 if(Now>deadline)throw new TimeoutException("Aktionsausgang unbekannt; Bestände neu prüfen, keine automatische Wiederholung");
 }catch(Exception ex){if(current!=null)try{Log(current,Phase,0,"Unklar/abgebrochen: "+ex.Message);}catch{}Finish("Abbruch: "+ex.Message);}}
 static int Count(StockSnapshot s,Key k)=>s.Slots.Where(x=>x.ItemId==k.ItemId&&x.Hq==k.Hq).Sum(x=>x.Quantity);
 static bool SameExcept(StockSnapshot a,StockSnapshot b,params (int,int)[] except)=>a.Slots.Where(s=>!except.Contains((s.Container,s.Slot))).SequenceEqual(b.Slots.Where(s=>!except.Contains((s.Container,s.Slot))));
 static bool OnlySplitChanged(Live a,Live b,StockSlot old,StockSlot added)=>a.Player.Slots.SequenceEqual(b.Player.Slots)&&SameExcept(a.Retainer,b.Retainer,(old.Container,old.Slot),(added.Container,added.Slot));
 static bool OnlyMoveChanged(Live a,Live b,StockSlot source,StockSlot target)=>SameExcept(a.Player,b.Player,(target.Container,target.Slot))&&SameExcept(a.Retainer,b.Retainer,(source.Container,source.Slot));
 void Log(Pick p,string action,int observed,string status){Receipts.Add(new(Now,action,p.Key.ItemId,p.Key.Hq,p.Quantity,observed,status));if(Receipts.Count>300)Receipts.RemoveAt(0);JournalChanged?.Invoke();}
 void Finish(string status){Running=false;queue.Clear();Phase="idle";Status=status;before=null;current=null;try{JournalChanged?.Invoke();}catch{Status+="; Journal nicht speicherbar";}}
}
