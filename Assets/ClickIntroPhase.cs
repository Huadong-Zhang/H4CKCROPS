using UnityEngine;
using Yarn.Unity;

public class ClickIntroPhase : MonoBehaviour
{
    MinigameManager gameM;

    void Start()
    {
        gameM = FindObjectOfType<MinigameManager>();
    }

    // Called from Yarn when intro finishes
    [YarnCommand("StartGameplay")]
    public void StartGameplay()
    {
        // Start Phase2 gameplay
        gameM.SetPhase();
    }
}