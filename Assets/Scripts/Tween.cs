using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Small animation helpers: move, bounce (punch), shake and fade.
// Example:  Tween.Shake(chest.transform);
public static class Tween
{
    static MonoBehaviour Host => GameSystems.Instance;

    public static Coroutine Run(IEnumerator routine)
    {
        return Host != null ? Host.StartCoroutine(routine) : null;
    }

    public static void Stop(Coroutine routine)
    {
        if (Host != null && routine != null) Host.StopCoroutine(routine);
    }

    // Moves a UI object to a world position. "hop" makes it jump in an arc.
    public static Coroutine Move(Transform target, Vector3 to, float duration, float hop = 0f, Action done = null)
    {
        return Run(MoveRoutine(target, to, duration, hop, done));
    }

    static IEnumerator MoveRoutine(Transform target, Vector3 to, float duration, float hop, Action done)
    {
        if (target == null) yield break;
        Vector3 from = target.position;
        float t = 0f;
        while (t < duration)
        {
            if (target == null) yield break;
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
            Vector3 p = Vector3.LerpUnclamped(from, to, k);
            p.y += Mathf.Sin(k * Mathf.PI) * hop * target.lossyScale.y;
            target.position = p;
            yield return null;
        }
        if (target == null) yield break;
        target.position = to;
        done?.Invoke();
    }

    // Quick "boing": grows a little and comes back. Keeps a flipped (negative) scale flipped.
    public static Coroutine Punch(Transform target, float amount = 0.2f, float duration = 0.25f)
    {
        return Run(PunchRoutine(target, amount, duration));
    }

    static IEnumerator PunchRoutine(Transform target, float amount, float duration)
    {
        if (target == null) yield break;
        Vector3 baseScale = target.localScale;
        float t = 0f;
        while (t < duration)
        {
            if (target == null) yield break;
            t += Time.unscaledDeltaTime;
            float k = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI);
            target.localScale = baseScale * (1f + amount * k);
            yield return null;
        }
        if (target != null) target.localScale = baseScale;
    }

    public static Coroutine Shake(Transform target, float duration = 0.35f, float strength = 14f)
    {
        return Run(ShakeRoutine(target, duration, strength));
    }

    static IEnumerator ShakeRoutine(Transform target, float duration, float strength)
    {
        if (target == null) yield break;
        RectTransform rt = target as RectTransform;
        Vector2 start = rt != null ? rt.anchoredPosition : (Vector2)target.localPosition;
        float t = 0f;
        while (t < duration)
        {
            if (target == null) yield break;
            t += Time.unscaledDeltaTime;
            float s = strength * (1f - t / duration);
            Vector2 offset = new Vector2(UnityEngine.Random.Range(-s, s), UnityEngine.Random.Range(-s, s) * 0.4f);
            if (rt != null) rt.anchoredPosition = start + offset;
            else target.localPosition = start + offset;
            yield return null;
        }
        if (target == null) yield break;
        if (rt != null) rt.anchoredPosition = start;
        else target.localPosition = start;
    }

    public static Coroutine Fade(Graphic graphic, float toAlpha, float duration)
    {
        return Run(FadeRoutine(graphic, toAlpha, duration));
    }

    static IEnumerator FadeRoutine(Graphic graphic, float toAlpha, float duration)
    {
        if (graphic == null) yield break;
        float from = graphic.color.a;
        float t = 0f;
        while (t < duration)
        {
            if (graphic == null) yield break;
            t += Time.deltaTime;
            Color c = graphic.color;
            c.a = Mathf.Lerp(from, toAlpha, t / duration);
            graphic.color = c;
            yield return null;
        }
        if (graphic == null) yield break;
        Color end = graphic.color;
        end.a = toAlpha;
        graphic.color = end;
    }
}
