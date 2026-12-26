using System;
using System.Collections.Generic;
using UnityEngine;

public enum EnemyConditionType
{
    None,
    SelfHPBelowPercent,      // e.g. HP <= 40%
    SelfHPAbovePercent,      // e.g. HP >= 80%
    SelfHasAnyDebuff,        // has at least 1 debuff
    SelfDebuffStacksAtLeast, // total debuff stacks >= X
    TargetHPBelowPercent     // player HP <= X%
}

[Serializable]
public class EnemyMoveSet
{
    [Tooltip("Abilities executed in order during this turn.")]
    public List<AbilityDefinition> actions = new List<AbilityDefinition>();

    public string GetDisplayDescription()
    {
        if (actions == null || actions.Count == 0) return "WAIT";

        List<string> parts = new List<string>();
        foreach (var ability in actions)
        {
            if (ability == null) continue;
            parts.Add(BuildAbilityShortDescription(ability));
        }
        return parts.Count > 0 ? string.Join(" + ", parts) : "WAIT";
    }

    private string BuildAbilityShortDescription(AbilityDefinition ability)
    {
        if (!ability.HasEffects) return ability.displayName.ToUpper();

        List<string> parts = new List<string>();
        foreach (var effect in ability.effects)
        {
            if (effect == null) continue;
            int power = effect.flatPower;

            if (power > 0 || effect.effectType != AbilityEffectType.ApplyStatus)
            {
                string label = !string.IsNullOrEmpty(effect.stepLabel)
                    ? effect.stepLabel.ToUpper()
                    : effect.effectType.ToString().ToUpper();
                parts.Add(power > 0 ? $"{label} {power}" : label);
            }

            if (effect.statusApplications != null)
            {
                foreach (var s in effect.statusApplications)
                {
                    if (s == null || s.status == null || s.stacks <= 0) continue;
                    parts.Add($"{s.status.displayName.ToUpper()} {s.stacks}");
                }
            }
        }

        return parts.Count > 0 ? string.Join(" + ", parts) : ability.displayName.ToUpper();
    }
}

[CreateAssetMenu(fileName = "NewEnemy", menuName = "Roll && Ruin/Enemy Definition")]
public class EnemyDefinition : ScriptableObject
{
    [Header("Identity")]
    public string enemyName = "Test Enemy";
    public int maxHP = 100;
    public Sprite portrait;
    [Tooltip("Optional custom death SFX for this enemy. If empty, CombatFX's default Enemy Death Sfx is used.")]
    public AudioClip deathSfx;

    [Header("Default Action Sequence")]
    public List<EnemyMoveSet> rotation = new List<EnemyMoveSet>();

    [Header("Conditional AI Rules")]
    [Tooltip("Checked before the default rotation (by priority).")]
    public List<EnemyConditionalRuleDefinition> conditionalRules = new List<EnemyConditionalRuleDefinition>();

    [Header("Passive Abilities")]
    [Tooltip("Passives that trigger automatically when their condition is met (e.g. Second Wind).")]
    public List<ReactivePassive> reactivePassives = new List<ReactivePassive>();
}