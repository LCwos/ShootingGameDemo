using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using UnityEngine.UI;
public class Chat_Messages : NetworkBehaviour
{
     UI_con uI_Con = UI_con.Instance;
    private void Update()
    {
        if(!isLocalPlayer)
        { 
            return;
        }
       string messages = uI_Con.inputtext.text;
        if(uI_Con.game_Object.gameObject.activeInHierarchy == true)
        {
            GetComponent<PlayerMove>().isMoving = false;
            GetComponent<CameraRotate>().enabled =false;    
            if (Input.GetKeyUp(KeyCode.Return))
            {
               ChatMessages(messages);
               StartCoroutine(ReactivateInputNextFrame());
            }

        }
        ChatAndMove_Change();
        
    }
    IEnumerator ReactivateInputNextFrame()
    {
        yield return null; // µÈ´ýÒ»Ö¡

        if (uI_Con.inputtext!= null)
        {
            uI_Con.inputtext.Select();
            uI_Con.inputtext.ActivateInputField();
        }
    }

    public void ChatMessages(string message)
    { 
        if(!isLocalPlayer) return;
        cmdChat(message);

    }
    [Command]
    public void cmdChat(string message)
    {
        string playerName = $"Player_{netId}";
        RpcChat(playerName,message);
    }
    [ClientRpc]
    public void RpcChat(string sender,string messages) 
    {

        uI_Con.chat(sender,messages);
  
    }
    public void ChatAndMove_Change()
    {

        if(Input.GetKeyUp(KeyCode.Y))
        {;
            uI_Con.game_Object.gameObject.SetActive(true);
            uI_Con.inputtext.ActivateInputField();
        }
        if (Input.GetKeyUp(KeyCode.Escape))
        {
            uI_Con.game_Object.gameObject.SetActive(false);
            GetComponent<PlayerMove>().isMoving = true;
            GetComponent<CameraRotate>().enabled = true;
        }
    }
}
