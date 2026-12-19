using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// FinalResult: tells the story of this playthrough and which ending the player got.
public class FinalResultManager : MonoBehaviour
{
    public TMP_Text titleText;
    public TMP_Text endingText;
    public TMP_Text journeyText;

    [Tooltip("Optional. Where the character stands on this screen.")]
    public RectTransform characterSpot;

    [Header("Background")]
    public Image backgroundImage;
    public Sprite luckyBackground;
    public Sprite unluckyBackground;

    [Header("Luck Stars (one per heart left, only for happy endings)")]
    public Image[] stars;

    void Start()
    {
        string ending = GameData.ending;
        bool lucky = GameData.IsHappyEnding();

        if (titleText != null)
            titleText.text = lucky ? "You Survived the Land of Dangers!" : "Your Unlucky Journey";

        if (endingText != null)
            endingText.text = GetEndingText(ending);

        if (journeyText != null)
            journeyText.text = BuildJourney();

        if (backgroundImage != null)
        {
            Sprite bg = lucky ? luckyBackground : unluckyBackground;
            if (bg != null) backgroundImage.sprite = bg;
        }

        int starCount = lucky ? GameData.hearts : 0;
        if (stars != null)
        {
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i].color = i < starCount ? new Color(1f, 0.85f, 0.2f) : new Color(0.15f, 0.15f, 0.15f, 0.6f);
                if (i < starCount) StartCoroutine(PopStar(stars[i].transform, 0.4f + i * 0.35f));
            }
        }

        AudioManager.Play(lucky ? "win" : "lose");
        StartCoroutine(PlaceCharacter());
    }

    IEnumerator PopStar(Transform star, float delay)
    {
        yield return new WaitForSeconds(delay);
        AudioManager.Play("key", 0.6f);
        Tween.Punch(star, 0.6f, 0.4f);
    }

    IEnumerator PlaceCharacter()
    {
        yield return null;

        CharacterFollower character = CharacterFollower.Instance;
        if (character == null)
            yield break;

        if (characterSpot != null)
        {
            character.PlaceAt(characterSpot);
            if (journeyText != null) character.FaceTowards(journeyText.rectTransform);
        }
        else if (endingText != null)
        {
            character.MoveBeside(endingText.rectTransform);
        }
    }

    string BuildJourney()
    {
        StringBuilder text = new StringBuilder();

        if (GameData.journey.Count == 0)
            text.AppendLine("- Your journey has just begun.");

        foreach (string step in GameData.journey)
            text.AppendLine("- " + step);

        if (GameData.ending == "time")
        {
            text.AppendLine(GameData.rewinds == 0
                ? "- You never had to rewind time. A perfect plan!"
                : "- You rewound time " + GameData.rewinds + " time(s) and learned from every one.");
            return text.ToString();
        }

        if (GameData.wrongChoices == 0)
            text.AppendLine("- You always found your lucky number on the first try!");
        else
            text.AppendLine("- You picked a wrong number " + GameData.wrongChoices + " time(s) before finding your luck.");

        return text.ToString();
    }

    string GetEndingText(string ending)
    {
        switch (ending)
        {
            case "time":
                return "TIMEKEEPER ENDING: You solved all 8 rooms in " + GameData.totalTicks +
                       " ticks. Time stopped so you could think - and your lucky number " + GameData.luckyNumber +
                       " opened every gate.";
            case "treasure":
                return "GOLDEN ENDING: Your lucky number " + GameData.luckyNumber +
                       " guided you past every danger to a treasure by the sea.";
            case "peaceful":
                return "PEACEFUL ENDING: Your lucky number " + GameData.luckyNumber +
                       " brought you a calm and happy life by the sea.";
            case "fire":
                return "FIRE ENDING: Your lucky number " + GameData.luckyNumber +
                       " opened the path, but the fire was stronger than your luck.";
            case "lion":
                return "LION ENDING: Your lucky number " + GameData.luckyNumber +
                       " was not enough to escape the running lion.";
            case "unlucky":
                return "OUT OF LUCK ENDING: You chose the wrong number too many times. Your luck hearts ran out!";
            default:
                return "UNLUCKY ENDING: The same lucky number can bring good or bad luck. Try again!";
        }
    }
}
