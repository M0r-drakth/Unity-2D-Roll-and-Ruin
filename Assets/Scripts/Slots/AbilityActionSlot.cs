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
        return ability.CanAcceptDie(dieValue);
    }

    public int GetComboBonus()
    {
        if (ability == null) return 0;
        return ability.GetComboBonus(assignedDice.Count);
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

        return Mathf.Max(0, baseValue + GetComboBonus() + ability.flatPower);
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

        if (ability.effectType == AbilityEffectType.Armor)
        {
            previewText.text = $"<b>{title}</b>\n{power} ARMOR";
        }
        else if (ability.effectType == AbilityEffectType.Heal)
        {
            previewText.text = $"<b>{title}</b>\n+{power} HP";
        }
        else if (ability.effectType == AbilityEffectType.Cleanse)
        {
            previewText.text = $"<b>{title}</b>\n-{power} DEBUFFS";
        }
        else if (ability.effectType == AbilityEffectType.Damage)
        {
            int combo = GetComboBonus();
            string dmgLabel = (ability.damageType == DamageType.True || ability.damageType == DamageType.Magical)
                ? "TRUE DMG"
                : "DMG";

            previewText.text = combo > 0
                ? $"<b>{title}</b>\n{power} {dmgLabel} (+{combo})"
                : $"<b>{title}</b>\n{power} {dmgLabel}";
        }
        else
        {
            previewText.text = $"<b>{title}</b>\nREADY";
        }
    }
}