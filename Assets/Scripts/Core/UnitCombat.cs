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
            CombatLog.Add($"<color=#A8DADC>{unitName}'s temporary Armor expired.</color>");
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
        CombatLog.Add($"<color=#4CC9F0>{unitName} gained +{amount} Armor (Armor: {CurrentArmor}).</color>");
        OnStatsChanged?.Invoke();
    }

    public void Heal(int rawAmount)
    {
        if (rawAmount <= 0 || IsDead) return;

        int finalHeal = Statuses != null ? Statuses.ModifyIncomingHeal(rawAmount) : rawAmount;
        int actualHealed = Mathf.Min(maxHP - CurrentHP, finalHeal);
        CurrentHP = Mathf.Min(maxHP, CurrentHP + finalHeal);

        string burnNote = (finalHeal < rawAmount) ? " (-25% Burn)" : "";
        CombatLog.Add($"<color=#6BCB77>{unitName} healed +{actualHealed} HP{burnNote} (HP: {CurrentHP}/{maxHP}).</color>");

        OnStatsChanged?.Invoke();
    }

    public void TakePhysicalDamage(int rawDamage, string sourceLabel = "Physical Attack")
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
            CombatLog.Add($"{unitName} took <color=#FF595E>{remainingDamage} DMG</color> from {sourceLabel} (<color=#4CC9F0>{absorbed} absorbed</color>) -> <b>HP: {CurrentHP}/{maxHP}</b>.");
        }
        else if (absorbed > 0)
        {
            CombatLog.Add($"{unitName}'s Armor <color=#4CC9F0>absorbed all {absorbed} DMG</color> from {sourceLabel} (HP: {CurrentHP}/{maxHP}).");
        }
        else
        {
            CombatLog.Add($"{unitName} took <color=#FF595E>{remainingDamage} DMG</color> from {sourceLabel} -> <b>HP: {CurrentHP}/{maxHP}</b>.");
        }

        OnStatsChanged?.Invoke();
        CheckDeath();
    }

    public void TakeTrueDamage(int damage, string sourceLabel = "Magic")
    {
        if (damage <= 0 || IsDead) return;

        CurrentHP = Mathf.Max(0, CurrentHP - damage);
        CombatLog.Add($"{unitName} took <color=#FF4D6D>{damage} True DMG</color> from {sourceLabel} (ignored Armor) -> <b>HP: {CurrentHP}/{maxHP}</b>.");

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