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

    private string OwnerName => GetComponent<UnitCombat>() != null ? GetComponent<UnitCombat>().UnitName : gameObject.name;

    public void AddBurn(int stacks)
    {
        if (stacks <= 0) return;
        int prev = BurnStacks;
        BurnStacks = Mathf.Min(MaxBurnStacks, BurnStacks + stacks);
        int applied = BurnStacks - prev;
        CombatLog.Add($"<color=#FF6B35>{OwnerName} gained +{applied} Burn ({BurnStacks}/{MaxBurnStacks}).</color>");
        OnStatusesChanged?.Invoke();
    }

    public void AddPoison(int stacks)
    {
        if (stacks <= 0) return;
        int prev = PoisonStacks;
        PoisonStacks = Mathf.Min(MaxPoisonStacks, PoisonStacks + stacks);
        int applied = PoisonStacks - prev;
        CombatLog.Add($"<color=#6BCB77>{OwnerName} gained +{applied} Poison ({PoisonStacks}/{MaxPoisonStacks}).</color>");
        OnStatusesChanged?.Invoke();
    }

    public void AddBleed(int stacks)
    {
        if (stacks <= 0) return;
        int prev = BleedStacks;
        BleedStacks = Mathf.Min(MaxBleedStacks, BleedStacks + stacks);
        int applied = BleedStacks - prev;
        CombatLog.Add($"<color=#FF4D6D>{OwnerName} gained +{applied} Bleed ({BleedStacks}/{MaxBleedStacks}).</color>");
        OnStatusesChanged?.Invoke();
    }

    public void ClearAll()
    {
        BurnStacks = 0;
        PoisonStacks = 0;
        BleedStacks = 0;
        OnStatusesChanged?.Invoke();
    }

    // Removes up to 'amount' total debuff stacks (Bleed -> Poison -> Burn)
    public void ReduceAllStatuses(int amount)
    {
        if (amount <= 0) return;

        int remaining = amount;

        int removedBleed = Mathf.Min(BleedStacks, remaining);
        BleedStacks -= removedBleed;
        remaining -= removedBleed;

        int removedPoison = Mathf.Min(PoisonStacks, remaining);
        PoisonStacks -= removedPoison;
        remaining -= removedPoison;

        int removedBurn = Mathf.Min(BurnStacks, remaining);
        BurnStacks -= removedBurn;

        int totalRemoved = removedBleed + removedPoison + removedBurn;
        if (totalRemoved > 0)
        {
            CombatLog.Add($"<color=#90E0EF>{OwnerName} cleansed {totalRemoved} debuff stack(s).</color>");
        }
        else
        {
            CombatLog.Add($"<color=#90E0EF>{OwnerName} used Cleanse (no active debuffs).</color>");
        }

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
            owner.TakePhysicalDamage(burnDamage, "Burn");
        }

        if (!owner.IsDead && PoisonStacks > 0)
        {
            int poisonDamage = PoisonStacks * 1;
            PoisonStacks--;
            changed = true;
            owner.TakeTrueDamage(poisonDamage, "Poison");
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

        owner.TakeTrueDamage(bleedDamage, "Bleed Detonation");
    }
}