using UnityEngine;
using UnityEngine.UI;

public class GHClickPhase : MonoBehaviour
{
    MinigameManager gameM;

    void Start()
    {
        gameM = GameObject.Find("MinigameManager").GetComponent<MinigameManager>();
        gameM.UpdateScoreText();
        gameM.UpdateTimerText();
    }

    public void OnClickButton()
    {
        gameM.UpdateScore(100);
    }

    public void EndPhase()
    {
        gameM.EndGame();
    }
}