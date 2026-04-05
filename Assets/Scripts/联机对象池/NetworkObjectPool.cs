using Mirror;
using System.Collections.Generic;
using UnityEngine;

public class NetworkObjectPool : NetworkBehaviour
{
    public static NetworkObjectPool Instance;

    [System.Serializable]
    public class PoolItem
    {
        public string name;
        public GameObject prefab;
        public int initialAmount = 10;
        public int maxAmount = 100;
    }

    public List<PoolItem> items;

    // 简化：只用一个池子，对象状态通过 isActive 判断
    private Dictionary<string, Queue<GameObject>> pools = new Dictionary<string, Queue<GameObject>>();
    private Dictionary<GameObject, string> objectToType = new Dictionary<GameObject, string>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    [Server]
    public override void OnStartServer()
    {
        base.OnStartServer();
        InitializeAllPools();
    }

    [Server]
    void InitializeAllPools()
    {
        foreach (PoolItem item in items)
        {
            CreatePool(item.name);
        }
        Debug.Log($"[NetworkObjectPool对象池] 初始化完成，共 {items.Count} 种对象");
    }

    [Server]
    void CreatePool(string itemName)
    {
        PoolItem item = items.Find(x => x.name == itemName);
        if (item == null) return;

        Queue<GameObject> pool = new Queue<GameObject>();
        GameObject parent = new GameObject(itemName + "Pool");
        parent.transform.parent = transform;

        for (int i = 0; i < item.initialAmount; i++)
        {
            GameObject obj = CreateObject(item, parent.transform, i);
            pool.Enqueue(obj);
        }

        pools[itemName] = pool;
    }

    [Server]
    GameObject CreateObject(PoolItem item, Transform parent, int index)
    {
        GameObject obj = Instantiate(item.prefab, Vector3.zero, Quaternion.identity, parent);
        obj.name = $"{item.name}_{index}";
        obj.SetActive(false);

        NetworkIdentity identity = obj.GetComponent<NetworkIdentity>();
        identity.sceneId = 0;  // 确保不是场景对象

        objectToType[obj] = item.name;
        return obj;
    }

    [Server]
    public GameObject Spawn(string itemName, Vector3 position, Quaternion rotation)
    {
        if (!pools.ContainsKey(itemName))
        {
            Debug.LogError($"[对象池] 找不到: {itemName}");
            return null;
        }

        PoolItem item = items.Find(x => x.name == itemName);
        Queue<GameObject> pool = pools[itemName];

        GameObject obj;
        if (pool.Count > 0)
        {
            obj = pool.Dequeue();
        }
        else
        {
            // 扩容
            GameObject parent = GameObject.Find(itemName + "Pool");
            obj = CreateObject(item, parent?.transform, items.Count);
            Debug.Log($"[对象池] 扩容: {itemName}");
        }
        ObjectReset[] resetComponents = obj.GetComponents<ObjectReset>();
        foreach (var reset in resetComponents)
        {
            reset.OnPoolSpawn();
        }
        // 设置位置并激活
        obj.transform.position = position;
        obj.transform.rotation = rotation;
        obj.SetActive(true);

        NetworkServer.Spawn(obj);

        return obj;
    }

    [Command(requiresAuthority = false)]
    public void CmdRequestDespawn(uint netId, NetworkConnectionToClient sender = null)
    {
        if (!isServer) return;

        if (NetworkServer.spawned.TryGetValue(netId, out NetworkIdentity identity))
        {
            Despawn(identity.gameObject);
        }
    }

    [Server]
    public void Despawn(GameObject obj)
    {
        if (obj == null) return;

        if (!objectToType.TryGetValue(obj, out string itemName))
        {
            Debug.LogError($"[对象池] 未知类型: {obj.name}");
            return;
        }

        ObjectReset[] resetComponents = obj.GetComponents<ObjectReset>();
        foreach (var reset in resetComponents)
        {
            reset.OnPoolSpawn();
        }
        NetworkServer.UnSpawn(obj);

        obj.SetActive(false);
        pools[itemName].Enqueue(obj);
    }

    [Server]
    public void DespawnAll()
    {
        foreach (var pool in pools.Values)
        {
            foreach (var obj in pool)
            {
                if (obj.activeInHierarchy)
                {
                    NetworkServer.UnSpawn(obj);
                    obj.SetActive(false);
                }
            }
        }
    }
}
