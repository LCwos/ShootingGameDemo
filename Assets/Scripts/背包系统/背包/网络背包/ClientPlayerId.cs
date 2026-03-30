using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
public static class ClientPlayerId
{
    private const string KEY = "PlayerUniqueId";
    private static string _cachedId;

    public static string GetId()
    {
        if (!string.IsNullOrEmpty(_cachedId))
            return _cachedId;

        // 尝试从 PlayerPrefs 读取
        _cachedId = PlayerPrefs.GetString(KEY, "");

        // 如果没有，生成新的
        if (string.IsNullOrEmpty(_cachedId))
        {
            _cachedId = "player_" + Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(KEY, _cachedId);
            PlayerPrefs.Save();
            Debug.Log($"[ClientPlayerId] 生成新ID: {_cachedId}");
        }
        else
        {
            Debug.Log($"[ClientPlayerId] 读取已有ID: {_cachedId}");
        }

        return _cachedId;
    }

}
