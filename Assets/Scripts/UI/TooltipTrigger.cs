using UnityEngine;
using UnityEngine.EventSystems;

public class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Option A: Dynamic Status from Database")]
    [SerializeField] private StatusDefinition statusDefinition;

    [Header("Option B: Custom Static Text")]
    [SerializeField] private string customTitle;
    [TextArea(2, 4)]
    [SerializeField] private string customBody;
    [SerializeField] private Color customTitleColor = Color.white;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (TooltipUI.Instance == null) return;

        if (statusDefinition != null)
        {
            TooltipUI.Instance.Show(
                statusDefinition.displayName,
                statusDefinition.GetFormattedTooltip(),
                statusDefinition.displayColor
            );
        }
        else if (!string.IsNullOrEmpty(customTitle) || !string.IsNullOrEmpty(customBody))
        {
            TooltipUI.Instance.Show(customTitle, customBody, customTitleColor);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (TooltipUI.Instance != null)
        {
            TooltipUI.Instance.Hide();
        }
    }
}