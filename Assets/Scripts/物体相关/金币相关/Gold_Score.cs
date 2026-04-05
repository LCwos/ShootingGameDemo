using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Mirror;
public class Gold_Score : NetworkBehaviour
{
    private UI_con uI_Con = UI_con.Instance;
    [SerializeField] private GameObject myPrefab;
    [SyncVar(hook = nameof(OnScoreChanged))]
    private int score = 0;

    private void OnTriggerEnter(Collider other)
    {
        // 只有本地玩家才能触发
        if (!isLocalPlayer) return;

        if (other.CompareTag("gold"))
        {
            // 客户端请求服务器增加分数
            CmdCollectGold(other.gameObject);
        }
    }

    [Command]
    private void CmdCollectGold(GameObject goldObject)
    {
        // 服务器验证并处理
        if (goldObject != null && goldObject.CompareTag("gold"))
        {
            // 增加分数（服务器修改，会自动同步）
            score++;

           NetworkPoolManager.Instance.ServerDespawnObject(myPrefab,goldObject);

            
        }
    }


    // SyncVar的hook：当分数变化时在所有客户端调用
    private void OnScoreChanged(int oldScore, int newScore)
    {
        // 更新UI（只在客户端执行）
        if (isLocalPlayer)  // 只有自己的分数才更新UI
        {
            UpdateScoreUI(1);
        }

        Debug.Log($"{gameObject.name} 分数更新: {oldScore} -> {newScore}");
    }

    private void UpdateScoreUI(int newScore)
    {
        if (uI_Con != null)
        {
            uI_Con.add(newScore);
        }
    }
}
