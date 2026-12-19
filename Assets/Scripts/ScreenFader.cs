using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Fades in from black on every scene change, and can flash the screen (red when you lose a heart).
public class ScreenFader : MonoBehaviour
{
    static ScreenFader instance;

    private Image overlay;
    private Coroutine running;

    void Awake()
    {
        instance = this;

        GameObject canvasObject = new GameObject("FaderCanvas");
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        GameObject imageObject = new GameObject("Overlay", typeof(RectTransform));
        imageObject.transform.SetParent(canvasObject.transform, false);
        RectTransform rt = imageObject.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        overlay = imageObject.AddComponent<Image>();
        overlay.raycastTarget = false; // never blocks clicks
        overlay.color = new Color(0, 0, 0, 0);

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Fade(Color.black, 0.45f);
    }

    // Starts at "color" and fades to transparent.
    void Fade(Color color, float duration)
    {
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(FadeRoutine(color, duration));
    }

    IEnumerator FadeRoutine(Color color, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            Color c = color;
            c.a = color.a * (1f - t / duration);
            overlay.color = c;
            yield return null;
        }
        overlay.color = new Color(0, 0, 0, 0);
        running = null;
    }

    public static void Flash(Color color, float duration = 0.35f)
    {
        if (instance != null)
            instance.Fade(color, duration);
    }
}
