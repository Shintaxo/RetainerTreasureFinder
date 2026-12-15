namespace RetainerTreasureFinder;
public enum BellStage { Transition,List,Menu,Inventory,Talk }
public sealed record BellView(ulong Character,ulong[] Roster,ulong Active,BellStage Stage,nint Token,long Epoch=0,bool DialogueOwned=false,bool DialogueReady=false,TalkContext Context=TalkContext.Greeting,bool RetainerDataReady=true) {
 public static BellView Unavailable(ulong character)=>new(character,[],0,BellStage.Transition,0,RetainerDataReady:false);
}
public interface IBellBridge {
 BellView Observe(); void Select(BellView expected,ulong owner);void OpenInventory(BellView expected);void CloseInventory(BellView expected);void LeaveRetainer(BellView expected);void AdvanceTalk(BellView expected);
}
// All UI requests are one-shot. A timeout ends the run without navigation cleanup or retry.
public sealed class BellController(IBellBridge nav,IGameBridge game,TransferController transfers,Configuration config,Action<Live> remember,Func<DateTimeOffset>? clock=null) {
 DateTimeOffset Now=>clock?.Invoke()??DateTimeOffset.UtcNow;
 BellView? origin;WithdrawalPlan? plan;ulong[] owners=[];int index;bool dry,stopping;DateTimeOffset deadline,stableSince;string fingerprint="",haltReason="";nint openedInventory;long inventoryEpoch;bool talkAdvanced;nint talkToken;long talkEpoch;
 public string LastFailureStatus{get;private set;}="";
 public bool Running{get;private set;}public string Phase{get;private set;}="idle";public string Status{get;private set;}="";public int Completed{get;private set;}public int Total=>owners.Length;
 public bool StartScan(bool paused)=>Start(null,true,paused);
 public bool StartPlan(WithdrawalPlan approved,bool dryRun,bool paused)=>Start(approved,dryRun,paused);
 bool Start(WithdrawalPlan? approved,bool dryRun,bool paused){
 if(Running||transfers.Running)return false;
 try{if(!paused)throw new InvalidOperationException("Andere Inventar-Automationen zuerst pausieren");if(game.IsCollision(out var reason))throw new InvalidOperationException(reason);
 var v=nav.Observe();if(!v.RetainerDataReady||v.Stage!=BellStage.List||v.Character==0||v.Roster.Length==0||v.Roster.Any(x=>x==0)||v.Roster.Distinct().Count()!=v.Roster.Length)throw new InvalidOperationException("Summoning Bell: Retainerliste öffnen");
 approved?.Validate(config,Now);if(approved!=null&&(approved.Character!=v.Character||approved.Owners.Any(o=>!v.Roster.Contains(o.Owner))))throw new InvalidOperationException("Plan gehört nicht zu dieser Retainerliste");
 if(approved!=null){var bags=Analysis.Unique(config.Snapshots,v.Character).Single(s=>s.Owner==v.Character);if(bags.Slots.Count(s=>s.ItemId==0)<approved.Owners.Sum(o=>o.Picks.Length))throw new InvalidOperationException("Gesamtplan benötigt einen freien Spielerplatz pro Teilstack");}
 origin=v with{Roster=v.Roster.ToArray()};plan=approved==null?null:approved with{Owners=approved.Owners.Select(o=>o with{Picks=o.Picks.ToArray()}).ToArray()};owners=approved==null?v.Roster.ToArray():approved.Owners.Select(o=>o.Owner).ToArray();index=0;Completed=0;openedInventory=0;haltReason="";dry=dryRun;stopping=false;Running=true;Enter("select");return true;
 }catch(Exception ex){Finish("Abgelehnt: "+ex.Message);return false;}}
 void Enter(string phase){talkAdvanced=false;talkToken=0;Phase=phase;deadline=Now.AddSeconds(20);var label=phase switch{"select"=>"Retainer öffnen","menu"=>"Menü abwarten","capture"=>"Bestand lesen","transfer"=>"Items entnehmen","exit"=>"Inventar schließen","return"=>"Zur Retainerliste",_=>phase};Status=$"{(plan==null?"Einlesen":"Entnahme")}: {Completed}/{Total} Retainer · {label}";}
 public void Stop(){if(!Running)return;stopping=true;transfers.Stop();if(!transfers.Running)Finish("Gestoppt; keine weiteren Menüaktionen");}
 public void Tick(){if(!Running)return;try{
 if(stopping){if(transfers.Running)transfers.Tick();else Finish(haltReason==""?"Gestoppt; laufenden Vorgang abgeglichen":haltReason+"; laufenden Vorgang abgeglichen");return;}
 var v=nav.Observe();if(origin==null||v.Character!=origin.Character)throw new InvalidOperationException("Charakter/Retainerliste geändert");
 if(game.IsCollision(out var reason))throw new InvalidOperationException(reason);
 if(Now>=deadline)throw new TimeoutException("Menü/Aktionsausgang unklar; keine Wiederholung");
 if(!v.RetainerDataReady){
 if(Phase!="return"||v.Stage!=BellStage.Transition||v.Token!=0||v.Active!=0||v.Roster.Length!=0)throw new InvalidOperationException("Retainerdaten nicht bereit");
 Status="Zur Retainerliste — warte auf frische Retainerdaten";return;
 }
 if(!v.Roster.SequenceEqual(origin.Roster))throw new InvalidOperationException("Charakter/Retainerliste geändert");
 ulong owner=owners[index];
 if(v.Stage==BellStage.Menu||v.Stage==BellStage.Inventory){if(v.Active!=owner)throw new InvalidOperationException("Unerwarteter Retainer geöffnet");}
 switch(Phase){
 case "select":if(v.Stage!=BellStage.List)throw new InvalidOperationException("Retainerliste nicht mehr geöffnet");nav.Select(v,owner);Enter("menu");break;
 case "menu":if(v.Stage==BellStage.Talk){HandleTalk(v,owner);break;}if(v.Stage==BellStage.Menu){nav.OpenInventory(v);openedInventory=0;fingerprint="";Enter("capture");}else if(v.Stage!=BellStage.Transition&&v.Stage!=BellStage.List)throw new InvalidOperationException("Unerwartetes Menü");break;
 case "capture":
 if(v.Stage==BellStage.Inventory){if(openedInventory==0){openedInventory=v.Token;inventoryEpoch=v.Epoch;}else if(openedInventory!=v.Token||inventoryEpoch!=v.Epoch)throw new InvalidOperationException("Inventar-UI ersetzt");Live live;try{live=game.Read();}catch(InvalidOperationException){break;}
 if(live.Player.Character!=origin.Character||live.Retainer.Owner!=owner)throw new InvalidOperationException("Bestandsidentität geändert");
 if(live.Player.Slots.Count!=140||live.Retainer.Slots.Count!=175)throw new InvalidOperationException("Bestand unvollständig");
 string f=string.Join(';',live.Player.Slots.Concat(live.Retainer.Slots).Select(s=>$"{s.Container}:{s.Slot}:{s.ItemId}:{s.Hq}:{s.Quantity}:{s.Eligible}"));
 if(f!=fingerprint){fingerprint=f;stableSince=Now;break;}if(Now-stableSince<TimeSpan.FromSeconds(2))break;
 remember(live);
 if(plan==null){nav.CloseInventory(v);Enter("exit");break;}
 var remaining=plan with{Owners=plan.Owners.Skip(index).ToArray()};remaining.Validate(config,Now);
 foreach(var g in plan.Owners.SelectMany(o=>o.Picks).GroupBy(p=>p.Key.ItemId))if(g.Sum(p=>(long)p.Quantity)>Analysis.Available(config.Snapshots,plan.Character,g.Key,config,Now))throw new InvalidOperationException("Gesamtreservebudget während Lauf geändert");
 var picks=plan.Owners[index].Picks;
 if(!transfers.Start(picks,true,dry,origin.Character,owner))throw new InvalidOperationException(transfers.Status);
 if(dry){nav.CloseInventory(v);Enter("exit");}else Enter("transfer");
 }else if(openedInventory!=0||v.Stage!=BellStage.Transition&&v.Stage!=BellStage.Menu)throw new InvalidOperationException("Inventar unerwartet geschlossen");break;
 case "transfer":if(v.Stage!=BellStage.Inventory||v.Token!=openedInventory||v.Epoch!=inventoryEpoch)throw new InvalidOperationException("Inventar während Entnahme geschlossen");transfers.Tick();if(!transfers.Running){if(transfers.Status!="Entnahme abgeschlossen")throw new InvalidOperationException(transfers.Status);nav.CloseInventory(v);Enter("exit");}else deadline=Now.AddSeconds(20);break;
 case "exit":if(v.Stage==BellStage.Menu){nav.LeaveRetainer(v);Enter("return");}else if(v.Stage!=BellStage.Inventory&&v.Stage!=BellStage.Transition)throw new InvalidOperationException("Unerwarteter Rückweg");break;
 case "return":if(v.Stage==BellStage.Talk){HandleTalk(v,owner);break;}if(v.Stage==BellStage.List){Completed++;index++;if(index==owners.Length)Finish(plan==null?"Alle Retainer erfasst":dry?"Gesamt-Dry-run bestanden":"Entnahmeliste abgeschlossen");else Enter("select");}else if(v.Stage!=BellStage.Menu&&v.Stage!=BellStage.Transition)throw new InvalidOperationException("Rückkehr zur Liste unterbrochen");break;
 }
 }catch(Exception ex){transfers.Stop();haltReason="Abbruch: "+ex.Message;if(transfers.Running){stopping=true;Phase="reconcile";Status=haltReason+"; nur laufenden Vorgang abgleichen";}else Finish(haltReason);}}
 void HandleTalk(BellView v,ulong owner){
 if(v.Active!=owner)throw new InvalidOperationException("Gespräch gehört nicht zum gewählten Retainer");
 if(talkAdvanced){if(talkToken!=v.Token||talkEpoch!=v.Epoch)throw new InvalidOperationException("Gespräch ersetzt; kein erneuter Aufruf");return;}
 var expectedContext=Phase=="return"?TalkContext.Farewell:TalkContext.Greeting;
 if(v.Context!=expectedContext){Status="Gespräch prüfen — Kontext passt nicht zum Ablaufschritt";return;}
 if(!v.DialogueOwned){Status="Gespräch prüfen — warte auf eindeutigen Sprecher und vollständige Dialogdaten";return;}
 if(!v.DialogueReady)return;talkAdvanced=true;talkToken=v.Token;talkEpoch=v.Epoch;nav.AdvanceTalk(v);
 }
 void Finish(string status){if(status.StartsWith("Abbruch:",StringComparison.Ordinal))LastFailureStatus=status;Running=false;Phase="idle";Status=status;}
}
