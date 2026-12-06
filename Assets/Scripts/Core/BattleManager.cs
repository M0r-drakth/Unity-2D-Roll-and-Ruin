using System;
using System.Collections;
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
    [SerializeField] private Button endTurnButton;

    [Header("Multi-Use Action Slots")]
    [SerializeField] private MultiActionSlot physicalAttackSlot;
    [SerializeField] private MultiActionSlot defenseSlot;

    [Header("Single-Use Action Slots")]
    [SerializeField] private SingleActionSlot magicSlot;
    [SerializeField] private SingleActionSlot healSlot;
    [SerializeField] private SingleActionSlot burnSlot;
    [SerializeField] private SingleActionSlot poisonSlot;
    [SerializeField] private SingleActionSlot bleedSlot;
    [SerializeField] private SingleActionSlot cleanseSlot;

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

        if (endTurnButton != null) endTurnButton.interactable = true;
    }

    private void OnEndTurnClicked()
    {
        if (CurrentState != BattleState.PlayerTurn) return;

        if (endTurnButton != null) endTurnButton.interactable = false;
        ResolvePlayerActions();

        if (!enemyUnit.IsDead && !playerUnit.IsDead)
        {
            StartCoroutine(EnemyTurnRoutine());
        }
    }

    private void ResolvePlayerActions()
    {
        // 1. Defense (Armor)
        if (defenseSlot != null && defenseSlot.CurrentTotalValue > 0)
        {
            playerUnit.AddArmor(defenseSlot.CurrentTotalValue);
        }

        // 2. Heal
        if (healSlot != null && healSlot.IsOccupied)
        {
            playerUnit.Heal(healSlot.GetCalculatedEffectAmount());
        }

        // 3. Apply Statuses to Enemy (Burn, Poison, Bleed)
        if (burnSlot != null && burnSlot.IsOccupied)
        {
            enemyUnit.Statuses.AddBurn(burnSlot.GetCalculatedEffectAmount());
        }
        if (poisonSlot != null && poisonSlot.IsOccupied)
        {
            enemyUnit.Statuses.AddPoison(poisonSlot.GetCalculatedEffectAmount());
        }
        if (bleedSlot != null && bleedSlot.IsOccupied)
        {
            enemyUnit.Statuses.AddBleed(bleedSlot.GetCalculatedEffectAmount());
        }

        // 4. Cleanse (purges debuffs before active attacks trigger Bleed/Poison penalties)
        if (cleanseSlot != null && cleanseSlot.IsOccupied)
        {
            playerUnit.Statuses.ReduceAllStatuses(cleanseSlot.GetCalculatedEffectAmount());
        }

        // 5. Physical & Magical Attacks
        int rawPhys = physicalAttackSlot != null ? physicalAttackSlot.CurrentTotalValue : 0;
        int rawMagic = (magicSlot != null && magicSlot.IsOccupied) ? magicSlot.GetCalculatedEffectAmount() : 0;
        bool performedActiveAttack = rawPhys > 0 || rawMagic > 0;

        if (performedActiveAttack)
        {
            playerUnit.Statuses.TriggerBleedOnAttack(playerUnit);
            if (playerUnit.IsDead) return;

            if (rawPhys > 0)
            {
                int finalPhys = playerUnit.Statuses.ModifyOutgoingDamage(rawPhys);
                enemyUnit.TakePhysicalDamage(finalPhys, "Physical Attack");
            }

            if (rawMagic > 0 && !enemyUnit.IsDead)
            {
                int finalMagic = playerUnit.Statuses.ModifyOutgoingDamage(rawMagic);
                enemyUnit.TakeTrueDamage(finalMagic, "Magic Attack");
            }
        }
    }

    private IEnumerator EnemyTurnRoutine()
    {
        CurrentState = BattleState.EnemyTurn;
        OnBattleStateChanged?.Invoke(CurrentState);

        CombatLog.Add("<b><color=#FF8FA3>--- ENEMY TURN ---</color></b>");
        enemyUnit.OnTurnStart();
        if (enemyUnit.IsDead) yield break;

        yield return new WaitForSeconds(0.8f);

        enemyAI.ExecuteCurrentIntent(playerUnit);
        if (playerUnit.IsDead || enemyUnit.IsDead) yield break;

        yield return new WaitForSeconds(0.5f);

        enemyAI.PrepareNextIntent();
        StartPlayerTurn();
    }

    private void ResetAllActionSlots()
    {
        if (physicalAttackSlot != null) physicalAttackSlot.ResetSlot();
        if (defenseSlot != null) defenseSlot.ResetSlot();
        if (magicSlot != null) magicSlot.ResetSlot();
        if (healSlot != null) healSlot.ResetSlot();
        if (burnSlot != null) burnSlot.ResetSlot();
        if (poisonSlot != null) poisonSlot.ResetSlot();
        if (bleedSlot != null) bleedSlot.ResetSlot();
        if (cleanseSlot != null) cleanseSlot.ResetSlot();
    }

    private void HandleUnitDied(UnitCombat deadUnit)
    {
        if (CurrentState == BattleState.Victory || CurrentState == BattleState.Defeat) return;

        if (endTurnButton != null) endTurnButton.interactable = false;
        CurrentState = (deadUnit == enemyUnit) ? BattleState.Victory : BattleState.Defeat;
        OnBattleStateChanged?.Invoke(CurrentState);
    }
}