using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Unity.VisualScripting;
using UnityEngine;


[Serializable]
public class InventoryItemWrapper
{
    public List<InventoryItem> items;
}

public class PackageSave : MonoBehaviour
{
    private static PackageSave _instance;
    public static PackageSave Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<PackageSave>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("PackageSave");
                    _instance = go.AddComponent<PackageSave>();
                    DontDestroyOnLoad(go);
                    Debug.Log("[PackageSave] 自动创建实例");
                }
            }
            return _instance;
        }
    }

    [Header("云端设置")]
    public GameAPIManager apiManager;
    public bool useCloudSave = true;
    public bool useLocalBackup = true;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);

        // 确保获取到 apiManager
        if (apiManager == null)
        {
            apiManager = GameAPIManager.Instance;
            Debug.Log($"[PackageSave] 自动获取 apiManager: {(apiManager != null ? "成功" : "失败")}");
        }

        if (apiManager == null)
        {
            Debug.LogError("[PackageSave] 无法获取 GameAPIManager，请在场景中创建！");
        }
    }
    private void Start()
    {
        Debug.Log("NetworkServer.active:" + NetworkServer.active);
        if (NetworkServer.active)
        {
            return;
        }
    }
    private string GetSavePath(string playerID)
    {
        return Path.Combine(Application.persistentDataPath, $"inventory_{playerID}.json");
    }

    private void SaveLocal(string playerId, List<InventoryItem> items)
    {
        try
        {
            InventoryItemWrapper wrapper = new InventoryItemWrapper { items = items };
            string json = JsonUtility.ToJson(wrapper);
            File.WriteAllText(GetSavePath(playerId), json);
            Debug.Log($"[PackageSave] 本地保存成功：{playerId}, 物品数：{items.Count}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[PackageSave] 本地保存失败：{e.Message}");
        }
    }

    private List<InventoryItem> LoadLocal(string playerId)
    {
        try
        {
            string path = GetSavePath(playerId);
            if (!File.Exists(path))
            {
                Debug.Log($"[PackageSave] 本地存档不存在：{playerId}");
                return null;
            }

            string json = File.ReadAllText(path);
            InventoryItemWrapper wrapper = JsonUtility.FromJson<InventoryItemWrapper>(json);

            if (wrapper != null && wrapper.items != null)
            {
                Debug.Log($"[PackageSave] 本地加载成功：{playerId}, 物品数：{wrapper.items.Count}");
                return wrapper.items;
            }

            return new List<InventoryItem>();
        }
        catch (Exception e)
        {
            Debug.LogError($"[PackageSave] 本地加载失败：{e.Message}");
            return null;
        }
    }

    public void SaveToCloud(List<InventoryItem> items, System.Action<bool> callback = null)
    {
        if (!useCloudSave || apiManager == null || string.IsNullOrEmpty(apiManager.authToken))
        {
            Debug.Log("[PackageSave] 云端未启用或未登录");
            callback?.Invoke(false);
            return;
        }

        Debug.Log($"[PackageSave] 开始保存到云端，物品数：{items.Count}");
        StartCoroutine(apiManager.SaveInventory(items, callback));
    }

    public void LoadFromCloud(string playerId, System.Action<List<InventoryItem>> callback)
    {
        if (!useCloudSave || apiManager == null || string.IsNullOrEmpty(apiManager.authToken))
        {
            Debug.Log("[PackageSave] 云端未启用或未登录");
            callback?.Invoke(null);
            return;
        }

        Debug.Log($"[PackageSave] 开始从云端加载 - playerId: {playerId}");
        StartCoroutine(apiManager.LoadInventory(callback));
    }

    public void Save(string playerId, List<InventoryItem> items)
    {
        Debug.Log($"[PackageSave] Save 被调用 - playerId: {playerId}, 物品数: {items.Count}");

        if (useLocalBackup)
        {
            SaveLocal(playerId, items);
        }

        if (useCloudSave && apiManager != null && !string.IsNullOrEmpty(apiManager.authToken))
        {
            if (IsCurrentPlayer(playerId))
            {
                Debug.Log($"[PackageSave] 准备保存到云端 - 物品数: {items.Count}");
                SaveToCloud(items, (success) => {
                    if (success)
                    {
                        Debug.Log("[PackageSave] 云端保存成功");
                    }
                    else
                    {
                        Debug.LogError("[PackageSave] 云端保存失败");
                    }
                });
            }
            else
            {
                Debug.Log($"[PackageSave] 不是当前玩家，不保存到云端: {playerId}");
            }
        }
    }

    public void Load(string playerId, System.Action<List<InventoryItem>> callback)
    {
        Debug.Log($"[PackageSave] Load被调用 - playerId: {playerId}");
        Debug.Log($"useCloudSave: {useCloudSave}");
        Debug.Log($"apiManager: {apiManager}");
        Debug.Log($"currentUserId: {(apiManager != null ? apiManager.currentUserId : 0)}");
        Debug.Log($"IsCurrentPlayer: {IsCurrentPlayer(playerId)}");

        // 如果是当前玩家，优先从云端加载
        if (useCloudSave && IsCurrentPlayer(playerId))
        {
            Debug.Log("[PackageSave] 尝试从云端加载");
            LoadFromCloud(playerId, (cloudItems) => {
                Debug.Log($"[PackageSave] 云端返回: {(cloudItems == null ? "null" : $"物品数:{cloudItems.Count}")}");

                if (cloudItems != null && cloudItems.Count > 0)
                {
                    Debug.Log("[PackageSave] 使用云端数据");

                    // 更新本地备份
                    if (useLocalBackup)
                    {
                        SaveLocal(playerId, cloudItems);
                    }

                    callback?.Invoke(cloudItems);
                }
                else
                {
                    Debug.Log("[PackageSave] 云端无数据，尝试本地");
                    var localItems = LoadLocal(playerId);
                    callback?.Invoke(localItems ?? new List<InventoryItem>());
                }
            });
        }
        else
        {
            Debug.Log("[PackageSave] 条件不满足，使用本地");
            var items = LoadLocal(playerId);
            callback?.Invoke(items ?? new List<InventoryItem>());
        }
    }

    private bool IsCurrentPlayer(string playerId)
    {
        if (apiManager == null || apiManager.currentUserId <= 0)
        {
            Debug.Log($"[IsCurrentPlayer] apiManager无效: {apiManager}, userId: {(apiManager != null ? apiManager.currentUserId : 0)}");
            return false;
        }

        bool result = playerId.StartsWith($"user_{apiManager.currentUserId}");
        Debug.Log($"[IsCurrentPlayer] playerId: {playerId}, userId: {apiManager.currentUserId}, result: {result}");
        return result;
    }

    public void DeleteLocalSave(string playerId)
    {
        string path = GetSavePath(playerId);
        if (File.Exists(path))
        {
            File.Delete(path);
            Debug.Log($"[PackageSave] 已删除本地存档: {playerId}");
        }
    }

    public bool HasLocalSave(string playerId)
    {
        return File.Exists(GetSavePath(playerId));
    }
}
