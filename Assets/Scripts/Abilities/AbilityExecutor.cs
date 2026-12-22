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
        if (ability == null || caster == null || caster.IsDead || !ability.HasSteps) return;

        string colorHex = ColorUtility.ToHtmlStringRGB(ability.displayColor);
        string abilityLabel = string.IsNullOrEmpty(ability.displayName) ? "an ability" : ability.displayName;
        CombatLog.Add($"<b>{caster.UnitName}</b> used <color=#{colorHex}><b>{abilityLabel}</b></color>!");

        fx?.PlayCast(ability);

        foreach (var step in ability.steps)
        {
            if (step == null || caster.IsDead) break;

            UnitCombat stepTarget = step.applyToSelf ? caster : target;
            int power = step.GetPower(dieValue, calculatedPowerOverride);

            ExecuteSingleEffect(
                ability.displayName,
                step.effectType,
                step.damageType,
                power,
                step.statusApplications,
                caster,
                stepTarget,
                dieValue,
                statusStacksOverride);

            fx?.PlayHit(ability, stepTarget != null ? stepTarget.transform : caster.transform);
        }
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