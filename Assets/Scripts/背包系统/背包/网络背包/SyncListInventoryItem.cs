using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public static class SyncListInventoryItem
{
    public static void WriteInventoryItem(this NetworkWriter writer, InventoryItem item)
    {
        if (item == null)
        {
            writer.WriteString(""); // 空 ID 表示 null
            writer.WriteInt(0);
            return;
        }
        writer.WriteString(item.Item_ID); 
        writer.WriteInt(item.count);
    }

    // 注册读取器
    public static InventoryItem ReadInventoryItem(this NetworkReader reader)
    {
        string itemId = reader.ReadString();
        int count = reader.ReadInt();

        if (string.IsNullOrEmpty(itemId))
            return null;

        Item template = ItemDatabase.GetItem(itemId);
        if (template == null)
        {
            Debug.LogError($"未知物品 ID: {itemId}");
            template = ScriptableObject.CreateInstance<Item>();
            template.ID = "invalid";
        }

        return new InventoryItem(template, count);
    }
}
