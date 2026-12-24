using UnityEngine;
using UnityEngine.EventSystems;

public class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Option A: Dynamic Ability (Recommended for Action Slots)")]
    [SerializeField] private AbilityDefinition abilityDefinition;

    [Header("Option B: Dynamic Status (For Status Icons/HUD)")]
    [SerializeField] private StatusDefinition statusDefinition;

    [Header("Option C: Custom Static Text")]
    [SerializeField] private string customTitle;
    [TextArea(2, 4)]
    [SerializeField] private string customBody;
    [SerializeField] private Color customTitleColor = Color.white;

    public void SetAbility(AbilityDefinition def)
    {
        abilityDefinition = def;
        statusDefinition = null;
    }

    public void SetStatus(StatusDefinition def)
    {
        statusDefinition = def;
        abilityDefinition = null;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        AudioManager.Instance?.PlayCardHover();

        if (TooltipUI.Instance == null) return;

        if (abilityDefinition != null)
        {
            TooltipUI.Instance.Show(
                abilityDefinition.displayName,
                abilityDefinition.GetFormattedTooltip(),
                abilityDefinition.displayColor
            );
        }
        else if (statusDefinition != null)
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