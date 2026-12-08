using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelSelector : MonoBehaviour
{
    // Loads the Level
    public void LoadLevel(string levelName)
    {
        SceneManager.LoadScene(levelName);
    }

    // Takes you back to the Main Menu
    public void Back()
    {
        SceneManager.LoadScene("MainMenuScene");
    }
}
