using System;
using UnityEngine;

public class StatusController : MonoBehaviour
{
    public int BurnStacks { get; private set; }
    public int PoisonStacks { get; private set; }
    public int BleedStacks { get; private set; }

    public event Action OnStatusesChanged;

    public void AddBurn(int stacks)
    {
        if (stacks <= 0) return;
        BurnStacks += stacks;
        OnStatusesChanged?.Invoke();
    }

    public void AddPoison(int stacks)
    {
        if (stacks <= 0) return;
        PoisonStacks += stacks;
        OnStatusesChanged?.Invoke();
    }

    public void AddBleed(int stacks)
    {
        if (stacks <= 0) return;
        BleedStacks += stacks;
        OnStatusesChanged?.Invoke();
    }

    public void ClearAll()
    {
        BurnStacks = 0;
        PoisonStacks = 0;
        BleedStacks = 0;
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
        if (BurnStacks > 0)
        {
            // Burn deals 2 DMG per stack, absorbed by Armor
            owner.TakePhysicalDamage(BurnStacks * 2);
        }

        if (PoisonStacks > 0)
        {
            // Poison deals 1 DMG per stack, bypasses Armor
            owner.TakeTrueDamage(PoisonStacks * 1);
        }
    }

    // Triggers when the unit performs an active attack
    public void TriggerBleedOnAttack(UnitCombat owner)
    {
        if (BleedStacks <= 0) return;

        int bleedDamage = BleedStacks * 5;
        BleedStacks = 0;
        OnStatusesChanged?.Invoke();

        // Bleed deals 5 DMG per stack directly to HP and resets to 0
        owner.TakeTrueDamage(bleedDamage);
    }
}