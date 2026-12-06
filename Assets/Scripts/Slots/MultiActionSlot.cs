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
        return true;
    }

    protected override void OnDiceAccepted(DiceInstance die)
    {
        placedDice.Add(die.Value);
        RecalculateTotal();
    }

    protected override void OnDiceRemoved(DiceInstance die)
    {
        if (placedDice.Count > 0)
        {
            placedDice.RemoveAt(placedDice.Count - 1);
        }
        RecalculateTotal();
    }

    private void RecalculateTotal()
    {
        int sum = 0;
        foreach (int val in placedDice)
        {
            sum += val;
        }
        CurrentTotalValue = sum * placedDice.Count;
    }

    public override void ResetSlot()
    {
        assignedDice.Clear();
        placedDice.Clear();
        CurrentTotalValue = 0;
        UpdatePreview();
    }

    protected override void UpdatePreview()
    {
        if (previewText == null) return;

        string label = slotType == MultiSlotType.PhysicalAttack ? "DAMAGE" : "ARMOR";
        if (placedDice.Count == 0)
        {
            previewText.text = $"{label}: 0";
            return;
        }

        int sum = 0;
        foreach (int v in placedDice) sum += v;
        previewText.text = placedDice.Count == 1
            ? $"{label}: {CurrentTotalValue}"
            : $"{sum} x {placedDice.Count} = {CurrentTotalValue} {label}";
    }
}