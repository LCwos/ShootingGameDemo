using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

[System.Serializable]
public class LoginRequest
{
    public string username;
    public string password;
}

[System.Serializable]
public class LoginResponse
{
    public bool success;
    public string message;
    public string token;
    public int userId;
    public string username;
}

[System.Serializable]
public class InventoryResponse
{
    public bool success;
    public string message;
    public List<InventoryItem> items;
}

[System.Serializable]
public class SaveInventoryData
{
    public int userId;
    public List<InventoryItem> items;
}

public class GameAPIManager : MonoBehaviour
{
    public static GameAPIManager Instance { get; private set; }

    [Header("服务器设置")]
    public string serverUrl = "http://49.232.189.156:3000";

    [Header("当前登录状态")]
    public string authToken;
    public int currentUserId;
    public string currentUsername;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadSavedLogin();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // 纯服务器模式销毁
        if (NetworkServer.active && !NetworkClient.active)
        {
            return;
        }
    }

    // 从本地恢复登录状态
    private void LoadSavedLogin()
    {
        if (PlayerPrefs.HasKey("AuthToken"))
        {
            authToken = PlayerPrefs.GetString("AuthToken");
            currentUserId = PlayerPrefs.GetInt("UserId");
            currentUsername = PlayerPrefs.GetString("Username");
            Debug.Log($"从本地恢复登录: {currentUsername}");
        }
    }

    // 登录
    public IEnumerator Login(string username, string password, Action<bool, string> callback)
    {
        string url = serverUrl + "/api/login";
        LoginRequest loginData = new LoginRequest { username = username, password = password };
        string jsonData = JsonUtility.ToJson(loginData);

        using (UnityWebRequest request = UnityWebRequest.PostWwwForm(url, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseText = request.downloadHandler.text;
                Debug.Log("登录响应: " + responseText);
                LoginResponse response = JsonUtility.FromJson<LoginResponse>(responseText);

                if (response.success)
                {
                    // 保存登录状态
                    authToken = response.token;
                    currentUserId = response.userId;
                    currentUsername = response.username;

                    // 保存到PlayerPrefs
                    PlayerPrefs.SetString("AuthToken", authToken);
                    PlayerPrefs.SetInt("UserId", currentUserId);
                    PlayerPrefs.SetString("Username", currentUsername);
                    PlayerPrefs.Save();

                    callback?.Invoke(true, "登录成功");
                }
                else
                {
                    callback?.Invoke(false, response.message);
                }
            }
            else
            {
                callback?.Invoke(false, "网络错误");
            }
        }
    }

    // 登出
    public void Logout()
    {
        Debug.Log("[GameAPIManager]登录信息清除");
        authToken = null;
        currentUserId = 0;
        currentUsername = null;

        PlayerPrefs.DeleteKey("AuthToken");
        PlayerPrefs.DeleteKey("UserId");
        PlayerPrefs.DeleteKey("Username");
        PlayerPrefs.Save();
    }

    // 加载背包
    public IEnumerator LoadInventory(Action<List<InventoryItem>> callback)
    {
        if (string.IsNullOrEmpty(authToken))
        {
            Debug.LogError("未登录，无法加载背包");
            callback?.Invoke(null);
            yield break;
        }

        string url = serverUrl + $"/api/inventory/{currentUserId}";
        Debug.Log("加载背包URL: " + url);

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.SetRequestHeader("Authorization", "Bearer " + authToken);
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseText = request.downloadHandler.text;
                Debug.Log("加载背包响应: " + responseText);
                InventoryResponse response = JsonUtility.FromJson<InventoryResponse>(responseText);

                if (response != null && response.success)
                {
                    Debug.Log($"解析成功，物品数量: {response.items?.Count ?? 0}");
                    callback?.Invoke(response.items);
                }
                else
                {
                    Debug.LogError("加载背包失败: " + (response?.message ?? "未知错误"));
                    callback?.Invoke(new List<InventoryItem>());
                }
            }
            else
            {
                Debug.LogError("加载背包请求失败: " + request.error);
                callback?.Invoke(null);
            }
        }
    }

    // 保存背包
    public IEnumerator SaveInventory(List<InventoryItem> items, Action<bool> callback)
    {
        if (string.IsNullOrEmpty(authToken))
        {
            Debug.LogError("未登录，无法保存背包");
            callback?.Invoke(false);
            yield break;
        }

        string url = serverUrl + "/api/inventory/save";
        SaveInventoryData saveData = new SaveInventoryData { userId = currentUserId, items = items };
        string jsonData = JsonUtility.ToJson(saveData);

        using (UnityWebRequest request = UnityWebRequest.PostWwwForm(url, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + authToken);

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseText = request.downloadHandler.text;
                bool success = responseText.Contains("\"success\":true");
                callback?.Invoke(success);
            }
            else
            {
                Debug.LogError("保存背包请求失败: " + request.error);
                callback?.Invoke(false);
            }
        }
    }
}