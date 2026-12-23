using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CombatLog : MonoBehaviour
{
    public static CombatLog Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI logText;
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private int maxLines = 100;

    [Header("File Logging")]
    [SerializeField] private bool saveToFile = true;
    [SerializeField] private string folderName = "CombatLogs";

    private readonly List<string> entries = new List<string>();
    private string currentLogFilePath;

    private static readonly Regex RichTextRegex = new Regex("<.*?>", RegexOptions.Compiled);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        StartNewLogFile();
    }

    public static void Add(string message)
    {
        if (Instance == null || string.IsNullOrEmpty(message)) return;
        Instance.AddEntry(message);
    }

    public static void Clear()
    {
        if (Instance == null) return;
        Instance.entries.Clear();
        if (Instance.logText != null)
        {
            Instance.logText.text = "";
        }
        Instance.StartNewLogFile();
        Instance.ScrollToBottom();
    }

    private void StartNewLogFile()
    {
        if (!saveToFile) return;

        try
        {
            string dir = Path.Combine(Application.persistentDataPath, folderName);
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            currentLogFilePath = Path.Combine(dir, $"combat_log_{timestamp}.txt");
            File.WriteAllText(currentLogFilePath, $"=== Roll & Ruin Combat Log ({DateTime.Now}) ===\n");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"CombatLog: Could not create log file: {e.Message}");
        }
    }

    private void AddEntry(string message)
    {
        entries.Add(message);
        while (entries.Count > maxLines)
        {
            entries.RemoveAt(0);
        }

        if (logText != null)
        {
            logText.text = string.Join("\n", entries);
        }

        AppendToFile(message);
        ScrollToBottom();
    }

    private void ScrollToBottom()
    {
        if (scrollRect == null) return;
        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = 0f;
    }

    private void AppendToFile(string message)
    {
        if (!saveToFile || string.IsNullOrEmpty(currentLogFilePath)) return;

        try
        {
            string cleanLine = RichTextRegex.Replace(message, string.Empty);
            string time = DateTime.Now.ToString("HH:mm:ss");
            File.AppendAllText(currentLogFilePath, $"[{time}] {cleanLine}\n");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"CombatLog: Failed to write to log file: {e.Message}");
        }
    }

    [ContextMenu("Open Logs Folder")]
    private void OpenLogsFolder()
    {
        string dir = Path.Combine(Application.persistentDataPath, folderName);
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        Application.OpenURL("file://" + dir);
    }
}