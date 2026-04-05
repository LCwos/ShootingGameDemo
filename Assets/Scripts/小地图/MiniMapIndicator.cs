using Mirror;
using UnityEngine;
using UnityEngine.UI;

public class MiniMapIcon : MonoBehaviour
{
    [Header("小地图图标预制体(UGUI Image)")]
    public GameObject iconPrefab;

    private GameObject _icon;
    private RectTransform _minimapUI;
    private Camera _miniCam;

    void Start()
    {
        if (!NetworkClient.active) return;
        // 赋值：提前给小地图相机打Tag=MiniMapCam，RawImage打Tag=MiniMapUI
        _miniCam = GameObject.FindWithTag("MiniMapCam").GetComponent<Camera>();
        _minimapUI = GameObject.FindWithTag("MiniMapUI").GetComponent<RectTransform>();

        // 生成图标到小地图UI下
        _icon = Instantiate(iconPrefab, _minimapUI);
    }

    void LateUpdate()
    {
        if (_miniCam == null || _icon == null) return;
        if (!NetworkClient.active) return;
        // 1. 把敌人世界点 → 小地图相机的视口坐标(0~1)
        Vector3 viewPos = _miniCam.WorldToViewportPoint(transform.position);

        // 2. 判断是否在相机视野内
        bool inBounds = viewPos.x >= 0f && viewPos.x <= 1f && viewPos.y >= 0f && viewPos.y <= 1f;

        Vector2 uiPos;
        if (inBounds)
        {
            uiPos = ViewportToUI(viewPos);
        }
        else
        {
            uiPos = CalcEdgeIconPos(viewPos);
        }

        // 赋值图标位置
        _icon.GetComponent<RectTransform>().anchoredPosition = uiPos;
    }

    // 视口坐标转小地图UI锚点坐标
    Vector2 ViewportToUI(Vector3 viewPos)
    {
        Rect rect = _minimapUI.rect;
        float x = (viewPos.x - 0.5f) * rect.width;
        float y = (viewPos.y - 0.5f) * rect.height;
        return new Vector2(x, y);
    }

    // 超出范围：吸附到小地图边缘（核心）
    Vector2 CalcEdgeIconPos(Vector3 viewPos)
    {
        Rect rect = _minimapUI.rect;
        float halfW = rect.width / 2f;
        float halfH = rect.height / 2f;

        // 相对于中心点的方向向量
        Vector2 dir = new Vector2(viewPos.x - 0.5f, viewPos.y - 0.5f).normalized;

        // 求与矩形边缘交点
        float ratioX = halfW / Mathf.Abs(dir.x);
        float ratioY = halfH / Mathf.Abs(dir.y);
        float scale = Mathf.Min(ratioX, ratioY);

        return dir * scale;
    }

    void OnDestroy()
    {
        if (_icon != null) Destroy(_icon);
    }
}