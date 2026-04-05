using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AddService : MonoBehaviour
{
    public bool AppIsServer = false;
    public NetworkManager networkManager;
    void Start()
    {
        Debug.Log("AddService.Start() 开始执行");
        networkManager = GetComponent<NetworkManager>();

        
        if (AppIsServer == true)
        {
            if (NetworkServer.active)
            {
            Debug.Log(" 检测到服务器已经启动，跳过重复启动");
            return;
            }
            // 作为服务端启动（Linux服务器）
            networkManager.StartServer();
            Debug.Log("Server started on Linux");
        }
       /*else
        {
            if (NetworkClient.active)
            {
                Debug.Log(" 检测到客户端已经启动，跳过重复启动");
                return;
            }
            // 作为客户端启动（Windows玩家）
            networkManager.StartClient();
            Debug.Log("Client started");
        }*/
    }
}
