using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LogoutButton : MonoBehaviour
{
    public LoginUIController loginController;
    [Client]
    public void OnLogoutClick()
    {
        if (loginController != null)
        {
            loginController.Logout();
        }
    }
}
