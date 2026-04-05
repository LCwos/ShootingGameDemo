using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface ObjectReset
{
    /// <summary>
    /// 当对象被回收回对象池时调用
    /// </summary>
    void OnPoolDespawn();

    /// <summary>
    /// 当对象从对象池取出时调用
    /// </summary>
    void OnPoolSpawn();
}
