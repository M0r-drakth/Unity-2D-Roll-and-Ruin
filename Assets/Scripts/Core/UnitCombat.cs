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
        CurrentHP = maxHP;
        CurrentArmor = 0;
    }

    public void Initialize(string newName, int newMaxHP)
    {
        unitName = newName;
        maxHP = newMaxHP;
        CurrentHP = maxHP;
        CurrentArmor = 0;
        Statuses.ClearAll();
        OnStatsChanged?.Invoke();
    }

    public void OnTurnStart()
    {
        // Temporary Armor resets to 0 at the start of the unit's turn
        CurrentArmor = 0;
        Statuses.ProcessTurnStartEffects(this);
        OnStatsChanged?.Invoke();
    }

    public void AddArmor(int amount)
    {
        if (amount <= 0 || IsDead) return;
        CurrentArmor += amount;
        OnStatsChanged?.Invoke();
    }

    // Absorbed 1:1 by Armor before reducing HP
    public void TakePhysicalDamage(int rawDamage)
    {
        if (rawDamage <= 0 || IsDead) return;

        int absorbed = Mathf.Min(CurrentArmor, rawDamage);
        CurrentArmor -= absorbed;
        int remainingDamage = rawDamage - absorbed;

        if (remainingDamage > 0)
        {
            ApplyHPLoss(remainingDamage);
        }

        OnStatsChanged?.Invoke();
    }

    // Bypasses Armor (Magic, Poison, Bleed)
    public void TakeTrueDamage(int damage)
    {
        if (damage <= 0 || IsDead) return;
        ApplyHPLoss(damage);
        OnStatsChanged?.Invoke();
    }

    public void Heal(int rawHeal)
    {
        if (rawHeal <= 0 || IsDead) return;

        int finalHeal = Statuses.ModifyIncomingHeal(rawHeal);
        CurrentHP = Mathf.Min(maxHP, CurrentHP + finalHeal);
        OnStatsChanged?.Invoke();
    }

    private void ApplyHPLoss(int amount)
    {
        CurrentHP = Mathf.Max(0, CurrentHP - amount);
        if (CurrentHP == 0)
        {
            OnUnitDied?.Invoke(this);
        }
    }
}