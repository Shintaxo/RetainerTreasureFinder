namespace RetainerTreasureFinder;
public sealed record Live(StockSnapshot Player,StockSnapshot Retainer,List<ulong> KnownRetainers);
public interface IGameBridge {
 Live Read();
 Live ReadWithdrawal()=>Read();
 bool IsCollision(out string reason);
 void OpenWithdrawal(StockSlot source,int amount);
 bool AdvanceWithdrawal();
 void EndWithdrawal();
}
