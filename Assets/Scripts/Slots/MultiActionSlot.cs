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

    public int CurrentTotalValue { get; private set; }

    public override bool CanAcceptDice(int dieValue)
    {
        return true;
    }

    protected override void OnDiceAccepted(DiceInstance die)
    {
        RecalculateTotal();
    }

    protected override void OnDiceRemoved(DiceInstance die)
    {
        RecalculateTotal();
    }

    private void RecalculateTotal()
    {
        int sum = 0;
        foreach (var d in assignedDice)
        {
            sum += d.Value;
        }
        CurrentTotalValue = sum * assignedDice.Count;
    }

    public override void ResetSlot()
    {
        assignedDice.Clear();
        CurrentTotalValue = 0;
        UpdatePreview();
    }

    protected override void UpdatePreview()
    {
        if (previewText == null) return;

        string label = slotType == MultiSlotType.PhysicalAttack ? "DAMAGE" : "ARMOR";
        if (assignedDice.Count == 0)
        {
            previewText.text = $"{label}: 0";
            return;
        }

        int sum = 0;
        foreach (var d in assignedDice) sum += d.Value;
        previewText.text = assignedDice.Count == 1
            ? $"{label}: {CurrentTotalValue}"
            : $"{sum} x {assignedDice.Count} = {CurrentTotalValue} {label}";
    }
}