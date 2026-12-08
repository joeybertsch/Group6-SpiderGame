using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    // Loads the Level Selector Scene
    public void PlayGame()
    {
        SceneManager.LoadScene("LevelSelectorScene");
    }

    // Closes the game
    public void QuitGame()
    {
        Application.Quit();
    }
}
