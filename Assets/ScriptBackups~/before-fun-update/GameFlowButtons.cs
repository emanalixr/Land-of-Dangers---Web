using UnityEngine;
using UnityEngine.SceneManagement;

// Small helper for buttons that only change scene or restart the game.
public class GameFlowButtons : MonoBehaviour
{
    public string mainMenuScene = "Main Menu";

    public void OpenScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    // Clears everything from the last playthrough and goes back to the Main Menu.
    public void RestartGame()
    {
        GameData.ResetGame();

        // Old keys from earlier versions of the game.
        PlayerPrefs.DeleteKey("LuckyNumber");
        PlayerPrefs.DeleteKey("Room1Key");
        PlayerPrefs.DeleteKey("Room1Exit");
        PlayerPrefs.Save();

        SceneManager.LoadScene(mainMenuScene);
    }
}
