using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

public static class TooltipFormatter
{
    // Central color palette (LoL-style)
    public const string PhysicalHex = "F2A33A"; // LoL AD - warm gold-amber
    public const string MagicalHex = "5CA8E6";  // LoL AP blue
    public const string TrueDmgHex = "FFFFFF";  // Pure white
    public const string ArmorHex = "94A3B8";    // Steel gray (Defend + Armor)
    public const string HealthHex = "86A789";   // Muted green (HP / Heal)
    public const string ClarityHex = "BAE6FD";  // Snowy light blue (Clarity / Purify)

    // Base non-status keywords (order matters: longer phrases first)
    private static readonly (string Pattern, string ColorHex)[] BaseKeywords = new[]
    {
        (@"\bPhysical DMG\b",   PhysicalHex),
        (@"\bphysical DMG\b",   PhysicalHex),
        (@"\bMagical DMG\b",    MagicalHex),
        (@"\bmagical DMG\b",    MagicalHex),
        (@"\bTrue DMG\b",       TrueDmgHex),
        (@"\btrue DMG\b",       TrueDmgHex),
        (@"\bArmor\b",          ArmorHex),
        (@"\bHP\b",             HealthHex),
        (@"\bdebuff stacks?\b", ClarityHex),
    };

    private static readonly List<(string Pattern, string ColorHex)> DynamicStatusKeywords = new List<(string Pattern, string ColorHex)>();
    private static StatusDatabase registeredDatabase;

    public static void RegisterStatusDatabase(StatusDatabase database)
    {
        if (database == null || database == registeredDatabase) return;

        registeredDatabase = database;
        DynamicStatusKeywords.Clear();

        if (database.statuses == null) return;

        foreach (var status in database.statuses)
        {
            if (status == null || string.IsNullOrWhiteSpace(status.displayName)) continue;

            string escapedName = Regex.Escape(status.displayName.Trim());
            string hex = ColorUtility.ToHtmlStringRGB(status.displayColor);
            DynamicStatusKeywords.Add(($@"\b{escapedName}\b", hex));
        }

        // Longer names first so partial matches don't break longer status names
        DynamicStatusKeywords.Sort((a, b) => b.Pattern.Length.CompareTo(a.Pattern.Length));
    }

    public static string HighlightKeywords(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;

        string result = text;

        foreach (var (pattern, hex) in BaseKeywords)
        {
            result = Regex.Replace(
                result,
                pattern,
                m => $"<color=#{hex}><b>{m.Value}</b></color>",
                RegexOptions.IgnoreCase
            );
        }

        foreach (var (pattern, hex) in DynamicStatusKeywords)
        {
            result = Regex.Replace(
                result,
                pattern,
                m => $"<color=#{hex}><b>{m.Value}</b></color>",
                RegexOptions.IgnoreCase
            );
        }

        return result;
    }
}