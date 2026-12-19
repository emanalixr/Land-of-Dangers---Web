using System.Collections;
using UnityEngine;
using TMPro;

// Stage5: the unlucky / losing screen.
public class ResultScreenManager : MonoBehaviour
{
    public TMP_Text messageText;
    public TMP_Text reasonText;

    void Start()
    {
        if (string.IsNullOrEmpty(GameData.ending))
            GameData.ending = "unlucky";

        if (reasonText != null)
            reasonText.text = GetReason(GameData.ending);

        AudioManager.Play("lose");
        if (messageText != null)
            Tween.Punch(messageText.transform, 0.3f, 0.6f);

        StartCoroutine(PlaceCharacter());
    }

    IEnumerator PlaceCharacter()
    {
        // Wait one frame so the layout is ready.
        yield return null;

        if (CharacterFollower.Instance != null && messageText != null)
            CharacterFollower.Instance.MoveBeside(messageText.rectTransform);
    }

    string GetReason(string ending)
    {
        switch (ending)
        {
            case "fire":
                return "The fire in the hallway spread too fast. Even a lucky number can burn out!";
            case "lion":
                return "The lion was faster than your luck in the garden.";
            default:
                return "You picked the wrong number too many times and used up all your luck hearts.";
        }
    }
}
