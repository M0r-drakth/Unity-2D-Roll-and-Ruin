using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StatusIconUI : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI stackText;
    [SerializeField] private TooltipTrigger tooltipTrigger;

    private void Awake()
    {
        if (iconImage == null) iconImage = GetComponent<Image>();
        if (stackText == null) stackText = GetComponentInChildren<TextMeshProUGUI>();
        if (tooltipTrigger == null) tooltipTrigger = GetComponent<TooltipTrigger>();
    }

    public void Setup(StatusDefinition def, int stacks)
    {
        if (def == null) return;

        if (iconImage != null)
        {
            iconImage.sprite = def.icon;
            iconImage.color = def.icon != null ? Color.white : def.displayColor;
            iconImage.preserveAspect = true;
        }

        if (stackText != null)
        {
            stackText.text = stacks.ToString();
        }

        if (tooltipTrigger != null)
        {
            tooltipTrigger.SetStatus(def);
        }
    }
}