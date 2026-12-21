using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public struct EnemyIntent
{
    public string description;
    public EnemyMoveSet move;
}

[RequireComponent(typeof(UnitCombat))]
public class EnemyAIController : MonoBehaviour
{
    [Header("Data Source")]
    [SerializeField] private EnemyDefinition enemyDefinition;

    private UnitCombat selfCombat;
    private UnitCombat cachedPlayerTarget;
    private int turnIndex;
    private readonly Dictionary<EnemyConditionalRule, int> ruleCooldowns = new Dictionary<EnemyConditionalRule, int>();

    public EnemyDefinition Definition => enemyDefinition;
    public EnemyIntent CurrentIntent { get; private set; }
    public event Action<EnemyIntent> OnIntentUpdated;

    private void Awake()
    {
        selfCombat = GetComponent<UnitCombat>();
    }

    public void SetDefinition(EnemyDefinition def)
    {
        enemyDefinition = def;
        ResetRotation();
    }

    public void ResetRotation()
    {
        turnIndex = 0;
        ruleCooldowns.Clear();
        PrepareNextIntent();
    }

    public void SetTarget(UnitCombat playerTarget)
    {
        cachedPlayerTarget = playerTarget;
    }

    public void PrepareNextIntent()
    {
        var keys = ruleCooldowns.Keys.ToList();
        foreach (var k in keys)
        {
            if (ruleCooldowns[k] > 0) ruleCooldowns[k]--;
        }

        if (enemyDefinition == null)
        {
            CurrentIntent = new EnemyIntent { description = "IDLE", move = null };
            OnIntentUpdated?.Invoke(CurrentIntent);
            return;
        }

        EnemyMoveSet chosenMove = PickConditionalMove();

        if (chosenMove == null && enemyDefinition.rotation != null && enemyDefinition.rotation.Count > 0)
        {
            chosenMove = enemyDefinition.rotation[turnIndex % enemyDefinition.rotation.Count];
            turnIndex++;
        }

        CurrentIntent = new EnemyIntent
        {
            description = chosenMove != null ? chosenMove.GetDisplayDescription() : "WAIT",
            move = chosenMove
        };

        OnIntentUpdated?.Invoke(CurrentIntent);
    }

    private EnemyMoveSet PickConditionalMove()
    {
        if (enemyDefinition.conditionalRules == null || enemyDefinition.conditionalRules.Count == 0)
            return null;

        var sortedRules = enemyDefinition.conditionalRules
            .Where(r => r != null && r.move != null)
            .OrderByDescending(r => r.priority);

        foreach (var rule in sortedRules)
        {
            if (ruleCooldowns.TryGetValue(rule, out int cd) && cd > 0)
                continue;

            if (EvaluateCondition(rule))
            {
                if (rule.cooldownTurns > 0)
                    ruleCooldowns[rule] = rule.cooldownTurns;
                return rule.move;
            }
        }

        return null;
    }

    private bool EvaluateCondition(EnemyConditionalRule rule)
    {
        if (selfCombat == null) return false;

        float selfHPPct = selfCombat.MaxHP > 0 ? (selfCombat.CurrentHP / (float)selfCombat.MaxHP) * 100f : 0f;

        switch (rule.condition)
        {
            case EnemyConditionType.None:
                return true;

            case EnemyConditionType.SelfHPBelowPercent:
                return selfHPPct <= rule.threshold;

            case EnemyConditionType.SelfHPAbovePercent:
                return selfHPPct >= rule.threshold;

            case EnemyConditionType.SelfHasAnyDebuff:
                return GetTotalDebuffStacks(selfCombat) > 0;

            case EnemyConditionType.SelfDebuffStacksAtLeast:
                return GetTotalDebuffStacks(selfCombat) >= Mathf.RoundToInt(rule.threshold);

            case EnemyConditionType.TargetHPBelowPercent:
                if (cachedPlayerTarget == null || cachedPlayerTarget.MaxHP <= 0) return false;
                float targetHPPct = (cachedPlayerTarget.CurrentHP / (float)cachedPlayerTarget.MaxHP) * 100f;
                return targetHPPct <= rule.threshold;

            default:
                return false;
        }
    }

    private int GetTotalDebuffStacks(UnitCombat unit)
    {
        if (unit == null || unit.Statuses == null) return 0;
        int total = 0;
        foreach (var kvp in unit.Statuses.ActiveStatuses)
        {
            if (kvp.Key != null && kvp.Key.isDebuff && kvp.Value > 0)
                total += kvp.Value;
        }
        return total;
    }

    public void ExecuteCurrentIntent(UnitCombat playerTarget)
    {
        cachedPlayerTarget = playerTarget;
        if (selfCombat.IsDead || playerTarget.IsDead || CurrentIntent.move == null) return;

        foreach (var action in CurrentIntent.move.actions)
        {
            if (selfCombat.IsDead || playerTarget.IsDead) break;
            if (action == null) continue;
            if (action.sourceType == EnemyActionSourceType.FromAbility && action.ability == null) continue;

            AbilityEffectType effectType = action.GetEffectType();
            DamageType damageType = action.GetDamageType();
            string displayName = action.GetDisplayName();
            int power = action.GetEffectivePower();

            switch (effectType)
            {
                case AbilityEffectType.Armor:
                    selfCombat.AddArmor(power);
                    ApplyActionStatuses(action, selfCombat);
                    break;

                case AbilityEffectType.Heal:
                    selfCombat.Heal(power, $"{selfCombat.UnitName}'s {displayName}");
                    ApplyActionStatuses(action, selfCombat);
                    break;

                case AbilityEffectType.Cleanse:
                    if (selfCombat.Statuses != null)
                        selfCombat.Statuses.ReduceAllStatuses(power);
                    ApplyActionStatuses(action, selfCombat);
                    break;

                case AbilityEffectType.Damage:
                    if (power > 0)
                    {
                        if (selfCombat.Statuses != null)
                        {
                            selfCombat.Statuses.TriggerBleedOnAttack(selfCombat);
                            if (selfCombat.IsDead) return;
                        }

                        int finalDamage = selfCombat.Statuses != null
                            ? selfCombat.Statuses.ModifyOutgoingDamage(power)
                            : power;

                        if (damageType == DamageType.True)
                            playerTarget.TakeTrueDamage(finalDamage, $"{selfCombat.UnitName}'s {displayName}");
                        else if (damageType == DamageType.Magical)
                            playerTarget.TakeMagicalDamage(finalDamage, $"{selfCombat.UnitName}'s {displayName}");
                        else
                            playerTarget.TakePhysicalDamage(finalDamage, $"{selfCombat.UnitName}'s {displayName}");
                    }
                    ApplyActionStatuses(action, playerTarget);
                    break;

                case AbilityEffectType.ApplyStatus:
                    ApplyActionStatuses(action, playerTarget);
                    break;
            }
        }
    }

    private void ApplyActionStatuses(EnemyActionEntry action, UnitCombat target)
    {
        if (target == null || target.IsDead || target.Statuses == null) return;

        if (action.sourceType == EnemyActionSourceType.Custom)
        {
            if (action.customStatuses == null) return;
            foreach (var entry in action.customStatuses)
            {
                if (entry == null || entry.status == null || entry.stacks <= 0) continue;
                target.Statuses.AddStatus(entry.status, entry.stacks);
            }
            return;
        }

        if (action.ability == null || action.ability.statusApplications == null) return;
        foreach (var app in action.ability.statusApplications)
        {
            if (app == null || app.status == null) continue;
            int stacks = action.statusStacksOverride > 0 ? action.statusStacksOverride : app.stacks;
            if (stacks > 0)
            {
                target.Statuses.AddStatus(app.status, stacks);
            }
        }
    }
}