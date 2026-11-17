
using Shared.GameData.Items;

namespace GameWorld.Items.Inventory;

public class ServerEntityInventory
{
    public event Action? OnChanged;
    private readonly ServerItem[] _slots;
    private byte _freeSlots;
    
    public ServerEntityInventory(byte slotCount)
    {
        
        _slots = new ServerItem[slotCount];
        _freeSlots = slotCount;

    }

    public bool TryAddItem(ItemId item)
    {
        
        if(_freeSlots == 0) return false;

        ServerItem newItem = new ServerItem(item);

        for(int i = 0; i < _slots.Length; i++)
        {
            
            ref var curSlot = ref _slots[i];
            if(curSlot == null)
            {
                curSlot = newItem;
                _freeSlots--;

                OnChanged?.Invoke();
                return true;
            }

        }

        return false;

    }

    public bool TryRemoveItem(ItemId item)
    {
        ServerItem? delete = null;
        
        foreach(var itm in _slots)
        {
            
            if(itm != null && itm.Item == item)
            {
                delete = itm;
                break;
            }

        }

        if(delete != null)
        {
            var index = Array.IndexOf(_slots, delete);
            _slots[index] = null!;
            _freeSlots++;

            OnChanged?.Invoke();
            return true;
        }

        return false;

    }
    public bool TryRemoveItem(byte slot)
    {
        
        if(slot >= _slots.Length) return false;

        ref var curSlot = ref _slots[slot];
        if (curSlot != null)
        {
            curSlot = null;
            _freeSlots++;

            OnChanged?.Invoke();
            return true;
        }

        return false;


    }

    public IEnumerable<StatModifier> GetStatModifiers()
    {
        
        foreach(var item in _slots)
        {
            
            if(item == null) continue;

            foreach(var mod in item.Data.Modifiers)
            {
                
                yield return mod;

            }

        }

    }

}