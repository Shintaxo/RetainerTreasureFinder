namespace RetainerTreasureFinder;
public enum BellStage { Transition,List,Menu,Inventory,Talk }
public sealed record BellView(ulong Character,ulong[] Roster,ulong Active,BellStage Stage,nint Token,long Epoch=0,bool DialogueOwned=false,bool DialogueReady=false,TalkContext Context=TalkContext.Greeting,bool RetainerDataReady=true) {
 public static BellView Unavailable(ulong character)=>new(character,[],0,BellStage.Transition,0,RetainerDataReady:false);
}
public interface IBellBridge {
 BellView Observe(); BellView ObserveWithdrawal()=>Observe(); void Select(BellView expected,ulong owner);void OpenInventory(BellView expected);void CloseInventory(BellView expected);void LeaveRetainer(BellView expected);void AdvanceTalk(BellView expected);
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
 try{if(!paused)throw new InvalidOperationException("Pause other inventory automation first");if(game.IsCollision(out var reason))throw new InvalidOperationException(reason);
 var v=nav.Observe();if(!v.RetainerDataReady||v.Stage!=BellStage.List||v.Character==0||v.Roster.Length==0||v.Roster.Any(x=>x==0)||v.Roster.Distinct().Count()!=v.Roster.Length)throw new InvalidOperationException("Summoning Bell: open the retainer list");
 approved?.Validate(config,Now);if(approved!=null&&(approved.Character!=v.Character||approved.Owners.Any(o=>!v.Roster.Contains(o.Owner))))throw new InvalidOperationException("Plan does not match this retainer list");
 if(approved!=null){var bags=Analysis.Unique(config.Snapshots,v.Character).Single(s=>s.Owner==v.Character);if(bags.Slots.Count(s=>s.ItemId==0)<approved.Owners.Sum(o=>o.Picks.Length))throw new InvalidOperationException("Plan needs one empty bag slot per stack");}
 origin=v with{Roster=v.Roster.ToArray()};plan=approved==null?null:approved with{Owners=approved.Owners.Select(o=>o with{Picks=o.Picks.ToArray()}).ToArray()};owners=approved==null?v.Roster.ToArray():approved.Owners.Select(o=>o.Owner).ToArray();index=0;Completed=0;openedInventory=0;haltReason="";dry=dryRun;stopping=false;Running=true;Enter("select");return true;
 }catch(Exception ex){Finish("Rejected: "+ex.Message);return false;}}
 void Enter(string phase){talkAdvanced=false;talkToken=0;Phase=phase;deadline=Now.AddSeconds(20);var label=phase switch{"select"=>"Open retainer","menu"=>"Wait for menu","capture"=>"Read inventory","transfer"=>"Withdraw items","exit"=>"Close inventory","return"=>"Return to retainer list",_=>phase};Status=$"{(plan==null?"Scanning":"Withdrawal")}: {Completed}/{Total} retainers · {label}";}
 public void Stop(){if(!Running)return;stopping=true;transfers.Stop();if(!transfers.Running)Finish("Stopped; no further menu actions");}
 public void Tick(){if(!Running)return;try{
 if(stopping){if(transfers.Running)transfers.Tick();else Finish(haltReason==""?"Stopped; pending request reconciled":haltReason+"; pending request reconciled");return;}
 var v=Phase=="transfer"?nav.ObserveWithdrawal():nav.Observe();if(origin==null||v.Character!=origin.Character)throw new InvalidOperationException("Character/retainer list changed");
 if(game.IsCollision(out var reason))throw new InvalidOperationException(reason);
 if(Now>=deadline)throw new TimeoutException("Menu/action outcome unclear; no retry");
 if(!v.RetainerDataReady){
 if(Phase!="return"||v.Stage!=BellStage.Transition||v.Token!=0||v.Active!=0||v.Roster.Length!=0)throw new InvalidOperationException("Retainer data not ready");
 Status="Returning to list — waiting for fresh retainer data";return;
 }
 if(!v.Roster.SequenceEqual(origin.Roster))throw new InvalidOperationException("Character/retainer list changed");
 ulong owner=owners[index];
 if(v.Stage==BellStage.Menu||v.Stage==BellStage.Inventory){if(v.Active!=owner)throw new InvalidOperationException("Unexpected retainer opened");}
 switch(Phase){
 case "select":if(v.Stage!=BellStage.List)throw new InvalidOperationException("Retainer list no longer open");nav.Select(v,owner);Enter("menu");break;
 case "menu":if(v.Stage==BellStage.Talk){HandleTalk(v,owner);break;}if(v.Stage==BellStage.Menu){nav.OpenInventory(v);openedInventory=0;fingerprint="";Enter("capture");}else if(v.Stage!=BellStage.Transition&&v.Stage!=BellStage.List)throw new InvalidOperationException("Unexpected menu");break;
 case "capture":
 if(v.Stage==BellStage.Inventory){if(openedInventory==0){openedInventory=v.Token;inventoryEpoch=v.Epoch;}else if(openedInventory!=v.Token||inventoryEpoch!=v.Epoch)throw new InvalidOperationException("Inventory UI replaced");Live live;try{live=game.Read();}catch(InvalidOperationException){break;}
 if(live.Player.Character!=origin.Character||live.Retainer.Owner!=owner)throw new InvalidOperationException("Inventory identity changed");
 if(live.Player.Slots.Count!=140||live.Retainer.Slots.Count!=175)throw new InvalidOperationException("Inventory incomplete");
 string f=string.Join(';',live.Player.Slots.Concat(live.Retainer.Slots).Select(s=>$"{s.Container}:{s.Slot}:{s.ItemId}:{s.Hq}:{s.Quantity}:{s.Eligible}"));
 if(f!=fingerprint){fingerprint=f;stableSince=Now;break;}if(Now-stableSince<TimeSpan.FromSeconds(2))break;
 remember(live);
 if(plan==null){nav.CloseInventory(v);Enter("exit");break;}
 var remaining=plan with{Owners=plan.Owners.Skip(index).ToArray()};remaining.Validate(config,Now);
 foreach(var g in plan.Owners.SelectMany(o=>o.Picks).GroupBy(p=>p.Key.ItemId))if(g.Sum(p=>(long)p.Quantity)>Analysis.Available(config.Snapshots,plan.Character,g.Key,config,Now))throw new InvalidOperationException("Protected amount changed during run");
 var picks=plan.Owners[index].Picks;
 if(!transfers.Start(picks,true,dry,origin.Character,owner))throw new InvalidOperationException(transfers.Status);
 if(dry){nav.CloseInventory(v);Enter("exit");}else Enter("transfer");
 }else if(openedInventory!=0||v.Stage!=BellStage.Transition&&v.Stage!=BellStage.Menu)throw new InvalidOperationException("Inventory closed unexpectedly");break;
 case "transfer":if(v.Stage!=BellStage.Inventory||v.Token!=openedInventory||v.Epoch!=inventoryEpoch)throw new InvalidOperationException("Inventory closed during withdrawal");transfers.Tick();if(!transfers.Running){if(transfers.Status!="Withdrawal complete")throw new InvalidOperationException(transfers.Status);nav.CloseInventory(nav.Observe());Enter("exit");}else deadline=Now.AddSeconds(20);break;
 case "exit":if(v.Stage==BellStage.Menu){nav.LeaveRetainer(v);Enter("return");}else if(v.Stage!=BellStage.Inventory&&v.Stage!=BellStage.Transition)throw new InvalidOperationException("Unexpected return navigation");break;
 case "return":if(v.Stage==BellStage.Talk){HandleTalk(v,owner);break;}if(v.Stage==BellStage.List){Completed++;index++;if(index==owners.Length)Finish(plan==null?"All retainers scanned":dry?"Simulation passed":"Withdrawal list complete");else Enter("select");}else if(v.Stage!=BellStage.Menu&&v.Stage!=BellStage.Transition)throw new InvalidOperationException("Return to list interrupted");break;
 }
 }catch(Exception ex){transfers.Stop();haltReason="Aborted: "+ex.Message;if(transfers.Running){stopping=true;Phase="reconcile";Status=haltReason+"; reconcile pending request only";}else Finish(haltReason);}}
 void HandleTalk(BellView v,ulong owner){
 if(v.Active!=owner)throw new InvalidOperationException("Dialogue belongs to another retainer");
 if(talkAdvanced){if(talkToken!=v.Token||talkEpoch!=v.Epoch)throw new InvalidOperationException("Dialogue replaced; no retry");return;}
 var expectedContext=Phase=="return"?TalkContext.Farewell:TalkContext.Greeting;
 if(v.Context!=expectedContext){Status="Dialogue does not match this step";return;}
 if(!v.DialogueOwned){Status="Waiting for confirmed speaker and complete dialogue";return;}
 if(!v.DialogueReady)return;talkAdvanced=true;talkToken=v.Token;talkEpoch=v.Epoch;nav.AdvanceTalk(v);
 }
 void Finish(string status){if(status.StartsWith("Aborted:",StringComparison.Ordinal))LastFailureStatus=status;Running=false;Phase="idle";Status=status;}
}
