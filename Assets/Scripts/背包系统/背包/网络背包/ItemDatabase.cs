using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class ItemDatabase
{
    private static readonly Dictionary<string, Item> itemMap = new Dictionary<string, Item>();

    // 在游戏启动时调用（如主菜单或 NetworkManager.Awake）
    public static void Initialize(Item_List databaseAsset)
    {
        if (databaseAsset == null)
        {
            Debug.LogError("[ItemDatabase] 数据库资产为空！");
            return;
        }

        itemMap.Clear();

        Debug.Log("[ItemDatabase] 开始初始化物品数据库...");

        foreach (Item item in databaseAsset.items)
        {
            if (item == null)
            {
                Debug.LogWarning("[ItemDatabase] 遇到空物品，跳过");
                continue;
            }

            if (string.IsNullOrEmpty(item.ID))
            {
                Debug.LogWarning($"[ItemDatabase] 物品 '{item.name}' 缺少 ID，跳过");
                continue;
            }

            if (itemMap.ContainsKey(item.ID))
            {
                Debug.LogError($"[ItemDatabase] 物品 ID 冲突: {item.ID}，已忽略重复项");
                continue;
            }

            itemMap[item.ID] = item;
            Debug.Log($"[ItemDatabase] 注册物品: {item.ID} - {item.Name}");
        }

        Debug.Log($"[ItemDatabase] 成功加载 {itemMap.Count} 个物品");

        // 打印所有可用的物品ID（方便调试）
        Debug.Log("=== 当前可用的物品ID列表 ===");
        foreach (var kvp in itemMap)
        {
            Debug.Log($"  {kvp.Key} - {kvp.Value.Name}");
        }
    }

    public static Item GetItem(string itemId)
    {
        if (string.IsNullOrEmpty(itemId))
        {
            Debug.LogWarning("[ItemDatabase] GetItem 收到空ID");
            return null;
        }

        if (itemMap.TryGetValue(itemId, out Item item))
        {
            return item;
        }

        Debug.LogWarning($"[ItemDatabase] 找不到物品ID: {itemId}");
        return null;
    }

    public static bool HasItem(string itemId)
    {
        return !string.IsNullOrEmpty(itemId) && itemMap.ContainsKey(itemId);
    }

    public static List<Item> GetAllItems()
    {
        return new List<Item>(itemMap.Values);
    }

    public static int GetItemCount()
    {
        return itemMap.Count;
    }

    public static void Clear()
    {
        itemMap.Clear();
        Debug.Log("[ItemDatabase] 数据库已清空");
    }
}
