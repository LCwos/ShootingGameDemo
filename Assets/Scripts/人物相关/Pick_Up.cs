using Mirror;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UIElements;

public class Pick_Up : NetworkBehaviour
{
    [SerializeField] private GameObject myPrefab;
    public Vector3 weaponPos = new Vector3(0.15f, 1f, 0.2f);   // 位置偏移
    public Vector3 weaponRot = new Vector3(5f, 180f, 0f);          // 旋转偏移

    // 核心修改1：添加SyncVar同步跟随状态到所有客户端
    [SyncVar(hook = nameof(OnIsFollowChanged))]
    private bool isFollow = false;

    // 核心修改2：用NetworkIdentity同步枪械，而非直接存GameObject（网络场景唯一标识）
    [SyncVar]
    private NetworkIdentity targetGunNetId;
    private GameObject targetGun => targetGunNetId != null ? targetGunNetId.gameObject : null;

    public float followSmoothSpeed = 25f;
    public float distance;
    private void Start()
    {
        if (isOwned)
        {
            Debug.Log($"我是拥有者客户端，netId: {netId}");
        }
    }

    private void Update()
    {
        if (!isLocalPlayer)
        {
            return;
        }
        if (Input.GetKeyDown(KeyCode.G))
        {

            // 核心修改3：客户端仅发送命令，服务器执行丢弃逻辑
            CmdStopFollow();
        }
        if (Input.GetMouseButtonDown(0) && isFollow)
        {
            // 核心修改4：客户端仅发送命令，服务器执行射击逻辑
            CmdShoot();
        }


    }

    // 触发拾取/挂载枪械
    private void OnTriggerEnter(Collider other)
    {
        if (!isLocalPlayer)
        {
            return;
        }
        if (other.CompareTag("Gun") && !isFollow)
        {
            Debug.Log("触发枪械：" + other.gameObject.name);
            NetworkIdentity gunNetId = other.GetComponent<NetworkIdentity>();
            if (gunNetId != null)
            {
                // 核心修改5：客户端发送拾取命令，服务器执行
                CmdPickUpGun(gunNetId);
            }
        }
    }

    private void LateUpdate()
    {
        // 核心修改6：移除isLocalPlayer限制，所有客户端执行跟随（保证视觉同步）
        if (isOwned && isFollow && targetGun != null)
        {
            Follow();
        }
    }

    private void Follow()
    {

        if (targetGun == null) return;
        if (Camera.main == null) return;
        Vector3 targetPosition = transform.GetChild(1).TransformPoint(weaponPos);
        Quaternion targetRotation = transform.GetChild(1).rotation * Quaternion.Euler(weaponRot);

        targetGun.transform.position = Vector3.Lerp(
            targetGun.transform.position,
            targetPosition,
            Time.deltaTime * followSmoothSpeed
        );

        Ray ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        Vector3 lookDir = ray.direction;
        Quaternion targetRot = Quaternion.LookRotation(lookDir, Vector3.up);
        targetGun.transform.rotation = Quaternion.Slerp(targetGun.transform.rotation, targetRot, Time.deltaTime * followSmoothSpeed);
    }

    // 核心修改7：SyncVar钩子，同步状态到客户端
    private void OnIsFollowChanged(bool oldValue, bool newValue)
    {
        isFollow = newValue;
    }

    #region 服务器命令（Command）- 网络权威核心
    // 拾取枪械：客户端请求，服务器执行
    [Command(requiresAuthority = true)]
    private void CmdPickUpGun(NetworkIdentity gunNetId)
    {

        Debug.Log($"[Server] 玩家 {netId} 捡起枪 {gunNetId.netId}");
        targetGunNetId = gunNetId;
        isFollow = true;
        GameObject gun = gunNetId.gameObject;

        // 服务器端禁用枪械碰撞体
        Collider[] gunColliders = gun.GetComponentsInChildren<Collider>();
        foreach (var col in gunColliders)
        {
            col.enabled = false;
        }
        // 分配枪械权限给当前玩家
        gunNetId.AssignClientAuthority(connectionToClient);
    }

    // 丢弃枪械：客户端请求，服务器执行
    [Command(requiresAuthority = true)]
    private void CmdStopFollow()
    {
        if (isFollow && targetGun != null)
        {
            isFollow = false;

           GunSet gunset = targetGun.transform.GetComponent<GunSet>();
            if (gunset != null) 
            {
                gunset.Throw();
            }
            // 服务器端恢复枪械碰撞体
            Collider[] gunColliders = targetGun.GetComponentsInChildren<Collider>();
            foreach (var col in gunColliders)
            {
                col.enabled = true;
            }
            
            // 移除枪械权限
            targetGunNetId.RemoveClientAuthority();
            targetGunNetId = null;
            Debug.Log("停止跟随枪械");
        }
    }
    // 射击：客户端请求，服务器执行
    [Command(requiresAuthority = true)]
    private void CmdShoot()
    {
        if (targetGun == null || NetworkPoolManager.Instance == null) return;
        Vector3 d = new Vector3(0, 0.05f, 0);

        Vector3 targetPosition = targetGun.transform.position - d;
        Quaternion bulletRotation = targetGun.transform.rotation * Quaternion.Euler(90, 0, 0);

        GameObject bullet =NetworkPoolManager.Instance.ServerSpawnObject(myPrefab, targetPosition, bulletRotation);
       BulletMove bulletMove = bullet.GetComponent<BulletMove>();
        if (bulletMove != null)
        {
            Vector3 shootDirection = bulletRotation * Vector3.forward;
            bulletMove.SetDirection(-shootDirection);
        }
    }
    #endregion




}