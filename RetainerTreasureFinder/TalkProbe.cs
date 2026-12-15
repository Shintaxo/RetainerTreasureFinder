namespace RetainerTreasureFinder;
// Counts and booleans only: never serialize speaker names, dialogue text or persistent IDs.
public sealed record TalkProbe(DateTimeOffset ObservedAt,bool CharacterMatches,bool ManagerMatches,bool ActiveMatches,int NodeCount,int VisibleTextCount,int NameMatches,int DialogueTextCount,int OtherTextCount,bool InputsIgnored,bool TextBoundExceeded,int DecodeFailureCount=0,TalkContext ExpectedContext=TalkContext.Greeting) {
 public string ExpectedStageContext=>ExpectedContext.ToString();
 public bool OwnershipProved=>(ExpectedContext is TalkContext.Greeting or TalkContext.Farewell)&&CharacterMatches&&ManagerMatches&&ActiveMatches&&!TextBoundExceeded&&DecodeFailureCount==0&&NameMatches==1&&DialogueTextCount==1&&OtherTextCount==0&&VisibleTextCount==2;
 public static TalkProbe Create(IEnumerable<string> input,string expected,bool character,bool manager,bool active,int nodes,bool ignored,bool exceeded,DateTimeOffset now,int decodeFailures=0,TalkContext context=TalkContext.Greeting){
 var text=input.Where(s=>!string.IsNullOrWhiteSpace(s)).ToArray();int names=string.IsNullOrWhiteSpace(expected)?0:text.Count(s=>s==expected),prompts=context is TalkContext.Greeting or TalkContext.Farewell?text.Count(s=>s!=expected):0;return new(now,character,manager,active,nodes,text.Length,names,prompts,text.Length-names-prompts,ignored,exceeded,decodeFailures,context);
 }
}

// Ephemeral in-memory text snapshots; no text is exposed by diagnostics.
public sealed class TalkReadiness {
 nint token;long epoch;string[] previous=[];DateTimeOffset since;
 public void Reset(){token=0;previous=[];}
 public bool Observe(nint current,long generation,IEnumerable<string> texts,bool owned,bool inputs,DateTimeOffset now){
 var copy=texts.ToArray();if(token!=current||epoch!=generation||!previous.SequenceEqual(copy)||!owned||!inputs){token=current;epoch=generation;previous=copy;since=now;}
 return current!=0&&owned&&inputs&&now-since>=TimeSpan.FromSeconds(1);
 }
}
