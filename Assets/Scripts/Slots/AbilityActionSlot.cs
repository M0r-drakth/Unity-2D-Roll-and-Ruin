using UnityEngine;

public class AbilityActionSlot : BaseActionSlot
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
        if (ability == null || assignedDice.Count == 0) return 0;

        if (ability.isSingleUse)
        {
            return ability.GetPowerForSingleDie(assignedDice[0].Value);
        }

        if (!ability.scalesWithDie)
        {
            return Mathf.Max(0, ability.flatPower);
        }

        int baseValue;
        if (ability.multiDiceCalculation == MultiDiceCalculation.Multiply)
        {
            baseValue = 1;
            foreach (var d in assignedDice)
            {
                baseValue *= d.Value;
            }
        }
        else
        {
            baseValue = 0;
            foreach (var d in assignedDice)
            {
                baseValue += d.Value;
            }
        }

        float mult = GetComboMultiplier();
        int total = Mathf.RoundToInt((baseValue + GetComboBonus() + ability.flatPower) * mult);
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

    protected override void UpdatePreview()
    {
        if (previewText == null || ability == null) return;

        string title = ability.displayName.ToUpper();

        if (!IsOccupied)
        {
            previewText.text = $"<b>{title}</b>\n({ability.GetDiceRuleText()})";
            return;
        }

        int power = CalculatePower();
        float mult = GetComboMultiplier();
        string multLabel = mult != 1f ? $" (x{mult})" : "";

        if (ability.effectType == AbilityEffectType.Armor)
        {
            previewText.text = $"<b>{title}</b>\n{power} ARMOR{multLabel}";
        }
        else if (ability.effectType == AbilityEffectType.Heal)
        {
            previewText.text = $"<b>{title}</b>\n+{power} HP{multLabel}";
        }
        else if (ability.effectType == AbilityEffectType.Cleanse)
        {
            previewText.text = $"<b>{title}</b>\n-{power} DEBUFFS{multLabel}";
        }
        else if (ability.effectType == AbilityEffectType.Damage)
        {
            int combo = GetComboBonus();
            string dmgLabel = (ability.damageType == DamageType.True || ability.damageType == DamageType.Magical)
                ? "TRUE DMG"
                : "DMG";

            if (combo > 0)
                previewText.text = $"<b>{title}</b>\n{power} {dmgLabel} (+{combo}){multLabel}";
            else
                previewText.text = $"<b>{title}</b>\n{power} {dmgLabel}{multLabel}";
        }
        else
        {
            previewText.text = $"<b>{title}</b>\nREADY";
        }
    }
}