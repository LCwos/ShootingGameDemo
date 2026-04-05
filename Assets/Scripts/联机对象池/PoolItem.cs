using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[Serializable]
public class PoolItem
{
    public string Name;          // 池名称（方便管理）
    public GameObject prefab;    // 对应预制体（必须带 NetworkIdentity）
    public int initialAmount = 10; // 初始预生成数量
    public int maxAmount = 100;  // 池最大容量（防止内存溢出）
}
