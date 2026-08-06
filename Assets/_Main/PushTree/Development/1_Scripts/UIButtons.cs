namespace _Main.PushTree.Development._1_Scripts
{
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

public class UIButtons : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.5f;

    [SerializeField] private SpriteRenderer sr;
    [SerializeField] private SpriteRenderer sr2;
    private TextMeshProUGUI _txt;
    private TextMeshProUGUI _txt2;
    private Coroutine _fadeCoroutine;
    private Coroutine _fadeCoroutine2;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        sr2 = GetComponent<SpriteRenderer>();
        _txt = GetComponent<TextMeshProUGUI>();
        _txt2 = GetComponent<TextMeshProUGUI>();
    }

    public void FadeOut1() => StartFade(sr, 0f, ref _fadeCoroutine);
    public void FadeOut2() => StartFade(sr2, 0f, ref _fadeCoroutine2);
    public void FadeIn1() => StartFade(sr, 1f, ref _fadeCoroutine);
    public void FadeIn2() => StartFade(sr2, 1f, ref _fadeCoroutine2);

    private void StartFade(SpriteRenderer sr, float alpha, ref Coroutine coroutine)
    {
        if (coroutine != null)
            StopCoroutine(coroutine);

        coroutine = StartCoroutine(Fade(sr, alpha));
    }

    private IEnumerator Fade(SpriteRenderer sr, float targetAlpha)
    {
        float initialAlpha = sr.color.a;

        for (float time = 0f; time < fadeDuration; time += Time.deltaTime)
        {
            SetAlpha(sr, Mathf.Lerp(initialAlpha, targetAlpha, time / fadeDuration));
            yield return null;
        }

        SetAlpha(sr, targetAlpha);
    }

    private void SetAlpha(SpriteRenderer sr, float alpha)
    {
        Color color = sr.color;
        color.a = alpha;
        sr.color = color;
    }
}
}
