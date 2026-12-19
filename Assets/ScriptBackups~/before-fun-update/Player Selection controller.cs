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

        SceneManager.LoadScene("NumberScene");
    }
}