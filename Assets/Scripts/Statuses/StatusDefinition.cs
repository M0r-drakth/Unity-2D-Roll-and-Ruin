using UnityEngine;

public enum StatusTriggerTiming
{
    TurnStart,
    OnActiveAttack,
    Passive
}

[CreateAssetMenu(fileName = "NewStatus", menuName = "Roll && Ruin/Status Definition")]
public class StatusDefinition : ScriptableObject
{
    [Header("Identity")]
    public string id;
    public string displayName;
    [Tooltip("Available placeholders: {name}, {max}, {dmg}, {dmgType}, {totalDmg}, {heal}, {totalHeal}, {decay}, {dmgMod}, {healMod}")]
    [TextArea(2, 4)]
    public string tooltipDescription;

    [Header("Visuals")]
    public Color displayColor = Color.white;
    public Sprite icon;

    [Header("Stacking & Cleanse")]
    [Tooltip("0 = unlimited stacks")]
    public int maxStacks = 0;
    public bool isDebuff = true;
    [Tooltip("Higher priority = Cleanse removes this status first.")]
    public int cleansePriority = 1;

    [Header("Trigger Behavior")]
    public StatusTriggerTiming triggerTiming = StatusTriggerTiming.TurnStart;
    public int damagePerStack = 0;
    public DamageType damageType = DamageType.Physical;
    public int healPerStack = 0;
    public int decayPerTrigger = 1;
    public bool clearAllOnTrigger = false;

    [Header("Passive Modifiers")]
    [Range(0f, 2f)] public float outgoingDamageMultiplier = 1f;
    [Range(0f, 2f)] public float incomingHealMultiplier = 1f;

    [Header("Feedback")]
    public AudioClip applySfx;
    public AudioClip triggerSfx;
    public GameObject applyVfxPrefab;
    public GameObject triggerVfxPrefab;

    public string GetFormattedTooltip(int currentStacks = 0)
    {
        if (string.IsNullOrEmpty(tooltipDescription))
            return string.Empty;

        string colorHex = ColorUtility.ToHtmlStringRGB(displayColor);
        string coloredName = $"<color=#{colorHex}>{displayName}</color>";

        string dmgType = damageType switch
        {
            DamageType.True => "True DMG",
            DamageType.Magical => "Magical DMG",
            _ => "Physical DMG"
        };

        int totalDmg = currentStacks * damagePerStack;
        int totalHeal = currentStacks * healPerStack;
        int dmgModPct = Mathf.RoundToInt(Mathf.Abs(outgoingDamageMultiplier - 1f) * 100f);
        int healModPct = Mathf.RoundToInt(Mathf.Abs(incomingHealMultiplier - 1f) * 100f);
        string maxText = maxStacks > 0 ? maxStacks.ToString() : "∞";

        return tooltipDescription
            .Replace("{name}", coloredName)
            .Replace("{max}", maxText)
            .Replace("{dmg}", damagePerStack.ToString())
            .Replace("{dmgType}", dmgType)
            .Replace("{totalDmg}", totalDmg.ToString())
            .Replace("{heal}", healPerStack.ToString())
            .Replace("{totalHeal}", totalHeal.ToString())
            .Replace("{decay}", decayPerTrigger.ToString())
            .Replace("{dmgMod}", dmgModPct.ToString())
            .Replace("{healMod}", healModPct.ToString());
    }
}