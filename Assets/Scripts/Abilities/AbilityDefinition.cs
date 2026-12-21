using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public enum AbilityEffectType
{
    Damage,
    Armor,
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
    public int dieValue = 1;
    public int resultValue = 1;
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

    [Tooltip("Opcjonalna tabela: konkretna kość -> dokładna liczba stacków (np. 1->5, 2->2, 3->10)")]
    public List<DieValueMapping> stackByDie = new List<DieValueMapping>();

    public int GetStacksForDie(int dieValue)
    {
        if (stackByDie != null && stackByDie.Count > 0)
        {
            for (int i = 0; i < stackByDie.Count; i++)
            {
                if (stackByDie[i].dieValue == dieValue)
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

                parts.Add($"{stackByDie[i].dieValue}→{resultText}");
            }
            return string.Join(", ", parts);
        }

        return useColor
            ? $"<color=#{resultColorHex}><b>{stacks}</b></color>"
            : stacks.ToString();
    }
}

[CreateAssetMenu(fileName = "NewAbility", menuName = "Roll && Ruin/Ability Definition")]
public class AbilityDefinition : ScriptableObject
{
    [Header("Identity")]
    public string id;
    public string displayName;
    public bool isCoreAction = false;
    public bool isSingleUse = true;

    [Header("Visuals")]
    public Color displayColor = Color.white;
    public Sprite icon;

    [Header("Dice Requirements")]
    public DiceRequirementType diceRequirement = DiceRequirementType.Any;
    public int minDieValue = 1;
    public int maxDieValue = 6;
    public int[] allowedValues;

    [Header("Effect & Scaling")]
    public AbilityEffectType effectType = AbilityEffectType.Damage;
    public DamageType damageType = DamageType.Physical;
    public bool scalesWithDie = true;
    public int flatPower = 0;

    [Tooltip("Opcjonalna tabela dla single-use: konkretna kość -> dokładna moc/DMG (nadpisuje scalesWithDie i flatPower)")]
    public List<DieValueMapping> powerByDie = new List<DieValueMapping>();

    [Header("Multi-Use Scaling")]
    [Tooltip("Maksymalna liczba kości w slocie (0 = bez limitu)")]
    public int maxDiceCount = 0;

    [Tooltip("Jak łączyć wiele wrzuconych kości: Sum (suma) lub Multiply (mnożenie)")]
    public MultiDiceCalculation multiDiceCalculation = MultiDiceCalculation.Sum;

    [Tooltip("Bonusy za liczbę wrzuconych kości (np. 2+ kości -> +3 lub x2)")]
    public List<ComboBonusMapping> comboBonuses = new List<ComboBonusMapping>();

    [Header("Status Applications")]
    public List<StatusApplication> statusApplications = new List<StatusApplication>();

    [Header("Tooltip Template")]
    [Tooltip("Placeholdery: {name}, {dice}, {useType}, {power}, {damageType}, {statuses}, {combo}")]
    [TextArea(2, 4)]
    public string tooltipDescription;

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

    public int GetPowerForSingleDie(int dieValue)
    {
        if (powerByDie != null && powerByDie.Count > 0)
        {
            for (int i = 0; i < powerByDie.Count; i++)
            {
                if (powerByDie[i].dieValue == dieValue)
                    return Mathf.Max(0, powerByDie[i].resultValue);
            }
        }

        return scalesWithDie
            ? Mathf.Max(0, dieValue + flatPower)
            : Mathf.Max(0, flatPower);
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

        string powerText;
        if (isSingleUse && powerByDie != null && powerByDie.Count > 0)
        {
            List<string> parts = new List<string>();
            for (int i = 0; i < powerByDie.Count; i++)
            {
                parts.Add($"{powerByDie[i].dieValue}→{powerByDie[i].resultValue}");
            }
            powerText = string.Join(", ", parts);
        }
        else if (!isSingleUse)
        {
            string opText = multiDiceCalculation == MultiDiceCalculation.Multiply
                ? "product of dice"
                : "sum of dice";
            powerText = flatPower > 0 ? $"{opText} + {flatPower}" : opText;
        }
        else
        {
            powerText = scalesWithDie
                ? (flatPower > 0 ? $"die + {flatPower}" : "die value")
                : flatPower.ToString();
        }

        string dmgTypeText = damageType == DamageType.None ? string.Empty : $"{damageType} DMG";
        string comboText = GetComboSummary();

        StringBuilder statusesBuilder = new StringBuilder();
        for (int i = 0; i < statusApplications.Count; i++)
        {
            var app = statusApplications[i];
            if (app == null || app.status == null) continue;

            if (statusesBuilder.Length > 0)
                statusesBuilder.AppendLine();

            string sHex = ColorUtility.ToHtmlStringRGB(app.status.displayColor);
            string coloredStacks = app.GetStacksSummary(sHex);
            string coloredStatusName = $"<color=#{sHex}>{app.status.displayName}</color>";
            statusesBuilder.Append($"• Applies {coloredStacks} {coloredStatusName}: {app.status.GetFormattedTooltip()}");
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
            .Replace("{power}", powerText)
            .Replace("{damageType}", dmgTypeText)
            .Replace("{statuses}", statusesBlock)
            .Replace("{combo}", comboText)
            .Trim();
    }
}