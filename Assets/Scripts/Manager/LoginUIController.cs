using Mirror;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class LoginUIController : MonoBehaviour
{
    [Header("登录UI")]
    public InputField usernameInput;
    public InputField passwordInput;
    public Button loginButton;
    public Button registerButton;
    public Text statusText;
    public GameObject loginCanvas;

    [Header("引用")]
    public NetWorkManager networkManager;
    public GameAPIManager apiManager;

    private bool isLoading = false;

    [Serializable]
    public class RegisterResponse
    {
        public bool success;
        public string message;
    }

    [Serializable]
    public class RegisterData
    {
        public string username;
        public string password;
        public RegisterData(string username, string password)
        {
            this.username = username;
            this.password = password;
        }
    }

    void Start()
    {
        // 纯服务器模式销毁
        if (NetworkServer.active && !NetworkClient.active)
        {
            Destroy(gameObject);
            return;
        }

        // 按钮事件绑定
        if (loginButton != null) loginButton.onClick.AddListener(OnLoginClick);
        if (registerButton != null) registerButton.onClick.AddListener(OnRegisterClick);

        // 自动登录
        if (apiManager != null && !string.IsNullOrEmpty(apiManager.authToken))
        {
            statusText.text = "自动登录中...";
            StartCoroutine(AutoLogin());
        }
    }

    bool ValidateInputs()
    {
        if (usernameInput.text.Length < 3)
        {
            statusText.text = "用户名至少需要3个字符";
            return false;
        }
        if (passwordInput.text.Length < 6)
        {
            statusText.text = "密码至少需要6个字符";
            return false;
        }
        return true;
    }

    void OnLoginClick()
    {
        if (isLoading) return;

        string username = usernameInput.text;
        string password = passwordInput.text;

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            statusText.text = "用户名密码不能为空";
            return;
        }

        if (!ValidateInputs()) return;

        isLoading = true;
        loginButton.interactable = false;
        registerButton.interactable = false;
        statusText.text = "登录中...";

        StartCoroutine(apiManager.Login(username, password, OnLoginResult));
    }

    void OnRegisterClick()
    {
        if (isLoading) return;

        string username = usernameInput.text;
        string password = passwordInput.text;

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            statusText.text = "用户名密码不能为空";
            return;
        }

        if (!ValidateInputs()) return;

        isLoading = true;
        loginButton.interactable = false;
        registerButton.interactable = false;
        statusText.text = "注册中...";

        StartCoroutine(Register(username, password));
    }

    IEnumerator Register(string username, string password)
    {
        string url = apiManager.serverUrl + "/api/register";
        RegisterData registerData = new RegisterData(username, password);
        string jsonData = JsonUtility.ToJson(registerData);

        using (UnityWebRequest request = UnityWebRequest.PostWwwForm(url, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            isLoading = false;
            loginButton.interactable = true;
            registerButton.interactable = true;

            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseText = request.downloadHandler.text;
                RegisterResponse response = JsonUtility.FromJson<RegisterResponse>(responseText);

                if (response != null && response.success)
                {
                    statusText.text = "注册成功，请登录";
                    statusText.color = Color.green;
                    usernameInput.text = username;
                    passwordInput.text = "";
                }
                else
                {
                    string errorMsg = response?.message ?? "注册失败，用户名可能已存在";
                    statusText.text = errorMsg;
                    statusText.color = Color.red;
                }
            }
            else
            {
                statusText.text = "网络错误: " + request.error;
                statusText.color = Color.red;
            }
        }
    }

    void OnLoginResult(bool success, string message)
    {
        isLoading = false;
        loginButton.interactable = true;
        registerButton.interactable = true;

        if (success)
        {
            statusText.text = "登录成功！";
            statusText.color = Color.green;

            // 传递 token 给 NetworkManager
            if (networkManager != null)
            {
                networkManager.OnLoginSuccess(
                    apiManager.currentUsername,
                    apiManager.currentUserId,
                    apiManager.authToken
                );
            }
        }
        else
        {
            statusText.text = "登录失败: " + message;
            statusText.color = Color.red;
        }
    }

    IEnumerator AutoLogin()
    {
        // 直接认为有token就是登录成功
        if (!string.IsNullOrEmpty(apiManager.authToken))
        {
            statusText.text = "自动登录成功";
            statusText.color = Color.green;
            if (networkManager != null)
            {
                networkManager.OnLoginSuccess(
                    apiManager.currentUsername,
                    apiManager.currentUserId,
                    apiManager.authToken
                );
                StartCoroutine(HideCanvasWithDelay());
            }
        }
        else
        {
            statusText.text = "自动登录失败，请手动登录";
            statusText.color = Color.yellow;
            apiManager.Logout();
        }

        yield return null;
    }

    IEnumerator HideCanvasWithDelay()
    {
        yield return new WaitForSeconds(0.5f);
        if (loginCanvas != null)
        {
            loginCanvas.SetActive(false);
        }
    }

    public void Logout()
    {
        StartCoroutine(LogoutCoroutine());
    }

    IEnumerator LogoutCoroutine()
    {
        Debug.Log("执行登出");
        NetworkPoolManager.Instance.ClearClientRegistered();//清理残留
        isLoading = false;
        if (apiManager != null)
        {
            apiManager.Logout();
        }

        if (networkManager != null)
        {
            networkManager.Logout();
        }

        if (loginCanvas != null)
        {
            Debug.Log("登录界面开启");
            loginCanvas.SetActive(true);
        }

        statusText.text = "已登出";
        statusText.color = Color.white;
        usernameInput.text = "";
        passwordInput.text = "";

        loginButton.interactable = true;
        registerButton.interactable = true;

        yield return null;
    }

    public void ShowKickMessage(string reason)
    {
        statusText.text = reason;
        statusText.color = Color.red;

        // 显示登录界面
        if (loginCanvas != null)
        {
            loginCanvas.SetActive(true);
        }

        // 清空密码
        passwordInput.text = "";
    }
}