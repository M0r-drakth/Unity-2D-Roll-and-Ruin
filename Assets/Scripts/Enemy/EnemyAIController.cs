using System;
using UnityEngine;

public enum EnemyIntentType
{
    Attack,
    DefendAndBleed,
    HeavyAttack
}

[Serializable]
public struct EnemyIntent
{
    public EnemyIntentType type;
    public int primaryValue;
    public int secondaryValue;
    public string description;
}

[RequireComponent(typeof(UnitCombat))]
public class EnemyAIController : MonoBehaviour
{
    [Header("Scripted 3-Turn Rotation")]
    [SerializeField]
    private EnemyIntent[] rotation = new EnemyIntent[]
    {
        new EnemyIntent { type = EnemyIntentType.Attack,         primaryValue = 6, secondaryValue = 0, description = "ATTACK: 6 DMG" },
        new EnemyIntent { type = EnemyIntentType.DefendAndBleed, primaryValue = 5, secondaryValue = 1, description = "DEFEND 5 + BLEED 1" },
        new EnemyIntent { type = EnemyIntentType.HeavyAttack,    primaryValue = 9, secondaryValue = 0, description = "HEAVY: 9 DMG" }
    };

    private UnitCombat selfCombat;
    private int turnIndex;

    public EnemyIntent CurrentIntent { get; private set; }
    public event Action<EnemyIntent> OnIntentUpdated;

    private void Awake()
    {
        selfCombat = GetComponent<UnitCombat>();
    }

    public void ResetRotation()
    {
        turnIndex = 0;
        PrepareNextIntent();
    }

    public void PrepareNextIntent()
    {
        if (rotation == null || rotation.Length == 0) return;

        CurrentIntent = rotation[turnIndex % rotation.Length];
        turnIndex++;
        OnIntentUpdated?.Invoke(CurrentIntent);
    }

    public void ExecuteCurrentIntent(UnitCombat playerTarget)
    {
        if (selfCombat.IsDead || playerTarget.IsDead) return;

        switch (CurrentIntent.type)
        {
            case EnemyIntentType.Attack:
            case EnemyIntentType.HeavyAttack:
                // Aktywny atak wyzwala Bleed na atakującym i uwzględnia redukcję z Poison (-25%)
                selfCombat.Statuses.TriggerBleedOnAttack(selfCombat);
                if (selfCombat.IsDead) return;

                int finalDamage = selfCombat.Statuses.ModifyOutgoingDamage(CurrentIntent.primaryValue);
                playerTarget.TakePhysicalDamage(finalDamage);
                break;

            case EnemyIntentType.DefendAndBleed:
                selfCombat.AddArmor(CurrentIntent.primaryValue);
                playerTarget.Statuses.AddBleed(CurrentIntent.secondaryValue);
                break;
        }
    }
}