namespace RetainerTreasureFinder;
public enum TalkContext { Greeting,Farewell,Unknown }
public static class RetainerMenuText {
 public static string? ExpectedPrompt(TalkContext context)=>context switch{TalkContext.Greeting=>"What would you ask?",TalkContext.Farewell=>"Farewell, then.",_=>null};
 public static bool OwnedInventoryTalk(IEnumerable<string> visibleTexts,string expectedName)=>OwnedTalk(visibleTexts,expectedName,TalkContext.Greeting);
 public static bool OwnedTalk(IEnumerable<string> visibleTexts,string expectedName,TalkContext context){
 var texts=visibleTexts.Where(t=>!string.IsNullOrWhiteSpace(t)).ToArray();
 var prompt=ExpectedPrompt(context);return prompt!=null&&!string.IsNullOrWhiteSpace(expectedName)&&texts.Length==2&&texts.Count(t=>t==expectedName)==1&&texts.Count(t=>t==prompt)==1;
 }

 // Only the observed occupancy decoration is variable; never arbitrary action-prefix matching.
 public static bool Matches(string expected,string actual,bool inventory){
 expected=expected.Trim();actual=actual.Trim();if(expected.Length==0)return false;
 if(expected==actual)return true;if(!inventory)return false;
 const string marker=" (Slots filled: ";
 var decoration=expected.LastIndexOf(marker,StringComparison.Ordinal);
 string basis=decoration>=0&&expected.EndsWith(')')?expected[..decoration]:expected;
 if(basis.Length==0||!actual.StartsWith(basis+marker,StringComparison.Ordinal)||!actual.EndsWith(')'))return false;
 var count=actual.AsSpan(basis.Length+marker.Length,actual.Length-basis.Length-marker.Length-1);
 return count.Length is >=1 and <=3&&count.ToArray().All(c=>c>='0'&&c<='9')&&int.TryParse(count,out var n)&&n<=175;
 }
}
