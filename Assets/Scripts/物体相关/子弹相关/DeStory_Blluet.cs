using System.Collections;
using UnityEngine;
using Mirror;

public class DeStory_Blluet : NetworkBehaviour
{
    public float maxLifeTime = 5f;
    private bool _hasHit = false;

    private void Start()
    {
        //  只在服务器启动计时器
        if (isServer)
        {
            StartCoroutine(LifeTimer());
        }
    }

    private IEnumerator LifeTimer()
    {
        yield return new WaitForSeconds(maxLifeTime);

        // 时间到，直接回收（ServerDespawnObject 会自动判断）
        if (!_hasHit)
        {
            NetworkPoolManager.Instance.ServerDespawnObject(gameObject);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        //  只在服务器处理碰撞
        if (!isServer) return;

        if (_hasHit) return;

        // 过滤
        if (other.CompareTag("Gun") || other.CompareTag("Bullet"))
            return;

        _hasHit = true;

        // 处理伤害...
      

        // 命中后直接回收
        NetworkPoolManager.Instance.ServerDespawnObject(gameObject);
    }
}