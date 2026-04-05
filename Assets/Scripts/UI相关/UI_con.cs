using Mirror;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
public class UI_con : MonoBehaviour
{
    private static UI_con instance;
    public Text srocetext;
    private int sroce = 0;
    public Text Chattext;
    public InputField inputtext;
    public GameObject game_Object;
    public GameObject pickupobject;
    public GameObject package;
    public Transform contentParent;
    public Text deailweapondescription;
    public Image deailweaponimage;
    private Item lastClickedItem = null;
    private PlayerPackage Player_Package;
    public GameObject DeleteItem;
    public GameObject CircleMask;
    private System.Text.StringBuilder sb = new System.Text.StringBuilder();
    private List<string> messageHistory = new List<string>();
    private const int MAX_MESSAGES = 50; // 限制最大行数
    public static UI_con Instance
    {
        get 
        { 
            return instance; 
        }
    }
    private void Awake()
    {
        instance = this;
    }
    void OnDestroy()
    {
        Debug.Log($"[OnDestroy] UI_con被销毁，可能原因：");
        Debug.Log($"[OnDestroy] 1. 场景切换");
        Debug.Log($"[OnDestroy] 2. 手动Destroy");
        Debug.Log($"[OnDestroy] 3. 应用退出");
    }
    // Start is called before the first frame update
    void Start()
    {
        game_Object.gameObject.SetActive(false);
        pickupobject.gameObject.SetActive(false);
        package.gameObject.SetActive(false);    
        CircleMask.SetActive(false);

    }

    // Update is called once per frame
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.B))
        {
            ShowAndHide_Package(package);
        }
        if(Input.GetKeyDown(KeyCode.P) && package.activeSelf)
        {
            ShowAndHide_Package(DeleteItem);
        }
    }
    public void add(int index)
    {
        sroce+=index;
        srocetext.text = "得分：" + sroce.ToString();
    }


    public void chat(string sender, string messages)
    {
        sb.Length = 0;
        sb.Append('[');
        sb.Append(System.DateTime.Now.Hour.ToString("00"));
        sb.Append(':');
        sb.Append(System.DateTime.Now.Minute.ToString("00"));
        sb.Append("] ");
        sb.Append(sender);
        sb.Append(": ");
        sb.Append(messages);

        string newLine = sb.ToString();

        // 2. 维护列表（用于限制最大数量）
        messageHistory.Add(newLine);


        if (!string.IsNullOrEmpty(Chattext.text))
        {
            Chattext.text += "\n" + newLine;
        }
        else
        {
            Chattext.text = newLine;
        }

        // 4. 如果超出了最大数量，移除最老的一条（从列表中移除）
        if (messageHistory.Count > MAX_MESSAGES)
        {
            messageHistory.RemoveAt(0); 
        }

        inputtext.text = "";
    }

    public void showpickup(GameObject gameObject)
    {
        gameObject.SetActive(true);
    }
    public void hidepickup(GameObject gameObject) 
    {
        gameObject.SetActive(false);
    }

    public void ShowAndHide_Package(GameObject gameObject)
    {
        gameObject.SetActive(!gameObject.activeSelf);
    }

    public void RefreshpackageItem()
    {
       
        RecycleAllGrandchildren(contentParent);
        if (Player_Package == null && NetworkClient.localPlayer != null)
        {
            Player_Package = NetworkClient.localPlayer.GetComponent<PlayerPackage>();
        }

        if (Player_Package == null)
        {
            Debug.LogError("无法获取本地玩家的背包组件");
            return;
        }
        var allItems = Player_Package.GetInventorySlots();
        // 3.3 遍历数据，生成子物体
        foreach (var item in allItems)
        {
            // 3.3.1 实例化：生成一个格子
            // 第三个参数 contentParent：指定这个新物体的父物体是谁
            GameObject newSlot = object_pool.Instance.Get("weaponUI", contentParent.position, Quaternion.identity);

            // 3.3.2 赋值：把数据填进去
            // 获取脚本
            Item_UI slotScript = newSlot.GetComponent<Item_UI>();
            slotScript.UpdateInfo(item);
        }
    }


    public void RecycleAllGrandchildren(Transform rootA)
    {
        if (rootA == null || object_pool.Instance == null)
            return;

        // 遍历所有直接子物体（第一层）
        foreach (Transform child in rootA)
        {
            if (child == null) continue;

            // 先收集所有孙子，避免遍历时结构变化
            var grandchildren = new System.Collections.Generic.List<Transform>();
            foreach (Transform grandchild in child)
            {
                if (grandchild != null)
                    grandchildren.Add(grandchild);
            }

            // 回收每个孙子
            foreach (Transform gc in grandchildren)
            {
                GameObject obj = gc.gameObject;

                // 尝试获取 PoolTag
                if (obj.TryGetComponent(out PoolTag tag))
                {
                    if (!string.IsNullOrEmpty(tag.poolName))
                    {
                        object_pool.Instance.Return(tag.poolName, obj);
                    }
                    else
                    {
                        Debug.LogWarning($"PoolTag.poolName 为空: {obj.name}");
                    }
                }
                else
                {
                    Debug.LogWarning($"未找到 PoolTag 组件: {obj.name}，跳过回收");
                }
            }
        }
    }

    public void ItemdeailShow(InventoryItem item)
    {

        deailweapondescription.text = ItemDatabase.GetItem(item.Item_ID).Description;
        deailweaponimage.sprite = ItemDatabase.GetItem(item.Item_ID).image;
    }

    public void OnItemSlotClicked(InventoryItem clickedInventoryItem)
    {
        if (clickedInventoryItem == null) return;

        Item currentItem = ItemDatabase.GetItem(clickedInventoryItem.Item_ID); // 获取 Item 类型

        // 如果和上次点击的是同一种物品，跳过逻辑
        if (currentItem == lastClickedItem)
        {
            return;
        }

        //  执行更新逻辑
        ItemdeailShow(clickedInventoryItem);

        // 更新记录
        lastClickedItem = currentItem;
    }

    ///<Summary>
    ///删除背包中的物品
    ///</Summary>
    public void Delete_Item(string itemID)
    {
        if(DeleteItem.activeSelf)
        {
            Player_Package.CmdUseItem(itemID);
        }
        
    }

    ///<Summary>
    ///取得背包
    ///</Summary>
    public void SetPlayerPackage(PlayerPackage pkg)
    {
        Player_Package = pkg;
        Debug.Log("[UI] playerPackage 已设置: " + (pkg != null));
        Debug.Log("[UI] playerPackage 属于: " + (pkg.name));
    }




}
