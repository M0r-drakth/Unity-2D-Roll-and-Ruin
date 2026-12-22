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

    [Header("Player Setup")]
    [SerializeField] private string playerName = "Hero";
    [SerializeField] private int playerMaxHP = 100;

    [Header("Player Controls")]
    [SerializeField] private DiceTray diceTray;
    [SerializeField] private ActionSlotSpawner actionSlotSpawner;
    [SerializeField] private Button endTurnButton;

    [Header("Turn Pacing")]
    [SerializeField] private float actionDelay = 1f;
    [SerializeField] private float betweenTurnsDelay = 1.5f;
    [SerializeField] private float turnStartDelay = 1.2f;

    [Header("FX")]
    [SerializeField] private CombatFX combatFX;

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
        CombatLog.Add("<b>--- BATTLE STARTED ---</b>");

        string enemyName = (enemyAI != null && enemyAI.Definition != null)
            ? enemyAI.Definition.enemyName
            : "Enemy";
        int enemyHP = (enemyAI != null && enemyAI.Definition != null)
            ? enemyAI.Definition.maxHP
            : 100;

        playerUnit.Initialize(playerName, playerMaxHP);
        enemyUnit.Initialize(enemyName, enemyHP);

        if (enemyAI != null && enemyAI.Definition != null)
        {
            enemyUnit.SetPassives(enemyAI.Definition.reactivePassives);
        }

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

        foreach (var slot in slots)
        {
            if (slot == null || !slot.IsOccupied || slot.Ability == null) continue;
            if (playerUnit.IsDead || enemyUnit.IsDead) yield break;

            AbilityExecutor.Execute(
                slot.Ability,
                playerUnit,
                enemyUnit,
                combatFX,
                slot.PlacedDieValue,
                slot.CalculatePower());

            Canvas.ForceUpdateCanvases();
            yield return new WaitForSeconds(actionDelay);
        }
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

        // Decide move in real time based on current HP & statuses
        enemyAI.PrepareNextIntent();
        enemyAI.ExecuteCurrentIntent(playerUnit, combatFX);
        Canvas.ForceUpdateCanvases();
        if (playerUnit.IsDead || enemyUnit.IsDead)
        {
            isResolvingTurn = false;
            yield break;
        }

        yield return new WaitForSeconds(betweenTurnsDelay);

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