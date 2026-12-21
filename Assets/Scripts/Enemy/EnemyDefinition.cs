using System;
using System.Collections.Generic;
using UnityEngine;

public enum EnemyActionSourceType
{
    FromAbility, // Gotowy asset AbilityDefinition
    Custom       // Własna akcja ustawiana bezpośrednio w EnemyDefinition
}

public enum EnemyConditionType
{
    None,
    SelfHPBelowPercent,      // np. HP <= 40%
    SelfHPAbovePercent,      // np. HP >= 80%
    SelfHasAnyDebuff,        // czy ma jakiegokolwiek debuffa
    SelfDebuffStacksAtLeast, // łączna liczba stacków debuffów >= X
    TargetHPBelowPercent     // czy gracz ma HP <= X%
}

[Serializable]
public class EnemyCustomStatusEntry
{
    public StatusDefinition status;
    public int stacks = 1;
}

[Serializable]
public class EnemyActionEntry
{
    [Header("Action Source")]
    public EnemyActionSourceType sourceType = EnemyActionSourceType.FromAbility;

    [Header("Option A: From Ability Asset")]
    [Tooltip("Gotowa umiejętność z Assets/Data/Abilities/")]
    public AbilityDefinition ability;
    [Tooltip("Stała moc akcji (jeśli 0, użyje flatPower z AbilityDefinition).")]
    public int powerOverride = 0;
    [Tooltip("Opcjonalna liczba stacków statusu (jeśli 0, użyje domyślnej z AbilityDefinition).")]
    public int statusStacksOverride = 0;

    [Header("Option B: Custom Inline Action")]
    public string customName = "Strike";
    public AbilityEffectType customEffectType = AbilityEffectType.Damage;
    public DamageType customDamageType = DamageType.Physical;
    public int customPower = 10;
    [Tooltip("Statusy nakładane przez tę customową akcję (z dokładną liczbą stacków).")]
    public List<EnemyCustomStatusEntry> customStatuses = new List<EnemyCustomStatusEntry>();

    public AbilityEffectType GetEffectType()
    {
        if (sourceType == EnemyActionSourceType.Custom)
            return customEffectType;
        return ability != null ? ability.effectType : AbilityEffectType.Damage;
    }

    public DamageType GetDamageType()
    {
        if (sourceType == EnemyActionSourceType.Custom)
            return customDamageType;
        return ability != null ? ability.damageType : DamageType.Physical;
    }

    public string GetDisplayName()
    {
        if (sourceType == EnemyActionSourceType.Custom)
            return string.IsNullOrEmpty(customName) ? customEffectType.ToString() : customName;
        return ability != null ? ability.displayName : "WAIT";
    }

    public int GetEffectivePower()
    {
        if (sourceType == EnemyActionSourceType.Custom)
            return Mathf.Max(0, customPower);

        if (powerOverride > 0) return powerOverride;
        return ability != null ? ability.flatPower : 0;
    }

    public string GetShortDescription()
    {
        int power = GetEffectivePower();
        string name = GetDisplayName().ToUpper();
        List<string> parts = new List<string>();

        if (power > 0 || GetEffectType() != AbilityEffectType.ApplyStatus)
        {
            parts.Add(power > 0 ? $"{name} {power}" : name);
        }

        if (sourceType == EnemyActionSourceType.Custom && customStatuses != null)
        {
            foreach (var s in customStatuses)
            {
                if (s != null && s.status != null && s.stacks > 0)
                {
                    parts.Add($"{s.status.displayName.ToUpper()} {s.stacks}");
                }
            }
        }

        return parts.Count > 0 ? string.Join(" + ", parts) : "WAIT";
    }
}

[Serializable]
public class EnemyMoveSet
{
    [Tooltip("Opcjonalna nazwa ruchu do UI (np. 'VENOM STRIKE'). Jeśli pusta, wygeneruje się z akcji.")]
    public string moveLabel;

    [Tooltip("Lista akcji wykonywanych w tej turze.")]
    public List<EnemyActionEntry> actions = new List<EnemyActionEntry>();

    public string GetDisplayDescription()
    {
        if (!string.IsNullOrEmpty(moveLabel)) return moveLabel.ToUpper();
        if (actions == null || actions.Count == 0) return "WAIT";

        List<string> parts = new List<string>();
        foreach (var a in actions)
        {
            if (a == null) continue;
            if (a.sourceType == EnemyActionSourceType.FromAbility && a.ability == null) continue;
            parts.Add(a.GetShortDescription());
        }
        return parts.Count > 0 ? string.Join(" + ", parts) : "WAIT";
    }
}

[Serializable]
public class EnemyConditionalRule
{
    public string ruleName = "Low HP Heal";
    public EnemyConditionType condition = EnemyConditionType.SelfHPBelowPercent;
    [Tooltip("Próg: dla HP to procent (np. 40 = 40%), dla debuffów liczba stacków.")]
    public float threshold = 40f;
    [Tooltip("Ile tur musi minąć, zanim wróg znowu użyje tej reguły (0 = brak cooldownu).")]
    public int cooldownTurns = 2;
    [Tooltip("Wyższy priorytet sprawdzany jest jako pierwszy.")]
    public int priority = 10;

    public EnemyMoveSet move;
}

[CreateAssetMenu(fileName = "NewEnemy", menuName = "Roll && Ruin/Enemy Definition")]
public class EnemyDefinition : ScriptableObject
{
    [Header("Identity")]
    public string enemyName = "Arena Champion";
    public int maxHP = 100;
    public Sprite portrait;

    [Header("Default Action Sequence")]
    public List<EnemyMoveSet> rotation = new List<EnemyMoveSet>();

    [Header("Conditional AI Rules")]
    [Tooltip("Sprawdzane przed domyślną sekwencją (według priorytetu).")]
    public List<EnemyConditionalRule> conditionalRules = new List<EnemyConditionalRule>();
}