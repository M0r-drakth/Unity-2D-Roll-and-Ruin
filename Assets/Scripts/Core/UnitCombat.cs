using System;
using UnityEngine;

[RequireComponent(typeof(StatusController))]
public class UnitCombat : MonoBehaviour
{
    [Header("Stats")]
    [SerializeField] private string unitName = "Gladiator";
    [SerializeField] private int maxHP = 100;

    public string UnitName => unitName;
    public int MaxHP => maxHP;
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
        unitName = nameOverride;
        maxHP = startingMaxHP;
        CurrentHP = maxHP;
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
            CombatLog.Add($"<color=#{TooltipFormatter.ArmorHex}>{unitName}'s temporary Armor expired.</color>");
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
        CombatLog.Add($"<color=#{TooltipFormatter.ArmorHex}>{unitName} gained +{amount} Armor (Armor: {CurrentArmor}).</color>");
        OnStatsChanged?.Invoke();
    }

    public void Heal(int rawAmount)
    {
        if (rawAmount <= 0 || IsDead) return;

        int finalHeal = Statuses != null ? Statuses.ModifyIncomingHeal(rawAmount) : rawAmount;
        int actualHealed = Mathf.Min(maxHP - CurrentHP, finalHeal);
        CurrentHP = Mathf.Min(maxHP, CurrentHP + finalHeal);

        string burnNote = (finalHeal < rawAmount) ? " (-25% Burn)" : "";
        CombatLog.Add($"<color=#{TooltipFormatter.HealthHex}>{unitName} healed +{actualHealed} HP{burnNote} (HP: {CurrentHP}/{maxHP}).</color>");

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
            CombatLog.Add($"{unitName} took <color=#{dmgColorHex}>{remainingDamage} {dmgLabel}</color> from {sourceLabel} (<color=#{TooltipFormatter.ArmorHex}>{absorbed} absorbed</color>) -> <b>HP: {CurrentHP}/{maxHP}</b>.");
        }
        else if (absorbed > 0)
        {
            CombatLog.Add($"{unitName}'s Armor <color=#{TooltipFormatter.ArmorHex}>absorbed all {absorbed} {dmgLabel}</color> from {sourceLabel} (HP: {CurrentHP}/{maxHP}).");
        }
        else
        {
            CombatLog.Add($"{unitName} took <color=#{dmgColorHex}>{remainingDamage} {dmgLabel}</color> from {sourceLabel} -> <b>HP: {CurrentHP}/{maxHP}</b>.");
        }

        OnStatsChanged?.Invoke();
        CheckDeath();
    }

    public void TakeTrueDamage(int damage, string sourceLabel = "True Damage")
    {
        if (damage <= 0 || IsDead) return;

        CurrentHP = Mathf.Max(0, CurrentHP - damage);
        CombatLog.Add($"{unitName} took <color=#{TooltipFormatter.TrueDmgHex}><b>{damage} True DMG</b></color> from {sourceLabel} (ignored Armor) -> <b>HP: {CurrentHP}/{maxHP}</b>.");

        OnStatsChanged?.Invoke();
        CheckDeath();
    }

    private void CheckDeath()
    {
        if (CurrentHP <= 0)
        {
            CombatLog.Add($"<b><color=#FFD166>{unitName} was defeated!</color></b>");
            OnUnitDied?.Invoke(this);
        }
    }
}