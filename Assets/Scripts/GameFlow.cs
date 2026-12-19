using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Shared game rules used by every stage.
public static class GameFlow
{
    public static void LoadScene(string sceneName, float delay = 0f)
    {
        if (delay <= 0f || GameSystems.Instance == null)
            SceneManager.LoadScene(sceneName);
        else
            Tween.Run(LoadLater(sceneName, delay));
    }

    static IEnumerator LoadLater(string sceneName, float delay)
    {
        yield return new WaitForSeconds(delay);
        SceneManager.LoadScene(sceneName);
    }

    // Call when the player clicks a wrong number.
    // Takes one luck heart. Returns false when no hearts are left (the game moves to Stage5).
    public static bool WrongChoice()
    {
        GameData.wrongChoices++;
        GameData.hearts = Mathf.Max(0, GameData.hearts - 1);

        AudioManager.Play("wrong");
        AudioManager.Play("heart_lost", 0.8f);
        ScreenFader.Flash(new Color(1f, 0f, 0f, 0.35f), 0.4f);

        if (GameData.hearts > 0)
            return true;

        GameData.ending = "unlucky";
        GameData.AddJourneyStep("You used up all your luck hearts.");
        LoadScene("Stage5", 1.5f);
        return false;
    }

    // Fills "count" different numbers from 1 to 10. Exactly one of them is the lucky number.
    // Returns the index of the lucky number.
    public static int FillNumbers(int[] numbers)
    {
        int lucky = Mathf.Clamp(GameData.luckyNumber, 1, 10);
        int luckyIndex = Random.Range(0, numbers.Length);

        for (int i = 0; i < numbers.Length; i++)
        {
            if (i == luckyIndex)
            {
                numbers[i] = lucky;
                continue;
            }

            int n;
            bool used;
            do
            {
                n = Random.Range(1, 11);
                used = n == lucky;
                for (int j = 0; j < i; j++) used |= numbers[j] == n;
            }
            while (used);

            numbers[i] = n;
        }

        return luckyIndex;
    }
}
