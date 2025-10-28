using System.Collections;
using System.Collections.Generic;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;

public class TitlescreenManager : MonoBehaviour
{
    public bool autoStart = false;

    public Text debugText;

    void Awake()
    {
        // Let GPGS take over Unity's Social API.
        PlayGamesPlatform.Activate();
    }

    public void Start()
    {


        PlayGamesPlatform.Instance.ManuallyAuthenticate(status =>
        {
            Debug.Log("Auth status: " + status);
            if (status == SignInStatus.Success)
            {
                Debug.Log("Authentication Successful!");
                string playerName = Social.localUser.userName;
                string playerId = Social.localUser.id;
                debugText.text = playerName + ", " + playerId;
            }
            else
            {
                Debug.Log("Authentication Failed: " + status);
                debugText.text = status.ToString();
            }
        });

        if (autoStart)
        {
            GetComponent<HelpfulButtonScripts>().LoadScene("GameManagerScene");
        }
    }

    public void OnLoginButton()
    {
        if (PlayGamesPlatform.Instance.IsAuthenticated())
        {
            debugText.text = "Already authed: " + Social.localUser.userName + " (" + Social.localUser.id + ")";
            return;
        }


        PlayGamesPlatform.Instance.ManuallyAuthenticate(status =>
        {
            Debug.Log("Auth status: " + status);
            if (status == SignInStatus.Success)
            {
                Debug.Log("Authentication Successful!");
                string playerName = Social.localUser.userName;
                string playerId = Social.localUser.id;
                debugText.text = playerName + ", " + playerId;
            }
            else
            {
                Debug.Log("Authentication Failed: " + status);
                debugText.text = status.ToString();
            }
        });
    }
}
