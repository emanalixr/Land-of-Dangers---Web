using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// One reusable script for Stage2, Stage3 and Stage4.
// Two numbered choices appear; one always shows the player's lucky number.
// The wrong one says "Find your lucky number!".
// The right one picks one of two outcomes at random (lucky or unlucky).
public class LuckyChoiceStage : MonoBehaviour
{
    [System.Serializable]
    public class Outcome
    {
        [Tooltip("Message shown on the screen when this outcome happens.")]
        [TextArea] public string message;

        [Tooltip("One line added to the player's story (shown in FinalResult).")]
        [TextArea] public string journeyStep;

        [Tooltip("Optional. Object that appears with this outcome (for example the fire extinguisher).")]
        public GameObject showObject;

        [Tooltip("Optional. Object that disappears with this outcome (for example the lion runs away).")]
        public GameObject hideObject;

        [Tooltip("Optional. The player clicks this button to go on. If empty, the next scene loads by itself.")]
        public Button continueButton;

        [Tooltip("Optional. Line added to the story when the player clicks the continue button.")]
        [TextArea] public string journeyOnContinue;

        [Tooltip("Scene loaded after this outcome.")]
        public string nextScene;

        [Tooltip("Optional. Ending saved in GameData.ending: treasure, peaceful, fire or lion.")]
        public string ending;

        [Tooltip("Optional. The character moves beside this object (for example the result message in Stage4).")]
        public RectTransform moveCharacterBeside;
    }

    [Header("Choices (exactly 2)")]
    public Button[] choiceButtons;
    public TMP_Text[] choiceNumbers;

    [Header("Messages")]
    public TMP_Text messageText;
    [TextArea] public string startMessage = "Find your lucky number!";
    [TextArea] public string wrongMessage = "Find your lucky number!";
    [TextArea] public string journeyOnEnter = "";

    [Header("Character")]
    [Tooltip("Optional. Where the character stands when the stage starts.")]
    public RectTransform characterStart;
    [Tooltip("Optional. The character looks at this object when the stage starts.")]
    public RectTransform characterLooksAt;

    [Header("Outcome A and Outcome B (one is picked at random)")]
    public Outcome outcomeA;
    public Outcome outcomeB;

    [Tooltip("Seconds to wait before loading the next scene when there is no continue button.")]
    public float autoContinueDelay = 3f;

    private int correctChoice;
    private bool chosen = false;
    private Outcome result;

    void Start()
    {
        int luckyNumber = GameData.luckyNumber;
        if (luckyNumber < 1 || luckyNumber > 10)
            luckyNumber = 1;

        int otherNumber = Random.Range(1, 11);
        while (otherNumber == luckyNumber)
            otherNumber = Random.Range(1, 11);

        correctChoice = Random.Range(0, 2);

        for (int i = 0; i < 2; i++)
        {
            choiceNumbers[i].text = (i == correctChoice ? luckyNumber : otherNumber).ToString();
            choiceButtons[i].gameObject.SetActive(true);
            choiceButtons[i].interactable = true;
        }

        HideOutcomeObjects(outcomeA);
        HideOutcomeObjects(outcomeB);

        ShowMessage(startMessage);
        GameData.AddJourneyStep(journeyOnEnter);

        CharacterFollower character = CharacterFollower.Instance;
        if (character != null)
        {
            if (characterStart != null) character.PlaceAt(characterStart);
            if (characterLooksAt != null) character.FaceTowards(characterLooksAt);
        }
    }

    void HideOutcomeObjects(Outcome outcome)
    {
        if (outcome == null) return;
        if (outcome.showObject != null) outcome.showObject.SetActive(false);
        if (outcome.continueButton != null) outcome.continueButton.gameObject.SetActive(false);
    }

    void ShowMessage(string text)
    {
        if (messageText != null)
            messageText.text = text;
        else
            Debug.Log(text);
    }

    // Connected to each choice button: index 0 or 1.
    public void Choose(int index)
    {
        if (chosen)
            return;

        if (index != correctChoice)
        {
            GameData.wrongChoices++;
            ShowMessage(wrongMessage);
            return;
        }

        chosen = true;

        choiceButtons[1 - correctChoice].gameObject.SetActive(false);
        choiceButtons[correctChoice].interactable = false;

        result = Random.Range(0, 2) == 0 ? outcomeA : outcomeB;

        ShowMessage(result.message);
        GameData.AddJourneyStep(result.journeyStep);

        if (!string.IsNullOrEmpty(result.ending))
            GameData.ending = result.ending;

        if (result.hideObject != null) result.hideObject.SetActive(false);
        if (result.showObject != null) result.showObject.SetActive(true);

        if (result.moveCharacterBeside != null)
        {
            // Wait one frame so the choice button finishes its own click first.
            StartCoroutine(MoveBesideNextFrame(result.moveCharacterBeside));
        }

        if (result.continueButton != null)
        {
            result.continueButton.gameObject.SetActive(true);
            result.continueButton.interactable = true;
        }
        else
        {
            StartCoroutine(LoadAfterDelay(result.nextScene, autoContinueDelay));
        }
    }

    IEnumerator MoveBesideNextFrame(RectTransform place)
    {
        yield return null;
        if (CharacterFollower.Instance != null)
            CharacterFollower.Instance.MoveBeside(place);
    }

    IEnumerator LoadAfterDelay(string sceneName, float delay)
    {
        yield return new WaitForSeconds(delay);
        SceneManager.LoadScene(sceneName);
    }

    // Connected to the continue button(s) (extinguisher, gate, "See Your Journey").
    public void ContinueToNextScene()
    {
        if (result == null || string.IsNullOrEmpty(result.nextScene))
            return;

        string next = result.nextScene;
        GameData.AddJourneyStep(result.journeyOnContinue);
        result = null; // stops a double click from adding the line twice

        SceneManager.LoadScene(next);
    }
}
