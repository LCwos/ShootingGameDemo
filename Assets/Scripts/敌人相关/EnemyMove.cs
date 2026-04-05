using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using Mirror;

public class EnemyMove : NetworkBehaviour
{
    private GameObject player;
    private NavMeshAgent agent;
    private float d;
    public float ChaseDistance = 10f;

    // 添加：是否找到目标的标志
    private bool hasTarget = false;
    private Coroutine searchCoroutine;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        searchCoroutine = StartCoroutine(WaitForLocalPlayer());
    }

    IEnumerator WaitForLocalPlayer()
    {
        Debug.Log("开始寻找本地玩家...");

        while (true)
        {
            // 查找所有玩家对象
            GameObject[] allPlayers = GameObject.FindGameObjectsWithTag("Player");

            foreach (GameObject potentialPlayer in allPlayers)
            {
                // 检查是否有NetworkIdentity组件且是本地玩家
                NetworkIdentity identity = potentialPlayer.GetComponent<NetworkIdentity>();
                if (identity != null && identity.isLocalPlayer)
                {
                    player = potentialPlayer;
                    hasTarget = true;
                    Debug.Log($"Enemy找到了本地玩家：{player.name}");

                    // 停止协程
                    yield break;
                }
            }

            Debug.Log("未找到本地玩家，继续搜索...");
            yield return new WaitForSeconds(0.5f);
        }
    }

    void Update()
    {
        // 如果还没有目标，直接返回
        if (!hasTarget || player == null) return;

        // 如果玩家被销毁了，重新开始搜索
        if (player == null)
        {
            hasTarget = false;
            searchCoroutine = StartCoroutine(WaitForLocalPlayer());
            return;
        }

        // 计算距离
        d = Vector3.Distance(player.transform.position, this.transform.position);

        // 追逐逻辑
        if (d < ChaseDistance)
        {
            agent.SetDestination(player.transform.position);
        }
        else if (agent.hasPath)  // 只在有路径时重置
        {
            agent.ResetPath();
        }
    }

    // 添加：玩家离开时处理
    void OnPlayerDisconnected()
    {
        player = null;
        hasTarget = false;

        // 如果玩家断开连接，重新开始搜索
        if (searchCoroutine != null)
            StopCoroutine(searchCoroutine);

        searchCoroutine = StartCoroutine(WaitForLocalPlayer());
    }

    // 添加：对象销毁时清理
    void OnDestroy()
    {
        if (searchCoroutine != null)
        {
            StopCoroutine(searchCoroutine);
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, ChaseDistance);
        
    }
}
