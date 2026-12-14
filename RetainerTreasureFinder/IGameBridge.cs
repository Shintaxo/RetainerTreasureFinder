namespace RetainerTreasureFinder;
public sealed record Live(StockSnapshot Player,StockSnapshot Retainer,List<ulong> KnownRetainers);
public interface IGameBridge { Live Read(); bool IsCollision(out string reason); void Move(StockSlot source,StockSlot destination); void Split(StockSlot source,int amount); }
