using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class ScreenFader : MonoBehaviour
{
    public float defaultDuration = 0.8f;

    private CanvasGroup canvasGroup;
    private Coroutine fadeRoutine;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    public void FadeOut()
    {
        StartFade(1f, defaultDuration, true);
    }

    public void FadeIn()
    {
        StartFade(0f, defaultDuration, false);
    }

    public void FadeOutAndIn()
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeOutAndInRoutine(defaultDuration, 0.3f, defaultDuration));
    }

    private void StartFade(float targetAlpha, float duration, bool blockInputAtEnd)
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeRoutine(targetAlpha, duration, blockInputAtEnd));
    }

    private IEnumerator FadeRoutine(float targetAlpha, float duration, bool blockInputAtEnd)
    {
        canvasGroup.blocksRaycasts = true;
        float startAlpha = canvasGroup.alpha;
        float dur = Mathf.Max(0.05f, duration);

        for (float t = 0f; t < dur; t += Time.deltaTime)
        {
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t / dur);
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
        canvasGroup.blocksRaycasts = blockInputAtEnd;
        fadeRoutine = null;
    }

    private IEnumerator FadeOutAndInRoutine(float outDur, float holdDur, float inDur)
    {
        yield return FadeRoutine(1f, outDur, true);
        yield return new WaitForSeconds(holdDur);
        yield return FadeRoutine(0f, inDur, false);
    }
}