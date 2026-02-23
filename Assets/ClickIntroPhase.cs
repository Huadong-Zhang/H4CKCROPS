using UnityEngine;

public class ClickIntroPhase : MonoBehaviour
{
    MinigameManager gameM;

    void Start()
    {
        gameM = GameObject.Find("MinigameManager")
            .GetComponent<MinigameManager>();
    }

    // Called from Yarn when dialogue finishes
    public void StartGameplay()
    {
        gameM.SetPhase();
    }
}