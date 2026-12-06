using System;
using UnityEngine;

[Serializable]
public struct EnemyIntent
{
    public string description;
    public int attackDamage;
    public int armorGain;
    public int bleedStacks;
    public int poisonStacks;
    public int cleanseAmount;
}

[RequireComponent(typeof(UnitCombat))]
public class EnemyAIController : MonoBehaviour
{
    private UnitCombat selfCombat;
    private int turnIndex;

    public EnemyIntent CurrentIntent { get; private set; }
    public event Action<EnemyIntent> OnIntentUpdated;

    private readonly EnemyIntent[] rotation = new EnemyIntent[]
    {
        new EnemyIntent
        {
            description = "ATTACK 10 + POISON 2",
            attackDamage = 10,
            armorGain = 0,
            bleedStacks = 0,
            poisonStacks = 2,
            cleanseAmount = 0
        },
        new EnemyIntent
        {
            description = "DEFEND 8 + CLEANSE 2",
            attackDamage = 0,
            armorGain = 8,
            bleedStacks = 0,
            poisonStacks = 0,
            cleanseAmount = 2
        },
        new EnemyIntent
        {
            description = "ATTACK 8 + BLEED 2",
            attackDamage = 8,
            armorGain = 0,
            bleedStacks = 2,
            poisonStacks = 0,
            cleanseAmount = 0
        },
        new EnemyIntent
        {
            description = "HEAVY ATTACK: 16 DMG",
            attackDamage = 16,
            armorGain = 0,
            bleedStacks = 0,
            poisonStacks = 0,
            cleanseAmount = 0
        }
    };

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
        CurrentIntent = rotation[turnIndex % rotation.Length];
        turnIndex++;
        OnIntentUpdated?.Invoke(CurrentIntent);
    }

    public void ExecuteCurrentIntent(UnitCombat playerTarget)
    {
        if (selfCombat.IsDead || playerTarget.IsDead) return;

        if (CurrentIntent.armorGain > 0)
        {
            selfCombat.AddArmor(CurrentIntent.armorGain);
        }

        if (CurrentIntent.cleanseAmount > 0 && selfCombat.Statuses != null)
        {
            selfCombat.Statuses.ReduceAllStatuses(CurrentIntent.cleanseAmount);
        }

        if (CurrentIntent.poisonStacks > 0 && playerTarget.Statuses != null)
        {
            playerTarget.Statuses.AddPoison(CurrentIntent.poisonStacks);
        }

        if (CurrentIntent.bleedStacks > 0 && playerTarget.Statuses != null)
        {
            playerTarget.Statuses.AddBleed(CurrentIntent.bleedStacks);
        }

        if (CurrentIntent.attackDamage > 0)
        {
            if (selfCombat.Statuses != null)
            {
                selfCombat.Statuses.TriggerBleedOnAttack(selfCombat);
                if (selfCombat.IsDead) return;
            }

            int finalDamage = selfCombat.Statuses != null
                ? selfCombat.Statuses.ModifyOutgoingDamage(CurrentIntent.attackDamage)
                : CurrentIntent.attackDamage;

            playerTarget.TakePhysicalDamage(finalDamage, $"{selfCombat.UnitName}'s {CurrentIntent.description}");
        }
    }
}