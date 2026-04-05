using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;


// 认证消息（客户端发给服务器）
public struct AuthMessage : NetworkMessage
{
    public string token;
    public int userId;
    public string username;
}

// 认证结果（服务器返回给客户端）
public struct AuthResultMessage : NetworkMessage
{
    public bool success;
    public int userId;
    public string username;
}

// 踢人消息（服务器通知客户端被踢）
public struct KickMessage : NetworkMessage
{
    public string reason;  // 被踢原因
}

public class NetWorkManager : NetworkManager
{
    [Header("物品配置")]
    public Item_List item;

    [Header("登录系统")]
    public GameAPIManager apiManager;
    public GameObject loginPanel;
    public GameObject gamePanel;

    // 认证信息
    private string authToken;

    public bool isAuthenticated { get; private set; }
    public string playerUsername { get; private set; }
    public int playerUserId { get; private set; }

    // 管理在线用户（key: userId, value: 连接）
    private Dictionary<int, NetworkConnectionToClient> activeUsers = new Dictionary<int, NetworkConnectionToClient>();

    public override void Awake()
    {
        Debug.Log("[NetWorkManager] Awake 开始执行！时间：" + Time.time);
        base.Awake();
        ItemDatabase.Initialize(item);
    }

    public override void Start()
    {
        if (NetworkServer.active && !NetworkClient.active)
        {
            Debug.Log("纯服务器模式运行");
            base.Start();
            return;
        }

        if (loginPanel != null) loginPanel.SetActive(true);
        if (gamePanel != null) gamePanel.SetActive(false);
    }

    // 登录成功后调用（由 LoginUIController 调用）
    public void OnLoginSuccess(string username, int userId, string token)
    {
        Debug.Log($"=== 登录成功: {username} (ID:{userId}) ===");
        if (NetworkPoolManager.Instance == null)
        {
            Debug.LogError("NetworkPoolManager.Instance == null");
            return;
        }
        NetworkPoolManager.Instance.InitializeClient();//初始化客户端对象池保证了一个进程只有一个客户端对象池实例
        NetworkPoolManager.Instance.RegisterAllClientHandlers();//注册客户端预制体
        isAuthenticated = true;
        playerUsername = username;
        playerUserId = userId;
        authToken = token;

        // 保存到 PlayerPrefs
        PlayerPrefs.SetInt("UserId", userId);
        PlayerPrefs.SetString("Username", username);
        PlayerPrefs.SetString("AuthToken", token);
        PlayerPrefs.Save();

        StartCoroutine(DelayedUISetup());

    }


    IEnumerator DelayedUISetup()
    {
        yield return null;

        if (loginPanel != null) loginPanel.SetActive(false);
        if (gamePanel != null) gamePanel.SetActive(true);

        yield return null;

        // 修改：不再预先加载背包数据，直接连接游戏服务器
        ConnectToGameServer();
    }

    // 连接到游戏服务器
    public void ConnectToGameServer()
    {
        if (!isAuthenticated || string.IsNullOrEmpty(authToken))
        {
            Debug.LogError("未认证，无法连接游戏服务器");
            return;
        }

        Debug.Log($"连接游戏服务器，用户ID: {playerUserId}");
        StartClient();
    }

    // 客户端连接成功后，发送认证信息
    public override void OnClientConnect()
    {
        base.OnClientConnect();

        // 注册客户端消息处理器
        NetworkClient.RegisterHandler<AuthResultMessage>(OnAuthResult);
        NetworkClient.RegisterHandler<KickMessage>(OnKickMessage);  // 注册踢人消息

        // 发送认证消息给服务器
        AuthMessage msg = new AuthMessage
        {
            token = authToken,
            userId = playerUserId,
            username = playerUsername
        };

        NetworkClient.Send(msg);
        Debug.Log($"[Client] 已发送认证信息到服务器");
    }

    // 服务器端注册消息处理器
    public override void OnStartServer()
    {
        base.OnStartServer();
        NetworkServer.RegisterHandler<AuthMessage>(OnAuthMessage);
        Debug.Log("[Server] 认证消息处理器已注册");
    }

    // 服务器处理认证消息
    void OnAuthMessage(NetworkConnectionToClient conn, AuthMessage msg)
    {
        Debug.Log($"[Server] 收到认证请求 - 连接ID: {conn.connectionId}, 用户ID: {msg.userId}");
        StartCoroutine(VerifyTokenWithAuthServer(conn, msg));
    }

    IEnumerator VerifyTokenWithAuthServer(NetworkConnectionToClient conn, AuthMessage msg)
    {
        string url = $"{apiManager.serverUrl}/api/verify";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.SetRequestHeader("Authorization", "Bearer " + msg.token);

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseText = request.downloadHandler.text;
                VerifyResponse response = JsonUtility.FromJson<VerifyResponse>(responseText);

                if (response != null && response.valid)
                {
                    Debug.Log($"[Server] 用户 {msg.userId} 认证成功");

                    // 检查用户是否已在其他设备登录
                    if (activeUsers.ContainsKey(msg.userId))
                    {
                        Debug.Log($"[Server] 用户 {msg.userId} 已在其他设备登录，踢掉旧连接");

                        // 获取旧连接
                        NetworkConnectionToClient oldConn = activeUsers[msg.userId];
                        // 通知旧连接被踢
                        KickMessage kickMsg = new KickMessage { reason = "账号在其他设备登录" };
                        oldConn.Send(kickMsg);
                        yield return new WaitForSeconds(0.1f);
                        // 断开旧连接
                        oldConn.Disconnect();
                        // 移除旧记录
                        activeUsers.Remove(msg.userId);

                        // 等待一帧确保旧连接完全断开
                        yield return null;
                    }

                    // 记录新连接
                    activeUsers[msg.userId] = conn;
                    Debug.Log($"[Server] 用户 {msg.userId} 新连接已记录，当前在线用户数: {activeUsers.Count}");

                    // 认证成功，保存用户ID到连接
                    conn.authenticationData = msg.userId.ToString();

                    // 通知客户端认证成功
                    AuthResultMessage result = new AuthResultMessage
                    {
                        success = true,
                        userId = msg.userId,
                        username = msg.username
                    };
                    conn.Send(result);

                    // 继续正常的玩家添加流程
                    base.OnServerAddPlayer(conn);

                    // 找到刚创建的玩家对象，设置用户ID（传入token用于后续加载背包）
                    if (conn.identity != null)
                    {
                        PlayerPackage playerPackage = conn.identity.GetComponent<PlayerPackage>();
                        if (playerPackage != null)
                        {
                            playerPackage.SetUserId(msg.userId, msg.token);  // 修改：传入token
                        }
                    }
                }
                else
                {
                    Debug.LogWarning($"[Server] 用户 {msg.userId} 认证失败 - token无效");
                    SendAuthFailed(conn);
                }
            }
            else
            {
                Debug.LogError($"[Server] 验证请求失败: {request.error}");
                SendAuthFailed(conn);
            }
        }
    }

    void SendAuthFailed(NetworkConnectionToClient conn)
    {
        AuthResultMessage result = new AuthResultMessage { success = false };
        conn.Send(result);
        conn.Disconnect();
    }

    // 客户端处理认证结果
    void OnAuthResult(AuthResultMessage msg)
    {
        if (msg.success)
        {
            Debug.Log($"[Client] 认证成功，用户ID: {msg.userId}");
        }
        else
        {
            Debug.LogError("[Client] 认证失败，断开连接");
            StopClient();
        }
    }

    // 客户端处理踢人消息
    void OnKickMessage(KickMessage msg)
    {
        Debug.LogWarning($"[Client] 被服务器踢出: {msg.reason}");
        NetworkPoolManager.Instance.ClearClientRegistered();
        // 显示提示信息
        if (loginPanel != null)
        {
            LoginUIController loginUI = FindObjectOfType<LoginUIController>();
            if (loginUI != null)
            {
                loginUI.ShowKickMessage(msg.reason);
            }
        }

        // 断开连接
        StopClient();
    }

    // 连接断开时清理在线用户记录
    public override void OnServerDisconnect(NetworkConnectionToClient conn)
    {
        // 查找并移除这个连接对应的用户
        int? disconnectedUserId = null;
        foreach (var kvp in activeUsers)
        {
            if (kvp.Value == conn)
            {
                disconnectedUserId = kvp.Key;
                break;
            }
        }

        if (disconnectedUserId.HasValue)
        {
            activeUsers.Remove(disconnectedUserId.Value);
            Debug.Log($"[Server] 用户 {disconnectedUserId.Value} 断开连接，当前在线用户数: {activeUsers.Count}");
        }

        base.OnServerDisconnect(conn);
    }

    public override void OnServerAddPlayer(NetworkConnectionToClient conn)
    {
        // 不在这里添加玩家，等待认证完成后添加
        Debug.Log($"[Server] 连接 {conn.connectionId} 等待认证...");
    }

    // 登出
    public void Logout()
    {
        Debug.Log("[NetWorkManager]清除客户端背包，Disconnect()");
        apiManager?.Logout();
        isAuthenticated = false;
        playerUsername = "";
        playerUserId = 0;
        authToken = "";
        if (loginPanel != null) loginPanel.SetActive(true);
        if (gamePanel != null) gamePanel.SetActive(false);

        if (NetworkClient.isConnected)
        {
            NetworkClient.Disconnect(); // 只退自己，不影响服务器
        }
    }
}

// 验证响应类
[System.Serializable]
public class VerifyResponse
{
    public bool valid;
    public int userId;
    public string username;
}