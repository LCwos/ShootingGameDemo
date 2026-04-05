using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Item_UI :MonoBehaviour , IPointerClickHandler
{
    public Text Name;
    public Image image;
    public Text count;
    public InventoryItem bindItem;
    private PlayerPackage playerPackage;

    private UI_con UI_Con
    {
        get
        {
            var instance = UI_con.Instance;
            if (instance == null)
            {
                Debug.LogError("UI_con.Instance Ϊ null");
            }
            return instance;
        }
    }
    public void OnPointerClick(PointerEventData eventData)
    {
        var uiCon = UI_Con;
        if (bindItem != null)
        {
            uiCon.OnItemSlotClicked(bindItem);
        }
        uiCon.Delete_Item(bindItem.Item_ID);
    }
    public void Initialize(PlayerPackage package)
    {
        playerPackage = package;
    }
    public void UpdateInfo(InventoryItem item)
    {
        Name.text = ItemDatabase.GetItem(item.Item_ID).Name;
        image.sprite = ItemDatabase.GetItem(item.Item_ID).image;
        count.text = item.count.ToString();
        bindItem = item;
    }
}
