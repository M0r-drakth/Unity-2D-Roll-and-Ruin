using System;
using UnityEngine;

public class StatusController : MonoBehaviour
{
    public const int MaxBurnStacks = 5;
    public const int MaxPoisonStacks = 5;
    public const int MaxBleedStacks = 4;

    public int BurnStacks { get; private set; }
    public int PoisonStacks { get; private set; }
    public int BleedStacks { get; private set; }

    public event Action OnStatusesChanged;

    public void AddBurn(int stacks)
    {
        if (stacks <= 0) return;
        BurnStacks = Mathf.Min(MaxBurnStacks, BurnStacks + stacks);
        OnStatusesChanged?.Invoke();
    }

    public void AddPoison(int stacks)
    {
        if (stacks <= 0) return;
        PoisonStacks = Mathf.Min(MaxPoisonStacks, PoisonStacks + stacks);
        OnStatusesChanged?.Invoke();
    }

    public void AddBleed(int stacks)
    {
        if (stacks <= 0) return;
        BleedStacks = Mathf.Min(MaxBleedStacks, BleedStacks + stacks);
        OnStatusesChanged?.Invoke();
    }

    public void ClearAll()
    {
        BurnStacks = 0;
        PoisonStacks = 0;
        BleedStacks = 0;
        OnStatusesChanged?.Invoke();
    }

    public void ReduceAllStatuses(int amount)
    {
        if (amount <= 0) return;

        BurnStacks = Mathf.Max(0, BurnStacks - amount);
        PoisonStacks = Mathf.Max(0, PoisonStacks - amount);
        BleedStacks = Mathf.Max(0, BleedStacks - amount);
        OnStatusesChanged?.Invoke();
    }

    // Burn reduces healing received by 25%
    public int ModifyIncomingHeal(int rawHeal)
    {
        if (BurnStacks <= 0 || rawHeal <= 0) return rawHeal;
        return Mathf.FloorToInt(rawHeal * 0.75f);
    }

    // Poison reduces outgoing attack damage by 25%
    public int ModifyOutgoingDamage(int rawDamage)
    {
        if (PoisonStacks <= 0 || rawDamage <= 0) return rawDamage;
        return Mathf.FloorToInt(rawDamage * 0.75f);
    }

    // Triggers at the start of the unit's turn
    public void ProcessTurnStartEffects(UnitCombat owner)
    {
        bool changed = false;

        if (BurnStacks > 0)
        {
            int burnDamage = BurnStacks * 2;
            BurnStacks--;
            changed = true;
            owner.TakePhysicalDamage(burnDamage);
        }

        if (!owner.IsDead && PoisonStacks > 0)
        {
            int poisonDamage = PoisonStacks * 1;
            PoisonStacks--;
            changed = true;
            owner.TakeTrueDamage(poisonDamage);
        }

        if (changed)
        {
            OnStatusesChanged?.Invoke();
        }
    }

    // Triggers when the unit performs an active attack
    public void TriggerBleedOnAttack(UnitCombat owner)
    {
        if (BleedStacks <= 0) return;

        int bleedDamage = BleedStacks * 5;
        BleedStacks = 0;
        OnStatusesChanged?.Invoke();

        owner.TakeTrueDamage(bleedDamage);
    }
}