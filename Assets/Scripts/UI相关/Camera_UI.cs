using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
public class Camera_UI : NetworkBehaviour
{
    public GameObject scopeOverlay;
    public string playerTag = "Player";
    public float maxWaitTime = 5f; // 最多等5秒，避免死循环
    bool isZooming =false;
    private Camera zoomCamera;

    void Start()
    {
        if (isServer) return;
        StartCoroutine(WaitForPlayer());
        scopeOverlay.transform.parent.gameObject.SetActive(false);
    }

    IEnumerator WaitForPlayer()
    {
        float timer = 0f;
        while (zoomCamera == null && timer < maxWaitTime)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
            if (playerObj != null)
            {
                Transform zoomCamTrans = playerObj.transform.GetChild(0). Find("ZoomCamera");
                if (zoomCamTrans != null)
                {
                    zoomCamera = zoomCamTrans.GetComponent<Camera>();
                    Debug.Log("成功找到 ZoomCamera！");
                    yield break; // 找到就退出
                }
            }

            timer += Time.deltaTime;
            yield return null; // 等待下一帧
        }

        if (zoomCamera == null)
        {
            Debug.LogError($"超时：{maxWaitTime}秒内未找到 Player 或 ZoomCamera！");
        }
    }

    void Update()
    {
        //bool isZooming = Input.GetMouseButton(1);
        

        if (Input.GetMouseButtonDown(1))
        {
            isZooming = !isZooming;
            SetScopeActive(isZooming);
        }
        
    }

    void SetScopeActive(bool active)
    {
        if(scopeOverlay.transform.parent.gameObject != null)
        {
            scopeOverlay.transform.parent.gameObject.SetActive(active);
        }
       
        if (scopeOverlay != null)
            scopeOverlay.SetActive(active);

        if (zoomCamera != null)
            zoomCamera.enabled = active;
    }
}
