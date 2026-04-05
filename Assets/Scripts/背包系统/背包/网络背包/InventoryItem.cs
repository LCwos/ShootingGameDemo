using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class InventoryItem
{
    public string Item_ID;
    public int count;

    public InventoryItem() { }
    public InventoryItem(Item itemData, int count)
    {
        this.count = count;
        this.Item_ID = itemData.ID;
    }

    public void AddCount(int amount) { count += amount; }
    public void RemoveCount(int amount) { count -= amount; }
}
