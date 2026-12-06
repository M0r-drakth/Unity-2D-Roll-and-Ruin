using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattleHUD : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private BattleManager battleManager;
    [SerializeField] private UnitCombat playerUnit;
    [SerializeField] private UnitCombat enemyUnit;
    [SerializeField] private EnemyAIController enemyAI;

    [Header("Player UI")]
    [SerializeField] private TextMeshProUGUI playerStatsText;
    [SerializeField] private TextMeshProUGUI playerStatusesText;
    [SerializeField] private Slider playerHPBar;
    [SerializeField] private GameObject playerArmorBadge;
    [SerializeField] private TextMeshProUGUI playerArmorText;

    [Header("Enemy UI")]
    [SerializeField] private TextMeshProUGUI enemyStatsText;
    [SerializeField] private TextMeshProUGUI enemyStatusesText;
    [SerializeField] private TextMeshProUGUI enemyIntentText;
    [SerializeField] private Slider enemyHPBar;
    [SerializeField] private GameObject enemyArmorBadge;
    [SerializeField] private TextMeshProUGUI enemyArmorText;

    [Header("Turn & Match Banner")]
    [SerializeField] private TextMeshProUGUI turnBannerText;
    [SerializeField] private Button restartButton;

    private void Awake()
    {
        if (restartButton != null)
        {
            restartButton.onClick.AddListener(OnRestartClicked);
            restartButton.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (playerUnit != null)
        {
            playerUnit.OnStatsChanged += RefreshPlayerUI;
            if (playerUnit.Statuses != null) playerUnit.Statuses.OnStatusesChanged += RefreshPlayerUI;
        }

        if (enemyUnit != null)
        {
            enemyUnit.OnStatsChanged += RefreshEnemyUI;
            if (enemyUnit.Statuses != null) enemyUnit.Statuses.OnStatusesChanged += RefreshEnemyUI;
        }

        if (enemyAI != null)
        {
            enemyAI.OnIntentUpdated += RefreshEnemyIntent;
        }

        if (battleManager != null)
        {
            battleManager.OnBattleStateChanged += RefreshBattleState;
        }
    }

    private void OnDisable()
    {
        if (playerUnit != null)
        {
            playerUnit.OnStatsChanged -= RefreshPlayerUI;
            if (playerUnit.Statuses != null) playerUnit.Statuses.OnStatusesChanged -= RefreshPlayerUI;
        }

        if (enemyUnit != null)
        {
            enemyUnit.OnStatsChanged -= RefreshEnemyUI;
            if (enemyUnit.Statuses != null) enemyUnit.Statuses.OnStatusesChanged -= RefreshEnemyUI;
        }

        if (enemyAI != null)
        {
            enemyAI.OnIntentUpdated -= RefreshEnemyIntent;
        }

        if (battleManager != null)
        {
            battleManager.OnBattleStateChanged -= RefreshBattleState;
        }
    }

    private void Start()
    {
        RefreshPlayerUI();
        RefreshEnemyUI();
        if (enemyAI != null) RefreshEnemyIntent(enemyAI.CurrentIntent);
        if (battleManager != null) RefreshBattleState(battleManager.CurrentState);
    }

    private void RefreshPlayerUI()
    {
        if (playerUnit == null) return;

        if (playerStatsText != null)
        {
            playerStatsText.text = $"{playerUnit.UnitName}\nHP: {playerUnit.CurrentHP}/{playerUnit.MaxHP}";
        }

        if (playerHPBar != null)
        {
            playerHPBar.maxValue = playerUnit.MaxHP;
            playerHPBar.value = playerUnit.CurrentHP;
        }

        if (playerArmorBadge != null)
        {
            playerArmorBadge.SetActive(playerUnit.CurrentArmor > 0);
        }

        if (playerArmorText != null)
        {
            playerArmorText.text = $"ARMOR: {playerUnit.CurrentArmor}";
        }

        if (playerStatusesText != null && playerUnit.Statuses != null)
        {
            playerStatusesText.text = FormatStatuses(playerUnit.Statuses);
        }
    }

    private void RefreshEnemyUI()
    {
        if (enemyUnit == null) return;

        if (enemyStatsText != null)
        {
            enemyStatsText.text = $"{enemyUnit.UnitName}\nHP: {enemyUnit.CurrentHP}/{enemyUnit.MaxHP}";
        }

        if (enemyHPBar != null)
        {
            enemyHPBar.maxValue = enemyUnit.MaxHP;
            enemyHPBar.value = enemyUnit.CurrentHP;
        }

        if (enemyArmorBadge != null)
        {
            enemyArmorBadge.SetActive(enemyUnit.CurrentArmor > 0);
        }

        if (enemyArmorText != null)
        {
            enemyArmorText.text = $"ARMOR: {enemyUnit.CurrentArmor}";
        }

        if (enemyStatusesText != null && enemyUnit.Statuses != null)
        {
            enemyStatusesText.text = FormatStatuses(enemyUnit.Statuses);
        }
    }

    private void RefreshEnemyIntent(EnemyIntent intent)
    {
        if (enemyIntentText == null) return;
        enemyIntentText.text = $"NEXT: {intent.description}";
    }

    private void RefreshBattleState(BattleState state)
    {
        if (turnBannerText != null)
        {
            turnBannerText.text = state switch
            {
                BattleState.PlayerTurn => "YOUR TURN",
                BattleState.EnemyTurn => "ENEMY TURN",
                BattleState.Victory => "VICTORY!",
                BattleState.Defeat => "DEFEAT",
                _ => ""
            };
        }

        if (restartButton != null)
        {
            bool matchOver = state == BattleState.Victory || state == BattleState.Defeat;
            restartButton.gameObject.SetActive(matchOver);
        }
    }

    private void OnRestartClicked()
    {
        if (battleManager != null)
        {
            battleManager.StartBattle();
        }
    }

    private string FormatStatuses(StatusController s)
    {
        return $"<color=#FF6B35>Burn: {s.BurnStacks}/5</color>  |  <color=#6BCB77>Poison: {s.PoisonStacks}/5</color>  |  <color=#FF4D6D>Bleed: {s.BleedStacks}/4</color>";
    }
}