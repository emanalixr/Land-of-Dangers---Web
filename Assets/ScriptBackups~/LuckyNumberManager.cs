using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class LuckyNumberManager : MonoBehaviour
{
    public Button[] numberButtons;

    public string nextSceneName = "Stage1";

    private bool numberSelected = false;

    void Start()
    {
        numberSelected = false;

        
        foreach (Button btn in numberButtons)
        {
            btn.interactable = true;
        }
    }

    public void SelectNumber(int number)
    {
       
        if (numberSelected)
            return;

        if (number < 1 || number > 10)
            return;

        
        numberSelected = true;

        PlayerPrefs.SetInt("LuckyNumber", number);
        PlayerPrefs.Save();

        Debug.Log("Lucky Number = " + number);

        
        foreach (Button btn in numberButtons)
        {
            btn.interactable = false;
        }

            
        SceneManager.LoadScene(nextSceneName);
    }
}