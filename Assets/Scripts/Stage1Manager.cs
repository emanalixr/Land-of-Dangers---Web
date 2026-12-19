using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class Stage1Manager : MonoBehaviour
{
    [Header("Chests")]
    public Button[] chestButtons;
    public TMP_Text[] chestNumbers;

    [Header("Chest Messages")]
    public TMP_Text chest1Message;
    public TMP_Text chest2Message;

    [Header("Exit Buttons")]
    public Button doorButton;
    public Button windowButton;

    [Header("Game Message")]
    public TMP_Text messageText;

    [Header("Found Key Pictures (optional)")]
    public GameObject doorKeyImage;
    public GameObject windowKeyImage;

    [Header("Scene Names")]
    public string doorScene = "Stage2";
    public string windowScene = "Stage3";

    private int luckyNumber;
    private int correctChest;
    private bool chestOpened = false;

    // 0 = no key yet, 2 = door key, 3 = window key
    private int exitType = 0;

    void Start()
    {
        luckyNumber = GameData.luckyNumber;

        if (luckyNumber < 1 || luckyNumber > 10)
        {
            ShowMessage("Error! Lucky number not found.");
            return;
        }

        // Generate another random number
        int otherNumber = Random.Range(1, 11);

        while (otherNumber == luckyNumber)
        {
            otherNumber = Random.Range(1, 11);
        }

        // Randomly choose the correct chest
        correctChest = Random.Range(0, 2);

        if (correctChest == 0)
        {
            chestNumbers[0].text = luckyNumber.ToString();
            chestNumbers[1].text = otherNumber.ToString();
        }
        else
        {
            chestNumbers[0].text = otherNumber.ToString();
            chestNumbers[1].text = luckyNumber.ToString();
        }

        // Show both chests
        chestButtons[0].gameObject.SetActive(true);
        chestButtons[1].gameObject.SetActive(true);

        chestButtons[0].interactable = true;
        chestButtons[1].interactable = true;

        // Clear chest messages
        chest1Message.text = "";
        chest2Message.text = "";

        // Hide exit buttons and key pictures
        doorButton.gameObject.SetActive(false);
        windowButton.gameObject.SetActive(false);
        if (doorKeyImage != null) doorKeyImage.SetActive(false);
        if (windowKeyImage != null) windowKeyImage.SetActive(false);

        ShowMessage("Find the chest with your lucky number!");
    }

    // Writes to messageText only if it is assigned in the Inspector.
    void ShowMessage(string text)
    {
        if (messageText != null)
        {
            messageText.text = text;
        }
        else
        {
            Debug.Log(text);
        }
    }

    public void OpenChest(int chestIndex)
    {
        if (chestOpened) return;

        // Wrong chest
        if (chestIndex != correctChest)
        {
            Tween.Shake(chestButtons[chestIndex].transform);
            if (!GameFlow.WrongChoice())
            {
                chestOpened = true; // no hearts left: the game moves to Stage5
                ShowMessage("Your luck ran out!");
                return;
            }

            if (chestIndex == 0)
            {
                chest1Message.text = "Wrong! Try Again.";
            }
            else
            {
                chest2Message.text = "Wrong! Try Again.";
            }

            ShowMessage("That is not your lucky number. Try again!");
            return;
        }

        // Correct chest
        chestOpened = true;

        chest1Message.text = "";
        chest2Message.text = "";

        // Hide the wrong chest
        int wrongChest = 1 - correctChest;
        chestButtons[wrongChest].gameObject.SetActive(false);

        chestButtons[correctChest].interactable = false;
        Tween.Punch(chestButtons[correctChest].transform, 0.25f, 0.35f);
        AudioManager.Play("chest");
        AudioManager.Play("key", 0.8f);

        TMP_Text correctMessage = correctChest == 0 ? chest1Message : chest2Message;

        // Random reward
        int reward = Random.Range(0, 2);

        if (reward == 0)
        {
            exitType = 2;
            correctMessage.text =
                "Congratulations! You got the Door Key! Click the door to open it.";
            ShowMessage("You found the Door Key!");
            if (doorKeyImage != null) doorKeyImage.SetActive(true);
            if (doorKeyImage != null) Tween.Punch(doorKeyImage.transform, 0.5f, 0.5f);

            GameData.AddJourneyStep(
                "In your childhood room, your lucky chest gave you the Door Key.");

            doorButton.gameObject.SetActive(true);
        }
        else
        {
            exitType = 3;
            correctMessage.text =
                "Congratulations! You got the Window Lock Key! Click the window to open it.";
            ShowMessage("You found the Window Key!");
            if (windowKeyImage != null) windowKeyImage.SetActive(true);
            if (windowKeyImage != null) Tween.Punch(windowKeyImage.transform, 0.5f, 0.5f);

            GameData.AddJourneyStep(
                "In your childhood room, your lucky chest gave you the Window Key.");

            windowButton.gameObject.SetActive(true);
        }
    }

    public void OpenDoor()
    {
        if (exitType == 2)
        {
            GameData.AddJourneyStep("You opened the door and walked into the hallway.");
            AudioManager.Play("door");
            SceneManager.LoadScene(doorScene);
        }
    }

    public void OpenWindow()
    {
        if (exitType == 3)
        {
            GameData.AddJourneyStep("You climbed out of the window into the garden.");
            AudioManager.Play("door");
            SceneManager.LoadScene(windowScene);
        }
    }
}
