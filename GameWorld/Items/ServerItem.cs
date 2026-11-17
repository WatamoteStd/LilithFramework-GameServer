
using Shared.GameData.Items;

namespace GameWorld.Items;

public class ServerItem
{
    
    public ItemId Item {get; protected set;}
    public ItemData Data {get; protected set;}

    public ServerItem(ItemId item)
    {
        Item = item;

        ItemsLibrary.TryGetItem(item, out var data);
        Data = data;

    }

}