using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
public class EnemyHurt : NetworkBehaviour
{
    [SyncVar]
    private float health = 100;
    private void Awake()
    {
        Debug.Log("EnemyHurt");
    }
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }





    private void OnTriggerEnter(Collider other)
    {
        if(other.gameObject.CompareTag("Bullet"))
        {
            Debug.Log("collider");
            if(isServer) 
            {
                health -= 10;
                Debug.Log(health);
                if(health <= 0)
                {
                   NetworkPoolManager.Instance.ServerDespawnObject(gameObject);
                }
            }
            
        }
    }

}
