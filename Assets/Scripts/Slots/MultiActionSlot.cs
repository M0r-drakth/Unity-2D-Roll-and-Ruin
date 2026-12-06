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

        string title = slotType == MultiSlotType.PhysicalAttack ? "ATTACK" : "DEFEND";
        string unit = slotType == MultiSlotType.PhysicalAttack ? "DMG" : "ARMOR";

        if (assignedDice.Count == 0)
        {
            previewText.text = $"<b>{title}</b>\n0 {unit} (ANY)";
            return;
        }

        int sum = 0;
        foreach (var d in assignedDice) sum += d.Value;
        previewText.text = assignedDice.Count == 1
            ? $"<b>{title}</b>\n{CurrentTotalValue} {unit}"
            : $"<b>{title}</b>\n{sum}x{assignedDice.Count} = {CurrentTotalValue} {unit}";
    }
}