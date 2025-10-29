using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TimerScoreTextFinder : MonoBehaviour
{


    public void EnableTimerAndScoreText()
    {
        if(FindObjectOfType<TimerDummy>(true) != null)
        {
            FindObjectOfType<TimerDummy>(true).gameObject.SetActive(true);
        }
        if (FindObjectOfType<ScoreDummy>(true) != null)
        {
            FindObjectOfType<ScoreDummy>(true).gameObject.SetActive(true);
        }
    }

    public void DisableTimerAndScoreText()
    {
        if (FindObjectOfType<TimerDummy>(true) != null)
        {
            FindObjectOfType<TimerDummy>(true).gameObject.SetActive(false);
        }
        if (FindObjectOfType<ScoreDummy>(true) != null)
        {
            FindObjectOfType<ScoreDummy>(true).gameObject.SetActive(false);
        }
    }
}
