using UnityEngine;

public class ClickGameplayPhase : MonoBehaviour
{
    MinigameManager gameM;
    bool resultTriggered = false;

    void Start()
    {
        gameM = FindObjectOfType<MinigameManager>();
        gameM.UpdateScoreText();
        gameM.UpdateTimerText();
    }

    public void OnTap()
    {
        if (!gameM.GetTimer()) return;

        gameM.UpdateScore(10);
    }

    void Update()
{
    if (!resultTriggered && !gameM.GetTimer() && gameM.GetTimeRemaining() <= 0)
    {
        resultTriggered = true;

        gameM.StopTimer();

        if (gameM.GetScore() >= 200)
        {
            gameM.dialogueRunner.StartDialogue("VictoryNode");
        }
        else
        {
            gameM.dialogueRunner.StartDialogue("GameOverNode");
        }
    }
}
}