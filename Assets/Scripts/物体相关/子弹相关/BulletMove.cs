using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class BulletMove : NetworkBehaviour, ObjectReset
{

    public float BulletSpeed = 20f;
    Vector3 direction;
    bool isMoving = false;

    public void OnPoolDespawn()
    {
       isMoving = false ;
       direction = Vector3.zero;
    }

    public void OnPoolSpawn()
    {
        Debug.Log("BulletMove:OnPoolSpawn");
    }


    void Update()
    {
        if (!isServer)
        {
            return;
        }
        if (isMoving)
        {
            transform.Translate(direction * BulletSpeed * Time.deltaTime);
        }
        
    }
    [Server]
    public void SetDirection(Vector3 shootDirection)
    {
        direction = shootDirection.normalized;
        isMoving = true;
    }
}
