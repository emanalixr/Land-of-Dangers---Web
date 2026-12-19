using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    public void StartGame()
    {
        // Every new game starts clean.
        GameData.ResetGame();
        SceneManager.LoadScene("ChildScene");
    }

    public void ExitGame()
    {
        Application.Quit();
    }
}
