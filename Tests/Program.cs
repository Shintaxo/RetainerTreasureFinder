using System.Net;
using System.Text;
using RetainerTreasureFinder;
var now=DateTimeOffset.UtcNow;int passed=0;
void Check(bool ok,string name){if(!ok)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);passed++;}
StockSlot Slot(int c,int s,uint id=10,bool hq=false,int q=20,bool eligible=true)=>new(c,s,id,hq,q,eligible,999,id==0?"":"Test material");
StockSnapshot Snap(ulong owner,params StockSlot[] rows)=>new(1,owner,"Fixture",now,rows.ToList());
var cfg=new Configuration{MinimumUnit=1,MinimumTotal=1,MaximumQuantity=999};
var bags=Snap(1,Slot(0,0,10,false,10),Slot(0,1,0,false,0,false),Slot(0,2,0,false,0,false));
var ret=Snap(2,Slot(10000,0),Slot(10000,1,10,true,30),Slot(10000,2,0,false,0,false));
var ret2=Snap(3,Slot(10000,0,10,false,40));
cfg.Snapshots=[bags,ret,ret2];cfg.Reserves[10]=80;
Check(Analysis.Available(cfg.Snapshots,1,10,cfg,now)==20,"Reserve pools NQ/HQ, bags and multiple retainers");
Check(Analysis.Available(cfg.Snapshots.Append(ret),1,10,cfg,now)==20,"Duplicate owner snapshot not double counted");
Check(Analysis.Available(cfg.Snapshots.Append(Snap(9) with {Updated=DateTimeOffset.MinValue}),1,10,cfg,now)==0,"Unknown owner blocks recommendations");
Check(Analysis.Available([bags,ret with{Updated=now.AddHours(-2)}],1,10,cfg,now)==0,"Stale inventory blocks withdrawal");
Check(!Analysis.Fresh(ret with{Slots=[ret.Slots[0],ret.Slots[0]]},now,30),"Duplicate physical slot invalid");
Check(!Analysis.Fresh(ret with{Slots=[Slot(10000,0,10,false,-1)]},now,30),"Negative stock rejected");
cfg.Blacklist.Add(10);Check(Analysis.Available(cfg.Snapshots,1,10,cfg,now)==0,"Blacklist excludes base item both qualities");cfg.Blacklist.Clear();
Check(Analysis.ValidatePick(new(10000,0,new(10,true),1,20,"x"),ret,bags,cfg.Snapshots,cfg,now)!="","HQ mismatch cannot execute");
Check(Analysis.ValidatePick(new(10000,0,new(10,false),1,19,"x"),ret,bags,cfg.Snapshots,cfg,now)!="","Changed quantity between preview and execution rejected");
Check(Analysis.ValidatePick(new(10000,0,new(10,false),1,20,"x"),ret with{Slots=[Slot(10000,0,10,false,20,false)]},bags,cfg.Snapshots,cfg,now)!="","Bound/unmarketable excluded");
var sales=Enumerable.Range(0,30).Select(i=>new Sale(false,100+i%3,20,now.AddHours(-i))).Append(new Sale(false,999999999,9999,now)).Concat(Enumerable.Range(0,5).Select(i=>new Sale(true,200,10,now.AddHours(-i)))).ToList();
var m=new Market(21,10,now,now,sales,[new(false,99,1)],false);
var e=Analysis.Evaluate(new(10,false),m,cfg,now);
Check(e.Unit<=95&&e.Unit>=90,"Extreme outlier cannot inflate robust price, listings cap and tax explicit");
Check(e.Sellable<100,"Demand limits large holdings");
Check(Analysis.Evaluate(new(10,true),m,cfg,now).Unit==190,"NQ/HQ prices separated");
Check(Analysis.Evaluate(new(10,false),m with{Uploaded=null},cfg,now).Sellable==0,"Unknown source upload not replaced with now");
Check(Analysis.Evaluate(new(10,false),m with{Uploaded=now.AddDays(-3)},cfg,now).Sellable==0,"Old market data excluded");
Check(Analysis.Evaluate(new(10,false),m with{Sales=[new(false,100,1,now)]},cfg,now).Sellable==0,"Insufficient sample excluded");
Check(Analysis.Evaluate(new(10,false),m with{Sales=Enumerable.Range(0,3).Select(i=>new Sale(false,100,1,now.AddHours(-i))).ToList()},cfg,now).Sellable==0,"Low volume does not value entire stock");
Check(Analysis.Evaluate(new(10,false),m with{Sales=sales.Select(s=>s with{Time=now.AddDays(-5)}).ToList()},cfg,now).Sellable==0,"Old actual sales rejected despite new upload");
Check(Analysis.Evaluate(new(10,false),m with{Fetched=now.AddDays(1)},cfg,now).Sellable==0,"Future fetched-at rejected");
var fake=new Fake(new(bags,ret,[2,3]));
void Remember(Live l){cfg.Snapshots.RemoveAll(s=>s.Owner==1||s.Owner==2);cfg.Snapshots.Add(l.Player);cfg.Snapshots.Add(l.Retainer);}
TransferController Controller()=>new(fake,cfg,Remember,()=>now);
var pick=new Pick(10000,0,new(10,false),20,20,"Test");var t=Controller();
Check(!t.Start([pick],false,false,1,2),"Confirmation mandatory");
Check(t.Start([pick],true,true,1,2)&&fake.Moves==0&&fake.Splits==0,"Dry-run emits no moves or splits");
Check(t.Start([pick],true,false,1,2)&&!t.Start([pick],true,false,1,2),"Repeated clicks do not start a second execution");t.Tick();fake.CompleteMove();t.Tick();now=now.AddSeconds(1);t.Tick();t.Tick();
Check(!t.Running&&fake.Moves==1&&t.Receipts.Last().Observed==20,"Whole stack verified by source and destination");
fake.Reset(new(bags,ret,[2,3]));Remember(fake.Live);t=Controller();t.Start([pick],true,false,1,2);t.Tick();fake.CompleteMove();t.Tick();
now=now.AddMilliseconds(999);t.Tick();Check(t.Running&&t.Receipts.All(r=>r.Observed==0),"Transient inventory change is not confirmed within one second");
fake.Live=new(bags,ret,[2,3]);now=now.AddMilliseconds(1);t.Tick();Check(!t.Running&&fake.Moves==1&&t.Receipts.All(r=>r.Observed==0),"Rollback during verification aborts without retry");
fake.Reset(new(bags,ret,[2,3]));Remember(fake.Live);t=Controller();var part=pick with{Quantity=5};Check(t.Start([part],true,false,1,2),"Partial quantity plan accepted");t.Tick();Check(fake.Splits==1&&fake.Moves==0,"Partial plan splits before movement");fake.CompleteSplit();t.Tick();fake.CompleteMove();t.Tick();now=now.AddSeconds(1);t.Tick();t.Tick();Check(t.Receipts.Last().Observed==5,"Partial quantity verifies exact split and exact destination");
fake.Reset(new(bags,ret,[2,3]));Remember(fake.Live);t=Controller();t.Start([pick],true,false,1,2);t.Tick();t.Stop();fake.CompleteMove();t.Tick();now=now.AddSeconds(1);t.Tick();t.Tick();Check(fake.Moves==1&&!t.Running&&t.Receipts.Last().Observed==20,"Stop observes in-flight completion without further movements");
fake.Reset(new(bags,ret,[2,3]));Remember(fake.Live);t=Controller();t.Start([part],true,false,1,2);t.Tick();t.Stop();fake.CompleteSplit();t.Tick();Check(fake.Moves==0&&!t.Running,"Stop after split leaves item with retainer");
fake.Reset(new(bags,ret,[2,3]));Remember(fake.Live);t=Controller();t.Start([pick],true,false,1,2);t.Tick();now=now.AddSeconds(9);t.Tick();Check(!t.Running&&fake.Moves==1&&t.Status.Contains("unknown"),"Unknown outcome times out without retry");
now=DateTimeOffset.UtcNow;
fake.Reset(new(bags,ret,[2,3]));Remember(fake.Live);t=Controller();t.Start([pick],true,false,1,2);fake.Live=fake.Live with{Retainer=ret with{Owner=3}};t.Tick();Check(!t.Running&&fake.Moves==0,"Retainer changed before movement aborts");
fake.Reset(new(bags,ret,[2,3]));Remember(fake.Live);t=Controller();t.Start([pick],true,false,1,2);fake.Collision=true;t.Tick();Check(!t.Running&&fake.Moves==0,"Colliding automation aborts");
fake.Reset(new(bags,ret,[2,3]));Remember(fake.Live);t=Controller();t.Start([pick],true,false,1,2);fake.ThrowRead=true;t.Tick();Check(!t.Running&&fake.Moves==0,"Closed UI fails closed");
fake.Reset(new(bags,ret,[2,3]));Remember(fake.Live);t=Controller();t.Start([pick],true,false,1,2);t.Tick();fake.CompleteMove(5);t.Tick();Check(!t.Running&&fake.Moves==1&&t.Receipts.Last().Observed==5,"Unexpected partial transfer records observed amount and stops");
fake.Reset(new(bags with{Slots=Enumerable.Range(0,140).Select(i=>Slot(i/35,i%35)).ToList()},ret,[2,3]));Remember(fake.Live);t=Controller();Check(!t.Start([pick],true,false,1,2)&&fake.Moves==0,"Full inventory rejects plan");
fake.Reset(new(bags,ret,[2,3]));Remember(fake.Live);t=Controller();Check(!t.Start([pick,pick],true,false,1,2),"Duplicate slot rejected at confirmation");
fake.Reset(new(bags,ret,[2,3]));Remember(fake.Live);t=Controller();Check(!t.Start([pick],true,false,1,99)&&fake.Moves==0,"Confirmation bound to exact previewed retainer");
fake.Reset(new(bags,ret,[2,3]));Remember(fake.Live);t=Controller();Check(!t.Start([pick],true,false,9,2),"Confirmation bound to exact previewed character");
fake.Reset(new(bags,ret,[2,3]));Remember(fake.Live);t=Controller();t.Start([pick],true,false,1,2);fake.Live=fake.Live with{Retainer=ret with{Slots=[Slot(10000,0,11,false,20),ret.Slots[1],ret.Slots[2]]}};t.Tick();Check(!t.Running&&fake.Moves==0,"Slot item changed after confirmation cannot move");
fake.Reset(new(bags,ret,[2,3]));Remember(fake.Live);t=Controller();t.Start([pick],true,false,1,2);cfg.Reserves[10]=1000;t.Tick();Check(!t.Running&&fake.Moves==0,"Fresh reserve changes enforced before native request");cfg.Reserves[10]=80;
fake.Reset(new(bags,ret,[2,3]));Remember(fake.Live);t=Controller();t.JournalChanged+=()=>throw new IOException("Journal disk full");t.Start([pick],true,false,1,2);t.Tick();Check(!t.Running&&fake.Moves==0,"Unpersistable action intent blocks native movement");
Check(Enumerable.Range(0,4).All(i=>InventoryLayout.ValidContainer(i,35,true,true))&&Enumerable.Range(10000,7).All(i=>InventoryLayout.ValidContainer(i,25,true,true)),"Verified 140 player and 175 retainer slot layout");
Check(!InventoryLayout.ValidContainer(10000,35,true,true)&&!InventoryLayout.ValidContainer(10000,25,false,true)&&!InventoryLayout.ValidContainer(12002,25,true,true)&&!InventoryLayout.ValidContainer(0,35,true,false),"Wrong-sized, unloaded, missing and forbidden containers fail closed");
fake.Reset(new(bags,ret,[2,3]));Remember(fake.Live);t=Controller();Check(!t.Start([pick with{Quantity=10},new(10000,1,new(10,true),15,30,"HQ")],true,false,1,2),"NQ and HQ picks share one reserve budget");
fake.Reset(new(bags,ret,[2,3]));Remember(fake.Live);t=Controller();t.Start([pick with{Quantity=10},new(10000,1,new(10,true),10,30,"HQ")],true,false,1,2);t.Tick();fake.CompleteSplit();t.Tick();fake.CompleteMove();t.Tick();now=now.AddSeconds(1);t.Tick();cfg.Reserves[10]=85;t.Tick();Check(!t.Running&&fake.Moves==1,"Spent budget plus new reserve stops later queued quality");cfg.Reserves[10]=80;
fake.Reset(new(bags,ret,[2,3]));Remember(fake.Live);t=Controller();t.Start([pick],true,false,1,2);t.Tick();fake.CompleteMove();fake.Live=fake.Live with{Player=fake.Live.Player with{Slots=fake.Live.Player.Slots.Select(s=>s.Slot==0?s with{Quantity=s.Quantity+1}:s).ToList()}};t.Tick();Check(!t.Running&&fake.Moves==1,"Unrelated inventory mutation prevents clean acknowledgement");
// Synthetic shape of reported coverage: player + one captured retainer + three unknown owners.
var unknownOwners=Enumerable.Range(4,3).Select(i=>Snap((ulong)i) with{Updated=DateTimeOffset.MinValue}).ToList();
var reportedShape=new[]{bags,ret}.Concat(unknownOwners).ToList();
var coverage=InventoryCoverage.Assess(reportedShape,1,cfg,now);
Check(coverage.KnownRetainers==4&&coverage.FreshRetainers==1&&coverage.UnknownRetainers==3&&!coverage.Ready&&coverage.BlockingReason.Contains("3 of 4"),"Reported one-of-four capture explains three unknown retainers explicitly");
Check(Analysis.Candidates(reportedShape,1,21,new(){{10,m}},cfg,now).Count==0,"Unknown-owner coverage blocks recommendations even when market data exists");
Check(!Analysis.Fresh(Snap(8),now,30),"Empty snapshot is unknown, never fresh authority");
coverage=InventoryCoverage.Assess([bags,ret,ret with{Owner=2,Updated=now.AddMinutes(-1)}],1,cfg,now);
Check(coverage.KnownRetainers==1&&coverage.FreshRetainers==1&&coverage.Ready,"Coverage deduplicates retainer owners consistently with reserve math");
coverage=InventoryCoverage.Assess([bags,ret,ret2 with{Updated=now.AddHours(-2)}],1,cfg,now);
Check(coverage.UnknownRetainers==0&&coverage.StaleRetainers==1&&!coverage.Ready&&coverage.BlockingReason.Contains("outdated"),"Coverage distinguishes stale from unopened retainer");
coverage=InventoryCoverage.Assess([ret],1,cfg,now);Check(!coverage.PlayerFresh&&!coverage.Ready&&coverage.BlockingReason.Contains("Player inventory"),"Coverage explains missing player inventory");
coverage=InventoryCoverage.Assess([bags],1,cfg,now);Check(coverage.KnownRetainers==0&&!coverage.Ready,"No retainer is not reported as full coverage");
var capture=new CaptureProgress();capture.Block("Dialog/context menu open");capture.Stabilizing();capture.Ready();
Check(capture.Phase=="ready"&&!capture.Message.Contains("Dialog"),"Successful capture clears obsolete dialog error");
capture.Block("Retainerfenster geschlossen");Check(capture.Phase=="blocked"&&capture.Message.Contains("geschlossen"),"Closed UI retains current capture blocker");
fake.Reset(new(bags,ret,[2,3]));Remember(fake.Live);t=Controller();var initialStatus=t.Status;t.Stop();t.Stop();
Check(!t.Running&&t.Phase=="idle"&&t.Status==initialStatus&&fake.Moves==0&&fake.Splits==0,"Repeated idle Stop never claims pending native action");
t.Start([pick],true,true,1,2);var dryStatus=t.Status;t.Stop();Check(t.Status==dryStatus,"Idle Stop preserves completed dry-run result");
t.Start([pick],true,false,1,2);t.Tick();now=now.AddSeconds(9);t.Tick();var unknownStatus=t.Status;t.Stop();
Check(t.Status==unknownStatus&&t.Status.Contains("unknown")&&fake.Moves==1,"Idle Stop preserves unknown-outcome warning and never retries");now=DateTimeOffset.UtcNow;
var handler=new MockHttp();using(var api=new UniversalisClient(handler)){
 var data=await api.Fetch(21,[10],CancellationToken.None);Check(data[10].Sales[0].Hq&&data[10].Uploaded.HasValue,"API single shape, HQ history and milliseconds upload parsed");
 await api.Fetch(21,[10],CancellationToken.None);Check(handler.Count==2,"API cache suppresses duplicate requests");}
using(var doc=System.Text.Json.JsonDocument.Parse("{\"items\":{\"10\":{\"itemID\":10}}}")){Check(UniversalisClient.Item(doc.RootElement,10).GetProperty("itemID").GetInt32()==10&&UniversalisClient.Item(doc.RootElement,11).ValueKind==System.Text.Json.JsonValueKind.Undefined,"Multi response and unresolved IDs normalized");}
using(var doc=System.Text.Json.JsonDocument.Parse("{\"items\":{\"10\":{\"itemID\":11,\"worldID\":21}}}")){Check(UniversalisClient.Item(doc.RootElement,10).ValueKind==System.Text.Json.JsonValueKind.Undefined,"Contradictory embedded item ID rejected");}
using(var doc=System.Text.Json.JsonDocument.Parse("[]")){Check(UniversalisClient.Item(doc.RootElement,10).ValueKind==System.Text.Json.JsonValueKind.Undefined,"Malformed root safely ignored");}
var wrongWorld=new MockHttp{History="{\"itemID\":10,\"worldID\":22,\"entries\":[]}"};using(var api=new UniversalisClient(wrongWorld)){Check((await api.Fetch(21,[10],CancellationToken.None)).Count==0,"History from wrong world cannot enter valuation");}
var malformed=new MockHttp{History="{\"itemID\":10,\"worldID\":21,\"entries\":{}}"};using(var api=new UniversalisClient(malformed)){Check((await api.Fetch(21,[10],CancellationToken.None)).Count==0,"Object-valued history array safely rejected");}
var badPrice=new MockHttp{History="{\"itemID\":10,\"worldID\":21,\"entries\":[{\"hq\":false,\"pricePerUnit\":\"999999999\",\"quantity\":1,\"timestamp\":1797268000}]}"};using(var api=new UniversalisClient(badPrice)){Check((await api.Fetch(21,[10],CancellationToken.None))[10].Sales.Count==0,"String-valued price never silently parsed or trusted");}
var cancel=new MockHttp();using(var api=new UniversalisClient(cancel)){using var cs=new CancellationTokenSource();cs.Cancel();try{await api.Fetch(21,[10],cs.Token);Check(false,"API cancellation");}catch(OperationCanceledException){Check(cancel.Count==0,"Cancellation emits no request");}}
var batchHandler=new MockHttp();using(var api=new UniversalisClient(batchHandler)){await api.Fetch(21,Enumerable.Range(1,101).Select(x=>(uint)x),CancellationToken.None);Check(batchHandler.Count==4&&batchHandler.Urls.All(u=>u.AbsolutePath.Split('/').Last().Split(',').Length<=100),"101 IDs batched at100, bounded serialized current/history requests");}
var longRetry=new MockHttp{Fail=true,RetrySeconds=300};using(var api=new UniversalisClient(longRetry)){for(int i=0;i<2;i++)try{await api.Fetch(21,[10],CancellationToken.None);}catch(HttpRequestException){}Check(longRetry.Count==1,"Long Retry-After stops bounded run and prevents premature later retry");}
var failing=new MockHttp{Fail=true};using(var api=new UniversalisClient(failing)){try{await api.Fetch(21,[10],CancellationToken.None);Check(false,"API outage");}catch(HttpRequestException){Check(failing.Count==4,"API 429 respects bounded backoff and fails after 4 attempts");}}
// Production catalogue: no market gate, shared reserve selection, complete visible stock.
var catalogueCfg=new Configuration{MaximumQuantity=9999,MinimumUnit=999999,MinimumTotal=999999};
var catalogueNow=DateTimeOffset.UtcNow;
var cb=bags with{Updated=catalogueNow};var cr=ret with{Updated=catalogueNow};var cr2=ret2 with{Updated=catalogueNow};
catalogueCfg.Snapshots=[cb,cr,cr2];catalogueCfg.Reserves[10]=80;
var catalogue=InventoryCatalogue.Rows(catalogueCfg.Snapshots,1,21,new(),catalogueCfg,catalogueNow);
Check(catalogue.Count==3&&catalogue.All(r=>r.Estimate.Unit==0),"All owner/HQ rows visible without any market data or price threshold");
var priced=catalogue[0] with{Estimate=catalogue[0].Estimate with{Unit=123}};
var unpriced=catalogue[1];
var values=InventoryCatalogue.Values([priced,unpriced],new(){[(priced.Stock.Owner,priced.Key)]=2,[(unpriced.Stock.Owner,unpriced.Key)]=1});
Check(values==(priced.Total*123m,246m,true,true),"Gil totals use full stock and selected quantities separately and flag missing prices");

var budgets=InventoryCatalogue.Budgets(catalogueCfg.Snapshots,1,catalogueCfg,catalogueNow);
var selections=new Dictionary<(ulong,Key),int>();InventoryCatalogue.SelectAll(catalogue,budgets,selections);
Check(selections.Values.Sum()==20,"Select all shares reserve budget across owners and NQ/HQ");
var cataloguePlan=WithdrawalPlan.Create(catalogue,selections,catalogueCfg,1,catalogueNow);
Check(cataloguePlan.Owners.Sum(o=>o.Picks.Sum(p=>p.Quantity))==20,"Unknown-price inventory produces an exact confirmed plan");
selections.Clear();var lastRow=catalogue.Last();selections[(lastRow.Stock.Owner,lastRow.Key)]=InventoryCatalogue.Limit(lastRow,budgets,selections);
Check(selections.Values.Sum()==20,"Last retainer can receive full remaining budget without predetermined owner starvation");
selections[(catalogue.First().Stock.Owner,catalogue.First().Key)]=20;
try{WithdrawalPlan.Create(catalogue,selections,catalogueCfg,1,catalogueNow);Check(false,"Overallocated catalogue reserve");}catch(InvalidOperationException){Check(true,"Overallocated cross-owner selection rejected at plan creation");}
catalogueCfg.Blacklist.Add(10);catalogue=InventoryCatalogue.Rows(catalogueCfg.Snapshots,1,21,new(),catalogueCfg,catalogueNow);
Check(catalogue.Count==3&&catalogue.All(r=>r.Available==0),"Protected items remain visible but disabled");catalogueCfg.Blacklist.Clear();
catalogueCfg.Snapshots=[cb,cr with{Updated=catalogueNow.AddHours(-2)},cr2];catalogue=InventoryCatalogue.Rows(catalogueCfg.Snapshots,1,21,new(),catalogueCfg,catalogueNow);
Check(catalogue.Count==3&&catalogue.All(r=>r.Available==0),"Stale captured rows stay visible with no withdrawal authority");
var bound=cr with{Slots=[Slot(10000,0,15,false,12,false)]};catalogueCfg.Snapshots=[cb,bound];catalogue=InventoryCatalogue.Rows(catalogueCfg.Snapshots,1,21,new(),catalogueCfg,catalogueNow);
Check(catalogue.Count==1&&catalogue[0].Total==12&&catalogue[0].Available==0,"Ineligible item visible without becoming transferable");
var large=cr with{Slots=[Slot(10000,0,17,false,9999)]};catalogueCfg.Snapshots=[cb,large];catalogue=InventoryCatalogue.Rows(catalogueCfg.Snapshots,1,21,new(),catalogueCfg,catalogueNow);budgets=InventoryCatalogue.Budgets(catalogueCfg.Snapshots,1,catalogueCfg,catalogueNow);selections.Clear();InventoryCatalogue.SelectAll(catalogue,budgets,selections);
Check(WithdrawalPlan.Create(catalogue,selections,catalogueCfg,1,catalogueNow).Owners[0].Picks[0].Quantity==9999,"All shortcut supports a complete maximum-sized stack");
Check(InventoryCatalogue.Rows(catalogueCfg.Snapshots,99,21,new(),catalogueCfg,catalogueNow).Count==0,"Catalogue never exposes another character stock");
catalogueCfg.MaximumQuantity=7;catalogue=InventoryCatalogue.Rows(catalogueCfg.Snapshots,1,21,new(),catalogueCfg,catalogueNow);Check(catalogue[0].Total==9999&&catalogue[0].Available==7,"Custom per-stack cap remains enforced without hiding full stock");
catalogueCfg.MaximumQuantity=9999;var manyStocks=Enumerable.Range(2,10).Select(i=>cr with{Owner=(ulong)i,Slots=Enumerable.Range(0,175).Select(j=>Slot(10000+j/25,j%25,(uint)(100+j),false,99)).ToList()}).Prepend(cb).ToList();catalogueCfg.Snapshots=manyStocks;var timer=System.Diagnostics.Stopwatch.StartNew();for(int i=0;i<20;i++)catalogue=InventoryCatalogue.Rows(manyStocks,1,21,new(),catalogueCfg,catalogueNow);timer.Stop();Check(catalogue.Count==1750,"Complete catalogue keeps all ten retainers and 175 occupied slots each");Console.WriteLine($"BENCH: complete catalogue 1750 rows: {timer.Elapsed.TotalMilliseconds/20:F2} ms/rebuild; not a game FPS measurement");
Check(LegacyCopy.Translate("Durch Quell- und Zielbestand bestätigt")=="Confirmed by source and destination inventories","Saved German success receipt displays in English without rewriting the record");
Check(LegacyCopy.Translate("Abbruch: Aktionsausgang unbekannt; Bestände neu prüfen, keine automatische Wiederholung")=="Aborted: Outcome unknown. Check inventories; no automatic retry.","Saved unknown-outcome receipt retains its no-retry warning in English");
BellTests.Run(Check);
Console.WriteLine($"RESULT: {passed} checks passed; these are fixture tests, NOT in-game evidence.");
sealed class Fake(Live initial):IGameBridge {
 public Live Live=initial;public int Moves,Splits;public bool Collision,ThrowRead;StockSlot? source,target;int split;
 public void Reset(Live live){Live=live;Moves=Splits=0;Collision=ThrowRead=false;source=target=null;}
 public Live Read()=>ThrowRead?throw new InvalidOperationException("UI closed"):Live;
 public bool IsCollision(out string reason){reason="Other automation";return Collision;}
 public void Move(StockSlot s,StockSlot d){Moves++;source=s;target=d;}
 public void Split(StockSlot s,int amount){Splits++;source=s;split=amount;}
 static StockSlot Empty(StockSlot s)=>s with{ItemId=0,Hq=false,Quantity=0,Eligible=false,StackSize=0,Name=""};
 public void CompleteMove(int? quantity=null){var n=quantity??source!.Quantity;Live=Live with{Player=Live.Player with{Slots=Live.Player.Slots.Select(s=>s.Container==target!.Container&&s.Slot==target.Slot?source! with{Container=s.Container,Slot=s.Slot,Quantity=n}:s).ToList()},Retainer=Live.Retainer with{Slots=Live.Retainer.Slots.Select(s=>s.Container==source!.Container&&s.Slot==source.Slot?(s.Quantity==n?Empty(s):s with{Quantity=s.Quantity-n}):s).ToList()}};}
 public void CompleteSplit(){var empty=Live.Retainer.Slots.First(s=>s.ItemId==0);Live=Live with{Retainer=Live.Retainer with{Slots=Live.Retainer.Slots.Select(s=>s.Container==source!.Container&&s.Slot==source.Slot?s with{Quantity=s.Quantity-split}:s.Container==empty.Container&&s.Slot==empty.Slot?source! with{Container=s.Container,Slot=s.Slot,Quantity=split}:s).ToList()}};}
}
sealed class MockHttp:HttpMessageHandler {
 public int Count;public int RetrySeconds=1;public bool Fail;public string? History;public List<Uri> Urls=new();
 protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct){Count++;Urls.Add(req.RequestUri!);if(Fail){var failure=new HttpResponseMessage((HttpStatusCode)429);failure.Headers.RetryAfter=new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(RetrySeconds));return Task.FromResult(failure);}
 var json=req.RequestUri!.AbsolutePath.Contains("history")?History??"{\"itemID\":10,\"worldID\":21,\"entries\":[{\"hq\":true,\"pricePerUnit\":100,\"quantity\":2,\"timestamp\":1797268000}]}":"{\"itemID\":10,\"worldID\":21,\"lastUploadTime\":1797268000000,\"listings\":[]}";return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(json,Encoding.UTF8,"application/json")});}
}
