using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameplayMenuManager : MonoBehaviour
{
    public GameObject pauseMenu;
    public GameObject deathMenu;
    public GameObject winMenu;

    public string nextLevelName;

    private SpiderLogic spider;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisibility;
    
    
    // Hides the pause menu when the level starts
    void Start()
    {
        pauseMenu.SetActive(false);
        deathMenu.SetActive(false);
        winMenu.SetActive(false);
    }

    // Checks if the player wants to pause
    void Update()
    {
        // Reuse the existing player's reported win/death states.
        if (!spider) spider = FindObjectOfType<SpiderLogic>();
        if (spider && spider.won)
        {
            if (!winMenu.activeSelf) ShowWinMenu();
            return;
        }
        if (spider && spider.dead)
        {
            if (!deathMenu.activeSelf) ShowDeathMenu();
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (deathMenu.activeSelf || winMenu.activeSelf)
            {
                return;
            }
            if (pauseMenu.activeSelf)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    //Pauses the game
    public void PauseGame()
    {
        previousCursorLock = Cursor.lockState;
        previousCursorVisibility = Cursor.visible;

        pauseMenu.SetActive(true);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    //Death Menu
    public void ShowDeathMenu()
    {
        pauseMenu.SetActive(false);
        winMenu.SetActive(false);
        deathMenu.SetActive(true);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    //Win Menu
    public void ShowWinMenu()
    {
        pauseMenu.SetActive(false);
        deathMenu.SetActive(false);
        winMenu.SetActive(true);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    //Resume's the game
    public void ResumeGame()
    {
        pauseMenu.SetActive(false);
        Time.timeScale = 1f;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisibility;
    }

    //Restarts the level
    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    //Loads the next level
    public void NextLevel()
    {
        Time.timeScale = 1f;

        if (string.IsNullOrEmpty(nextLevelName))
        {
            LevelSelect();
        }
        else
        {
            SceneManager.LoadScene(nextLevelName);
        }
    }

    //Returns to Level Select
    public void LevelSelect()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("LevelSelectorScene");
    }

    //Returns to Main Menu
    public void MainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenuScene");
    }
}
