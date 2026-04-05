using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public class PlayerPackage : NetworkBehaviour
{
    [Header("背包容量")]
    public int maxSlots = 20;

    [Header("持久化")]
    public string playerId;
    public float autoSaveInterval = 30f;

    private readonly SyncList<InventoryItem> inventory = new SyncList<InventoryItem>();
    private Dictionary<string, int> totalItemCountCache = new Dictionary<string, int>();

    private float autoSaveTimer = 0f;
    private bool isDataLoaded = false;  // 标记数据是否已加载

    [SyncVar]
    private int userId;

    [SyncVar]
    private string authToken;  // 保存token用于HTTP请求

    public override void OnStartServer()
    {
        base.OnStartServer();
        inventory.Clear();
        RefreshTotalCache();
        Debug.Log("[PlayerPackage] 服务器启动，等待用户ID...");
    }

    // 服务器设置用户ID（由认证系统在 OnAuthMessage 后调用）
    [Server]
    public void SetUserId(int newUserId, string token)  // 修改：增加token参数
    {
        if (userId != newUserId)
        {
            Debug.Log($"[PlayerPackage] 用户ID变化: {userId} -> {newUserId}");

            userId = newUserId;
            authToken = token;  // 保存token
            playerId = $"user_{userId}";

            // 重置加载状态，准备加载新用户的数据
            isDataLoaded = false;

            Debug.Log($"[PlayerPackage] 用户ID已设置: {userId}，开始加载数据");
            StartCoroutine(LoadUserData());
        }
        else if (isDataLoaded)
        {
            // 如果ID相同且数据已加载，直接刷新UI
            Debug.Log("[PlayerPackage] 用户ID未变，数据已加载，刷新UI");
            TargetRefreshUI(connectionToClient);
        }
    }

    [Server]
    private IEnumerator LoadUserData()
    {
        if (userId == 0 || string.IsNullOrEmpty(authToken))
        {
            Debug.LogError("[PlayerPackage] 无法加载背包：缺少用户ID或token");
            yield break;
        }

        Debug.Log($"[PlayerPackage] 开始加载用户 {userId} 的数据");

        inventory.Clear();
        totalItemCountCache.Clear();

        // 从认证服务器加载背包数据
        string url = $"{GameAPIManager.Instance.serverUrl}/api/inventory/{userId}";
        Debug.Log($"[Server] 加载背包URL: {url}");

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.SetRequestHeader("Authorization", "Bearer " + authToken);
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseText = request.downloadHandler.text;
                Debug.Log("[Server] 背包响应: " + responseText);
                InventoryResponse response = JsonUtility.FromJson<InventoryResponse>(responseText);

                if (response != null && response.success && response.items != null)
                {
                    Debug.Log($"[Server] 加载到 {response.items.Count} 个物品");

                    foreach (var item in response.items)
                    {
                        Item template = ItemDatabase.GetItem(item.Item_ID);
                        if (template != null)
                        {
                            inventory.Add(new InventoryItem(template, item.count));
                        }
                        else
                        {
                            Debug.LogWarning($"[Server] 未知物品ID: {item.Item_ID}，跳过");
                        }
                    }
                }
                else
                {
                    Debug.Log("[Server] 无存档或加载失败，使用空背包");
                }
            }
            else
            {
                Debug.LogError($"[Server] 加载背包请求失败: {request.error}");
            }

            // 标记数据加载完成
            isDataLoaded = true;
            RefreshTotalCache();

            Debug.Log($"[PlayerPackage] 用户 {userId} 数据加载完成，物品数: {inventory.Count}");
            TargetRefreshUI(connectionToClient);
        }
    }

    [Server]
    private void SaveInventoryToServer()
    {
        if (!isDataLoaded || userId == 0 || string.IsNullOrEmpty(authToken))
        {
            Debug.LogWarning($"[PlayerPackage] 保存失败: isDataLoaded={isDataLoaded}, userId={userId}");
            return;
        }

        // 构建保存数据
        SaveInventoryData saveData = new SaveInventoryData
        {
            userId = userId,
            items = new List<InventoryItem>()
        };

        foreach (var slot in inventory)
        {
            saveData.items.Add(new InventoryItem
            {
                Item_ID = slot.Item_ID,
                count = slot.count
            });
        }

        Debug.Log($"[PlayerPackage] 保存到云端 - 用户 {userId}, 物品数: {saveData.items.Count}");
        StartCoroutine(SaveInventoryCoroutine(saveData));
    }

    [Server]
    private IEnumerator SaveInventoryCoroutine(SaveInventoryData saveData)
    {
        string url = $"{GameAPIManager.Instance.serverUrl}/api/inventory/save";
        string jsonData = JsonUtility.ToJson(saveData);

        using (UnityWebRequest request = UnityWebRequest.PostWwwForm(url, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + authToken);

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"[PlayerPackage] 用户 {userId} 背包保存成功");
            }
            else
            {
                Debug.LogError($"[PlayerPackage] 保存背包失败: {request.error}");
            }
        }
    }

    [TargetRpc]
    public void TargetRefreshUI(NetworkConnection conn)
    {
        RefreshTotalCache();
        UI_con uI_Con = UI_con.Instance;
        if (uI_Con != null)
        {
            uI_Con.RefreshpackageItem();
        }
    }

    public override void OnStartClient()
    {
        inventory.Callback += OnInventoryChanged;
        RefreshTotalCache();

        if (isLocalPlayer)
        {
            StartCoroutine(InitUI());
        }

        Debug.Log($"[PlayerPackage] 客户端启动");
    }

    private IEnumerator InitUI()
    {
        yield return null;
        UI_con uI_Con = UI_con.Instance;
        if (uI_Con != null)
        {
            uI_Con.SetPlayerPackage(this);
            uI_Con.RefreshpackageItem();
        }
    }

    private void OnInventoryChanged(SyncList<InventoryItem>.Operation operation, int index, InventoryItem oldItem, InventoryItem newItem)
    {
        RefreshTotalCache();

        UI_con uI_Con = UI_con.Instance;
        if (uI_Con != null)
        {
            uI_Con.RefreshpackageItem();
        }

        // 只有服务器且数据已加载才保存
        if (isServer && isDataLoaded)
        {
            SaveInventoryToServer();
        }
    }

    private void RefreshTotalCache()
    {
        totalItemCountCache.Clear();
        foreach (var slot in inventory)
        {
            if (totalItemCountCache.ContainsKey(slot.Item_ID))
                totalItemCountCache[slot.Item_ID] += slot.count;
            else
                totalItemCountCache[slot.Item_ID] = slot.count;
        }
    }

    void Update()
    {
        // 自动保存：只有服务器且数据已加载才自动保存
        if (isServer && isDataLoaded)
        {
            autoSaveTimer += Time.deltaTime;
            if (autoSaveTimer >= autoSaveInterval)
            {
                autoSaveTimer = 0f;
                SaveInventoryToServer();
            }
        }
    }

    public override void OnStopServer()
    {
        // 服务器关闭前保存（只有数据已加载才需要保存）
        if (isServer && isDataLoaded)
        {
            Debug.Log($"[PlayerPackage] 服务器关闭，保存用户 {userId} 的数据");
            SaveInventoryToServer();
        }
    }

    public override void OnStopClient()
    {
        inventory.Callback -= OnInventoryChanged;
    }

    // ========================
    // 物品操作
    // ========================

    [Server]
    public bool ServerAddItem(string itemId, int addCount = 1)
    {
        if (addCount <= 0) return false;

        Item template = ItemDatabase.GetItem(itemId);
        if (template == null)
        {
            Debug.LogWarning($"[背包] 尝试添加未知物品: {itemId}");
            return false;
        }

        int remaining = addCount;

        // 填充已有格子
        for (int i = 0; i < inventory.Count && remaining > 0; i++)
        {
            var slot = inventory[i];
            if (slot.Item_ID == itemId)
            {
                int space = template.MaxStack - slot.count;
                if (space > 0)
                {
                    int take = Mathf.Min(remaining, space);
                    inventory[i] = new InventoryItem(template, slot.count + take);
                    remaining -= take;
                }
            }
        }

        // 新增格子
        while (remaining > 0 && inventory.Count < maxSlots)
        {
            int take = Mathf.Min(remaining, template.MaxStack);
            inventory.Add(new InventoryItem(template, take));
            remaining -= take;
        }

        if (remaining > 0)
        {
            Debug.Log($"[背包] 已满，{remaining} 个 {itemId} 未能放入");
        }

        // 数据已加载才保存
        if (isDataLoaded)
        {
            SaveInventoryToServer();
        }

        return remaining == 0;
    }

    [Server]
    public void ServerRemoveItem(string itemId, int removeCount = 1)
    {
        if (removeCount <= 0) return;

        int remaining = removeCount;

        for (int i = inventory.Count - 1; i >= 0 && remaining > 0; i--)
        {
            var slot = inventory[i];
            if (slot.Item_ID == itemId)
            {
                if (slot.count <= remaining)
                {
                    remaining -= slot.count;
                    inventory.RemoveAt(i);
                }
                else
                {
                    Item template = ItemDatabase.GetItem(slot.Item_ID);
                    inventory[i] = new InventoryItem(template, slot.count - remaining);
                    remaining = 0;
                }
            }
        }

        // 数据已加载才保存
        if (isDataLoaded)
        {
            SaveInventoryToServer();
        }
    }

    [Command]
    public void CmdAddItem(string itemId)
    {
        ServerAddItem(itemId, 1);
    }

    [Command]
    public void CmdUseItem(string itemId)
    {
        ServerRemoveItem(itemId, 1);
    }

    // ========================
    // 提供给 UI 的只读接口
    // ========================

    public List<InventoryItem> GetInventorySlots()
    {
        return new List<InventoryItem>(inventory);
    }

    public int GetTotalItemCount(string itemId)
    {
        totalItemCountCache.TryGetValue(itemId, out int count);
        return count;
    }

    public bool HasItem(string itemId, int count = 1)
    {
        return GetTotalItemCount(itemId) >= count;
    }

    public int GetUsedSlotCount() => inventory.Count;
    public bool IsFull() => inventory.Count >= maxSlots;
}