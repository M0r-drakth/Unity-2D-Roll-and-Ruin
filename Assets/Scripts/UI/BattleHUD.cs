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

        if (playerStatusesText != null && playerStatuses != null)
        {
            playerStatusesText.text = FormatStatuses(playerStatuses);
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

        if (enemyStatusesText != null && enemyStatuses != null)
        {
            enemyStatusesText.text = FormatStatuses(enemyStatuses);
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

    private string FormatStatuses(StatusController s)
    {
        if (s == null || s.ActiveStatuses == null || s.ActiveStatuses.Count == 0)
        {
            return "<color=#A8DADC>No active statuses</color>";
        }

        List<string> parts = new List<string>();
        foreach (var kvp in s.ActiveStatuses)
        {
            StatusDefinition def = kvp.Key;
            int stacks = kvp.Value;
            if (def == null || stacks <= 0) continue;

            string colorHex = ColorUtility.ToHtmlStringRGB(def.displayColor);
            string stackText = def.maxStacks > 0 ? $"{stacks}/{def.maxStacks}" : stacks.ToString();
            parts.Add($"<color=#{colorHex}>{def.displayName}: {stackText}</color>");
        }

        return parts.Count > 0
            ? string.Join("  |  ", parts)
            : "<color=#A8DADC>No active statuses</color>";
    }
}