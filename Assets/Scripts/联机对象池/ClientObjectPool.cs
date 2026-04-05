using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ClientObjectPool
{
    private Dictionary<GameObject, Queue<GameObject>> _pools = new();
    private Dictionary<GameObject, PoolItem> _poolConfigs = new();
    private Dictionary<GameObject, int> _currentCounts = new();

    // 新增：只注册配置，不创建对象（用于 Awake 中）
    public void RegisterConfig(PoolItem item)
    {
        if (item.prefab == null) return;

        if (!_poolConfigs.ContainsKey(item.prefab))
        {
            _poolConfigs[item.prefab] = item;
            _pools[item.prefab] = new Queue<GameObject>();
            _currentCounts[item.prefab] = 0;
            Debug.Log($"[ClientObjectPool] 注册配置: {item.Name}");
        }
    }

    // 原有的 InitPool 方法（创建对象）
    public void InitPool(PoolItem item)
    {
        if (item.prefab == null) return;

        // 确保配置已注册
        if (!_poolConfigs.ContainsKey(item.prefab))
        {
            RegisterConfig(item);
        }

        // 如果已经有对象了，不重复创建
        if (_currentCounts[item.prefab] > 0) return;

        // 预生成初始数量
        for (int i = 0; i < item.initialAmount; i++)
        {
            GameObject newObj = CreateNewObject(item.prefab, false);
            _pools[item.prefab].Enqueue(newObj);
        }

        Debug.Log($"[客户端池] 初始化 {item.Name}，创建 {item.initialAmount} 个对象");
    }

    private GameObject CreateNewObject(GameObject prefab, bool setActive)
    {
        GameObject obj = Object.Instantiate(prefab);
        Debug.Log("client对象池初始化生成对象：" + prefab.name);
        obj.SetActive(setActive);
        _currentCounts[prefab]++; // 总数量+1
        return obj;
    }

    public GameObject Get(GameObject prefab, Vector3 pos, Quaternion rot)
    {
        if (!_poolConfigs.ContainsKey(prefab))
        {
            Debug.LogError($"未配置预制体 {prefab.name} 的池参数");
            return null;
        }

        PoolItem config = _poolConfigs[prefab];
        GameObject obj;

        if (_pools[prefab].Count > 0)
        {
            obj = _pools[prefab].Dequeue();
            obj.transform.SetPositionAndRotation(pos, rot);
            obj.SetActive(true);
        }
        else if (_currentCounts[prefab] < config.maxAmount)
        {
            obj = CreateNewObject(prefab, true);
            obj.transform.SetPositionAndRotation(pos, rot);
        }
        else
        {
            Debug.LogWarning($"池 {config.Name} 已达最大数量 {config.maxAmount}，临时创建物体");
            obj = Object.Instantiate(prefab, pos, rot);
            obj.SetActive(true);
            obj.AddComponent<TempPoolObject>().prefab = prefab;
        }
        ObjectReset[] resetComponents = obj.GetComponents<ObjectReset>();
        foreach (var reset in resetComponents)
        {
            reset.OnPoolSpawn();
        }
        return obj;
    }

    public void Release(GameObject prefab, GameObject obj)
    {
        if (!_poolConfigs.ContainsKey(prefab) || obj == null) return;

        PoolItem config = _poolConfigs[prefab];
        TempPoolObject tempObj = obj.GetComponent<TempPoolObject>();

        if (tempObj != null)
        {
            Object.Destroy(obj);
            return;
        }
        ObjectReset[] resetComponents = obj.GetComponents<ObjectReset>();
        foreach (var reset in resetComponents)
        {
            reset.OnPoolDespawn();
        }
        if (_currentCounts[prefab] <= config.maxAmount)
        {
            obj.SetActive(false);
            _pools[prefab].Enqueue(obj);
        }
        else
        {
            Object.Destroy(obj);
            _currentCounts[prefab]--;
        }
    }

    public void ClearAll()
    {
        foreach (var kvp in _pools)
        {
            var queue = kvp.Value;
            while (queue.Count > 0)
            {
                GameObject obj = queue.Dequeue();
                if (obj != null)
                {
                    Object.Destroy(obj);
                }
            }
        }

        _pools.Clear();
        _currentCounts.Clear();
        Debug.Log("[ClientObjectPool] 所有对象池已清空");
    }
    private class TempPoolObject : MonoBehaviour
    {
        public GameObject prefab;
    }
}