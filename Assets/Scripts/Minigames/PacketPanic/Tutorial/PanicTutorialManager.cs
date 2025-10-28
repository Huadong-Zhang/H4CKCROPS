using System.Collections;
using UnityEngine;
using Yarn.Unity;

public class PanicTutorialManager : MonoBehaviour
{
    public PacketSpawner blueSpawner;
    public PacketSpawner redSpawner;

    private DialogueRunner dialogueRunner;
    private Coroutine redLoopCoroutine;
    private bool maliciousClicked;

    void Start()
    {
        dialogueRunner = FindObjectOfType<DialogueRunner>();
        if (dialogueRunner == null)
            Debug.LogError("Can't find DialogueRunner¡£");

        //dialogueRunner.StartDialogue("PacketPanic_Phase1");
    }

    [YarnCommand("SpawnAntivirusTutorial")]
    public void SpawnAntivirusTutorial()
    {
        blueSpawner.SendTutorialPacket(false);
        Invoke("SpawnMaliciousTutorial", 4.0f);
    }

    [YarnCommand("StartRedLoop")]
    public void StartRedLoop()
    {
        maliciousClicked = false;
        if (redLoopCoroutine != null)
            StopCoroutine(redLoopCoroutine);
        redLoopCoroutine = StartCoroutine(RedLoop());
    }

    private IEnumerator RedLoop()
    {
        while (!maliciousClicked)
        {
            redSpawner.SendTutorialPacket(true);
            yield return new WaitForSeconds(5f);
        }
    }

    public void SpawnMaliciousTutorial()
    {
        dialogueRunner.StartDialogue("Malicious_Tutorial");
    }

    public void OnMaliciousTapped()
    {
        maliciousClicked = true;
        if (redLoopCoroutine != null)
            StopCoroutine(redLoopCoroutine);

        dialogueRunner.StartDialogue("PacketPanic_Success");
    }
}
