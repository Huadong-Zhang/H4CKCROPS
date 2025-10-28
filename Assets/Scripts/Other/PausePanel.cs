using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PausePanel : MonoBehaviour
{
    public Button pauseButton;
    public GameObject pausePanelObject;
    public Button resumeButton;
    public Button menuButton;

    void Start()
    {
        pauseButton.onClick.AddListener(PauseGame);
        resumeButton.onClick.AddListener(ResumeGame);
        menuButton.onClick.AddListener(BackToMenu);

        pauseButton.gameObject.SetActive(true);
        pausePanelObject.SetActive(false);
    }


    void Update()
    {
        
    }

    public void PauseGame()
    {
        Time.timeScale = 0;
        pauseButton.gameObject.SetActive(false);
        pausePanelObject.SetActive(true);
    }

    public void ResumeGame()
    {
        Time.timeScale = 1;
        pauseButton.gameObject.SetActive(true);
        pausePanelObject.SetActive(false);
    }

    public void BackToMenu()
    {
        Time.timeScale = 1;
        pauseButton.gameObject.SetActive(true);
        pausePanelObject.SetActive(false);
        FindObjectOfType<GameManager>().EndStreak();
    }
}
