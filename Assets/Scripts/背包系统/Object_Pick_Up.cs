using Mirror;
using Mirror.Examples.Common;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class Object_Pick_Up : NetworkBehaviour
{
    [Header("拾取设置")]
    public float pickupDistance = 3f;        // 最大拾取距离
    public LayerMask pickupLayer;            // 可拾取的层（可选，比 Tag 更高效）
    private Camera playerCamera;
    private UI_con uI_Con = UI_con.Instance;

    public override void OnStartLocalPlayer()
    {
        base.OnStartLocalPlayer();
        // 获取本地玩家相机（确保只在本地玩家运行）
        playerCamera = GetComponentInChildren<Camera>();
    }

    void Update()
    {
        if (!isLocalPlayer) return; // 只有本地玩家执行拾取检测

        CheckPickup();
    }

    private void CheckPickup()
    {;
        if (playerCamera == null) return;

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));

        if (Physics.Raycast(ray, out RaycastHit hit, pickupDistance, pickupLayer))
        {
            // 检查是否是可拾取的网络物品（必须带 NetworkIdentity 和 Item_Messages）
            if (hit.collider.TryGetComponent<NetworkIdentity>(out var netId) &&
                hit.collider.TryGetComponent<Item_Messages>(out var itemMsg))
            {
                uI_Con?.showpickup(uI_Con.pickupobject);

                if (Input.GetKeyDown(KeyCode.F))
                {
                    // 发送命令给服务器：请求拾取这个 NetId 的物品
                    CmdRequestPickup(netId.netId);
                }
            }
            else
            {
                uI_Con?.hidepickup(uI_Con.pickupobject);
            }
        }
        else
        {
            uI_Con?.hidepickup(uI_Con.pickupobject);
        }
    }

    // ========== 服务端执行 ==========
    [Command]
    private void CmdRequestPickup(uint targetNetId)
    {
        // 1. 验证目标是否存在
        if (!NetworkServer.active || !NetworkServer.spawned.TryGetValue(targetNetId, out NetworkIdentity target))
        {
            return; // 物品已被拾取或不存在
        }

        // 2. 验证距离（防止远距离作弊）
        float distance = Vector3.Distance(transform.position, target.transform.position);
        if (distance > pickupDistance)
        {
            return; // 距离太远，拒绝
        }

        // 3. 获取物品数据
        if (!target.TryGetComponent<Item_Messages>(out var itemMsg))
        {
            return;
        }

        Item packageItem = itemMsg.Item;

        // 4. 添加到背包
        if (TryGetComponent<PlayerPackage>(out var package))
        {
            package.ServerAddItem(packageItem.ID);
        }
        else
        {
            Debug.LogWarning("玩家缺少 PlayerInventory 组件！");
        }
        // 5. 销毁物品（服务端权威）
        NetworkPoolManager.Instance.ServerDespawnObject(target.gameObject);
    }
}
