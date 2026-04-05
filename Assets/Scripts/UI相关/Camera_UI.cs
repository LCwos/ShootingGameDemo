using System.Collections;
using UnityEngine;
using Mirror;

public class Camera_UI : NetworkBehaviour
{
    public GameObject scopeOverlayParent;    // 整个瞄准镜 UI 的父物体（包含 CircleMask 和 RawImage）
    public string playerTag = "Player";
    public float maxWaitTime = 5f;

    [Header("开镜平滑参数")]
    public float normalFOV = 60f;
    public float aimingFOV = 30f;
    public float aimDuration = 0.2f;

    private bool isZooming = false;
    private Camera zoomCamera;                // 用于渲染放大的摄像机
    private float currentZoomFOV;
    private float aimLerpVelocity;
    private Coroutine closeScopeCoroutine;

    void Start()
    {
        if (isServer) return;
        StartCoroutine(WaitForPlayer());
        // 初始隐藏瞄准镜 UI
        if (scopeOverlayParent != null)
            scopeOverlayParent.SetActive(false);
    }

    IEnumerator WaitForPlayer()
    {
        float timer = 0f;
        while (zoomCamera == null && timer < maxWaitTime)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
            if (playerObj != null)
            {
                Transform zoomCamTrans = playerObj.transform.GetChild(0).Find("ZoomCamera");
                if (zoomCamTrans != null)
                {
                    zoomCamera = zoomCamTrans.GetComponent<Camera>();
                    Debug.Log("成功找到 ZoomCamera！");
                    currentZoomFOV = normalFOV;
                    zoomCamera.fieldOfView = currentZoomFOV;
                    // ZoomCamera 可以始终保持启用（因为它渲染到 RenderTexture，不会覆盖主摄像机）
                    // 如果你希望节省性能，也可以只在开镜时启用，但这里保持启用也可以
                    zoomCamera.enabled = true;
                    yield break;
                }
            }
            timer += Time.deltaTime;
            yield return null;
        }
        if (zoomCamera == null)
            Debug.LogError($"超时：{maxWaitTime}秒内未找到 Player 或 ZoomCamera！");
    }

    void Update()
    {
        if (isServer) return;
        if (zoomCamera == null) return;

        // 右键按下切换开镜状态
        if (Input.GetMouseButtonDown(1))
        {
            isZooming = !isZooming;
            if (isZooming)
                OpenScope();
            else
                CloseScope();
        }

        // 始终平滑 ZoomCamera 的 FOV
        float targetFOV = isZooming ? aimingFOV : normalFOV;
        currentZoomFOV = Mathf.SmoothDamp(currentZoomFOV, targetFOV, ref aimLerpVelocity, aimDuration);
        zoomCamera.fieldOfView = currentZoomFOV;
    }

    void OpenScope()
    {
        // 取消正在进行的关镜协程
        if (closeScopeCoroutine != null)
            StopCoroutine(closeScopeCoroutine);
        // 显示瞄准镜 UI（RawImage 会显示 ZoomCamera 渲染的纹理）
        if (scopeOverlayParent != null)
            scopeOverlayParent.SetActive(true);
    }

    void CloseScope()
    {
        // 启动协程，延迟隐藏 UI，等待 FOV 平滑恢复
        if (closeScopeCoroutine != null)
            StopCoroutine(closeScopeCoroutine);
        closeScopeCoroutine = StartCoroutine(CloseScopeCoroutine());
    }

    IEnumerator CloseScopeCoroutine()
    {
        // 等待平滑恢复完成（FOV 从 aimingFOV 变回 normalFOV 所需时间）
        yield return new WaitForSeconds(aimDuration);
        // 恢复完成后，隐藏瞄准镜 UI
        if (scopeOverlayParent != null)
            scopeOverlayParent.SetActive(false);
        // 注意：此时 isZooming 已经为 false，ZoomCamera 的 FOV 已恢复正常
        // ZoomCamera 可以保持启用，或者你也可以在此处禁用（下次开镜再启用）
        // 为了性能，可以取消下面这行的注释
        // zoomCamera.enabled = false;
    }
}