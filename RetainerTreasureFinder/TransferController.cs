namespace RetainerTreasureFinder;
// Client-independent serial executor; native requests are never treated as acknowledgements.
public sealed class TransferController(IGameBridge bridge,Configuration config,Action<Live> remember,Func<DateTimeOffset>? clock=null) {
 DateTimeOffset Now => clock?.Invoke()??DateTimeOffset.UtcNow;
 readonly Queue<Pick> queue=new(); readonly Dictionary<uint,int> spent=new();
 Live? before; Pick? current; StockSlot? moving; StockSlot? destination;
 ulong character,owner; DateTimeOffset deadline; bool stopping;
 DateTimeOffset? moveSeenAt;
 public bool Running {get;private set;}
 public string Status {get;private set;}="Ready — nothing selected";
 public List<Receipt> Receipts {get;}=new();
 public event Action? JournalChanged;
 public string Phase {get;private set;}="idle";
 public bool Start(IEnumerable<Pick> picks,bool confirmed,bool dryRun,ulong expectedCharacter,ulong expectedOwner){
 if(Running||!confirmed)return false;
 var selected=picks.ToArray();if(selected.Length==0){Status="Nothing selected";return false;}
 try{var live=bridge.Read();if(live.Player.Character!=expectedCharacter||live.Retainer.Owner!=expectedOwner)throw new InvalidOperationException("Confirmed character/retainer no longer open");remember(live);if(bridge.IsCollision(out var reason))throw new InvalidOperationException(reason);
 foreach(var g in selected.GroupBy(p=>p.Key.ItemId))if(g.Sum(p=>(long)p.Quantity)>Analysis.Available(config.Snapshots,live.Player.Character,g.Key,config,Now))throw new InvalidOperationException("Selection exceeds unprotected stock");
 if(selected.Select(p=>(p.Container,p.Slot)).Distinct().Count()!=selected.Length)throw new InvalidOperationException("Slot selected twice");
 foreach(var p in selected){reason=Analysis.ValidatePick(p,live.Retainer,live.Player,config.Snapshots,config,Now);if(reason!="")throw new InvalidOperationException(reason);}
 if(live.Player.Slots.Count(s=>s.ItemId==0)<selected.Length)throw new InvalidOperationException("One empty bag slot required per selected stack");
 if(dryRun){foreach(var p in selected)Log(p,"Dry-run",0,"Checked; no items moved");Status="Simulation passed — no items moved";return true;}
 character=live.Player.Character;owner=live.Retainer.Owner;queue.Clear();spent.Clear();foreach(var p in selected)queue.Enqueue(p);stopping=false;Running=true;Phase="ready";Status="Confirmed; withdrawing one stack at a time";return true;
 }catch(Exception ex){Status="Rejected: "+ex.Message;return false;}}
 public void Stop(){if(!Running)return;stopping=true;queue.Clear();if(Phase=="ready")Finish("Stopped");else Status="Stop requested — reconcile pending action only";}
 public void Tick(){if(!Running)return;try{
 var live=bridge.Read();remember(live);
 if(live.Player.Character!=character||live.Retainer.Owner!=owner)throw new InvalidOperationException("Character/retainer changed; no further actions");
 if(bridge.IsCollision(out var reason))throw new InvalidOperationException(reason);
 if(Phase=="ready"){
 if(stopping||queue.Count==0){Finish(stopping?"Stopped":"Withdrawal complete");return;}
 current=queue.Dequeue();reason=Analysis.ValidatePick(current,live.Retainer,live.Player,config.Snapshots,config,Now);if(reason!="")throw new InvalidOperationException(reason);
 if(current.Quantity+spent.GetValueOrDefault(current.Key.ItemId)>Analysis.Available(config.Snapshots,character,current.Key.ItemId,config,Now))throw new InvalidOperationException("Protected amount changed");
 moving=live.Retainer.Slots.Single(s=>s.Container==current.Container&&s.Slot==current.Slot);
 destination=live.Player.Slots.FirstOrDefault(s=>s.ItemId==0)??throw new InvalidOperationException("Player inventory full");
 before=live;moveSeenAt=null;deadline=Now.AddSeconds(8);
 if(current.Quantity<moving.Quantity){if(!live.Retainer.Slots.Any(s=>s.ItemId==0))throw new InvalidOperationException("Partial withdrawal needs an empty retainer slot");Phase="split";Status="Splitting stack; waiting for result";Log(current,"Split requested",0,"Request recorded; outcome not confirmed");bridge.Split(moving,current.Quantity);}
 else {Phase="move";Status="Transfer requested; checking inventories";Log(current,"Transfer requested",0,"Request recorded; outcome not confirmed");bridge.Move(moving,destination);}
 return;
 }
 if(before==null||current==null||moving==null||destination==null)throw new InvalidOperationException("Invalid internal workflow state");
 int playerDelta=Count(live.Player,current.Key)-Count(before.Player,current.Key);
 int retainerDelta=Count(before.Retainer,current.Key)-Count(live.Retainer,current.Key);
 if(Phase=="split"){
 var old=live.Retainer.Slots.Single(s=>s.Container==moving.Container&&s.Slot==moving.Slot);
 var newly=live.Retainer.Slots.Where(s=>s.ItemId==current.Key.ItemId&&s.Hq==current.Key.Hq&&s.Quantity==current.Quantity&&before.Retainer.Slots.Any(b=>b.Container==s.Container&&b.Slot==s.Slot&&b.ItemId==0)).ToArray();
 if(old.Quantity==moving.Quantity-current.Quantity&&old.ItemId==moving.ItemId&&old.Hq==moving.Hq&&newly.Length==1&&playerDelta==0&&retainerDelta==0){
 if(!OnlySplitChanged(before,live,moving,newly[0]))throw new InvalidOperationException("Unexpected inventory change during split");
 if(stopping){Log(current,"Split",0,"Stopped after split; no transfer");Finish("Stopped; split stack remains with retainer");return;}
 // Recheck identity, reserves, destination and eligibility after split, on fresh snapshot.
 moving=newly[0];var p=new Pick(moving.Container,moving.Slot,current.Key,current.Quantity,moving.Quantity,current.Name);
 reason=Analysis.ValidatePick(p,live.Retainer,live.Player,config.Snapshots,config,Now);if(reason!="")throw new InvalidOperationException(reason);
 if(current.Quantity+spent.GetValueOrDefault(current.Key.ItemId)>Analysis.Available(config.Snapshots,character,current.Key.ItemId,config,Now))throw new InvalidOperationException("Protected amount changed after split");
 destination=live.Player.Slots.FirstOrDefault(s=>s.ItemId==0)??throw new InvalidOperationException("No empty destination slot");
 before=live;moveSeenAt=null;deadline=Now.AddSeconds(8);Phase="move";Log(current,"Transfer requested",0,"Request recorded; outcome not confirmed");bridge.Move(moving,destination);return;
 }
 }else if(Phase=="move"){
 var target=live.Player.Slots.Single(s=>s.Container==destination.Container&&s.Slot==destination.Slot);
 var source=live.Retainer.Slots.Single(s=>s.Container==moving.Container&&s.Slot==moving.Slot);
 if(playerDelta==current.Quantity&&retainerDelta==current.Quantity&&target.ItemId==current.Key.ItemId&&target.Hq==current.Key.Hq&&target.Quantity==current.Quantity&&source.ItemId==0){
 if(!OnlyMoveChanged(before,live,moving,destination))throw new InvalidOperationException("Additional inventory change; reconciliation required");
 var now=Now;moveSeenAt??=now;
 if(now-moveSeenAt.Value<TimeSpan.FromSeconds(1)){Status="Waiting for inventory to settle";return;}
 Log(current,"Transfer",current.Quantity,"Confirmed by source and destination inventories");spent[current.Key.ItemId]=spent.GetValueOrDefault(current.Key.ItemId)+current.Quantity;Phase="ready";before=null;current=null;Status="Transfer confirmed";return;
 }
 if(moveSeenAt.HasValue)throw new InvalidOperationException("Inventory changed during transfer verification; check both inventories");
 if(playerDelta!=0||retainerDelta!=0){Log(current,"Transfer",Math.Max(0,Math.Min(playerDelta,retainerDelta)),"Partial/unclear; stopped without retry");current=null;throw new InvalidOperationException("Partial transfer/unexpected change");}
 }
 if(Now>deadline)throw new TimeoutException("Outcome unknown. Check inventories; no automatic retry.");
 }catch(Exception ex){if(current!=null)try{Log(current,Phase,0,"Unclear/aborted: "+ex.Message);}catch{}Finish("Aborted: "+ex.Message);}}
 static int Count(StockSnapshot s,Key k)=>s.Slots.Where(x=>x.ItemId==k.ItemId&&x.Hq==k.Hq).Sum(x=>x.Quantity);
 static bool SameExcept(StockSnapshot a,StockSnapshot b,params (int,int)[] except)=>a.Slots.Where(s=>!except.Contains((s.Container,s.Slot))).SequenceEqual(b.Slots.Where(s=>!except.Contains((s.Container,s.Slot))));
 static bool OnlySplitChanged(Live a,Live b,StockSlot old,StockSlot added)=>a.Player.Slots.SequenceEqual(b.Player.Slots)&&SameExcept(a.Retainer,b.Retainer,(old.Container,old.Slot),(added.Container,added.Slot));
 static bool OnlyMoveChanged(Live a,Live b,StockSlot source,StockSlot target)=>SameExcept(a.Player,b.Player,(target.Container,target.Slot))&&SameExcept(a.Retainer,b.Retainer,(source.Container,source.Slot));
 void Log(Pick p,string action,int observed,string status){Receipts.Add(new(Now,action,p.Key.ItemId,p.Key.Hq,p.Quantity,observed,status));if(Receipts.Count>300)Receipts.RemoveAt(0);JournalChanged?.Invoke();}
 void Finish(string status){Running=false;queue.Clear();Phase="idle";Status=status;before=null;current=null;try{JournalChanged?.Invoke();}catch{Status+="; cannot save journal";}}
}
