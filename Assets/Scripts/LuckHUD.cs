using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Shows the luck hearts in the top-left corner of every Stage scene.
public class LuckHUD : MonoBehaviour
{
    private GameObject root;
    private Image[] heartImages;
    private int shownHearts = -1;

    static readonly Color FullColor = new Color(1f, 0.25f, 0.4f, 1f);
    static readonly Color EmptyColor = new Color(0.2f, 0.2f, 0.2f, 0.45f);

    void Awake()
    {
        root = new GameObject("LuckHUDCanvas");
        root.transform.SetParent(transform, false);

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        Sprite heart = Resources.Load<Sprite>("UI/heart");

        heartImages = new Image[GameData.MaxHearts];
        for (int i = 0; i < heartImages.Length; i++)
        {
            GameObject h = new GameObject("Heart" + (i + 1), typeof(RectTransform));
            h.transform.SetParent(root.transform, false);
            RectTransform rt = h.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(60 + i * 75, -55);
            rt.sizeDelta = new Vector2(64, 64);

            heartImages[i] = h.AddComponent<Image>();
            heartImages[i].sprite = heart;
            heartImages[i].preserveAspect = true;
            heartImages[i].raycastTarget = false;
        }

        SceneManager.sceneLoaded += OnSceneLoaded;
        root.SetActive(false);
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Stage1 is the time rooms: there, time rewinds instead of taking hearts.
        root.SetActive(scene.name.StartsWith("Stage") && scene.name != "Stage1");
        shownHearts = -1;
    }

    void Update()
    {
        if (!root.activeSelf || shownHearts == GameData.hearts)
            return;

        bool lostOne = shownHearts > GameData.hearts;
        shownHearts = GameData.hearts;

        for (int i = 0; i < heartImages.Length; i++)
            heartImages[i].color = i < shownHearts ? FullColor : EmptyColor;

        if (lostOne && shownHearts < heartImages.Length)
            Tween.Punch(heartImages[shownHearts].transform, 0.6f, 0.4f);
    }
}
