using Dalamud.Configuration;
namespace RetainerTreasureFinder;
public sealed class Configuration : IPluginConfiguration {
 public int Version {get;set;}=1;
 public Dictionary<uint,int> Reserves {get;set;}=new();
 public HashSet<uint> Blacklist {get;set;}=new();
 public List<StockSnapshot> Snapshots {get;set;}=new();
 public List<Receipt> LastReceipts {get;set;}=new();
 public string LastRunState {get;set;}="Keine vorherige Ausführung";
 public int MinimumUnit {get;set;}=100;
 public int MinimumTotal {get;set;}=1000;
 public int MaximumQuantity {get;set;}=9999;
 public int StockMaxAgeMinutes {get;set;}=30;
 public int MarketMaxAgeHours {get;set;}=24;
 public double TaxRate {get;set;}=0.05;
}
public readonly record struct Key(uint ItemId,bool Hq);
public sealed record StockSlot(int Container,int Slot,uint ItemId,bool Hq,int Quantity,bool Eligible,int StackSize,string Name);
public sealed record StockSnapshot(ulong Character,ulong Owner,string Name,DateTimeOffset Updated,List<StockSlot> Slots);
public sealed record Sale(bool Hq,long Price,int Quantity,DateTimeOffset Time);
public sealed record Listing(bool Hq,long Price,int Quantity);
public sealed record Market(uint World,uint ItemId,DateTimeOffset Fetched,DateTimeOffset? Uploaded,List<Sale> Sales,List<Listing> Listings,bool Truncated);
public sealed record Estimate(Key Key,decimal Unit,int Sellable,double Daily,int Samples,string Confidence,string Note,DateTimeOffset? Uploaded);
public sealed record Candidate(StockSnapshot Stock,Key Key,string Name,int Total,int Available,Estimate Estimate);
public sealed record Pick(int Container,int Slot,Key Key,int Quantity,int SourceQuantity,string Name);
public sealed record Receipt(DateTimeOffset Time,string Action,uint ItemId,bool Hq,int Requested,int Observed,string Status);
