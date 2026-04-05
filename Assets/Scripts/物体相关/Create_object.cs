using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.Serialization;
using UnityEngine;
using UnityEngine.AI;
using Debug = UnityEngine.Debug;
public class Create_object : NetworkBehaviour
{

    [Serializable]
    public class span
    {
        [Header("生成设置")]
        public GameObject prefab;
        public int spawnCount = 10;       // 生成数量
        public float spawnRadius = 10f;   // 生成半径
        public float checkRadius = 1f;    // 检查点有效性的半径
        public LayerMask walkableMask;    // 可行走层
    }

    public List<span> spans;

    // 记录已生成的对象
    private List<GameObject> spawnedObjects = new List<GameObject>();

    [Server]
    public override void OnStartServer()
    {
        base.OnStartServer();
        Debug.Log($"OnStartServer 被调用！服务器激活状态: {NetworkServer.active}");
        NetworkPoolManager.Instance.InitializeServer();
        // 启动时生成
        StartCoroutine(SpawnRandomObjects());
    }
    
    [Server]
    IEnumerator SpawnRandomObjects()
    {
        yield return null;

        foreach (span item in spans)
        {
            if (item.prefab == null || !item.prefab.GetComponent<NetworkIdentity>())
            {
                Debug.LogError($"跳过生成：预制体 {item.prefab?.name ?? "空"} 无效或缺少 NetworkIdentity");
                continue;
            }
            // 校验预制体是否已注册到 NetworkManager
            if (!NetworkManager.singleton.spawnPrefabs.Contains(item.prefab))
            {
                Debug.LogError($"跳过生成：预制体 {item.prefab.name} 未注册到 NetworkManager");
                continue;
            }
            if (NetworkManager.singleton.spawnPrefabs.Contains(item.prefab))
            {
                Debug.Log($"预制体 {item.prefab.name} 注册到 NetworkManager");
            }
            for (int i = 0; i < item.spawnCount; i++)
            {
                Vector3 randomPoint = GetRandomNavMeshPosition(item.spawnRadius, item.checkRadius, item.walkableMask);

                if (randomPoint != Vector3.negativeInfinity)
                {
                    randomPoint.y = GetObjectHeight(item.prefab);   
                    // 记录生成的对象
                    GameObject newObj = NetworkPoolManager.Instance.ServerSpawnObject(item.prefab, randomPoint, Quaternion.identity);
                    if (newObj != null)
                    {
                        spawnedObjects.Add(newObj);
                    }
                }
            }
        }
    }

    float GetObjectHeight(GameObject prefab)
    {
        Renderer ren = prefab.GetComponent<Renderer>();
        if (ren != null)
        {
            Collider collider = prefab.GetComponent<Collider>();
            if (collider != null)
            {
                return collider.bounds.max.y;
            }
        }

        // 默认值
        return 0.15f;
    }

    // 获取导航网格上的随机位置
    Vector3 GetRandomNavMeshPosition(float spawnRadius, float checkRadius, LayerMask walkableMask)
    {
        // 尝试最多30次找到有效点
        for (int i = 0; i < 30; i++)
        {
            // 在半径内随机一个点
            Vector3 randomDirection = UnityEngine.Random.insideUnitSphere * spawnRadius;
            randomDirection += transform.position;

            // 导航网格取样
            if (NavMesh.SamplePosition(randomDirection, out NavMeshHit hit, spawnRadius, NavMesh.AllAreas))
            {
                // 检查点是否有效（不在障碍物上）
                if (IsPositionValid(hit.position, checkRadius, walkableMask))
                {
                    return hit.position;
                }
            }
        }

        Debug.LogWarning("未能找到有效的导航网格位置！设置为v3(0,0,0)");
        return Vector3.zero;
    }

    // 检查位置是否有效
    bool IsPositionValid(Vector3 position, float checkRadius, LayerMask walkableMask)
    {
        // 检查是否有障碍物
        bool hasObstacle = Physics.CheckSphere(position, checkRadius, walkableMask);

        // 检查是否太靠近其他对象
        Collider[] colliders = Physics.OverlapSphere(position, checkRadius, walkableMask);
        bool tooCloseToOthers = colliders.Length > 0;

        return !hasObstacle && !tooCloseToOthers;
    }

    // 在Scene视图中显示生成范围（调试用）
    void OnDrawGizmosSelected()
    {
        foreach (span item in spans)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, item.spawnRadius);
        }
    }
}
