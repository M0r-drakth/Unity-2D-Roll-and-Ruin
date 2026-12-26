using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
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
    [FormerlySerializedAs("actionSlotSpawner")]
    [SerializeField] private ActionCardSpawner actionCardSpawner;
    [SerializeField] private Button endTurnButton;

    [Header("Turn Pacing")]
    [SerializeField] private float actionDelay = 1.2f;
    [SerializeField] private float betweenTurnsDelay = 1.4f;
    [SerializeField] private float turnStartDelay = 1.4f;
    [Tooltip("Delay (seconds) after death before showing the Victory/Defeat panel and playing its stinger.")]
    [SerializeField] private float endScreenDelay = 1.2f;

    [Header("Audio Pacing")]
    [Tooltip("Max duration (seconds) the cast SFX is allowed to play before fading out.")]
    [SerializeField] private float castDuration = 0.6f;
    [Tooltip("Pause (seconds) between the end of the cast SFX and the hit SFX/effect.")]
    [SerializeField] private float castToHitDelay = 0.15f;
    [Tooltip("Max duration (seconds) the hit SFX is allowed to play before fading out.")]
    [SerializeField] private float hitDuration = 1.1f;
    [Tooltip("Max duration (seconds) a status trigger SFX (Burn, Poison, Bleed, etc.) is allowed to play.")]
    [SerializeField] private float statusTriggerDuration = 0.6f;
    [Tooltip("Max duration (seconds) a status apply SFX is allowed to play.")]
    [SerializeField] private float statusApplyDuration = 0.4f;
    [Tooltip("Pause (seconds) between each status ticking at turn start.")]
    [SerializeField] private float statusTickDelay = 0.25f;
    [Tooltip("Fade-out time (seconds) when a clip is cut early so there is no harsh click.")]
    [SerializeField] private float fadeOutDuration = 0.05f;

    [Header("FX")]
    [SerializeField] private CombatFX combatFX;

    private bool isResolvingTurn = false;
    private Coroutine endBattleRoutine;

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

        ConfigureStatusAudioPacing();
    }

    private void OnValidate()
    {
        ConfigureStatusAudioPacing();
    }

    private void ConfigureStatusAudioPacing()
    {
        if (combatFX != null)
        {
            combatFX.ConfigureStatusAudio(statusApplyDuration, statusTriggerDuration, fadeOutDuration);
        }
    }

    private void Start()
    {
        StartBattle();
    }

    public void StartBattle()
    {
        StopAllCoroutines();
        endBattleRoutine = null;
        isResolvingTurn = false;
        ConfigureStatusAudioPacing();

        AudioManager.Instance?.PlayMusicForScene(SceneManager.GetActiveScene().name);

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
            enemyUnit.SetCustomDeathSfx(enemyAI.Definition.deathSfx);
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
        AudioManager.Instance?.PlayTurnStart(true);

        CombatLog.Add("<b><color=#FFD166>--- YOUR TURN ---</color></b>");
        Canvas.ForceUpdateCanvases();
        yield return new WaitForSeconds(turnStartDelay * 0.5f);

        yield return StartCoroutine(playerUnit.OnTurnStartRoutine(
            combatFX,
            statusTriggerDuration,
            statusTickDelay,
            fadeOutDuration));

        Canvas.ForceUpdateCanvases();
        if (playerUnit.IsDead) yield break;

        ResetAllActionCards();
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
        if (actionCardSpawner == null) yield break;

        List<AbilityActionCard> cards = actionCardSpawner.GetActiveCards();

        foreach (var card in cards)
        {
            if (card == null || !card.IsOccupied || card.Ability == null) continue;
            if (playerUnit.IsDead || enemyUnit.IsDead) yield break;

            yield return StartCoroutine(AbilityExecutor.ExecuteRoutine(
                card.Ability,
                playerUnit,
                enemyUnit,
                combatFX,
                card.PlacedDieValue,
                card.CalculatePower(),
                null,
                castDuration,
                castToHitDelay,
                hitDuration,
                fadeOutDuration));

            Canvas.ForceUpdateCanvases();
            yield return new WaitForSeconds(actionDelay);
        }
    }

    private IEnumerator EnemyTurnRoutine()
    {
        CurrentState = BattleState.EnemyTurn;
        OnBattleStateChanged?.Invoke(CurrentState);
        AudioManager.Instance?.PlayTurnStart(false);

        CombatLog.Add("<b><color=#FF8FA3>--- ENEMY TURN ---</color></b>");
        Canvas.ForceUpdateCanvases();
        yield return new WaitForSeconds(turnStartDelay);

        yield return StartCoroutine(enemyUnit.OnTurnStartRoutine(
            combatFX,
            statusTriggerDuration,
            statusTickDelay,
            fadeOutDuration));

        Canvas.ForceUpdateCanvases();
        if (enemyUnit.IsDead)
        {
            isResolvingTurn = false;
            yield break;
        }

        yield return new WaitForSeconds(betweenTurnsDelay);

        // Decide move in real time based on current HP & statuses
        enemyAI.PrepareNextIntent();
        yield return StartCoroutine(enemyAI.ExecuteCurrentIntentRoutine(
            playerUnit,
            combatFX,
            castDuration,
            castToHitDelay,
            hitDuration,
            fadeOutDuration));

        Canvas.ForceUpdateCanvases();
        if (playerUnit.IsDead || enemyUnit.IsDead)
        {
            isResolvingTurn = false;
            yield break;
        }

        yield return new WaitForSeconds(betweenTurnsDelay);

        StartPlayerTurn();
    }

    private void ResetAllActionCards()
    {
        if (actionCardSpawner == null) return;

        foreach (var card in actionCardSpawner.GetActiveCards())
        {
            card.ResetCard();
        }
    }

    private void HandleUnitDied(UnitCombat deadUnit)
    {
        if (CurrentState == BattleState.Victory || CurrentState == BattleState.Defeat) return;
        if (endBattleRoutine != null) return;

        isResolvingTurn = false;
        if (endTurnButton != null) endTurnButton.interactable = false;

        bool playerWon = (deadUnit == enemyUnit);
        endBattleRoutine = StartCoroutine(ShowEndScreenRoutine(playerWon));
    }

    private IEnumerator ShowEndScreenRoutine(bool playerWon)
    {
        CurrentState = playerWon ? BattleState.Victory : BattleState.Defeat;

        if (endScreenDelay > 0f)
        {
            yield return new WaitForSeconds(endScreenDelay);
        }

        AudioManager.Instance?.FadeOutMusic(0.4f);

        if (playerWon)
        {
            AudioManager.Instance?.PlayVictory();
        }
        else
        {
            AudioManager.Instance?.PlayDefeat();
        }

        OnBattleStateChanged?.Invoke(CurrentState);
        endBattleRoutine = null;
    }
}