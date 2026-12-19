using UnityEngine;

// Created automatically when the game starts (no need to put it in any scene).
// Holds the systems that live for the whole game: sound, screen fades and the luck hearts.
public class GameSystems : MonoBehaviour
{
    public static GameSystems Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (Instance != null)
            return;

        GameObject go = new GameObject("GameSystems");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<GameSystems>();
        go.AddComponent<AudioManager>();
        go.AddComponent<ScreenFader>();
        go.AddComponent<LuckHUD>();
    }
}
