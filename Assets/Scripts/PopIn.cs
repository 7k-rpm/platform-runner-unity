using System.Collections;
using UnityEngine;

// Put on any UI panel or button: it pops in (scale + fade) every time it is shown.
// Works while the game is paused.
public class PopIn : MonoBehaviour
{
    public float duration = 0.35f;
    public float delay = 0f;
    public float startScale = 0.8f;

    CanvasGroup cg;

    void OnEnable()
    {
        if (!cg)
        {
            cg = GetComponent<CanvasGroup>();
            if (!cg) cg = gameObject.AddComponent<CanvasGroup>();
        }
        StopAllCoroutines();
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        transform.localScale = Vector3.one * startScale;
        cg.alpha = 0f;
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / duration;
            float k = Mathf.Clamp01(t);
            transform.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, 1f, EaseOutBack(k));
            cg.alpha = Mathf.Clamp01(k * 2f);
            yield return null;
        }
        transform.localScale = Vector3.one;
        cg.alpha = 1f;
    }

    public static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
}
