using Mirror.Examples.Common;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Mirror;
public class CameraRotate : NetworkBehaviour
{
    
    private float mousex, mousey;
    private float xRotation;
    private float yRotation;
    public float rotationSpeed;
    // Start is called before the first frame update
    void Start()
    {
        if(!isLocalPlayer)
        {
            this.transform.GetChild(0).gameObject.SetActive(false);
            return;
        }
       this.transform.GetChild(0).rotation = Quaternion.Euler(0, 0, 0);
        AudioListener newListener = this.transform.GetChild(0).gameObject.AddComponent<AudioListener>();
    }

    // Update is called once per frame
    void Update()
    {
        if(!isLocalPlayer)
        {
            return ;
        }
        Rotate();
    }
    private void Rotate()
    {
         mousex = Input.GetAxis("Mouse X") * rotationSpeed * Time.deltaTime;
        mousey = Input.GetAxis("Mouse Y") * rotationSpeed * Time.deltaTime;
        xRotation -= mousey;
        yRotation -= mousex;
        xRotation = Mathf.Clamp(xRotation, -70f, 70f);
        this.transform.GetChild(0).rotation = Quaternion.Euler(xRotation, -yRotation, 0);


        if(transform.Find("minicamera") != null)
        {
            transform.Find("minicamera").transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

    }
}
