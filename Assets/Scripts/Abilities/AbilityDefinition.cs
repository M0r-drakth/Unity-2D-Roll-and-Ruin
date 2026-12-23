using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public enum AbilityEffectType
{
    Damage,
    Armor,
    StripArmor,
    Heal,
    ApplyStatus,
    Cleanse
}

public enum DamageType
{
    None,
    Physical,
    Magical,
    True
}

public enum DiceRequirementType
{
    Any,
    Range,
    SpecificValues
}

public enum MultiDiceCalculation
{
    Sum,
    Multiply
}

[Serializable]
public class DieValueMapping
{
    public bool isRange = false;
    public int dieValue = 1;     // used as exact value when isRange == false, or min value when isRange == true
    public int maxDieValue = 6;  // used only when isRange == true
    public int resultValue = 1;

    public bool Matches(int rolledDie)
    {
        if (isRange)
            return rolledDie >= dieValue && rolledDie <= maxDieValue;
        return rolledDie == dieValue;
    }

    public string GetRangeText()
    {
        return isRange ? $"{dieValue}-{maxDieValue}" : dieValue.ToString();
    }
}

[Serializable]
public class ComboBonusMapping
{
    public int minDiceCount = 2;
    public int bonusValue = 0;
    public float multiplier = 1f;
}

[Serializable]
public class StatusApplication
{
    public StatusDefinition status;
    public int stacks = 1;

    [Tooltip("Optional table: specific die or range -> exact stack count (e.g. 1-2->1, 3-4->2, 5->3). For multi-use abilities, the first placed die is checked.")]
    public List<DieValueMapping> stackByDie = new List<DieValueMapping>();

    public int GetStacksForDie(int dieValue)
    {
        if (stackByDie != null && stackByDie.Count > 0)
        {
            for (int i = 0; i < stackByDie.Count; i++)
            {
                if (stackByDie[i].Matches(dieValue))
                    return stackByDie[i].resultValue;
            }
        }
        return stacks;
    }

    public string GetStacksSummary(string resultColorHex = null)
    {
        bool useColor = !string.IsNullOrEmpty(resultColorHex);

        if (stackByDie != null && stackByDie.Count > 0)
        {
            List<string> parts = new List<string>();
            for (int i = 0; i < stackByDie.Count; i++)
            {
                string resultText = useColor
                    ? $"<color=#{resultColorHex}><b>{stackByDie[i].resultValue}</b></color>"
                    : stackByDie[i].resultValue.ToString();

                parts.Add($"{stackByDie[i].GetRangeText()}→{resultText}");
            }
            return string.Join(", ", parts);
        }

        return useColor
            ? $"<color=#{resultColorHex}><b>{stacks}</b></color>"
            : stacks.ToString();
    }
}

[Serializable]
public class AbilityEffectStep
{
    [Tooltip("Optional step name in the Inspector (e.g. 'Guard', 'Bash', 'Strip').")]
    public string stepLabel;

    public AbilityEffectType effectType = AbilityEffectType.Damage;
    public DamageType damageType = DamageType.Physical;

    [Tooltip("If checked, the effect targets the caster (e.g. Armor, Heal, Cleanse, Buff).")]
    public bool applyToSelf = false;

    public bool scalesWithDie = false;
    public int flatPower = 0;

    [Tooltip("Optional table for single-use: specific die or range -> step power.")]
    public List<DieValueMapping> powerByDie = new List<DieValueMapping>();

    [Tooltip("Statuses applied by this step (defaults to the same target as the step effect).")]
    public List<StatusApplication> statusApplications = new List<StatusApplication>();

    public int GetPower(int dieValue, int? powerOverride = null)
    {
        if (powerOverride.HasValue && powerOverride.Value > 0)
            return powerOverride.Value;

        if (powerByDie != null && powerByDie.Count > 0)
        {
            for (int i = 0; i < powerByDie.Count; i++)
            {
                if (powerByDie[i].Matches(dieValue))
                    return Mathf.Max(0, powerByDie[i].resultValue);
            }
        }

        return scalesWithDie
            ? Mathf.Max(0, dieValue + flatPower)
            : Mathf.Max(0, flatPower);
    }
}

[CreateAssetMenu(fileName = "NewAbility", menuName = "Roll && Ruin/Ability Definition")]
public class AbilityDefinition : ScriptableObject
{
    [Header("Identity")]
    public string displayName;
    public bool isCoreAction = false;
    public bool isSingleUse = true;

    [Header("Visuals")]
    public Color displayColor = Color.white;
    public Sprite icon;

    [Header("Audio & VFX")]
    [Tooltip("Sound played when the ability is cast.")]
    public AudioClip castSfx;
    [Tooltip("Sound played on target hit (or when the effect is applied).")]
    public AudioClip hitSfx;
    [Tooltip("VFX prefab spawned on the target on hit.")]
    public GameObject hitVfxPrefab;

    [Header("Dice Requirements")]
    public DiceRequirementType diceRequirement = DiceRequirementType.Any;
    public int minDieValue = 1;
    public int maxDieValue = 6;
    public int[] allowedValues;

    [Header("Multi-Use Scaling")]
    [Tooltip("Maximum number of dice in the slot (0 = unlimited).")]
    public int maxDiceCount = 0;

    [Tooltip("How to combine multiple dice: Sum or Multiply.")]
    public MultiDiceCalculation multiDiceCalculation = MultiDiceCalculation.Sum;

    [Tooltip("Bonuses for the number of placed dice (e.g. 2+ dice -> +3 or x2).")]
    public List<ComboBonusMapping> comboBonuses = new List<ComboBonusMapping>();

    [Tooltip("All steps executed in order by this ability.")]
    public List<AbilityEffectStep> steps = new List<AbilityEffectStep>();

    [Header("Tooltip Template")]
    [Tooltip("Placeholders: {name}, {dice}, {useType}, {statuses}, {combo}")]
    [InspectorName("Description")]
    [TextArea(8, 20)]
    public string tooltipDescription;

    public bool HasSteps => steps != null && steps.Count > 0;
    public AbilityEffectStep PrimaryStep => HasSteps ? steps[0] : null;

    public string GetDiceRuleText()
    {
        return diceRequirement switch
        {
            DiceRequirementType.Any => "ANY",
            DiceRequirementType.Range => $"{minDieValue}-{maxDieValue}",
            DiceRequirementType.SpecificValues => allowedValues != null && allowedValues.Length > 0
                ? string.Join(", ", allowedValues)
                : "NONE",
            _ => "ANY"
        };
    }

    public bool CanAcceptDie(int dieValue)
    {
        switch (diceRequirement)
        {
            case DiceRequirementType.Any:
                return true;

            case DiceRequirementType.Range:
                return dieValue >= minDieValue && dieValue <= maxDieValue;

            case DiceRequirementType.SpecificValues:
                if (allowedValues == null) return false;
                for (int i = 0; i < allowedValues.Length; i++)
                {
                    if (allowedValues[i] == dieValue)
                        return true;
                }
                return false;

            default:
                return false;
        }
    }

    private ComboBonusMapping GetBestCombo(int diceCount)
    {
        if (isSingleUse || comboBonuses == null || comboBonuses.Count == 0)
            return null;

        int bestMin = -1;
        ComboBonusMapping best = null;
        for (int i = 0; i < comboBonuses.Count; i++)
        {
            if (diceCount >= comboBonuses[i].minDiceCount && comboBonuses[i].minDiceCount > bestMin)
            {
                bestMin = comboBonuses[i].minDiceCount;
                best = comboBonuses[i];
            }
        }
        return best;
    }

    public int GetComboBonus(int diceCount)
    {
        var best = GetBestCombo(diceCount);
        return best != null ? best.bonusValue : 0;
    }

    public float GetComboMultiplier(int diceCount)
    {
        var best = GetBestCombo(diceCount);
        return (best != null && best.multiplier > 0f) ? best.multiplier : 1f;
    }

    public string GetComboSummary()
    {
        if (isSingleUse || comboBonuses == null || comboBonuses.Count == 0)
            return string.Empty;

        List<string> parts = new List<string>();
        for (int i = 0; i < comboBonuses.Count; i++)
        {
            var c = comboBonuses[i];
            List<string> effects = new List<string>();
            if (c.multiplier != 1f) effects.Add($"x{c.multiplier}");
            if (c.bonusValue != 0) effects.Add($"+{c.bonusValue}");
            if (effects.Count == 0) continue;

            parts.Add($"{c.minDiceCount}+ dice = {string.Join(" ", effects)}");
        }
        return parts.Count > 0 ? "Combo: " + string.Join(", ", parts) + "." : string.Empty;
    }

    public string GetFormattedTooltip()
    {
        string colorHex = ColorUtility.ToHtmlStringRGB(displayColor);
        string coloredName = $"<color=#{colorHex}>{displayName}</color>";
        string useType = isSingleUse
            ? "Single-use"
            : (maxDiceCount > 0 ? $"Multi-use (max {maxDiceCount})" : "Multi-use");
        string diceText = GetDiceRuleText();
        string comboText = GetComboSummary();

        StringBuilder statusesBuilder = new StringBuilder();
        if (steps != null)
        {
            for (int s = 0; s < steps.Count; s++)
            {
                var step = steps[s];
                if (step == null || step.statusApplications == null) continue;

                for (int i = 0; i < step.statusApplications.Count; i++)
                {
                    var app = step.statusApplications[i];
                    if (app == null || app.status == null) continue;

                    if (statusesBuilder.Length > 0)
                        statusesBuilder.AppendLine();

                    string sHex = ColorUtility.ToHtmlStringRGB(app.status.displayColor);
                    string coloredStacks = app.GetStacksSummary(sHex);
                    string coloredStatusName = $"<color=#{sHex}>{app.status.displayName}</color>";
                    statusesBuilder.Append($"• Applies {coloredStacks} {coloredStatusName}: {app.status.GetFormattedTooltip()}");
                }
            }
        }

        string statusesBlock = statusesBuilder.ToString();

        if (string.IsNullOrEmpty(tooltipDescription))
        {
            return statusesBlock;
        }

        return tooltipDescription
            .Replace("{name}", coloredName)
            .Replace("{dice}", diceText)
            .Replace("{useType}", useType)
            .Replace("{statuses}", statusesBlock)
            .Replace("{combo}", comboText)
            .Trim();
    }
}