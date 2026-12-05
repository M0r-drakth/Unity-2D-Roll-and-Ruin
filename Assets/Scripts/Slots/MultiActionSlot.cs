using System.Collections.Generic;
using UnityEngine;

public enum MultiSlotType
{
    PhysicalAttack,
    Defense
}

public class MultiActionSlot : BaseActionSlot
{
    [Header("Multi-Slot Config")]
    [SerializeField] private MultiSlotType slotType;

    private readonly List<int> placedDice = new List<int>();
    public int CurrentTotalValue { get; private set; }

    public override bool CanAcceptDice(int dieValue)
    {
        if (slotType == MultiSlotType.PhysicalAttack)
        {
            return dieValue >= 1 && dieValue <= 6;
        }

        // Defense akceptuje wyłącznie kości <= 3 (1, 2, 3)
        return dieValue >= 1 && dieValue <= 3;
    }

    protected override void OnDiceAccepted(int dieValue)
    {
        placedDice.Add(dieValue);

        if (slotType == MultiSlotType.PhysicalAttack)
        {
            CurrentTotalValue += dieValue;
        }
        else if (slotType == MultiSlotType.Defense)
        {
            CurrentTotalValue = placedDice.Count == 1
                ? dieValue
                : CurrentTotalValue * dieValue;
        }
    }

    public override void ResetSlot()
    {
        placedDice.Clear();
        CurrentTotalValue = 0;
        UpdatePreview();
    }

    protected override void UpdatePreview()
    {
        if (previewText == null) return;

        if (slotType == MultiSlotType.PhysicalAttack)
        {
            previewText.text = $"DAMAGE: {CurrentTotalValue}";
        }
        else
        {
            previewText.text = placedDice.Count > 1
                ? $"{string.Join(" x ", placedDice)} = {CurrentTotalValue} ARMOR"
                : $"{CurrentTotalValue} ARMOR";
        }
    }
}