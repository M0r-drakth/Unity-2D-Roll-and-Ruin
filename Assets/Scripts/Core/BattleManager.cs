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
    [SerializeField] private float actionDelay = 0.55f;
    [SerializeField] private float betweenTurnsDelay = 0.8f;
    [SerializeField] private float turnStartDelay = 0.5f;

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

        playerUnit.Initialize("Player Gladiator", 100);
        enemyUnit.Initialize("Arena Champion", 100);
        enemyAI.ResetRotation();

        StartPlayerTurn();
    }

    private void StartPlayerTurn()
    {
        if (playerUnit.IsDead || enemyUnit.IsDead) return;

        CurrentState = BattleState.PlayerTurn;
        OnBattleStateChanged?.Invoke(CurrentState);

        CombatLog.Add("<b><color=#FFD166>--- YOUR TURN ---</color></b>");
        playerUnit.OnTurnStart();
        if (playerUnit.IsDead) return;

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
                yield return new WaitForSeconds(actionDelay);
            }
            else if (ability.effectType == AbilityEffectType.Heal)
            {
                playerUnit.Heal(power);
                yield return new WaitForSeconds(actionDelay);
            }
            else if (ability.effectType == AbilityEffectType.Cleanse)
            {
                playerUnit.Statuses.ReduceAllStatuses(power);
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
                if (bleedBefore > 0) yield return new WaitForSeconds(actionDelay);
                if (playerUnit.IsDead) yield break;

                int finalDamage = playerUnit.Statuses.ModifyOutgoingDamage(rawPower);

                if (ability.damageType == DamageType.True || ability.damageType == DamageType.Magical)
                {
                    enemyUnit.TakeTrueDamage(finalDamage, ability.displayName);
                }
                else
                {
                    enemyUnit.TakePhysicalDamage(finalDamage, ability.displayName);
                }

                yield return new WaitForSeconds(actionDelay);
            }

            // Nałóż wszystkie statusy przypisane do umiejętności (np. Fireball -> Burn, Blight -> Poison, Rupture -> Bleed)
            if (ability.statusApplications != null && ability.statusApplications.Count > 0 && !enemyUnit.IsDead)
            {
                foreach (var app in ability.statusApplications)
                {
                    if (app == null || app.status == null) continue;
                    int stacksToApply = app.GetStacksForDie(slot.PlacedDieValue);
                    if (stacksToApply <= 0) continue;
                    enemyUnit.Statuses.AddStatus(app.status, stacksToApply);
                }
                yield return new WaitForSeconds(actionDelay);
            }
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
        enemyUnit.OnTurnStart();
        if (enemyUnit.IsDead)
        {
            isResolvingTurn = false;
            yield break;
        }

        yield return new WaitForSeconds(betweenTurnsDelay);

        enemyAI.ExecuteCurrentIntent(playerUnit);
        if (playerUnit.IsDead || enemyUnit.IsDead)
        {
            isResolvingTurn = false;
            yield break;
        }

        yield return new WaitForSeconds(turnStartDelay);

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