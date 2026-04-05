using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Package_Item_deail : MonoBehaviour
{
    public Image image;
    public Text SkillDescription;

    private void Start()
    {
       
    }

    public void UpdateInfo(Item item)
    {
        image.sprite = item.image;
        SkillDescription.text = item.Description;
    }
}
