using System.Collections.Generic;
using System.Text.RegularExpressions;

public static class TooltipFormatter
{
    // Centralna paleta kolorów (LoL-style + Twoje poprawki)
    public const string PhysicalHex = "F2A33A"; // LoL AD - ciepły złoto-bursztynowy
    public const string MagicalHex = "5CA8E6";  // LoL AP niebieski
    public const string TrueDmgHex = "FFFFFF";  // czysty biały
    public const string ArmorHex = "94A3B8";    // stalowo-szary (Defend + Armor)
    public const string HealthHex = "86A789";   // wyblakła zieleń (HP / Heal / Regeneration)
    public const string PoisonHex = "A3E635";   // jaskrawa trucizna (Poison / Blight)
    public const string BurnHex = "EA580C";     // ogień (Burn) - mocniejszy pomarańcz
    public const string BleedHex = "A8202C";    // ciemna krew (Bleed)
    public const string ClarityHex = "BAE6FD";  // śnieżny jasnoniebieski (Clarity / Purify)

    // Kolejność ma znaczenie: dłuższe frazy na górze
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