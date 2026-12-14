namespace RetainerTreasureFinder;
public static class InventoryLayout {
 public static int ExpectedSize(int container)=>container is >=0 and <=3?35:container is >=10000 and <=10006?25:0;
 public static bool ValidContainer(int container,int size,bool loaded,bool hasItems)=>ExpectedSize(container)!=0&&size==ExpectedSize(container)&&loaded&&hasItems;
}
