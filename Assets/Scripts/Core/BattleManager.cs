using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum BattleState
{
    PlayerTurn,
    EnemyTurn,
    Victory,
    Defeat
}

public class BattleManager : MonoBehaviour
{
    [Header("Combatants")]
    [SerializeField] private UnitCombat playerUnit;
    [SerializeField] private UnitCombat enemyUnit;
    [SerializeField] private EnemyAIController enemyAI;

    [Header("Player Controls")]
    [SerializeField] private DiceTray diceTray;
    [SerializeField] private ActionSlotSpawner actionSlotSpawner;
    [SerializeField] private Button endTurnButton;

    [Header("Turn Pacing")]
    [SerializeField] private float actionDelay = 1f;
    [SerializeField] private float betweenTurnsDelay = 1.5f;
    [SerializeField] private float turnStartDelay = 1.2f;

    private bool isResolvingTurn = false;

    public BattleState CurrentState { get; private set; }
    public event Action<BattleState> OnBattleStateChanged;

    private void Awake()
    {
        if (endTurnButton != null)
        {
            endTurnButton.onClick.AddListener(OnEndTurnClicked);
        }

        if (playerUnit != null) playerUnit.OnUnitDied += HandleUnitDied;
        if (enemyUnit != null) enemyUnit.OnUnitDied += HandleUnitDied;
    }

    private void Start()
    {
        StartBattle();
    }

    public void StartBattle()
    {
        StopAllCoroutines();
        isResolvingTurn = false;

        CombatLog.Clear();
        CombatLog.Add("<b>--- DUEL STARTED ---</b>");

        string enemyName = (enemyAI != null && enemyAI.Definition != null)
            ? enemyAI.Definition.enemyName
            : "Arena Champion";
        int enemyHP = (enemyAI != null && enemyAI.Definition != null)
            ? enemyAI.Definition.maxHP
            : 100;

        playerUnit.Initialize("Player Gladiator", 100);
        enemyUnit.Initialize(enemyName, enemyHP);

        if (enemyAI != null)
        {
            enemyAI.SetTarget(playerUnit);
            enemyAI.ResetRotation();
        }

        StartPlayerTurn();
    }

    private void StartPlayerTurn()
    {
        if (playerUnit.IsDead || enemyUnit.IsDead) return;
        StartCoroutine(StartPlayerTurnRoutine());
    }

    private IEnumerator StartPlayerTurnRoutine()
    {
        CurrentState = BattleState.PlayerTurn;
        OnBattleStateChanged?.Invoke(CurrentState);

        CombatLog.Add("<b><color=#FFD166>--- YOUR TURN ---</color></b>");
        Canvas.ForceUpdateCanvases();
        yield return new WaitForSeconds(turnStartDelay * 0.5f);

        playerUnit.OnTurnStart();
        Canvas.ForceUpdateCanvases();
        if (playerUnit.IsDead) yield break;

        ResetAllActionSlots();
        diceTray.RollNewTurn();

        isResolvingTurn = false;
        if (endTurnButton != null) endTurnButton.interactable = true;
    }

    private void OnEndTurnClicked()
    {
        if (CurrentState != BattleState.PlayerTurn || isResolvingTurn) return;

        isResolvingTurn = true;
        if (endTurnButton != null) endTurnButton.interactable = false;

        StartCoroutine(ResolveTurnSequence());
    }

    private IEnumerator ResolveTurnSequence()
    {
        yield return StartCoroutine(ResolvePlayerActionsRoutine());

        if (!enemyUnit.IsDead && !playerUnit.IsDead)
        {
            yield return new WaitForSeconds(betweenTurnsDelay);
            yield return StartCoroutine(EnemyTurnRoutine());
        }
        else
        {
            isResolvingTurn = false;
        }
    }

    private IEnumerator ResolvePlayerActionsRoutine()
    {
        if (actionSlotSpawner == null) yield break;

        List<AbilityActionSlot> slots = actionSlotSpawner.GetActiveSlots();

        // Kolejność wykonywania: 1. Armor/Heal/Cleanse -> 2. Statusy -> 3. Ataki (Damage)
        foreach (var slot in slots)
        {
            if (slot == null || !slot.IsOccupied || slot.Ability == null) continue;
            var ability = slot.Ability;
            int power = CalculatePower(slot);

            if (ability.effectType == AbilityEffectType.Armor)
            {
                playerUnit.AddArmor(power);
                ApplySlotStatusesToTarget(slot, playerUnit);
                Canvas.ForceUpdateCanvases();
                yield return new WaitForSeconds(actionDelay);
            }
            else if (ability.effectType == AbilityEffectType.Heal)
            {
                playerUnit.Heal(power);
                ApplySlotStatusesToTarget(slot, playerUnit);
                Canvas.ForceUpdateCanvases();
                yield return new WaitForSeconds(actionDelay);
            }
            else if (ability.effectType == AbilityEffectType.Cleanse)
            {
                playerUnit.Statuses.ReduceAllStatuses(power);
                ApplySlotStatusesToTarget(slot, playerUnit);
                Canvas.ForceUpdateCanvases();
                yield return new WaitForSeconds(actionDelay);
            }
        }

        // Wykonywanie ataków i nakładania statusów
        foreach (var slot in slots)
        {
            if (slot == null || !slot.IsOccupied || slot.Ability == null) continue;
            if (playerUnit.IsDead || enemyUnit.IsDead) yield break;

            var ability = slot.Ability;
            if (ability.effectType != AbilityEffectType.Damage && ability.effectType != AbilityEffectType.ApplyStatus)
                continue;

            int rawPower = CalculatePower(slot);

            if (ability.effectType == AbilityEffectType.Damage && rawPower > 0)
            {
                // Jeśli gracz ma Bleed, wyzwala się przy aktywnym ataku
                int bleedBefore = playerUnit.Statuses.BleedStacks;
                playerUnit.Statuses.TriggerBleedOnAttack(playerUnit);
                if (bleedBefore > 0)
                {
                    Canvas.ForceUpdateCanvases();
                    yield return new WaitForSeconds(actionDelay);
                }
                if (playerUnit.IsDead) yield break;

                int finalDamage = playerUnit.Statuses.ModifyOutgoingDamage(rawPower);

                if (ability.damageType == DamageType.True)
                {
                    enemyUnit.TakeTrueDamage(finalDamage, ability.displayName);
                }
                else if (ability.damageType == DamageType.Magical)
                {
                    enemyUnit.TakeMagicalDamage(finalDamage, ability.displayName);
                }
                else
                {
                    enemyUnit.TakePhysicalDamage(finalDamage, ability.displayName);
                }

                Canvas.ForceUpdateCanvases();
                yield return new WaitForSeconds(actionDelay);
            }

            // Nałóż wszystkie statusy przypisane do umiejętności (np. Fireball -> Burn, Blight -> Poison, Rupture -> Bleed)
            if (ability.statusApplications != null && ability.statusApplications.Count > 0 && !enemyUnit.IsDead)
            {
                ApplySlotStatusesToTarget(slot, enemyUnit);
                Canvas.ForceUpdateCanvases();
                yield return new WaitForSeconds(actionDelay);
            }
        }
    }

    private void ApplySlotStatusesToTarget(AbilityActionSlot slot, UnitCombat target)
    {
        if (slot == null || slot.Ability == null || target == null || target.IsDead) return;
        var ability = slot.Ability;
        if (ability.statusApplications == null || ability.statusApplications.Count == 0) return;

        foreach (var app in ability.statusApplications)
        {
            if (app == null || app.status == null) continue;
            int stacksToApply = app.GetStacksForDie(slot.PlacedDieValue);
            if (stacksToApply <= 0) continue;
            target.Statuses.AddStatus(app.status, stacksToApply);
        }
    }

    private int CalculatePower(AbilityActionSlot slot)
    {
        return slot != null ? slot.CalculatePower() : 0;
    }

    private IEnumerator EnemyTurnRoutine()
    {
        CurrentState = BattleState.EnemyTurn;
        OnBattleStateChanged?.Invoke(CurrentState);

        CombatLog.Add("<b><color=#FF8FA3>--- ENEMY TURN ---</color></b>");
        Canvas.ForceUpdateCanvases();
        yield return new WaitForSeconds(turnStartDelay);

        enemyUnit.OnTurnStart();
        Canvas.ForceUpdateCanvases();
        if (enemyUnit.IsDead)
        {
            isResolvingTurn = false;
            yield break;
        }

        yield return new WaitForSeconds(betweenTurnsDelay);

        enemyAI.ExecuteCurrentIntent(playerUnit);
        Canvas.ForceUpdateCanvases();
        if (playerUnit.IsDead || enemyUnit.IsDead)
        {
            isResolvingTurn = false;
            yield break;
        }

        yield return new WaitForSeconds(betweenTurnsDelay);

        enemyAI.PrepareNextIntent();
        StartPlayerTurn();
    }

    private void ResetAllActionSlots()
    {
        if (actionSlotSpawner == null) return;

        foreach (var slot in actionSlotSpawner.GetActiveSlots())
        {
            slot.ResetSlot();
        }
    }

    private void HandleUnitDied(UnitCombat deadUnit)
    {
        if (CurrentState == BattleState.Victory || CurrentState == BattleState.Defeat) return;

        isResolvingTurn = false;
        if (endTurnButton != null) endTurnButton.interactable = false;
        CurrentState = (deadUnit == enemyUnit) ? BattleState.Victory : BattleState.Defeat;
        OnBattleStateChanged?.Invoke(CurrentState);
    }
}