using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum PassiveTriggerType
{
    BelowHpPercent,   // e.g. HP <= 40%
    OnLethalDamage    // triggers instead of dying, blocks remaining damage
}

[Serializable]
public class ReactivePassive
{
    public string passiveName = "Second Wind";
    public PassiveTriggerType triggerType = PassiveTriggerType.BelowHpPercent;

    [Range(0f, 1f)]
    public float hpThresholdPercent = 0.40f;

    public int maxUses = 1;
    public AbilityDefinition abilityToTrigger;

    [HideInInspector] public int usesRemaining;
}

[RequireComponent(typeof(StatusController))]
public class UnitCombat : MonoBehaviour
{
    [Header("Identity")]
    [SerializeField] private bool isPlayer = false;

    [Header("Defense Limits")]
    [SerializeField] private int maxArmor = 50; // 0 = no cap

    [Header("Visual FX")]
    [SerializeField] private UnitVisualFX visualFX;

    public string UnitName { get; private set; }
    public int MaxHP { get; private set; }
    public int CurrentHP { get; private set; }
    public int CurrentArmor { get; private set; }
    public int MaxArmor => maxArmor;
    public bool IsDead => CurrentHP <= 0;

    public StatusController Statuses { get; private set; }

    public event Action OnStatsChanged;
    public event Action<UnitCombat> OnUnitDied;

    private List<ReactivePassive> reactivePassives = new List<ReactivePassive>();
    private CombatFX cachedFX;
    private AudioClip customDeathSfx;

    private void Awake()
    {
        Statuses = GetComponent<StatusController>();
        cachedFX = FindFirstObjectByType<CombatFX>();
    }

    public void Initialize(string nameOverride, int startingMaxHP)
    {
        UnitName = nameOverride;
        MaxHP = startingMaxHP;
        CurrentHP = MaxHP;
        CurrentArmor = 0;

        if (Statuses != null)
        {
            Statuses.ClearAll();
        }

        reactivePassives.Clear();
        customDeathSfx = null;

        OnStatsChanged?.Invoke();
    }

    public void SetCustomDeathSfx(AudioClip clip)
    {
        customDeathSfx = clip;
    }

    public void SetPassives(List<ReactivePassive> passives)
    {
        reactivePassives = new List<ReactivePassive>();
        if (passives == null) return;

        foreach (var p in passives)
        {
            if (p == null) continue;
            reactivePassives.Add(new ReactivePassive
            {
                passiveName = p.passiveName,
                triggerType = p.triggerType,
                hpThresholdPercent = p.hpThresholdPercent,
                maxUses = p.maxUses,
                abilityToTrigger = p.abilityToTrigger,
                usesRemaining = p.maxUses
            });
        }
    }

    public void OnTurnStart()
    {
        if (Statuses != null)
        {
            Statuses.ProcessTurnStartEffects(this);
        }
    }

    public IEnumerator OnTurnStartRoutine(
        CombatFX fx,
        float statusTriggerDuration,
        float statusTickDelay,
        float fadeOutDuration)
    {
        if (Statuses != null)
        {
            yield return StartCoroutine(Statuses.ProcessTurnStartEffectsRoutine(
                this,
                fx,
                statusTriggerDuration,
                statusTickDelay,
                fadeOutDuration));
        }
    }

    public void AddArmor(int amount)
    {
        if (amount <= 0 || IsDead) return;

        int prevArmor = CurrentArmor;
        CurrentArmor = maxArmor > 0 ? Mathf.Min(maxArmor, CurrentArmor + amount) : CurrentArmor + amount;
        int gained = CurrentArmor - prevArmor;

        if (gained <= 0 && maxArmor > 0)
        {
            CombatLog.Add($"<color=#{TooltipFormatter.ArmorHex}>{UnitName} is already at max Armor ({maxArmor}).</color>");
        }
        else if (gained < amount && maxArmor > 0)
        {
            CombatLog.Add($"<color=#{TooltipFormatter.ArmorHex}>{UnitName} gained +{gained} Armor (capped at {maxArmor}).</color>");
            FloatingTextSpawner.Spawn(isPlayer, $"+{gained} ARMOR", TooltipFormatter.ArmorHex);
            visualFX?.PlayFlash(new Color(0.58f, 0.80f, 1f), 0.25f);
        }
        else
        {
            CombatLog.Add($"<color=#{TooltipFormatter.ArmorHex}>{UnitName} gained +{gained} Armor (Armor: {CurrentArmor}).</color>");
            FloatingTextSpawner.Spawn(isPlayer, $"+{gained} ARMOR", TooltipFormatter.ArmorHex);
            visualFX?.PlayFlash(new Color(0.58f, 0.80f, 1f), 0.25f);
        }

        OnStatsChanged?.Invoke();
    }

    public void RemoveArmor(int amount, string sourceLabel = "Armor Break")
    {
        if (amount <= 0 || IsDead || CurrentArmor <= 0) return;
        int removed = Mathf.Min(CurrentArmor, amount);
        CurrentArmor -= removed;
        CombatLog.Add($"<color=#{TooltipFormatter.ArmorHex}>{UnitName} lost -{removed} Armor from {sourceLabel} (Armor: {CurrentArmor}).</color>");
        FloatingTextSpawner.Spawn(isPlayer, $"-{removed} ARMOR", TooltipFormatter.ArmorHex);
        visualFX?.PlayHitShake(0.6f);
        visualFX?.PlayFlash(new Color(0.58f, 0.64f, 0.72f), 0.18f);
        OnStatsChanged?.Invoke();
    }

    public void Heal(int rawAmount, string sourceLabel = null)
    {
        if (rawAmount <= 0 || IsDead) return;

        int finalHeal = Statuses != null ? Statuses.ModifyIncomingHeal(rawAmount) : rawAmount;
        int actualHealed = Mathf.Min(MaxHP - CurrentHP, finalHeal);
        CurrentHP = Mathf.Min(MaxHP, CurrentHP + finalHeal);

        string sourceNote = !string.IsNullOrEmpty(sourceLabel) ? $" from {sourceLabel}" : "";
        string burnNote = (finalHeal < rawAmount) ? " (-25% Burn)" : "";
        CombatLog.Add($"<color=#{TooltipFormatter.HealthHex}>{UnitName} healed +{actualHealed} HP{sourceNote}{burnNote} (HP: {CurrentHP}/{MaxHP}).</color>");

        if (actualHealed > 0)
        {
            FloatingTextSpawner.Spawn(isPlayer, $"+{actualHealed}", TooltipFormatter.HealthHex);
            visualFX?.PlayFlash(new Color(0.52f, 0.90f, 0.55f), 0.25f);
        }

        OnStatsChanged?.Invoke();
    }

    public void TakePhysicalDamage(int rawDamage, string sourceLabel = "Physical Attack")
    {
        TakeMitigatedDamage(rawDamage, sourceLabel, TooltipFormatter.PhysicalHex, "DMG");
    }

    public void TakeMagicalDamage(int rawDamage, string sourceLabel = "Magical Attack")
    {
        TakeMitigatedDamage(rawDamage, sourceLabel, TooltipFormatter.MagicalHex, "Magical DMG");
    }

    private void TakeMitigatedDamage(int rawDamage, string sourceLabel, string dmgColorHex, string dmgLabel)
    {
        if (rawDamage <= 0 || IsDead) return;

        int absorbed = Mathf.Min(CurrentArmor, rawDamage);
        CurrentArmor -= absorbed;
        int remainingDamage = rawDamage - absorbed;

        if (remainingDamage > 0)
        {
            if (TryTriggerSaveOrThresholdPassive(remainingDamage))
            {
                return;
            }
            CurrentHP = Mathf.Max(0, CurrentHP - remainingDamage);
        }

        if (absorbed > 0 && remainingDamage > 0)
        {
            CombatLog.Add($"{UnitName} took <color=#{dmgColorHex}>{remainingDamage} {dmgLabel}</color> from {sourceLabel} (<color=#{TooltipFormatter.ArmorHex}>{absorbed} absorbed</color>) -> <b>HP: {CurrentHP}/{MaxHP}</b>.");
            FloatingTextSpawner.Spawn(isPlayer, $"-{remainingDamage}", dmgColorHex);
            if (visualFX != null)
            {
                visualFX.PlayHitShake(remainingDamage >= 15 ? 1.5f : 1f);
                visualFX.PlayFlash(new Color(1f, 0.35f, 0.35f), 0.18f);
            }
        }
        else if (absorbed > 0)
        {
            if (cachedFX == null) cachedFX = FindFirstObjectByType<CombatFX>();
            cachedFX?.PlayBlocked();

            CombatLog.Add($"{UnitName}'s Armor <color=#{TooltipFormatter.ArmorHex}>absorbed all {absorbed} {dmgLabel}</color> from {sourceLabel} (HP: {CurrentHP}/{MaxHP}).");
            FloatingTextSpawner.Spawn(isPlayer, "BLOCKED", TooltipFormatter.ArmorHex);
            if (visualFX != null)
            {
                visualFX.PlayHitShake(0.5f);
                visualFX.PlayFlash(new Color(0.58f, 0.80f, 1f), 0.18f);
            }
        }
        else
        {
            CombatLog.Add($"{UnitName} took <color=#{dmgColorHex}>{remainingDamage} {dmgLabel}</color> from {sourceLabel} -> <b>HP: {CurrentHP}/{MaxHP}</b>.");
            FloatingTextSpawner.Spawn(isPlayer, $"-{remainingDamage}", dmgColorHex);
            if (visualFX != null)
            {
                visualFX.PlayHitShake(remainingDamage >= 15 ? 1.5f : 1f);
                visualFX.PlayFlash(new Color(1f, 0.35f, 0.35f), 0.18f);
            }
        }

        OnStatsChanged?.Invoke();
        CheckDeath();
    }

    public void TakeTrueDamage(int damage, string sourceLabel = "True Damage")
    {
        if (damage <= 0 || IsDead) return;

        if (TryTriggerSaveOrThresholdPassive(damage))
        {
            return;
        }

        CurrentHP = Mathf.Max(0, CurrentHP - damage);
        CombatLog.Add($"{UnitName} took <color=#{TooltipFormatter.TrueDmgHex}><b>{damage} True DMG</b></color> from {sourceLabel} (ignored Armor) -> <b>HP: {CurrentHP}/{MaxHP}</b>.");
        FloatingTextSpawner.Spawn(isPlayer, $"-{damage}", TooltipFormatter.TrueDmgHex);

        if (visualFX != null)
        {
            visualFX.PlayHitShake(damage >= 15 ? 1.5f : 1f);
            visualFX.PlayFlash(Color.white, 0.18f);
        }

        OnStatsChanged?.Invoke();
        CheckDeath();
    }

    private bool TryTriggerSaveOrThresholdPassive(int incomingDamageAfterArmor)
    {
        if (reactivePassives == null || reactivePassives.Count == 0) return false;

        int projectedHP = CurrentHP - incomingDamageAfterArmor;
        float projectedPercent = MaxHP > 0 ? (float)projectedHP / MaxHP : 0f;

        foreach (var passive in reactivePassives)
        {
            if (passive == null || passive.usesRemaining <= 0) continue;

            bool shouldTrigger =
                (passive.triggerType == PassiveTriggerType.OnLethalDamage && projectedHP <= 0) ||
                (passive.triggerType == PassiveTriggerType.BelowHpPercent && projectedPercent <= passive.hpThresholdPercent);

            if (!shouldTrigger) continue;

            passive.usesRemaining--;

            if (projectedHP <= 0)
            {
                CurrentHP = 1;
            }

            CombatLog.Add($"<b><color=#FFD166>{UnitName} triggered {passive.passiveName}!</color></b>");
            FloatingTextSpawner.Spawn(isPlayer, passive.passiveName.ToUpper() + "!", "FFD166");

            if (visualFX != null)
            {
                visualFX.PlayHitShake(1.2f);
                visualFX.PlayFlash(new Color(1f, 0.82f, 0.40f), 0.35f);
            }

            if (passive.abilityToTrigger != null)
            {
                AbilityExecutor.Execute(passive.abilityToTrigger, this, this, cachedFX);
            }

            OnStatsChanged?.Invoke();
            return projectedHP <= 0;
        }

        return false;
    }

    private void CheckDeath()
    {
        if (CurrentHP <= 0)
        {
            if (cachedFX == null) cachedFX = FindFirstObjectByType<CombatFX>();
            cachedFX?.PlayDeath(isPlayer, customDeathSfx);

            CombatLog.Add($"<b><color=#FFD166>{UnitName} was defeated!</color></b>");
            OnUnitDied?.Invoke(this);
        }
    }
}