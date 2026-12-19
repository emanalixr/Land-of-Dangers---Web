using System.Collections.Generic;

public static class GameData
{
    public static int luckyNumber = 1;
    public static string gender = "";

    // Luck hearts: every wrong number costs one. At 0 the player loses.
    public const int MaxHearts = 3;
    public static int hearts = MaxHearts;

    // The story of this playthrough, one line per important event.
    // FinalResult shows these lines to the player.
    public static List<string> journey = new List<string>();

    // How the game ended: "time" (all time rooms solved), "treasure", "peaceful", "fire", "lion", "unlucky" (empty while playing).
    public static string ending = "";

    // How many times the player clicked a choice without their lucky number.
    public static int wrongChoices = 0;

    // The time rooms (Stage1): which room the player is in, how often time was
    // rewound (caught or burned), and how many ticks all the rooms took.
    public static int room = 0;
    public static int rewinds = 0;
    public static int totalTicks = 0;

    public static bool IsHappyEnding()
    {
        return ending == "time" || ending == "treasure" || ending == "peaceful";
    }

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
        hearts = MaxHearts;
        room = 0;
        rewinds = 0;
        totalTicks = 0;
    }

    public static void ResetGame()
    {
        luckyNumber = 1;
        gender = "";
        StartNewJourney();
    }
}
