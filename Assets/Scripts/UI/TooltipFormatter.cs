using System.Collections.Generic;
using System.Text.RegularExpressions;

public static class TooltipFormatter
{
    // Central color palette (LoL-style)
    public const string PhysicalHex = "F2A33A"; // LoL AD - warm gold-amber
    public const string MagicalHex = "5CA8E6";  // LoL AP blue
    public const string TrueDmgHex = "FFFFFF";  // Pure white
    public const string ArmorHex = "94A3B8";    // Steel gray (Defend + Armor)
    public const string HealthHex = "86A789";   // Muted green (HP / Heal / Regeneration)
    public const string PoisonHex = "A3E635";   // Bright poison green (Poison / Blight)
    public const string BurnHex = "EA580C";     // Fire orange (Burn)
    public const string BleedHex = "A8202C";    // Dark blood red (Bleed)
    public const string ClarityHex = "BAE6FD";  // Snowy light blue (Clarity / Purify)

    // Order matters: longer phrases first
    private static readonly (string Pattern, string ColorHex)[] Keywords = new[]
    {
        (@"\bPhysical DMG\b",   PhysicalHex),
        (@"\bphysical DMG\b",   PhysicalHex),
        (@"\bMagical DMG\b",    MagicalHex),
        (@"\bmagical DMG\b",    MagicalHex),
        (@"\bTrue DMG\b",       TrueDmgHex),
        (@"\btrue DMG\b",       TrueDmgHex),
        (@"\bArmor\b",          ArmorHex),
        (@"\bRegeneration\b",   HealthHex),
        (@"\bPoison\b",         PoisonHex),
        (@"\bBurn\b",           BurnHex),
        (@"\bBleed\b",          BleedHex),
        (@"\bClarity\b",        ClarityHex),
        (@"\bHP\b",             HealthHex),
        (@"\bdebuff stacks?\b", ClarityHex),
    };

    public static string HighlightKeywords(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;

        string result = text;
        foreach (var (pattern, hex) in Keywords)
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