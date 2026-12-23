using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class UnitVisualFX : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private Image targetImage;

    [Header("Shake Settings")]
    [SerializeField] private float defaultShakeDuration = 0.18f;
    [SerializeField] private float defaultShakeStrength = 10f;

    [Header("Glow / Flash Settings")]
    [SerializeField] private float defaultFlashDuration = 0.2f;

    private Vector2 baseAnchoredPosition;
    private Color baseColor;
    private Coroutine shakeRoutine;
    private Coroutine flashRoutine;

    private void Awake()
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
        if (targetImage == null) targetImage = GetComponent<Image>();

        if (rectTransform != null)
            baseAnchoredPosition = rectTransform.anchoredPosition;

        if (targetImage != null)
            baseColor = targetImage.color;
    }

    public void PlayHitShake(float intensityMultiplier = 1f)
    {
        if (rectTransform == null) return;
        if (shakeRoutine != null) StopCoroutine(shakeRoutine);
        shakeRoutine = StartCoroutine(ShakeRoutine(defaultShakeDuration, defaultShakeStrength * intensityMultiplier));
    }

    public void PlayFlash(Color flashColor, float duration = -1f)
    {
        if (targetImage == null) return;
        if (duration <= 0f) duration = defaultFlashDuration;

        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine(flashColor, duration));
    }

    private IEnumerator ShakeRoutine(float duration, float strength)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float damper = 1f - (elapsed / duration); // wygaszanie drgań
            Vector2 offset = Random.insideUnitCircle * (strength * damper);
            rectTransform.anchoredPosition = baseAnchoredPosition + offset;
            yield return null;
        }

        rectTransform.anchoredPosition = baseAnchoredPosition;
        shakeRoutine = null;
    }

    private IEnumerator FlashRoutine(Color flashColor, float duration)
    {
        targetImage.color = flashColor;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            targetImage.color = Color.Lerp(flashColor, baseColor, t);
            yield return null;
        }

        targetImage.color = baseColor;
        flashRoutine = null;
    }
}