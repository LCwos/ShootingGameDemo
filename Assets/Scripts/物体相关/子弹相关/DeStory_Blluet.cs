using System.Collections;
using UnityEngine;
using Mirror;

public class DeStory_Blluet : NetworkBehaviour, ObjectReset
{
    public float maxLifeTime = 5f;
    private bool _hasHit = false;
    private Coroutine _lifeCoroutine;

    // 只做初始化，不启动协程
    private void Start()
    {
        _hasHit = false;
    }

    // 超时回收协程
    private IEnumerator LifeTimer()
    {
        yield return new WaitForSeconds(maxLifeTime);

        if (!_hasHit && isServer)
        {
            NetworkPoolManager.Instance.ServerDespawnObject(gameObject);
        }
    }

    // 碰撞命中
    private void OnTriggerEnter(Collider other)
    {
        if (!isServer) return;
        if (_hasHit) return;

        if (other.CompareTag("Gun") || other.CompareTag("Bullet"))
            return;

        _hasHit = true;
        NetworkPoolManager.Instance.ServerDespawnObject(gameObject);
    }


    // 对象池回收时：停止协程
    public void OnPoolDespawn()
    {

        if (NetworkClient.active) return;
        Debug.Log("DeStory_Blluet : OnPoolDespawn");
        if (_lifeCoroutine != null)
        {
            StopCoroutine(_lifeCoroutine);
            _lifeCoroutine = null;
        }
    }

    // 对象池生成时：先停旧协程 → 再开新协程
    public void OnPoolSpawn()
    {
       
        _hasHit = false;
        // 只有服务器管超时
        if (NetworkServer.active)
        { 
            Debug.Log("DeStory_Blluet : OnPoolSpawn");
            // 先停掉上一个协程（必须先写这个）
            if (_lifeCoroutine != null)
            {
                StopCoroutine(_lifeCoroutine);
                _lifeCoroutine = null;
            }

            // 再启动新的计时
            _lifeCoroutine = StartCoroutine(LifeTimer());
        }
    }
}