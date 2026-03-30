using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Text.RegularExpressions; // 用于命名校验

public class object_pool : MonoBehaviour
{
    public static object_pool Instance;

    [System.Serializable]
    public class PoolItem
    {
        public string name;          // 池名称（如 "Enemy"）
        public GameObject prefab;    // 预制体
        public int amount = 10;      // 初始数量
        [HideInInspector] public Transform parent; // 缓存父对象，避免 Find
    }

    public List<PoolItem> items; // 在 Unity Inspector 中配置

    private Dictionary<string, Queue<GameObject>> pools = new Dictionary<string, Queue<GameObject>>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            CreateAllPools();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void CreateAllPools()
    {
        foreach (PoolItem item in items)
        {
            Queue<GameObject> queue = new Queue<GameObject>();

            // 创建池的父对象（如 "EnemyPool"）
            GameObject parentObj = new GameObject(item.name + "Pool");
            parentObj.transform.SetParent(transform, false);
            item.parent = parentObj.transform;
            parentObj.gameObject.AddComponent<GridLayoutGroup>();

            RectTransform rectTransform = parentObj.GetComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(0, 0);
            rectTransform.anchorMax = new Vector2(1, 1);
            rectTransform.offsetMax = new Vector2(0, 0);
            rectTransform.offsetMin = new Vector2(0, 0);

            parentObj.GetComponent<GridLayoutGroup>().padding.left = 40;
            parentObj.GetComponent<GridLayoutGroup>().padding.top = 20;

            Vector2 cell = parentObj.GetComponent<GridLayoutGroup>().cellSize;
            cell.x = 120;
            cell.y = 150;
            parentObj.GetComponent<GridLayoutGroup>().cellSize = cell;

            parentObj.GetComponent<GridLayoutGroup>().startAxis = GridLayoutGroup.Axis.Horizontal;

            Vector2 spcing = parentObj.GetComponent<GridLayoutGroup>().spacing;
            spcing.x = 20;
            spcing.y = 25;
            parentObj.GetComponent<GridLayoutGroup>().spacing = spcing;
            parentObj.gameObject.AddComponent<ContentSizeFitter>();

            parentObj.AddComponent<ContentSizeFitter>();

            // 实例化初始对象
            for (int i = 0; i < item.amount; i++)
            {
                GameObject obj = Instantiate(item.prefab);
                obj.name = item.name + i; // 命名：Enemy0, Enemy1...
                obj.transform.SetParent(parentObj.transform, false);
                obj.SetActive(false);
                queue.Enqueue(obj);
            }

            pools.Add(item.name, queue);
        }
    }

    // 获取对象
    public GameObject Get(string name, Vector3 position, Quaternion rotation)
    {
        if (!pools.TryGetValue(name, out Queue<GameObject> queue))
        {
            Debug.LogError($"对象池未找到: {name}");
            return null;
        }

        if (queue.Count == 0)
        {
            // 动态创建新对象，仍遵守命名规范
            int nextIndex = GetNextAvailableIndex(name);
            GameObject newObj = Instantiate(items.Find(x => x.name == name).prefab);
            newObj.name = name + nextIndex; // 如 Enemy10, Enemy11...
            //newObj.transform.SetParent(items.Find(x => x.name == name).parent);
            newObj.SetActive(false);
            queue.Enqueue(newObj);
        }

        GameObject obj = queue.Dequeue();
        obj.SetActive(true);
        obj.transform.position = position;
        obj.transform.rotation = rotation;
        return obj;
    }

    // 归还对象（带安全校验）
    public void Return(string name, GameObject obj)
    {
        if (obj == null)
        {
            Debug.LogWarning(" 尝试回收 null 对象！");
            return;
        }

        if (!pools.ContainsKey(name))
        {
            Debug.LogError($" 对象池不存在: {name}");
            return;
        }

        //  校验命名格式：必须是 "name + 纯数字"
        string pattern = $"^{Regex.Escape(name)}\\d+$";
        if (!Regex.IsMatch(obj.name, pattern))
        {
            return;
        }

        obj.SetActive(false);
        //obj.transform.SetParent(items.Find(x => x.name == name)?.parent ?? transform);
        pools[name].Enqueue(obj);
    }

    // 辅助方法：获取下一个可用索引（基于现有最大编号）
    private int GetNextAvailableIndex(string poolName)
    {
        PoolItem item = items.Find(x => x.name == poolName);
        if (item?.parent == null) return 0;

        int maxIndex = -1;
        foreach (Transform child in item.parent)
        {
            string objName = child.name;
            if (objName.StartsWith(poolName))
            {
                string suffix = objName.Substring(poolName.Length);
                if (int.TryParse(suffix, out int index))
                {
                    if (index > maxIndex) maxIndex = index;
                }
            }
        }
        return maxIndex + 1;
    }
}