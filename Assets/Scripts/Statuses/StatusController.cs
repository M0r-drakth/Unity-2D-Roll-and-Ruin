using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class StatusController : MonoBehaviour
{
    [Header("Data Source")]
    [SerializeField] private StatusDatabase database;

    private readonly Dictionary<StatusDefinition, int> activeStatuses = new Dictionary<StatusDefinition, int>();

    public IReadOnlyDictionary<StatusDefinition, int> ActiveStatuses => activeStatuses;

    public int BurnStacks => GetStacksById("burn");
    public int PoisonStacks => GetStacksById("poison");
    public int BleedStacks => GetStacksById("bleed");

    public event Action OnStatusesChanged;

    private string OwnerName => GetComponent<UnitCombat>() != null ? GetComponent<UnitCombat>().UnitName : gameObject.name;

    public int GetStacks(StatusDefinition def)
    {
        if (def == null) return 0;
        return activeStatuses.TryGetValue(def, out int count) ? count : 0;
    }

    public int GetStacksById(string id)
    {
        if (database == null) return 0;
        return GetStacks(database.GetById(id));
    }

    public void AddStatus(StatusDefinition def, int amount)
    {
        if (def == null || amount <= 0) return;

        int prev = GetStacks(def);
        int next = Mathf.Min(def.maxStacks, prev + amount);
        activeStatuses[def] = next;

        int applied = next - prev;
        string colorHex = ColorUtility.ToHtmlStringRGB(def.displayColor);
        CombatLog.Add($"<color=#{colorHex}>{OwnerName} gained +{applied} {def.displayName} ({next}/{def.maxStacks}).</color>");
        OnStatusesChanged?.Invoke();
    }

    public void AddStatusById(string id, int amount)
    {
        if (database == null) return;
        AddStatus(database.GetById(id), amount);
    }

    // Aliasy kompatybilności ze starymi slotami / AI
    public void AddBurn(int amount) => AddStatusById("burn", amount);
    public void AddPoison(int amount) => AddStatusById("poison", amount);
    public void AddBleed(int amount) => AddStatusById("bleed", amount);

    public void ClearAll()
    {
        activeStatuses.Clear();
        OnStatusesChanged?.Invoke();
    }

    // Usuwa do 'amount' stacków debuffów według cleansePriority z bazy danych
    public void ReduceAllStatuses(int amount)
    {
        if (amount <= 0) return;

        int remaining = amount;
        int totalRemoved = 0;

        var debuffsByPriority = activeStatuses
            .Where(kvp => kvp.Key != null && kvp.Key.isDebuff && kvp.Value > 0)
            .OrderByDescending(kvp => kvp.Key.cleansePriority)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var def in debuffsByPriority)
        {
            if (remaining <= 0) break;
            int current = activeStatuses[def];
            int removed = Mathf.Min(current, remaining);
            activeStatuses[def] = current - removed;
            if (activeStatuses[def] <= 0) activeStatuses.Remove(def);
            remaining -= removed;
            totalRemoved += removed;
        }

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

    public int ModifyIncomingHeal(int rawHeal)
    {
        if (rawHeal <= 0) return rawHeal;

        float multiplier = 1f;
        foreach (var kvp in activeStatuses)
        {
            if (kvp.Key != null && kvp.Value > 0)
            {
                multiplier *= kvp.Key.incomingHealMultiplier;
            }
        }

        return Mathf.FloorToInt(rawHeal * multiplier);
    }

    public int ModifyOutgoingDamage(int rawDamage)
    {
        if (rawDamage <= 0) return rawDamage;

        float multiplier = 1f;
        foreach (var kvp in activeStatuses)
        {
            if (kvp.Key != null && kvp.Value > 0)
            {
                multiplier *= kvp.Key.outgoingDamageMultiplier;
            }
        }

        return Mathf.FloorToInt(rawDamage * multiplier);
    }

    public void ProcessTurnStartEffects(UnitCombat owner)
    {
        ExecuteByTiming(owner, StatusTriggerTiming.TurnStart);
    }

    public void TriggerBleedOnAttack(UnitCombat owner)
    {
        ExecuteByTiming(owner, StatusTriggerTiming.OnActiveAttack);
    }

    private void ExecuteByTiming(UnitCombat owner, StatusTriggerTiming timing)
    {
        bool changed = false;
        var snapshot = activeStatuses
            .Where(kvp => kvp.Key != null && kvp.Value > 0 && kvp.Key.triggerTiming == timing)
            .ToList();

        foreach (var kvp in snapshot)
        {
            if (owner.IsDead) break;

            StatusDefinition def = kvp.Key;
            int current = kvp.Value;

            if (def.clearAllOnTrigger)
            {
                activeStatuses.Remove(def);
            }
            else
            {
                int next = Mathf.Max(0, current - def.decayPerTrigger);
                if (next == 0) activeStatuses.Remove(def);
                else activeStatuses[def] = next;
            }
            changed = true;

            if (def.damagePerStack > 0)
            {
                int dmg = current * def.damagePerStack;
                if (def.isTrueDamage)
                    owner.TakeTrueDamage(dmg, def.displayName);
                else
                    owner.TakePhysicalDamage(dmg, def.displayName);
            }

            if (!owner.IsDead && def.healPerStack > 0)
            {
                owner.Heal(current * def.healPerStack);
            }
        }

        if (changed) OnStatusesChanged?.Invoke();
    }
}