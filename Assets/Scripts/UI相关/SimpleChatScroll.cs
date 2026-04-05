using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class SimpleChatScroll : MonoBehaviour
{
    public Text chatText;        // 聊天文本
    public Scrollbar scrollbar;  // 滚动条

    [Header("消息设置")]
    [SerializeField] private int maxMessages = 20;  // 最大消息数

    private List<string> messageList = new List<string>();  // 存储消息的列表

    void Start()
    {
        // 监听滚动条变化
        if (scrollbar != null)
        {
            scrollbar.onValueChanged.AddListener(OnScroll);
        }
    }

    // 添加新消息
    public void AddMessage(string message)
    {
        // 1. 添加到列表
        messageList.Insert(0, message);  // 新消息在最前面

        // 2. 检查是否超过最大消息数
        if (messageList.Count > maxMessages)
        {
            // 删除最旧的消息（最后面的）
            messageList.RemoveAt(messageList.Count - 1);
        }

        // 3. 更新文本显示
        UpdateTextDisplay();

        // 4. 自动滚动到顶部（最新消息）
        ScrollToTop();
    }

    // 更新文本显示
    void UpdateTextDisplay()
    {
        if (chatText == null) return;

        // 把所有消息拼接成文本
        string fullText = "";
        foreach (string msg in messageList)
        {
            fullText += msg + "\n";
        }

        // 移除最后一个多余的换行符
        if (fullText.EndsWith("\n"))
        {
            fullText = fullText.Substring(0, fullText.Length - 1);
        }

        chatText.text = fullText;
    }

    // 滚动到顶部（最新消息）
    void ScrollToTop()
    {
        if (scrollbar != null)
        {
            scrollbar.value = 1f;  // 1 = 顶部
        }
    }

    // 滚动到底部（最旧消息）
    public void ScrollToBottom()
    {
        if (scrollbar != null)
        {
            scrollbar.value = 0f;  // 0 = 底部
        }
    }

    // 清空所有消息
    public void ClearAllMessages()
    {
        messageList.Clear();
        chatText.text = "";
    }

    // 获取当前消息数量
    public int GetMessageCount()
    {
        return messageList.Count;
    }

    // 获取最旧的消息
    public string GetOldestMessage()
    {
        if (messageList.Count > 0)
        {
            return messageList[messageList.Count - 1];
        }
        return "";
    }

    // 获取最新的消息
    public string GetLatestMessage()
    {
        if (messageList.Count > 0)
        {
            return messageList[0];
        }
        return "";
    }

    // 滚动条被拖动时
    void OnScroll(float value)
    {
        // value: 0=底部, 1=顶部
        // 这里可以根据需要调整显示内容
    }

    void OnDestroy()
    {
        if (scrollbar != null)
        {
            scrollbar.onValueChanged.RemoveListener(OnScroll);
        }
    }
}