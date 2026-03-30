using UnityEngine;

public class MouseControl : MonoBehaviour
{
    [Header("鼠标配置")]
    [Tooltip("是否默认隐藏并固定鼠标")]
    public bool defaultLockMouse = false;

    private bool isMouseLocked = false; // 记录当前逻辑状态



    public static MouseControl instance;

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        // 初始化鼠标状态
        SetMouseLock(defaultLockMouse);
    }

    private void Update()
    {
        // 示例：按 LeftAlt 临时解锁（可自定义触发条件）
        bool shouldUnlock = Input.GetKey(KeyCode.LeftAlt);

        // 只有状态变化时才更新
        if (shouldUnlock && isMouseLocked)
        {
            UnlockMouse();
        }
        else if (!shouldUnlock && !isMouseLocked)
        {
            LockMouse();
        }
    }

    /// <summary>
    /// 锁定鼠标（隐藏+固定在屏幕中心）
    /// </summary>
    public void LockMouse()
    {
        SetMouseLock(true);
    }

    /// <summary>
    /// 释放鼠标（显示+可自由移动）
    /// </summary>
    public void UnlockMouse()
    {
        SetMouseLock(false);
    }

    /// <summary>
    /// 内部统一设置方法，避免重复调用
    /// </summary>
    private void SetMouseLock(bool lockState)
    {
        if (isMouseLocked == lockState) return; // 状态未变，直接返回

        isMouseLocked = lockState;

        if (lockState)
        {
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;

        }
        else
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

        }
    }

    // 其他辅助方法（按需调用，不自动触发）
    public void HideMouseOnly()
    {
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.None;
        isMouseLocked = false; // 注意：这不算“锁定”
    }

    public void ConfineMouseInWindow()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.Confined;
        isMouseLocked = false;
    }

    // 游戏失去焦点时自动释放鼠标
    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            UnlockMouse();
        }
        else
        {
            // 切回时恢复到“期望状态”（不是强制锁定！）
            SetMouseLock(defaultLockMouse);
        }
    }

    // 防止退出游戏后鼠标仍隐藏
    private void OnDestroy()
    {
        UnlockMouse();
    }

}