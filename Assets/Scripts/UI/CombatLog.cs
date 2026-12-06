using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class CombatLog : MonoBehaviour
{
    public static CombatLog Instance { get; private set; }

    [SerializeField] private TextMeshProUGUI logText;
    [SerializeField] private int maxLines = 12;

    private readonly List<string> entries = new List<string>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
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
    }
}