using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class AbilityExecutor
{
    public static void Execute(
        AbilityDefinition ability,
        UnitCombat caster,
        UnitCombat target,
        CombatFX fx = null,
        int dieValue = 0,
        int? calculatedPowerOverride = null,
        int? statusStacksOverride = null)
    {
        if (ability == null || caster == null || caster.IsDead || !ability.HasEffects) return;

        LogAbilityUse(ability, caster);
        fx?.PlayCast(ability, 0f, 0f, caster.transform);

        UnitCombat primaryHitTarget = ExecuteAllEffects(ability, caster, target, dieValue, calculatedPowerOverride, statusStacksOverride);

        fx?.PlayHit(ability, primaryHitTarget != null ? primaryHitTarget.transform : caster.transform);
    }

    public static IEnumerator ExecuteRoutine(
        AbilityDefinition ability,
        UnitCombat caster,
        UnitCombat target,
        CombatFX fx,
        int dieValue,
        int? calculatedPowerOverride,
        int? statusStacksOverride,
        float castDuration,
        float castToHitDelay,
        float hitDuration,
        float fadeOutDuration)
    {
        if (ability == null || caster == null || caster.IsDead || !ability.HasEffects) yield break;

        LogAbilityUse(ability, caster);

        if ((ability.castSfx != null || ability.castVfxPrefab != null) && fx != null)
        {
            fx.PlayCast(ability, castDuration, fadeOutDuration, caster.transform);

            bool shouldWaitForCast = ability.projectilePrefab != null;
            if (ability.castSfx != null && shouldWaitForCast)
            {
                float actualCastWait = castDuration > 0f
                    ? Mathf.Min(ability.castSfx.length, castDuration)
                    : ability.castSfx.length;

                float totalWait = actualCastWait + Mathf.Max(0f, castToHitDelay);
                if (totalWait > 0f)
                {
                    yield return new WaitForSeconds(totalWait);
                }
            }
        }

        if (caster == null || caster.IsDead) yield break;

        // Lot pocisku od rzucającego do celu przed zadaniem obrażeń i efektem trafienia
        if (fx != null && ability.projectilePrefab != null)
        {
            UnitCombat projectileTarget = GetPrimaryTarget(ability, caster, target);
            if (projectileTarget != null)
            {
                yield return fx.PlayProjectileRoutine(ability, caster.transform, projectileTarget.transform);
            }
        }

        if (caster == null || caster.IsDead) yield break;

        UnitCombat primaryHitTarget = ExecuteAllEffects(ability, caster, target, dieValue, calculatedPowerOverride, statusStacksOverride);

        if (fx != null)
        {
            fx.PlayHit(ability, primaryHitTarget != null ? primaryHitTarget.transform : caster.transform, hitDuration, fadeOutDuration);
        }
    }

    private static UnitCombat GetPrimaryTarget(AbilityDefinition ability, UnitCombat caster, UnitCombat target)
    {
        UnitCombat primaryHitTarget = null;

        foreach (var effect in ability.effects)
        {
            if (effect == null) continue;
            UnitCombat effectTarget = effect.applyToSelf ? caster : target;
            if (primaryHitTarget == null || !effect.applyToSelf)
            {
                primaryHitTarget = effectTarget;
            }
        }

        return primaryHitTarget != null ? primaryHitTarget : target;
    }

    private static void LogAbilityUse(AbilityDefinition ability, UnitCombat caster)
    {
        string colorHex = ColorUtility.ToHtmlStringRGB(ability.displayColor);
        string abilityLabel = string.IsNullOrEmpty(ability.displayName) ? "an ability" : ability.displayName;
        CombatLog.Add($"<b>{caster.UnitName}</b> used <color=#{colorHex}><b>{abilityLabel}</b></color>!");
    }

    private static UnitCombat ExecuteAllEffects(
        AbilityDefinition ability,
        UnitCombat caster,
        UnitCombat target,
        int dieValue,
        int? calculatedPowerOverride,
        int? statusStacksOverride)
    {
        UnitCombat primaryHitTarget = null;

        foreach (var effect in ability.effects)
        {
            if (effect == null || caster.IsDead) break;

            UnitCombat effectTarget = effect.applyToSelf ? caster : target;
            if (primaryHitTarget == null || !effect.applyToSelf)
            {
                primaryHitTarget = effectTarget;
            }

            int power = effect.GetPower(dieValue, calculatedPowerOverride);

            ExecuteSingleEffect(
                ability.displayName,
                effect.effectType,
                effect.damageType,
                power,
                effect.statusApplications,
                caster,
                effectTarget,
                dieValue,
                statusStacksOverride);
        }

        return primaryHitTarget;
    }

    private static void ExecuteSingleEffect(
        string abilityName,
        AbilityEffectType effectType,
        DamageType damageType,
        int rawPower,
        List<StatusApplication> statuses,
        UnitCombat caster,
        UnitCombat target,
        int dieValue,
        int? statusStacksOverride)
    {
        string sourceLabel = string.IsNullOrEmpty(abilityName)
            ? effectType.ToString()
            : $"{caster.UnitName}'s {abilityName}";

        switch (effectType)
        {
            case AbilityEffectType.Armor:
                if (target != null && !target.IsDead && rawPower > 0)
                    target.AddArmor(rawPower);
                ApplyStatuses(statuses, target, dieValue, statusStacksOverride);
                break;

            case AbilityEffectType.StripArmor:
                if (target != null && !target.IsDead && rawPower > 0)
                    target.RemoveArmor(rawPower, sourceLabel);
                ApplyStatuses(statuses, target, dieValue, statusStacksOverride);
                break;

            case AbilityEffectType.Heal:
                if (target != null && !target.IsDead && rawPower > 0)
                    target.Heal(rawPower, abilityName);
                ApplyStatuses(statuses, target, dieValue, statusStacksOverride);
                break;

            case AbilityEffectType.Cleanse:
                if (target != null && !target.IsDead && rawPower > 0 && target.Statuses != null)
                    target.Statuses.ReduceAllStatusesPercent(rawPower);
                ApplyStatuses(statuses, target, dieValue, statusStacksOverride);
                break;

            case AbilityEffectType.Damage:
                if (target != null && !target.IsDead && rawPower > 0)
                {
                    if (caster.Statuses != null)
                    {
                        caster.Statuses.TriggerBleedOnAttack(caster);
                        if (caster.IsDead) return;
                    }

                    int finalDamage = caster.Statuses != null
                        ? caster.Statuses.ModifyOutgoingDamage(rawPower)
                        : rawPower;

                    if (damageType == DamageType.True)
                        target.TakeTrueDamage(finalDamage, sourceLabel);
                    else if (damageType == DamageType.Magical)
                        target.TakeMagicalDamage(finalDamage, sourceLabel);
                    else
                        target.TakePhysicalDamage(finalDamage, sourceLabel);
                }
                ApplyStatuses(statuses, target, dieValue, statusStacksOverride);
                break;

            case AbilityEffectType.ApplyStatus:
                ApplyStatuses(statuses, target, dieValue, statusStacksOverride);
                break;
        }
    }

    private static void ApplyStatuses(
        List<StatusApplication> statuses,
        UnitCombat target,
        int dieValue,
        int? statusStacksOverride)
    {
        if (statuses == null || target == null || target.IsDead || target.Statuses == null) return;

        foreach (var app in statuses)
        {
            if (app == null || app.status == null) continue;
            int stacks = statusStacksOverride.HasValue && statusStacksOverride.Value > 0
                ? statusStacksOverride.Value
                : (dieValue > 0 ? app.GetStacksForDie(dieValue) : app.stacks);

            if (stacks > 0)
            {
                target.Statuses.AddStatus(app.status, stacks);
            }
        }
    }
}