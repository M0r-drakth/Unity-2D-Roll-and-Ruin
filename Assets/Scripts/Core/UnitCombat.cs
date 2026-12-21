using System;
using UnityEngine;

[RequireComponent(typeof(StatusController))]
public class UnitCombat : MonoBehaviour
{
    public string UnitName { get; private set; }
    public int MaxHP { get; private set; }
    public int CurrentHP { get; private set; }
    public int CurrentArmor { get; private set; }
    public bool IsDead => CurrentHP <= 0;

    public StatusController Statuses { get; private set; }

    public event Action OnStatsChanged;
    public event Action<UnitCombat> OnUnitDied;

    private void Awake()
    {
        Statuses = GetComponent<StatusController>();
    }

    public void Initialize(string nameOverride, int startingMaxHP)
    {
        UnitName = nameOverride;
        MaxHP = startingMaxHP;
        CurrentHP = MaxHP;
        CurrentArmor = 0;

        if (Statuses != null)
        {
            Statuses.ClearAll();
        }

        OnStatsChanged?.Invoke();
    }

    public void OnTurnStart()
    {
        if (CurrentArmor > 0)
        {
            CurrentArmor = 0;
            CombatLog.Add($"<color=#{TooltipFormatter.ArmorHex}>{UnitName}'s temporary Armor expired.</color>");
            OnStatsChanged?.Invoke();
        }

        if (Statuses != null)
        {
            Statuses.ProcessTurnStartEffects(this);
        }
    }

    public void AddArmor(int amount)
    {
        if (amount <= 0 || IsDead) return;
        CurrentArmor += amount;
        CombatLog.Add($"<color=#{TooltipFormatter.ArmorHex}>{UnitName} gained +{amount} Armor (Armor: {CurrentArmor}).</color>");
        OnStatsChanged?.Invoke();
    }

    public void Heal(int rawAmount, string sourceLabel = null)
    {
        if (rawAmount <= 0 || IsDead) return;

        int finalHeal = Statuses != null ? Statuses.ModifyIncomingHeal(rawAmount) : rawAmount;
        int actualHealed = Mathf.Min(MaxHP - CurrentHP, finalHeal);
        CurrentHP = Mathf.Min(MaxHP, CurrentHP + finalHeal);

        string sourceNote = !string.IsNullOrEmpty(sourceLabel) ? $" from {sourceLabel}" : "";
        string burnNote = (finalHeal < rawAmount) ? " (-25% Burn)" : "";
        CombatLog.Add($"<color=#{TooltipFormatter.HealthHex}>{UnitName} healed +{actualHealed} HP{sourceNote}{burnNote} (HP: {CurrentHP}/{MaxHP}).</color>");

        OnStatsChanged?.Invoke();
    }

    public void TakePhysicalDamage(int rawDamage, string sourceLabel = "Physical Attack")
    {
        TakeMitigatedDamage(rawDamage, sourceLabel, TooltipFormatter.PhysicalHex, "DMG");
    }

    public void TakeMagicalDamage(int rawDamage, string sourceLabel = "Magical Attack")
    {
        TakeMitigatedDamage(rawDamage, sourceLabel, TooltipFormatter.MagicalHex, "Magical DMG");
    }

    private void TakeMitigatedDamage(int rawDamage, string sourceLabel, string dmgColorHex, string dmgLabel)
    {
        if (rawDamage <= 0 || IsDead) return;

        int absorbed = Mathf.Min(CurrentArmor, rawDamage);
        CurrentArmor -= absorbed;
        int remainingDamage = rawDamage - absorbed;

        if (remainingDamage > 0)
        {
            CurrentHP = Mathf.Max(0, CurrentHP - remainingDamage);
        }

        if (absorbed > 0 && remainingDamage > 0)
        {
            CombatLog.Add($"{UnitName} took <color=#{dmgColorHex}>{remainingDamage} {dmgLabel}</color> from {sourceLabel} (<color=#{TooltipFormatter.ArmorHex}>{absorbed} absorbed</color>) -> <b>HP: {CurrentHP}/{MaxHP}</b>.");
        }
        else if (absorbed > 0)
        {
            CombatLog.Add($"{UnitName}'s Armor <color=#{TooltipFormatter.ArmorHex}>absorbed all {absorbed} {dmgLabel}</color> from {sourceLabel} (HP: {CurrentHP}/{MaxHP}).");
        }
        else
        {
            CombatLog.Add($"{UnitName} took <color=#{dmgColorHex}>{remainingDamage} {dmgLabel}</color> from {sourceLabel} -> <b>HP: {CurrentHP}/{MaxHP}</b>.");
        }

        OnStatsChanged?.Invoke();
        CheckDeath();
    }

    public void TakeTrueDamage(int damage, string sourceLabel = "True Damage")
    {
        if (damage <= 0 || IsDead) return;

        CurrentHP = Mathf.Max(0, CurrentHP - damage);
        CombatLog.Add($"{UnitName} took <color=#{TooltipFormatter.TrueDmgHex}><b>{damage} True DMG</b></color> from {sourceLabel} (ignored Armor) -> <b>HP: {CurrentHP}/{MaxHP}</b>.");

        OnStatsChanged?.Invoke();
        CheckDeath();
    }

    private void CheckDeath()
    {
        if (CurrentHP <= 0)
        {
            CombatLog.Add($"<b><color=#FFD166>{UnitName} was defeated!</color></b>");
            OnUnitDied?.Invoke(this);
        }
    }
}