using Mirror;
using UnityEngine;

public class SceneIdDebugger : MonoBehaviour
{
    void Start()
    {
        Invoke("FindAllSceneObjects", 1f);
    }

    void FindAllSceneObjects()
    {
        Debug.Log("========== 列出所有场景物体 ==========");

        GameObject[] allObjects = FindObjectsOfType<GameObject>(true);
        foreach (GameObject go in allObjects)
        {
            NetworkIdentity identity = go.GetComponent<NetworkIdentity>();
            if (identity != null && identity.sceneId != 0)
            {
                Debug.Log($"物体: {go.name} | sceneId: {identity.sceneId:X} ({identity.sceneId})");

                // 检查是否匹配日志中的值
                if (identity.sceneId == 0xDBA1EADE || identity.sceneId == 0xBC7EBB84)
                {
                    Debug.LogError($"★★★ 匹配成功！物体: {go.name} ★★★");
                }
            }
        }

        Debug.Log("========== 列表结束 ==========");
    }
}