using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class BattleHUD : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private BattleManager battleManager;
    [SerializeField] private UnitCombat playerUnit;
    [SerializeField] private UnitCombat enemyUnit;
    [SerializeField] private EnemyAIController enemyAI;

    [Header("Status Icons")]
    [SerializeField] private StatusIconUI statusIconPrefab;
    [SerializeField] private Transform playerStatusesContainer;
    [SerializeField] private Transform enemyStatusesContainer;

    [Header("Player UI")]
    [SerializeField] private TextMeshProUGUI playerStatsText;
    [SerializeField] private TextMeshProUGUI playerHPText;
    [SerializeField] private Slider playerHPBar;
    [SerializeField] private DelayedHPBar playerDelayedHPBar;
    [SerializeField] private GameObject playerArmorBadge;
    [SerializeField] private TextMeshProUGUI playerArmorText;

    [Header("Enemy UI")]
    [SerializeField] private TextMeshProUGUI enemyStatsText;
    [SerializeField] private TextMeshProUGUI enemyHPText;
    [SerializeField] private TextMeshProUGUI enemyIntentText;
    [SerializeField] private Slider enemyHPBar;
    [SerializeField] private DelayedHPBar enemyDelayedHPBar;
    [SerializeField] private GameObject enemyArmorBadge;
    [SerializeField] private TextMeshProUGUI enemyArmorText;

    [Header("Turn & Match Banner")]
    [SerializeField] private TextMeshProUGUI turnBannerText;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private StatusController playerStatuses;
    private StatusController enemyStatuses;

    private void Awake()
    {
        if (restartButton != null)
        {
            restartButton.onClick.AddListener(OnRestartClicked);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }

        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (playerUnit != null)
        {
            playerUnit.OnStatsChanged += RefreshPlayerUI;
            playerStatuses = playerUnit.GetComponent<StatusController>();
            if (playerStatuses != null) playerStatuses.OnStatusesChanged += RefreshPlayerUI;
        }

        if (enemyUnit != null)
        {
            enemyUnit.OnStatsChanged += RefreshEnemyUI;
            enemyStatuses = enemyUnit.GetComponent<StatusController>();
            if (enemyStatuses != null) enemyStatuses.OnStatusesChanged += RefreshEnemyUI;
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
        }
        if (playerStatuses != null)
        {
            playerStatuses.OnStatusesChanged -= RefreshPlayerUI;
        }

        if (enemyUnit != null)
        {
            enemyUnit.OnStatsChanged -= RefreshEnemyUI;
        }
        if (enemyStatuses != null)
        {
            enemyStatuses.OnStatusesChanged -= RefreshEnemyUI;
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
            playerStatsText.text = playerUnit.UnitName;
        }

        if (playerHPText != null)
        {
            playerHPText.text = $"{playerUnit.CurrentHP}/{playerUnit.MaxHP}";
        }

        if (playerDelayedHPBar != null)
        {
            playerDelayedHPBar.SetHP(playerUnit.CurrentHP, playerUnit.MaxHP);
        }
        else if (playerHPBar != null)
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
            playerArmorText.text = playerUnit.CurrentArmor.ToString();
        }

        RefreshStatusIcons(playerStatuses, playerStatusesContainer);
    }

    private void RefreshEnemyUI()
    {
        if (enemyUnit == null) return;

        if (enemyStatsText != null)
        {
            enemyStatsText.text = enemyUnit.UnitName;
        }

        if (enemyHPText != null)
        {
            enemyHPText.text = $"{enemyUnit.CurrentHP}/{enemyUnit.MaxHP}";
        }

        if (enemyDelayedHPBar != null)
        {
            enemyDelayedHPBar.SetHP(enemyUnit.CurrentHP, enemyUnit.MaxHP);
        }
        else if (enemyHPBar != null)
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
            enemyArmorText.text = enemyUnit.CurrentArmor.ToString();
        }

        RefreshStatusIcons(enemyStatuses, enemyStatusesContainer);
    }

    private void RefreshStatusIcons(StatusController s, Transform container)
    {
        if (container == null || statusIconPrefab == null) return;

        for (int i = container.childCount - 1; i >= 0; i--)
        {
            Destroy(container.GetChild(i).gameObject);
        }

        if (s == null || s.ActiveStatuses == null) return;

        foreach (var kvp in s.ActiveStatuses)
        {
            StatusDefinition def = kvp.Key;
            int stacks = kvp.Value;
            if (def == null || stacks <= 0) continue;

            StatusIconUI icon = Instantiate(statusIconPrefab, container);
            icon.Setup(def, stacks);
        }
    }

    private void RefreshEnemyIntent(EnemyIntent intent)
    {
        if (enemyIntentText == null) return;
        enemyIntentText.text = ""; // Hidden since AI decides in real time on its turn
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

        if (resultPanel != null)
        {
            bool matchOver = state == BattleState.Victory || state == BattleState.Defeat;
            resultPanel.SetActive(matchOver);
        }
    }

    private void OnRestartClicked()
    {
        if (battleManager != null)
        {
            battleManager.StartBattle();
        }
    }

    private void OnMainMenuClicked()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }
}