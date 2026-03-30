using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
public class GunSet : NetworkBehaviour
{

    void Start()
    {
        if (!isServer)
        {
            GetComponent<NetworkTransformUnreliable>().enabled = true;
        }
    }

    private void FixedUpdate()
    {
        // 只在服务器执行物理检测
        if (!isServer) return;

        int playerLayer = LayerMask.NameToLayer("player");
        int weaponLayer = LayerMask.NameToLayer("gun");

        // 构建要忽略的层掩码（用位运算）
        int ignoreLayer = (1 << playerLayer) | (1 << weaponLayer);

        // 使用 ~ 操作符：取反 → 表示“除了 Player 和 Weapon 之外的所有层”
        LayerMask layermask = ~ignoreLayer;

        RaycastHit hit;
        if (Physics.Raycast(transform.position, Vector3.down, out hit, 0.17f, layermask))
        {
            // 服务器端修改状态
            GetComponent<Rigidbody>().isKinematic = true;
            GetComponent<Rigidbody>().useGravity = false;
            GetComponent<Collider>().isTrigger = true;

            // 通知所有客户端更新状态
            RpcSetGunState(true, false, true);
        }
    }

    public void Throw()
    {
        if (!isServer) return;

        Rigidbody GunRb = GetComponent<Rigidbody>();
        Collider gunCol = GetComponent<Collider>();
        Vector3 throwVelocity = transform.forward * 5f;

        if (GunRb != null)
        {
            // 关键：先改 kinematic 再设速度
            GunRb.isKinematic = false;
            GunRb.useGravity = true;
            GunRb.velocity = throwVelocity;
            GunRb.angularVelocity = Vector3.zero;
        }

        if (gunCol != null)
        {
            gunCol.isTrigger = false;
        }

        // 通知所有客户端同步状态和速度
        RpcSetGunState(false, true, false, throwVelocity);

        Debug.Log($"丢出 {gameObject.name}，速度: {throwVelocity}");
        Debug.Log($"{gameObject.name}: isKinematic={GetComponent<Rigidbody>().isKinematic}, useGravity={GetComponent<Rigidbody>().useGravity}");
    }

    [ClientRpc]
    void RpcSetGunState(bool isKinematic, bool useGravity, bool isTrigger)
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        Collider col = GetComponent<Collider>();

        if (rb != null)
        {
            rb.isKinematic = isKinematic;
            rb.useGravity = useGravity;
        }

        if (col != null)
        {
            col.isTrigger = isTrigger;
        }
    }

    [ClientRpc]
    void RpcSetGunState(bool isKinematic, bool useGravity, bool isTrigger, Vector3 velocity)
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        Collider col = GetComponent<Collider>();

        if (rb != null)
        {
            rb.isKinematic = isKinematic;
            rb.useGravity = useGravity;

            // 如果不是 kinematic，可以设置速度
            if (!isKinematic)
            {
                rb.velocity = velocity;
                rb.angularVelocity = Vector3.zero;
            }
        }

        if (col != null)
        {
            col.isTrigger = isTrigger;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, Vector3.down * 0.17f);
    }

}
