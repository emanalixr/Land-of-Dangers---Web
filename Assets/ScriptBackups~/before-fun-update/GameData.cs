using System.Collections.Generic;

public static class GameData
{
    public static int luckyNumber = 1;
    public static string gender = "";

    // The story of this playthrough, one line per important event.
    // FinalResult shows these lines to the player.
    public static List<string> journey = new List<string>();

    // How the game ended: "treasure", "peaceful", "fire", "lion" (empty while playing).
    public static string ending = "";

    // How many times the player clicked a choice without their lucky number.
    public static int wrongChoices = 0;

    public static void AddJourneyStep(string step)
    {
        if (!string.IsNullOrEmpty(step))
            journey.Add(step);
    }

    // Called when a new playthrough starts (after the lucky number is chosen).
    // Keeps gender and luckyNumber.
    public static void StartNewJourney()
    {
        journey.Clear();
        ending = "";
        wrongChoices = 0;
    }

    public static void ResetGame()
    {
        luckyNumber = 1;
        gender = "";
        StartNewJourney();
    }
}
