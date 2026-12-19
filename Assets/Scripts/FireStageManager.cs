using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Stage2 - Hallway with Fire: a race against time.
// Find the path with your lucky number before the fire spreads, then click the fire extinguisher.
// Luck twist: sometimes the fire blocks your lucky path and your number jumps to another path.
public class FireStageManager : MonoBehaviour
{
    [Header("Paths (3)")]
    public Button[] pathButtons;
    public TMP_Text[] pathNumbers;

    [Header("UI")]
    public TMP_Text messageText;
    public TMP_Text timerText;
    public Image fireOverlay;
    public Button extinguisher;
    public RectTransform characterStart;

    [Header("Rules")]
    public float timeLimit = 12f;
    public float wrongPenalty = 2f;
    [Range(0f, 1f)] public float blockedChance = 0.35f;
    public string winScene = "Stage3";
    public string loseScene = "Stage5";

    enum Phase { Choosing, Extinguish, Done }
    Phase phase = Phase.Choosing;

    float timeLeft;
    int correctIndex;
    bool blockedOnce;
    int lastWholeSecond;

    // Read by the automated tests.
    public int CorrectIndex => correctIndex;
    public bool IsChoosing => phase == Phase.Choosing;
    public bool IsExtinguishing => phase == Phase.Extinguish;

    void Start()
    {
        timeLeft = timeLimit;
        lastWholeSecond = Mathf.CeilToInt(timeLeft);

        AssignNumbers();
        extinguisher.gameObject.SetActive(false);

        ShowMessage("The hallway is on fire! Find the path with your lucky number before it spreads!");
        AudioManager.PlayLoop("fire_loop", 0.35f);

        if (CharacterFollower.Instance != null && characterStart != null)
            CharacterFollower.Instance.PlaceAt(characterStart);
    }

    void AssignNumbers()
    {
        int[] numbers = new int[pathButtons.Length];
        correctIndex = GameFlow.FillNumbers(numbers);
        for (int i = 0; i < pathButtons.Length; i++)
        {
            pathNumbers[i].text = numbers[i].ToString();
            Tween.Punch(pathNumbers[i].transform, 0.3f, 0.25f);
        }
    }

    void Update()
    {
        if (phase == Phase.Done)
            return;

        timeLeft -= Time.deltaTime;

        float danger = 1f - Mathf.Clamp01(timeLeft / timeLimit);
        if (fireOverlay != null)
        {
            Color c = fireOverlay.color;
            c.a = Mathf.Lerp(0.05f, 0.6f, danger) + Mathf.Sin(Time.time * 8f) * 0.04f;
            fireOverlay.color = c;
        }
        AudioManager.SetLoopVolume(Mathf.Lerp(0.35f, 0.9f, danger));

        int whole = Mathf.Max(0, Mathf.CeilToInt(timeLeft));
        if (timerText != null)
        {
            timerText.text = "Time: " + whole;
            timerText.color = whole <= 3 ? new Color(1f, 0.3f, 0.2f) : Color.white;
        }
        if (whole < lastWholeSecond)
        {
            lastWholeSecond = whole;
            if (whole <= 3 && whole > 0)
            {
                AudioManager.Play("tick");
                if (timerText != null) Tween.Punch(timerText.transform, 0.4f, 0.3f);
            }
        }

        if (timeLeft <= 0f)
            Burn();
    }

    // Connected to Path1, Path2 and Path3 (index 0, 1, 2).
    public void ChoosePath(int index)
    {
        if (phase != Phase.Choosing)
            return;

        if (index != correctIndex)
        {
            Tween.Shake(pathButtons[index].transform);
            timeLeft -= wrongPenalty;
            ShowMessage("Find your lucky number! The fire grows...");
            if (!GameFlow.WrongChoice())
                phase = Phase.Done;
            return;
        }

        // Luck twist: the same lucky number is not always lucky.
        if (!blockedOnce && Random.value < blockedChance)
        {
            blockedOnce = true;
            AudioManager.Play("fire_burst");
            Tween.Shake(pathButtons[index].transform, 0.5f, 20f);
            ShowMessage("Unlucky! Fire blocked that path. Your number jumped - find it again!");
            AssignNumbers();
            return;
        }

        phase = Phase.Extinguish;
        for (int i = 0; i < pathButtons.Length; i++)
            if (i != correctIndex) pathButtons[i].gameObject.SetActive(false);
        pathButtons[correctIndex].interactable = false;

        extinguisher.gameObject.SetActive(true);
        Tween.Punch(extinguisher.transform, 0.4f, 0.4f);
        AudioManager.Play("chest");
        ShowMessage("Lucky! A fire extinguisher! Click it quickly to put out the fire!");
        GameData.AddJourneyStep("In the burning hallway, your lucky path led you to a fire extinguisher.");
    }

    // Connected to the FireExtinguisher button.
    public void UseExtinguisher()
    {
        if (phase != Phase.Extinguish)
            return;

        phase = Phase.Done;
        AudioManager.Play("spray");
        AudioManager.StopLoop();
        if (fireOverlay != null) Tween.Fade(fireOverlay, 0f, 1f);
        if (timerText != null) timerText.text = "Safe!";
        Tween.Shake(extinguisher.transform, 0.8f, 8f);

        ShowMessage("You put out the fire! Run to the garden!");
        GameData.AddJourneyStep("You put out the fire with " + Mathf.CeilToInt(timeLeft) + " seconds to spare.");
        GameFlow.LoadScene(winScene, 1.6f);
    }

    void Burn()
    {
        phase = Phase.Done;
        if (timerText != null) timerText.text = "Time: 0";
        AudioManager.Play("fire_burst");
        ScreenFader.Flash(new Color(1f, 0.4f, 0f, 0.7f), 0.8f);

        GameData.ending = "fire";
        GameData.AddJourneyStep("In the burning hallway, the fire spread before you could escape.");
        ShowMessage("The fire spread everywhere! Unlucky!");
        GameFlow.LoadScene(loseScene, 2.2f);
    }

    void ShowMessage(string text)
    {
        if (messageText != null) messageText.text = text;
    }
}
