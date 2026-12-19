using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class CharacterSelectionController : MonoBehaviour
{
    public GameObject boySelection;
    public GameObject girlSelection;

    public Button continueButton;

    void Start()
    {
        
        boySelection.SetActive(false);
        girlSelection.SetActive(false);

        
        continueButton.interactable = false;
    }

    public void SelectBoy()
    {
        GameData.gender = "Boy";

        boySelection.SetActive(true);
        girlSelection.SetActive(false);

        continueButton.interactable = true;
    }

    public void SelectGirl()
    {
        GameData.gender = "Girl";

        girlSelection.SetActive(true);
        boySelection.SetActive(false);

        continueButton.interactable = true;
    }

    public void ContinueToNumber()
    {
        if (GameData.gender == "")
            return;

        // No number screen any more: the clock gives the player a lucky number (1-10).
        // It is still saved in GameData, and the lucky switch rooms use it.
        GameData.luckyNumber = Random.Range(1, 11);
        GameData.StartNewJourney();
        GameData.AddJourneyStep("You chose the " + GameData.gender + ", and the old clock gave you the lucky number " +
                                GameData.luckyNumber + ".");

        SceneManager.LoadScene("Stage1");
    }
}