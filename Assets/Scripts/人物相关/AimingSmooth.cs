using Mirror;
using UnityEngine;

public class AimingSmooth : NetworkBehaviour
{
    [Header("摄像机设置")]
    public Camera playerCamera;              // 主摄像机
    public float normalFOV = 60f;            // 正常视野
    public float aimingFOV = 30f;            // 开镜视野
    public float aimDuration = 0.2f;         // 平滑过渡时间（秒）

    [Header("开镜动画（可选）")]
    public Animator weaponAnimator;           // 武器模型的 Animator

    [SyncVar(hook = nameof(OnAimingChanged))]
    private bool isAiming = false;

    private float currentFOV;
    private float aimLerpVelocity;

    void Start()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;
        currentFOV = normalFOV;
        playerCamera.fieldOfView = currentFOV;
    }

    void Update()
    {
        if (!isLocalPlayer) return;

        // 右键按住开镜，松开关镜
        if (Input.GetMouseButton(1))
        {
            if (!isAiming)
                CmdSetAiming(true);
        }
        else
        {
            if (isAiming)
                CmdSetAiming(false);
        }

        // 平滑过渡 FOV
        float targetFOV = isAiming ? aimingFOV : normalFOV;
        currentFOV = Mathf.SmoothDamp(currentFOV, targetFOV, ref aimLerpVelocity, aimDuration);
        playerCamera.fieldOfView = currentFOV;
    }

    [Command]
    void CmdSetAiming(bool aiming)
    {
        isAiming = aiming;
    }

    void OnAimingChanged(bool oldValue, bool newValue)
    {
        // 非本地玩家收到同步时，可以触发动画（例如武器抬高）
        if (!isLocalPlayer && weaponAnimator != null)
        {
            weaponAnimator.SetBool("isAiming", newValue);
        }
        // 本地玩家也可以触发自己的动画
        if (isLocalPlayer && weaponAnimator != null)
        {
            weaponAnimator.SetBool("isAiming", newValue);
        }
    }
}