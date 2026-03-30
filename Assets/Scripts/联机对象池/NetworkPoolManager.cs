using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NetworkPoolManager : MonoBehaviour
{
    public static NetworkPoolManager Instance;

    [Header("对象池配置")]
    public List<PoolItem> items;

    private ServerObjectPool _serverPool;
    private ClientObjectPool _clientPool;
    private Dictionary<GameObject, PoolItem> _prefabToItem = new();
    private HashSet<uint> _clientRegisteredAssetIds = new();
    private Dictionary<uint, GameObject> _assetIdToPrefab = new();
    private bool _clientHandlersRegistered = false;
    private bool _clientInitialized = false;

    private void Awake()
    {
        // --- 单例设置 ---
        if (Instance != null && Instance != this)
        {
            if (Instance.gameObject == null)
            {
                Debug.LogWarning("检测到旧的 NetworkPoolManager 实例已失效（僵尸对象），当前对象将接管单例职责。");
            }
            else
            {
                Debug.LogWarning("检测到存活的重复 NetworkPoolManager 实例，已销毁当前新对象！");
                Destroy(gameObject);
                return;
            }
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadPoolConfigs();// 加载配置,构建映射
    }

    private void LoadPoolConfigs()// 加载配置,构建映射
    {
        // 如果 Inspector 中没有配置，尝试从 Resources 加载
        if (items == null || items.Count == 0)
        {
            Debug.LogWarning("[Pool] 检测到 items 列表为空，正在尝试从 Resources/PoolPrefabs 动态加载...");

            GameObject[] loadedPrefabs = Resources.LoadAll<GameObject>("Prefabs/item");

            if (loadedPrefabs.Length > 0)
            {
                items = new List<PoolItem>();
                foreach (var go in loadedPrefabs)
                {
                    if (go.GetComponent<NetworkIdentity>() != null)
                    {
                        items.Add(new PoolItem
                        {
                            prefab = go,
                            Name = go.name,
                            initialAmount = 5,
                            maxAmount = 20
                        });
                        Debug.Log($"[Pool] 动态加载预制体: {go.name}");
                    }
                    else
                    {
                        Debug.LogWarning($"[Pool] 跳过 {go.name}，缺少 NetworkIdentity 组件。");
                    }
                }
                Debug.Log($"[Pool] 成功动态加载 {items.Count} 个配置项。");
            }
            else
            {
                Debug.LogError("[Pool] 严重错误：Items 为空且未找到任何预制体！对象池将无法工作。");
                items = new List<PoolItem>();
            }
        }

        // 构建映射
        if (items != null)
        {
            foreach (var item in items)
            {
                if (item.prefab != null && item.prefab.GetComponent<NetworkIdentity>())
                {
                    _prefabToItem[item.prefab] = item;
                }
                else if (item.prefab != null)
                {
                    Debug.LogWarning($"PoolItem {item.Name} 的预制体无效或缺少NetworkIdentity，已跳过");
                }
            }

            foreach (var item in items)
            {
                if (item.prefab != null)
                {
                    NetworkIdentity identity = item.prefab.GetComponent<NetworkIdentity>();
                    if (identity != null)
                    {
                        _assetIdToPrefab[identity.assetId] = item.prefab;
                    }
                }
            }
        }
    }



    public void InitializeClient()//当登录成功后调用，初始化客户端对象池，注册客户端预制体
    {
        if (_clientInitialized) return;
        if (items == null) return;

        Debug.Log("[客户端] 开始初始化客户端对象池");
        if (_clientPool == null) 
        { 
            _clientPool = new ClientObjectPool();
        }
        
        // 创建客户端池对象
        CreateClientPoolObjects();
        _clientInitialized = true;
        Debug.Log("[客户端] 对象池初始化完成");
    }

    public void InitializeServer()// 注册预制体到 NetworkManager，初始化服务端池
    {
        if (items == null) return;
        
        Debug.Log("[服务端] 开始初始化服务端对象池");

        // 注册预制体到 NetworkManager
        foreach (var item in items)
        {
            if (item.prefab != null && item.prefab.GetComponent<NetworkIdentity>())
            {
                if (!NetworkManager.singleton.spawnPrefabs.Contains(item.prefab))
                {
                    NetworkManager.singleton.spawnPrefabs.Add(item.prefab);
                    Debug.Log($"[服务端] 注册预制体 {item.Name} 到 NetworkManager");
                }
            }
        }
        // 初始化服务端池
        InitServerPools();
        Debug.Log("[服务端] 对象池初始化完成");
    }

    public void RegisterAllClientHandlers()
    {
        Debug.Log("_clientHandlersRegistered:" + _clientHandlersRegistered + "items:" + items.Count);
        if (_clientHandlersRegistered) return;
        if (items == null) return;
       
        _clientRegisteredAssetIds.Clear();
        foreach (var item in items)
        {
            if (item.prefab == null) continue;
            NetworkIdentity identity = item.prefab.GetComponent<NetworkIdentity>();
            if (identity == null) continue;
            RegisterSpawnHandler(item);
        }

        _clientHandlersRegistered = true;
        Debug.Log($"[客户端] 所有 SpawnHandler 注册完成，共 {_clientRegisteredAssetIds.Count} 个");
    }

    private void RegisterSpawnHandler(PoolItem item)
    {
        NetworkIdentity identity = item.prefab.GetComponent<NetworkIdentity>();
        if (_clientRegisteredAssetIds.Contains(identity.assetId))
        {
            Debug.LogWarning($"预制体 {item.Name} 的SpawnHandler已注册，跳过");
            return;
        }
        NetworkClient.RegisterSpawnHandler(
            identity.assetId,
            (position, assetId) => { return ClientSpawn(item.prefab, position, Quaternion.identity); },
            (obj) => ClientDespawn(item.prefab, obj)
        );

        _clientRegisteredAssetIds.Add(identity.assetId);
        Debug.Log($"[客户端] 注册预制体 {item.Name} (assetId: {identity.assetId})");
    }

    private void CreateClientPoolObjects()
    {
        if (_clientPool == null)
        {
            Debug.LogError("[客户端] 客户端池实例不存在！");
            return;
        }
        if (items == null) return;

        Debug.Log("[客户端] 开始创建客户端池对象实例");

        foreach (var item in items)
        {
            if (item.prefab != null)
            {
                _clientPool.InitPool(item);
                Debug.Log($"[客户端] 创建池对象: {item.Name} (创建 {item.initialAmount} 个 inactive 对象)");
            }
        }
        Debug.Log($"[客户端] 客户端池对象创建完成");
    }

    private void InitServerPools()
    {
        if (_serverPool != null) return;
        if (items == null) return;

        _serverPool = new ServerObjectPool();

        foreach (var item in items)
        {
            if (item.prefab != null)
            {
                _serverPool.InitPool(item);
                Debug.Log($"[服务端] 创建对象池: {item.Name} (初始数量: {item.initialAmount})");
            }
        }
        Debug.Log($"[服务端] 对象池初始化完成，共 {items.Count} 个池配置");
    }

    private GameObject ClientSpawn(GameObject prefab, Vector3 pos, Quaternion rot)
    {
        if (_clientPool == null)
        {
            Debug.LogError("客户端对象池不存在！");
            return Object.Instantiate(prefab, pos, rot);
        }
        return _clientPool.Get(prefab, pos, rot);
    }

    private void ClientDespawn(GameObject prefab, GameObject obj)
    {
        if (_clientPool == null || obj == null) return;
        _clientPool.Release(prefab, obj);
    }

    public void ServerDespawnObject(GameObject obj)
    {
        if (!NetworkServer.active || obj == null) return;
        NetworkIdentity identity = obj.GetComponent<NetworkIdentity>();
        if (identity != null && _assetIdToPrefab.TryGetValue(identity.assetId, out GameObject prefab))
        {
            ServerDespawnObject(prefab, obj);
        }
        else
        {
            Debug.LogWarning($"找不到对象 {obj.name} 对应的预制体，直接销毁");
            NetworkServer.Destroy(obj);
        }
    }

    public GameObject ServerSpawnObject(GameObject prefab, Vector3 pos, Quaternion rot)
    {
        if (!NetworkServer.active)
        {
            Debug.LogError("非服务端环境，无法调用ServerSpawnObject");
            return null;
        }
        if (!_prefabToItem.ContainsKey(prefab))
        {
            Debug.LogError($"预制体 {prefab.name} 未配置对象池，无法Spawn");
            return null;
        }
        if (!NetworkManager.singleton.spawnPrefabs.Contains(prefab))
        {
            Debug.LogError($"[服务端] 预制体 {prefab.name} 未注册到 NetworkManager！");
            return null;
        }

        GameObject obj = _serverPool.Get(prefab, pos, rot);
        if (obj == null) return null;

        obj.transform.SetPositionAndRotation(pos, rot);
        NetworkServer.Spawn(obj);
        return obj;
    }

    public void ServerDespawnObject(GameObject prefab, GameObject obj)
    {
        if (!NetworkServer.active || obj == null) return;
        if (!_prefabToItem.ContainsKey(prefab))
        {
            Debug.LogError($"预制体 {prefab.name} 未配置对象池，无法Despawn");
            return;
        }
        _serverPool.Release(prefab, obj);
        NetworkServer.UnSpawn(obj);
    }

    public PoolItem GetPoolConfig(GameObject prefab)
    {
        _prefabToItem.TryGetValue(prefab, out var item);
        return item;
    }

    public void ClearClientRegistered()
    {
        _clientHandlersRegistered = false;
        Debug.Log("[客户端] 客户端预制体注册状态重置");
    }

    private void ClearServerPool()
    {
        if (_serverPool == null) return;
        _serverPool.ClearAll();
        Debug.Log("[服务端] 对象池已清空");
    }
    public void ShowassetIdToPrefab()
    {
        foreach (var kvp in _assetIdToPrefab)
        {
            string prefabName = kvp.Value != null ? kvp.Value.name : "null";
            Debug.Log($"[字典内容] AssetId: {kvp.Key} -> 预制体: {prefabName}");
        }
    }

   
}