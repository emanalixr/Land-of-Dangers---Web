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
                return "The fire in the hallway blocked your way. Even a lucky number can burn out!";
            case "lion":
                return "The lion woke up and guarded the gate. Your luck ran out in the garden.";
            default:
                return "Your luck turned against you this time.";
        }
    }
}
