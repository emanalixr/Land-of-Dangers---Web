using UnityEngine;

public class PersistentCharacterUI : MonoBehaviour
{
    private static PersistentCharacterUI instance;

    private CharacterFollower follower;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        DontDestroyOnLoad(gameObject);

        follower = GetComponentInChildren<CharacterFollower>(true);
    }

    void Start()
    {
        if (follower != null)
        {
            follower.UpdateCharacterImage();
        }
        else
        {
            Debug.LogError(
                "CharacterFollower was not found inside CharacterCanvas!"
            );
        }
    }
}