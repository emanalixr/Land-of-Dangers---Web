using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Stage3 - Garden with Lion: the lion RUNS at you!
// The numbers on the items keep jumping around. Click the item showing your lucky number
// before the lion reaches you. Wrong number = the lion leaps closer.
// Luck twist: sometimes the lion dodges your first good hit.
public class LionChaseManager : MonoBehaviour
{
    [Header("Items (3)")]
    public Button[] itemButtons;
    public TMP_Text[] itemNumbers;

    [Header("Scene objects")]
    public TMP_Text messageText;
    public RectTransform lion;
    public Button gateButton;
    public RectTransform characterStart;
    public RectTransform shakeOnCatch; // the background

    [Header("Rules")]
    public float lionSpeed = 65f;        // canvas units per second
    public float lionLeap = 140f;        // extra jump after a wrong number
    public float shuffleEvery = 2.2f;    // seconds between number jumps
    [Range(0f, 1f)] public float dodgeChance = 0.35f;
    public string winScene = "Stage4";
    public string loseScene = "Stage5";

    enum Phase { Chasing, Escaped, Done }
    Phase phase = Phase.Chasing;

    int correctIndex;
    bool dodgedOnce;
    float lionBaseY;
    float runTime;
    Coroutine shuffling;

    // Read by the automated tests.
    public int CorrectIndex => correctIndex;
    public bool IsChasing => phase == Phase.Chasing;
    public bool HasEscaped => phase == Phase.Escaped;

    void Start()
    {
        gateButton.gameObject.SetActive(false);
        lionBaseY = lion.anchoredPosition.y;

        CharacterFollower character = CharacterFollower.Instance;
        if (character != null)
        {
            if (characterStart != null) character.PlaceAt(characterStart);
            character.FaceTowards(lion);
            character.SetScared(true);
        }

        AssignNumbers();
        AudioManager.Play("roar");
        Tween.Punch(lion, 0.12f, 0.5f);
        ShowMessage("The lion is running at you! Click the item with your lucky number!");

        shuffling = StartCoroutine(ShuffleNumbers());
    }

    IEnumerator ShuffleNumbers()
    {
        while (phase == Phase.Chasing)
        {
            yield return new WaitForSeconds(shuffleEvery);
            if (phase != Phase.Chasing) yield break;
            AssignNumbers();
            AudioManager.Play("shuffle", 0.35f);
        }
    }

    void AssignNumbers()
    {
        int[] numbers = new int[itemButtons.Length];
        int old = correctIndex;
        correctIndex = GameFlow.FillNumbers(numbers);

        // Make the lucky number really jump to another item.
        if (correctIndex == old && itemButtons.Length > 1)
        {
            int other = (old + Random.Range(1, itemButtons.Length)) % itemButtons.Length;
            int tmp = numbers[other];
            numbers[other] = numbers[old];
            numbers[old] = tmp;
            correctIndex = other;
        }

        for (int i = 0; i < itemButtons.Length; i++)
        {
            itemNumbers[i].text = numbers[i].ToString();
            Tween.Punch(itemNumbers[i].transform, 0.3f, 0.2f);
        }
    }

    void Update()
    {
        if (phase != Phase.Chasing)
            return;

        // Run toward the player with a galloping bounce.
        runTime += Time.deltaTime;
        Vector2 p = lion.anchoredPosition;
        p.x += lionSpeed * Time.deltaTime;
        p.y = lionBaseY + Mathf.Abs(Mathf.Sin(runTime * 9f)) * 18f;
        lion.anchoredPosition = p;
        lion.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(runTime * 9f) * 3f);

        if (LionReachedPlayer())
            Caught();
    }

    bool LionReachedPlayer()
    {
        CharacterFollower character = CharacterFollower.Instance;
        if (character == null || character.characterImage == null)
            return lion.anchoredPosition.x > 500f;

        Vector3[] lionCorners = new Vector3[4];
        Vector3[] charCorners = new Vector3[4];
        lion.GetWorldCorners(lionCorners);
        character.characterImage.rectTransform.GetWorldCorners(charCorners);

        float lionFront = Mathf.Max(lionCorners[0].x, lionCorners[2].x);
        float charBack = Mathf.Min(charCorners[0].x, charCorners[2].x);
        float charWidth = Mathf.Abs(charCorners[2].x - charCorners[0].x);

        // The picture has empty space around the child, so allow some overlap.
        return lionFront >= charBack + charWidth * 0.3f;
    }

    // Connected to WaterGun, ToyBlaster and Extinguisher (index 0, 1, 2).
    public void UseItem(int index)
    {
        if (phase != Phase.Chasing)
            return;

        if (index != correctIndex)
        {
            Tween.Shake(itemButtons[index].transform);
            LionLeap(lionLeap);
            ShowMessage("Wrong number! The lion leaps closer!");
            if (!GameFlow.WrongChoice())
                Stop();
            return;
        }

        AudioManager.Play("spray");

        // Luck twist: the lion dodges once in a while.
        if (!dodgedOnce && Random.value < dodgeChance)
        {
            dodgedOnce = true;
            LionLeap(lionLeap * 0.5f);
            ShowMessage("The lion dodged! Quick - your number jumped, find it again!");
            AssignNumbers();
            return;
        }

        Escape(index);
    }

    void LionLeap(float distance)
    {
        AudioManager.Play("roar", 0.6f);
        Vector2 p = lion.anchoredPosition;
        p.x += distance;
        lion.anchoredPosition = p;
        Tween.Punch(lion, 0.15f, 0.3f);

        // The child jumps back in fear (but stays on screen).
        CharacterFollower character = CharacterFollower.Instance;
        if (character != null)
        {
            RectTransform rt = character.characterImage.rectTransform;
            float away = Mathf.Sign(rt.position.x - lion.position.x);
            Vector3 back = rt.position + new Vector3(40f * Mathf.Abs(rt.lossyScale.x) * away, 0, 0);
            if (RectTransformUtility.WorldToScreenPoint(null, back).x < Screen.width * 0.85f)
                character.WalkTo(back);
        }

        if (LionReachedPlayer())
            Caught();
    }

    void Escape(int index)
    {
        phase = Phase.Escaped;
        Stop();

        for (int i = 0; i < itemButtons.Length; i++)
            if (i != index) itemButtons[i].gameObject.SetActive(false);
        itemButtons[index].interactable = false;

        // The lion turns around and runs away off the screen.
        // (Turning with rotation, not scale, so a running bounce animation cannot undo it.)
        lion.localRotation = Quaternion.Euler(0, 180, 0);
        AudioManager.Play("roar", 0.8f);
        Vector3 away = lion.position + new Vector3(-Screen.width, 0, 0);
        Tween.Move(lion, away, 1.2f, 30f, () => { if (lion != null) lion.gameObject.SetActive(false); });

        gateButton.gameObject.SetActive(true);
        Tween.Punch(gateButton.transform, 0.3f, 0.4f);

        CharacterFollower character = CharacterFollower.Instance;
        if (character != null)
        {
            character.SetScared(false);
            character.FaceTowards(gateButton.GetComponent<RectTransform>());
        }

        AudioManager.Play("win", 0.6f);
        ShowMessage("Splash! The lion is scared and runs away! Click the open gate!");
        GameData.AddJourneyStep("In the lion's garden, your lucky number scared the running lion away.");
    }

    // Connected to the GateButton.
    public void OpenGate()
    {
        if (phase != Phase.Escaped)
            return;

        phase = Phase.Done;
        AudioManager.Play("door");
        GameData.AddJourneyStep("You ran through the open gate toward the sea.");

        CharacterFollower character = CharacterFollower.Instance;
        if (character != null)
            character.MoveBeside(gateButton.GetComponent<RectTransform>());

        GameFlow.LoadScene(winScene, 0.8f);
    }

    void Caught()
    {
        Stop();
        AudioManager.Play("roar");
        ScreenFader.Flash(new Color(0.6f, 0f, 0f, 0.7f), 0.8f);
        if (shakeOnCatch != null) Tween.Shake(shakeOnCatch, 0.8f, 25f);

        GameData.ending = "lion";
        GameData.AddJourneyStep("In the lion's garden, the lion was faster than your luck.");
        ShowMessage("The lion caught up with you! Unlucky!");
        GameFlow.LoadScene(loseScene, 2.2f);
    }

    void Stop()
    {
        if (phase == Phase.Chasing) phase = Phase.Done;
        if (shuffling != null) StopCoroutine(shuffling);
        shuffling = null;
        lion.localRotation = Quaternion.identity;
    }

    void ShowMessage(string text)
    {
        if (messageText != null) messageText.text = text;
    }
}
