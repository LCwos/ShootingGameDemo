using Mirror;
using UnityEngine;

public class PlayerMinimapIcon : MonoBehaviour
{
    [Header("小地图图标")]
    public GameObject iconPrefab;      // 玩家移动方向图标
    public GameObject camimagePrefab;  // 主相机视角图标
    private RectTransform _iconRect;
    private RectTransform _camRect;
    private PlayerMove _playerMove;

    void Start()
    {
        if (!NetworkClient.active) return;
        // 只给本地玩家显示图标
        if (!GetComponent<NetworkIdentity>().isLocalPlayer)
        {
            Destroy(this);
            return;
        }

        // 获取你的移动脚本
        _playerMove = GetComponent<PlayerMove>();

        // 创建小地图UI
        RectTransform minimapUI = GameObject.FindWithTag("MiniMapUI").GetComponent<RectTransform>();

        // === 玩家移动方向图标 ===
        GameObject icon = Instantiate(iconPrefab, minimapUI);
        _iconRect = icon.GetComponent<RectTransform>();
        _iconRect.anchoredPosition = Vector2.zero;
        _iconRect.sizeDelta = new Vector2(20, 20);

        // === 主相机视角图标 ===
        GameObject camicon = Instantiate(camimagePrefab, minimapUI);
        _camRect = camicon.GetComponent<RectTransform>();
        _camRect.anchoredPosition = Vector2.zero;
        _camRect.sizeDelta = new Vector2(10, 10);
    }

    void LateUpdate()
    {
        if (_iconRect == null || _camRect == null || _playerMove == null) return;

        // ==========================
        // 1. 玩家移动方向旋转（原有）
        // ==========================
        Vector3 dir = _playerMove.MoveDirection;
        if (dir.magnitude > 0.01f)
        {
            dir.Normalize();
            float angle = Vector3.SignedAngle(Vector3.forward, dir, Vector3.up);
            _iconRect.localEulerAngles = new Vector3(0, 0,-angle);
        }

        float camY = Camera.main.transform.eulerAngles.y; // 取相机Y轴旋转
        _camRect.localEulerAngles = new Vector3(0, 0,-camY);
    }

    void OnDestroy()
    {
        if (_iconRect != null) Destroy(_iconRect.gameObject);
        if (_camRect != null) Destroy(_camRect.gameObject);
    }
}