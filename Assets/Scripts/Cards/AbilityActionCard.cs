using System.Collections.Generic;
using UnityEngine;

public class AbilityActionCard : BaseActionCard
{
    [SerializeField] private AbilityDefinition ability;

    public AbilityDefinition Ability => ability;
    public bool IsOccupied => assignedDice.Count > 0;
    public int PlacedDieValue => assignedDice.Count > 0 ? assignedDice[0].Value : 0;

    public void SetAbility(AbilityDefinition def)
    {
        ability = def;
        UpdatePreview();
    }

    public override bool CanAcceptDice(int dieValue)
    {
        if (ability == null) return false;
        if (ability.isSingleUse && IsOccupied) return false;
        if (!ability.isSingleUse && ability.maxDiceCount > 0 && assignedDice.Count >= ability.maxDiceCount) return false;
        return ability.CanAcceptDie(dieValue);
    }

    public int GetComboBonus()
    {
        if (ability == null) return 0;
        return ability.GetComboBonus(assignedDice.Count);
    }

    public float GetComboMultiplier()
    {
        if (ability == null) return 1f;
        return ability.GetComboMultiplier(assignedDice.Count);
    }

    public int CalculatePower()
    {
        if (ability == null || assignedDice.Count == 0 || !ability.HasEffects) return 0;

        AbilityEffectStep primary = ability.PrimaryEffect;
        if (primary == null) return 0;

        if (ability.isSingleUse)
        {
            return primary.GetPower(assignedDice[0].Value);
        }

        if (!primary.scalesWithDie)
        {
            return Mathf.Max(0, primary.flatPower);
        }

        int baseValue;
        if (ability.multiDiceCalculation == MultiDiceCalculation.Multiply)
        {
            baseValue = 1;
            foreach (var d in assignedDice)
                baseValue *= d.Value;
        }
        else
        {
            baseValue = 0;
            foreach (var d in assignedDice)
                baseValue += d.Value;
        }

        float mult = GetComboMultiplier();
        int total = Mathf.RoundToInt((baseValue + GetComboBonus() + primary.flatPower) * mult);
        return Mathf.Max(0, total);
    }

    protected override void OnDiceAccepted(DiceInstance die)
    {
        UpdatePreview();
    }

    protected override void OnDiceRemoved(DiceInstance die)
    {
        UpdatePreview();
    }

    protected override void NotifyRejected(int dieValue)
    {
        if (ability == null) return;

        if (ability.isSingleUse && IsOccupied)
        {
            CombatLog.Add($"<color=#FF6B6B>{ability.displayName} only accepts 1 die (slot is already occupied).</color>");
        }
        else if (!ability.isSingleUse && ability.maxDiceCount > 0 && assignedDice.Count >= ability.maxDiceCount)
        {
            CombatLog.Add($"<color=#FF6B6B>{ability.displayName} already has the maximum number of dice ({ability.maxDiceCount}).</color>");
        }
        else
        {
            CombatLog.Add($"<color=#FF6B6B>{ability.displayName} requires dice: ({ability.GetDiceRuleText()}), but got {dieValue}.</color>");
        }
    }

    protected override void UpdatePreview()
    {
        if (previewText == null || ability == null) return;

        string title = ability.displayName.ToUpper();

        if (!IsOccupied)
        {
            previewText.text = $"<b>{title}</b>\n({ability.GetDiceRuleText()})";
            return;
        }

        AbilityEffectStep primary = ability.PrimaryEffect;
        if (primary == null)
        {
            previewText.text = $"<b>{title}</b>\nREADY";
            return;
        }

        int power = CalculatePower();
        float mult = GetComboMultiplier();
        string multLabel = mult != 1f ? $" (x{mult})" : "";
        string statusPreview = GetStatusPreviewText();

        if (primary.effectType == AbilityEffectType.Armor)
        {
            previewText.text = $"<b>{title}</b>\n{power} ARMOR{multLabel}{statusPreview}";
        }
        else if (primary.effectType == AbilityEffectType.StripArmor)
        {
            previewText.text = $"<b>{title}</b>\n-{power} ARMOR{multLabel}{statusPreview}";
        }
        else if (primary.effectType == AbilityEffectType.Heal)
        {
            previewText.text = $"<b>{title}</b>\n+{power} HP{multLabel}{statusPreview}";
        }
        else if (primary.effectType == AbilityEffectType.Cleanse)
        {
            previewText.text = $"<b>{title}</b>\n-{power}% DEBUFFS{multLabel}{statusPreview}";
        }
        else if (primary.effectType == AbilityEffectType.Damage)
        {
            int combo = GetComboBonus();
            string dmgLabel = primary.damageType switch
            {
                DamageType.True => "TRUE DMG",
                DamageType.Magical => "MAGIC DMG",
                _ => "DMG"
            };

            if (combo > 0)
                previewText.text = $"<b>{title}</b>\n{power} {dmgLabel} (+{combo}){multLabel}{statusPreview}";
            else
                previewText.text = $"<b>{title}</b>\n{power} {dmgLabel}{multLabel}{statusPreview}";
        }
        else
        {
            previewText.text = $"<b>{title}</b>\n{(string.IsNullOrEmpty(statusPreview) ? "READY" : statusPreview.TrimStart())}";
        }
    }

    private string GetStatusPreviewText()
    {
        if (ability == null || !ability.HasEffects)
            return string.Empty;

        int dieVal = PlacedDieValue;
        List<string> parts = new List<string>();

        foreach (var effect in ability.effects)
        {
            if (effect == null || effect.statusApplications == null) continue;
            foreach (var app in effect.statusApplications)
            {
                if (app == null || app.status == null) continue;
                int stacks = app.GetStacksForDie(dieVal);
                if (stacks > 0)
                {
                    string colorHex = ColorUtility.ToHtmlStringRGB(app.status.displayColor);
                    string shortName = GetShortStatusLabel(app.status.displayName);
                    parts.Add($"<color=#{colorHex}>+{stacks} {shortName}</color>");
                }
            }
        }

        return parts.Count > 0 ? $"\n{string.Join(", ", parts)}" : string.Empty;
    }

    private string GetShortStatusLabel(string rawName)
    {
        if (string.IsNullOrEmpty(rawName)) return string.Empty;

        string upper = rawName.Trim().ToUpper();
        return upper switch
        {
            "REGENERATION" => "REGEN",
            _ => upper
        };
    }
}