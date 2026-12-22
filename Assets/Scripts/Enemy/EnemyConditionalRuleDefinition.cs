using UnityEngine;

[CreateAssetMenu(fileName = "NewConditionalRule", menuName = "Roll && Ruin/Enemy Conditional Rule")]
public class EnemyConditionalRuleDefinition : ScriptableObject
{
    [Header("Rule Identity")]
    public string ruleName = "Low HP Heal";

    [Header("Condition")]
    public EnemyConditionType condition = EnemyConditionType.SelfHPBelowPercent;
    [Tooltip("Threshold: percentage for HP (e.g. 40 = 40%), stack count for debuffs.")]
    public float threshold = 40f;
    [Tooltip("Turns before this rule can trigger again (0 = no cooldown).")]
    public int cooldownTurns = 2;
    [Tooltip("Higher priority is checked first.")]
    public int priority = 10;

    [Header("Move To Execute")]
    public EnemyMoveSet move;
}