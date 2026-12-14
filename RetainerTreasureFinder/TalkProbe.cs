namespace RetainerTreasureFinder;
// Counts and booleans only: never serialize speaker names, dialogue text or persistent IDs.
public sealed record TalkProbe(DateTimeOffset ObservedAt,bool CharacterMatches,bool ManagerMatches,bool ActiveMatches,int NodeCount,int VisibleTextCount,int NameMatches,int PromptMatches,int OtherTextCount,bool InputsIgnored,bool TextBoundExceeded,int DecodeFailureCount=0) {
 public bool OwnershipProved=>CharacterMatches&&ManagerMatches&&ActiveMatches&&!TextBoundExceeded&&DecodeFailureCount==0&&NameMatches==1&&PromptMatches==1&&OtherTextCount==0&&VisibleTextCount==2;
 public static TalkProbe Create(IEnumerable<string> input,string expected,bool character,bool manager,bool active,int nodes,bool ignored,bool exceeded,DateTimeOffset now,int decodeFailures=0){
 var text=input.Where(s=>!string.IsNullOrWhiteSpace(s)).ToArray();int names=text.Count(s=>s==expected),prompts=text.Count(s=>s=="What would you ask?");return new(now,character,manager,active,nodes,text.Length,names,prompts,text.Length-names-prompts,ignored,exceeded,decodeFailures);
 }
}
