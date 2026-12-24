using System;
using System.Collections;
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
    public int RegenerationStacks => GetStacksById("regeneration");
    public int ClarityStacks => GetStacksById("clarity");

    public event Action OnStatusesChanged;

    private CombatFX cachedFX;
    private string OwnerName => GetComponent<UnitCombat>() != null ? GetComponent<UnitCombat>().UnitName : gameObject.name;

    private void Awake()
    {
        cachedFX = FindFirstObjectByType<CombatFX>();
    }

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

        if (def.isDebuff && GetStacksById("clarity") > 0)
        {
            int originalAmount = amount;
            amount = Mathf.FloorToInt(amount * 0.5f);
            if (amount <= 0)
            {
                CombatLog.Add($"<color=#{TooltipFormatter.ClarityHex}>{OwnerName}'s Clarity blocked {def.displayName}!</color>");
                return;
            }
            CombatLog.Add($"<color=#{TooltipFormatter.ClarityHex}>{OwnerName}'s Clarity reduced {def.displayName} ({originalAmount} -> {amount}).</color>");
        }

        int prev = GetStacks(def);
        int next = def.maxStacks > 0 ? Mathf.Min(def.maxStacks, prev + amount) : prev + amount;
        activeStatuses[def] = next;

        int applied = next - prev;
        if (applied > 0 && def.applySfx != null)
        {
            if (cachedFX == null) cachedFX = FindFirstObjectByType<CombatFX>();
            if (cachedFX != null) cachedFX.PlayStatusApply(def.applySfx);
            else AudioManager.Instance?.PlaySFX(def.applySfx);
        }

        string colorHex = ColorUtility.ToHtmlStringRGB(def.displayColor);
        string maxLabel = def.maxStacks > 0 ? $"/{def.maxStacks}" : "";
        OnStatusesChanged?.Invoke();
        CombatLog.Add($"<color=#{colorHex}>{OwnerName} gained +{applied} {def.displayName} ({next}{maxLabel}).</color>");
    }

    public void AddStatusById(string id, int amount)
    {
        if (database == null) return;
        AddStatus(database.GetById(id), amount);
    }

    public void AddBurn(int amount) => AddStatusById("burn", amount);
    public void AddPoison(int amount) => AddStatusById("poison", amount);
    public void AddBleed(int amount) => AddStatusById("bleed", amount);

    public void ClearAll()
    {
        activeStatuses.Clear();
        OnStatusesChanged?.Invoke();
    }

    public void ReduceAllStatusesPercent(int percent)
    {
        if (percent <= 0) return;

        int totalDebuffs = activeStatuses
            .Where(kvp => kvp.Key != null && kvp.Key.isDebuff && kvp.Value > 0)
            .Sum(kvp => kvp.Value);

        if (totalDebuffs <= 0)
        {
            CombatLog.Add($"<color=#{TooltipFormatter.ClarityHex}>{OwnerName} used Cleanse (no active debuffs).</color>");
            return;
        }

        int toRemove = Mathf.Max(1, Mathf.RoundToInt(totalDebuffs * (percent / 100f)));
        ReduceAllStatuses(toRemove);
    }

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

        OnStatusesChanged?.Invoke();

        if (totalRemoved > 0)
        {
            CombatLog.Add($"<color=#{TooltipFormatter.ClarityHex}>{OwnerName} cleansed {totalRemoved} debuff stack(s).</color>");
        }
        else
        {
            CombatLog.Add($"<color=#{TooltipFormatter.ClarityHex}>{OwnerName} used Cleanse (no active debuffs).</color>");
        }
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

    public IEnumerator ProcessTurnStartEffectsRoutine(
        UnitCombat owner,
        CombatFX fx,
        float statusTriggerDuration,
        float statusTickDelay,
        float fadeOutDuration)
    {
        var snapshot = activeStatuses
            .Where(kvp => kvp.Key != null && kvp.Value > 0 && kvp.Key.triggerTiming == StatusTriggerTiming.TurnStart)
            .ToList();

        foreach (var kvp in snapshot)
        {
            if (owner == null || owner.IsDead) yield break;

            ExecuteSingleStatus(owner, kvp.Key, kvp.Value, fx, statusTriggerDuration, fadeOutDuration);
            Canvas.ForceUpdateCanvases();

            if (kvp.Key.triggerSfx != null)
            {
                float clipPlayTime = statusTriggerDuration > 0f
                    ? Mathf.Min(kvp.Key.triggerSfx.length, statusTriggerDuration)
                    : kvp.Key.triggerSfx.length;

                float totalWait = clipPlayTime + Mathf.Max(0f, statusTickDelay);
                if (totalWait > 0f)
                {
                    yield return new WaitForSeconds(totalWait);
                }
            }
            else if (statusTickDelay > 0f)
            {
                yield return new WaitForSeconds(statusTickDelay);
            }
        }
    }

    public void TriggerBleedOnAttack(UnitCombat owner)
    {
        ExecuteByTiming(owner, StatusTriggerTiming.OnActiveAttack);
    }

    private void ExecuteByTiming(UnitCombat owner, StatusTriggerTiming timing)
    {
        var snapshot = activeStatuses
            .Where(kvp => kvp.Key != null && kvp.Value > 0 && kvp.Key.triggerTiming == timing)
            .ToList();

        foreach (var kvp in snapshot)
        {
            if (owner == null || owner.IsDead) break;
            ExecuteSingleStatus(owner, kvp.Key, kvp.Value, cachedFX, -1f, -1f);
        }
    }

    private void ExecuteSingleStatus(
        UnitCombat owner,
        StatusDefinition def,
        int current,
        CombatFX fx,
        float maxDuration,
        float fadeOutDuration)
    {
        if (def.triggerSfx != null)
        {
            if (fx == null) fx = FindFirstObjectByType<CombatFX>();
            if (fx != null) fx.PlayStatusTrigger(def.triggerSfx, maxDuration, fadeOutDuration);
            else AudioManager.Instance?.PlaySFX(def.triggerSfx);
        }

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

        OnStatusesChanged?.Invoke();

        if (def.damagePerStack > 0)
        {
            int dmg = current * def.damagePerStack;
            if (def.damageType == DamageType.True)
                owner.TakeTrueDamage(dmg, def.displayName);
            else if (def.damageType == DamageType.Magical)
                owner.TakeMagicalDamage(dmg, def.displayName);
            else
                owner.TakePhysicalDamage(dmg, def.displayName);
        }

        if (!owner.IsDead && def.healPerStack > 0)
        {
            owner.Heal(current * def.healPerStack, def.displayName);
        }
    }
}