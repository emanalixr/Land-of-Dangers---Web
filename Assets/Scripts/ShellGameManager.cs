using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Stage4 - The Sea: a chest-shuffle game.
// Watch the chest with your lucky number, the chests close and shuffle... then pick the right one.
// First try = Golden treasure ending. Later try = Peaceful ending. Each miss costs a luck heart.
public class ShellGameManager : MonoBehaviour
{
    [Header("Chests (3)")]
    public Button[] chests;
    public TMP_Text[] chestNumbers;

    [Header("UI")]
    public TMP_Text messageText;
    public GameObject resultText;      // "You are lucky! you won."
    public Button journeyButton;
    public RectTransform characterStart;

    [Header("Rules")]
    public float showTime = 1.8f;
    public int swaps = 5;
    public float swapTime = 0.38f;

    enum Phase { Showing, Shuffling, Picking, Done }
    Phase phase = Phase.Showing;

    Button luckyChest;
    int tries;
    string[] numbers;

    // Read by the automated tests.
    public int LuckyIndex => System.Array.IndexOf(chests, luckyChest);
    public bool IsPicking => phase == Phase.Picking;

    void Start()
    {
        if (resultText != null) resultText.SetActive(false);
        journeyButton.gameObject.SetActive(false);

        // Chests stay fully visible while they cannot be clicked (no grey "disabled" look).
        foreach (Button chest in chests)
        {
            ColorBlock colors = chest.colors;
            colors.disabledColor = Color.white;
            chest.colors = colors;
        }

        if (CharacterFollower.Instance != null && characterStart != null)
            CharacterFollower.Instance.PlaceAt(characterStart);

        StartCoroutine(Round(swaps));
    }

    IEnumerator Round(int swapCount)
    {
        phase = Phase.Showing;
        SetInteractable(false);

        int[] values = new int[chests.Length];
        int luckyIndex = GameFlow.FillNumbers(values);
        luckyChest = chests[luckyIndex];
        numbers = new string[chests.Length];
        for (int i = 0; i < chests.Length; i++)
        {
            numbers[i] = values[i].ToString();
            chestNumbers[i].text = numbers[i];
        }

        ShowMessage("Watch the chest with your lucky number " + GameData.luckyNumber + "!");
        Tween.Punch(luckyChest.transform, 0.25f, 0.5f);
        AudioManager.Play("key", 0.7f);
        yield return new WaitForSeconds(showTime);

        // Close the chests and shuffle them.
        foreach (TMP_Text t in chestNumbers) t.text = "?";
        phase = Phase.Shuffling;
        ShowMessage("Shuffling...");

        for (int s = 0; s < swapCount; s++)
        {
            int a = Random.Range(0, chests.Length);
            int b = (a + Random.Range(1, chests.Length)) % chests.Length;
            yield return SwapPlaces(chests[a].GetComponent<RectTransform>(), chests[b].GetComponent<RectTransform>());
        }

        phase = Phase.Picking;
        SetInteractable(true);
        ShowMessage("Which chest has your lucky number?");
    }

    IEnumerator SwapPlaces(RectTransform a, RectTransform b)
    {
        AudioManager.Play("shuffle", 0.5f);
        Vector2 pa = a.anchoredPosition, pb = b.anchoredPosition;
        float t = 0f;
        while (t < swapTime)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / swapTime));
            float arc = Mathf.Sin(k * Mathf.PI) * 60f;
            a.anchoredPosition = Vector2.Lerp(pa, pb, k) + new Vector2(0, arc);
            b.anchoredPosition = Vector2.Lerp(pb, pa, k) - new Vector2(0, arc);
            yield return null;
        }
        a.anchoredPosition = pb;
        b.anchoredPosition = pa;
    }

    // Connected to SeaChest1, SeaChest2, SeaChest3 (index 0, 1, 2).
    public void Pick(int index)
    {
        if (phase != Phase.Picking)
            return;

        tries++;
        Button picked = chests[index];

        for (int i = 0; i < chests.Length; i++)
            chestNumbers[i].text = numbers[i];

        if (picked == luckyChest)
        {
            Win(picked);
            return;
        }

        phase = Phase.Done;
        SetInteractable(false);
        Tween.Shake(picked.transform);
        ShowMessage("Not this one! Watch more carefully...");
        if (GameFlow.WrongChoice())
            StartCoroutine(NextRoundAfter(1.3f));
    }

    IEnumerator NextRoundAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        yield return Round(swaps + tries);   // a little harder every time
    }

    void Win(Button picked)
    {
        phase = Phase.Done;
        SetInteractable(false);

        foreach (Button chest in chests)
            if (chest != picked) chest.gameObject.SetActive(false);

        Tween.Punch(picked.transform, 0.35f, 0.5f);
        AudioManager.Play("chest");
        AudioManager.Play("win");

        if (tries == 1)
        {
            GameData.ending = "treasure";
            ShowMessage("First try! You opened a GOLDEN TREASURE by the sea!");
            GameData.AddJourneyStep("By the sea, you followed your lucky chest on the first try and found golden treasure.");
        }
        else
        {
            GameData.ending = "peaceful";
            ShowMessage("You found it! The chest held a map to a calm, happy home.");
            GameData.AddJourneyStep("By the sea, after " + tries + " tries, your lucky chest showed you the way to a peaceful home.");
        }

        if (resultText != null)
        {
            resultText.SetActive(true);
            Tween.Punch(resultText.transform, 0.3f, 0.5f);
            if (CharacterFollower.Instance != null)
                CharacterFollower.Instance.MoveBeside(resultText.GetComponent<RectTransform>());
        }

        journeyButton.gameObject.SetActive(true);
        journeyButton.interactable = true;
    }

    // Connected to the JourneyButton.
    public void ContinueToJourney()
    {
        GameFlow.LoadScene("FinalResult");
    }

    void SetInteractable(bool on)
    {
        foreach (Button chest in chests) chest.interactable = on;
    }

    void ShowMessage(string text)
    {
        if (messageText != null) messageText.text = text;
    }
}
