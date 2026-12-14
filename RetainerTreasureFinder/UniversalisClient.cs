using System.Net;
using System.Text.Json;
namespace RetainerTreasureFinder;
// One in-flight request, <=1 request/second, <=100 IDs. No buyer/seller metadata retained.
public sealed class UniversalisClient : IDisposable {
 readonly HttpClient http;
 readonly SemaphoreSlim gate=new(1,1);
 readonly Dictionary<(uint,uint),Market> cache=new();
 DateTimeOffset next=DateTimeOffset.MinValue;
 public UniversalisClient(HttpMessageHandler? handler=null){http=handler==null?new HttpClient():new HttpClient(handler);http.Timeout=TimeSpan.FromSeconds(25);http.DefaultRequestHeaders.UserAgent.ParseAdd("RetainerTreasureFinder/0.1.2");}
 public async Task<Dictionary<uint,Market>> Fetch(uint world,IEnumerable<uint> ids,CancellationToken ct){
 if(world==0) throw new ArgumentException("Home world unknown");
 await gate.WaitAsync(ct);try{
 var result=new Dictionary<uint,Market>();var updates=new Dictionary<(uint,uint),Market>(); var missing=new List<uint>();
 foreach(var id in ids.Where(x=>x>0).Distinct()){if(cache.TryGetValue((world,id),out var m)&&DateTimeOffset.UtcNow-m.Fetched<TimeSpan.FromMinutes(10))result[id]=m;else missing.Add(id);}
 foreach(var batch in missing.Chunk(100)){
 var path=world+"/"+string.Join(',',batch);
 using var current=await Get(path+"?listings=100&entries=0",ct);
 using var history=await Get("history/"+path+"?entriesToReturn=500&entriesWithin=604800",ct);
 foreach(var id in batch){var c=Item(current.RootElement,id);var h=Item(history.RootElement,id);if(c.ValueKind!=JsonValueKind.Object||h.ValueKind!=JsonValueKind.Object)continue;
 // World-scoped response must not silently become DC/region data.
 if(!ValidIdentity(c,id,world)||!ValidIdentity(h,id,world)||!c.TryGetProperty("listings",out var listingArray)||listingArray.ValueKind!=JsonValueKind.Array||!h.TryGetProperty("entries",out var historyArray)||historyArray.ValueKind!=JsonValueKind.Array)continue;
 var sales=new List<Sale>();var listings=new List<Listing>();
 foreach(var s in historyArray.EnumerateArray().Where(x=>x.ValueKind==JsonValueKind.Object)){
 var price=Long(s,"pricePerUnit");var qty=Long(s,"quantity");var time=Long(s,"timestamp");
 if(HasQuality(s)&&price>0&&price<=999999999&&qty>0&&qty<=9999&&time>0)try{sales.Add(new Sale(Bool(s,"hq"),price,(int)qty,DateTimeOffset.FromUnixTimeSeconds(time)));}catch(ArgumentOutOfRangeException){}
 }
 foreach(var s in listingArray.EnumerateArray().Where(x=>x.ValueKind==JsonValueKind.Object)){var p=Long(s,"pricePerUnit");var q=Long(s,"quantity");if(HasQuality(s)&&p>0&&p<=999999999&&q>0&&q<=9999)listings.Add(new Listing(Bool(s,"hq"),p,(int)q));}
 DateTimeOffset? upload=null;var ms=Long(c,"lastUploadTime");if(ms>0)try{upload=DateTimeOffset.FromUnixTimeMilliseconds(ms);}catch(ArgumentOutOfRangeException){}
 var market=new Market(world,id,DateTimeOffset.UtcNow,upload,sales,listings,sales.Count>=500||Long(c,"listingsCount")>listings.Count);updates[(world,id)]=market;result[id]=market;
 }
 }
 foreach(var (key,value) in updates)cache[key]=value;
 return result;
 }finally{gate.Release();}}
 async Task<JsonDocument> Get(string path,CancellationToken ct){
 for(int attempt=0;attempt<4;attempt++){
 var delay=next-DateTimeOffset.UtcNow;if(delay>TimeSpan.FromSeconds(120))throw new HttpRequestException("Server cooldown active; no early retry");if(delay>TimeSpan.Zero)await Task.Delay(delay,ct);
 using var response=await http.GetAsync("https://universalis.app/api/v2/"+path,HttpCompletionOption.ResponseHeadersRead,ct);next=DateTimeOffset.UtcNow.AddSeconds(1);
 if(response.StatusCode==(HttpStatusCode)429||(int)response.StatusCode>=500){
 if(attempt==3)throw new HttpRequestException("Universalis unavailable/rate limited; cached data unchanged");
 var wait=response.Headers.RetryAfter?.Delta??(response.Headers.RetryAfter?.Date-DateTimeOffset.UtcNow)??TimeSpan.FromSeconds(Math.Pow(2,attempt+1));
 var seconds=Math.Max(1,wait.TotalSeconds);next=seconds>(DateTimeOffset.MaxValue-DateTimeOffset.UtcNow).TotalSeconds?DateTimeOffset.MaxValue:DateTimeOffset.UtcNow.AddSeconds(seconds);if(seconds>120)throw new HttpRequestException("Server Retry-After exceeds bounded wait; cooldown retained, no early retry");continue;
 }
 response.EnsureSuccessStatusCode();
 await using var stream=await response.Content.ReadAsStreamAsync(ct);
 // Bound payload size before deserialization.
 using var buffer=new MemoryStream();var bytes=new byte[16384];int n;while((n=await stream.ReadAsync(bytes,ct))>0){if(buffer.Length+n>16*1024*1024)throw new InvalidDataException("API response exceeds safety limit");buffer.Write(bytes,0,n);}buffer.Position=0;return await JsonDocument.ParseAsync(buffer,cancellationToken:ct);
 }throw new HttpRequestException("No data");}
 public static JsonElement Item(JsonElement root,uint id){if(root.ValueKind!=JsonValueKind.Object)return default;if(root.TryGetProperty("items",out var items)){if(items.ValueKind!=JsonValueKind.Object||!items.TryGetProperty(id.ToString(),out var i)||i.ValueKind!=JsonValueKind.Object||Long(i,"itemID")!=id)return default;return i;}return Long(root,"itemID")==id?root:default;}
 public static bool ValidIdentity(JsonElement e,uint item,uint world)=>e.ValueKind==JsonValueKind.Object&&Long(e,"itemID")==item&&Long(e,"worldID")==world;
 static long Long(JsonElement e,string name)=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(name,out var v)&&v.ValueKind==JsonValueKind.Number&&v.TryGetInt64(out var n)?n:0;
 static bool HasQuality(JsonElement e)=>e.TryGetProperty("hq",out var v)&&(v.ValueKind==JsonValueKind.True||v.ValueKind==JsonValueKind.False);
 static bool Bool(JsonElement e,string name)=>e.TryGetProperty(name,out var v)&&v.ValueKind==JsonValueKind.True;
 public void Dispose(){http.Dispose();}
}
