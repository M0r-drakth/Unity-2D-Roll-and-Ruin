using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class DelayedHPBar : MonoBehaviour
{
    [SerializeField] private Slider mainSlider;
    [SerializeField] private Image delayedFillImage;

    [Header("Timing")]
    [SerializeField] private float delayBeforeDrain = 0.35f;
    [SerializeField] private float drainSpeed = 1.5f;

    private Coroutine drainRoutine;
    private float targetFill = 1f;

    private void Awake()
    {
        if (mainSlider == null) mainSlider = GetComponent<Slider>();
    }

    public void SetHP(int currentHP, int maxHP, bool instant = false)
    {
        if (mainSlider == null) return;

        mainSlider.maxValue = maxHP;
        mainSlider.value = currentHP;

        targetFill = maxHP > 0 ? Mathf.Clamp01((float)currentHP / maxHP) : 0f;

        if (delayedFillImage == null) return;

        // Przy resecie walki lub leczeniu biały pasek od razu dogania główny
        if (instant || targetFill >= delayedFillImage.fillAmount)
        {
            if (drainRoutine != null)
            {
                StopCoroutine(drainRoutine);
                drainRoutine = null;
            }
            delayedFillImage.fillAmount = targetFill;
            return;
        }

        // Przy obrażeniach uruchamiamy opóźnione zjeżdżanie
        if (drainRoutine != null) StopCoroutine(drainRoutine);
        drainRoutine = StartCoroutine(DrainRoutine());
    }

    private IEnumerator DrainRoutine()
    {
        yield return new WaitForSeconds(delayBeforeDrain);

        while (delayedFillImage.fillAmount > targetFill)
        {
            delayedFillImage.fillAmount = Mathf.MoveTowards(
                delayedFillImage.fillAmount,
                targetFill,
                drainSpeed * Time.deltaTime
            );
            yield return null;
        }

        delayedFillImage.fillAmount = targetFill;
        drainRoutine = null;
    }
}