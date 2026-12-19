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

    void Start()
    {
        string ending = GameData.ending;
        bool lucky = ending == "treasure" || ending == "peaceful";

        if (titleText != null)
            titleText.text = lucky ? "Your Lucky Journey" : "Your Unlucky Journey";

        if (endingText != null)
            endingText.text = GetEndingText(ending);

        if (journeyText != null)
            journeyText.text = BuildJourney();

        if (backgroundImage != null)
        {
            Sprite bg = lucky ? luckyBackground : unluckyBackground;
            if (bg != null) backgroundImage.sprite = bg;
        }

        StartCoroutine(PlaceCharacter());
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
                       " was not enough to calm the lion in the garden.";
            default:
                return "UNLUCKY ENDING: The same lucky number can bring good or bad luck. Try again!";
        }
    }
}
