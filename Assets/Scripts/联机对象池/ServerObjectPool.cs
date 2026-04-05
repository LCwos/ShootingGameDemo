using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ServerObjectPool
{
    private Dictionary<GameObject, Queue<GameObject>> _pools = new();//存储物体为flase的物体
    private Dictionary<GameObject, PoolItem> _poolConfigs = new();//将预制体设置与预制体连接
    private Dictionary<GameObject, int> _currentCounts = new();//存储该物体有多少

    // 初始化单个池（按 PoolItem 配置）
    public void InitPool(PoolItem item)
    {
        if (item.prefab == null || !item.prefab.GetComponent<NetworkIdentity>())
        {
            Debug.LogError($"预制体 {item.Name} 缺少 NetworkIdentity 组件");
            return;
        }

        _poolConfigs[item.prefab] = item;
        if (!_pools.ContainsKey(item.prefab))
        {
            _pools[item.prefab] = new Queue<GameObject>();
            _currentCounts[item.prefab] = 0;

            // 预生成初始数量
            for (int i = 0; i < item.initialAmount; i++)
            {
                GameObject newObj = CreateNewObject(item.prefab, false);
                _pools[item.prefab].Enqueue(newObj); 
            }
            Debug.Log($"[ServerObjectPool服务端池] 预创建 {item.initialAmount} 个 {item.Name}，全部设为 inactive");
        }
    }

    // 创建新逻辑物体（内部用）
    private GameObject CreateNewObject(GameObject prefab, bool setActive)
    {
        GameObject obj = Object.Instantiate(prefab);
        Debug.Log("server对象池初始化生成对象："+prefab.name);
        obj.SetActive(setActive);
        _currentCounts[prefab]++;
        return obj;
    }

    // 服务器获取物体
    public GameObject Get(GameObject prefab, Vector3 pos, Quaternion rot)
    {
        if (!NetworkServer.active || !_poolConfigs.ContainsKey(prefab)) return null;

        PoolItem config = _poolConfigs[prefab];
        GameObject obj =null;

        // 池内有闲置 → 取旧的
        if (_pools[prefab].Count > 0)
        {
            obj = _pools[prefab].Dequeue();
            obj.transform.SetPositionAndRotation(pos, rot);
            obj.SetActive(true);
        }
        // 没到最大数量 → 新建
        else if (_currentCounts[prefab] < config.maxAmount)
        {
            obj = CreateNewObject(prefab, true);
            obj.transform.SetPositionAndRotation(pos, rot);
        }
        // 超最大数量 → 临时创建
        else if (_currentCounts[prefab] >= config.maxAmount) 
        {
            Debug.LogWarning($"服务器池 {config.Name} 已达最大数量 {config.maxAmount}，临时创建物体");
            obj = Object.Instantiate(prefab, pos, rot);
            obj.SetActive(true);
            obj.AddComponent<TempPoolObject>().prefab = prefab;
        }

        ObjectReset[] resetComponents = obj.GetComponents<ObjectReset>();
        foreach (var reset in resetComponents)
        {
            reset.OnPoolSpawn();
        }
        Debug.Log("生成物体："+obj.name);
        return obj;
    }

    // 服务器回收物体
    public void Release(GameObject prefab, GameObject obj)
    {
        if (!NetworkServer.active || !_poolConfigs.ContainsKey(prefab) || obj == null) return;

        PoolItem config = _poolConfigs[prefab];
        TempPoolObject tempObj = obj.GetComponent<TempPoolObject>();
        // 临时物体 → 销毁
        if (tempObj != null)
        {
            Object.Destroy(obj);
            Object.Destroy(tempObj);
            return;
        }
        ObjectReset[] resetComponents = obj.GetComponents<ObjectReset>();
        foreach (var reset in resetComponents)
        {
            reset.OnPoolDespawn();
        }
        // 未超最大数量 → 回池
        if (_currentCounts[prefab] <= config.maxAmount)
        {
            obj.SetActive(false);
            _pools[prefab].Enqueue(obj);
        }
        // 超量 → 销毁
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
                    // 服务端需要先 UnSpawn
                    if (NetworkServer.active && obj != null)
                    {
                        NetworkServer.UnSpawn(obj);
                    }
                    Object.Destroy(obj);
                }
            }
        }

        _pools.Clear();
        _currentCounts.Clear();
        Debug.Log("[ServerObjectPool] 所有对象池已清空");
    }
    // 临时物体标记
    private class TempPoolObject : MonoBehaviour
    {
        public GameObject prefab;
    }
}
