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
        if (slotType == MultiSlotType.PhysicalAttack)
        {
            return dieValue >= 1 && dieValue <= 6;
        }

        // Defense accepts only dice <= 3 (1, 2, 3)
        return dieValue >= 1 && dieValue <= 3;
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
        if (assignedDice.Count == 0)
        {
            CurrentTotalValue = 0;
            return;
        }

        if (slotType == MultiSlotType.PhysicalAttack)
        {
            int sum = 0;
            foreach (var d in assignedDice)
            {
                sum += d.Value;
            }

            int comboBonus = assignedDice.Count switch
            {
                2 => 3,
                >= 3 => 8,
                _ => 0
            };

            CurrentTotalValue = sum + comboBonus;
        }
        else
        {
            int product = 1;
            foreach (var d in assignedDice)
            {
                product *= d.Value;
            }
            CurrentTotalValue = product;
        }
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

        if (slotType == MultiSlotType.PhysicalAttack)
        {
            if (assignedDice.Count == 0)
            {
                previewText.text = "<b>ATTACK</b>\n0 DMG (ANY)";
                return;
            }

            int comboBonus = assignedDice.Count switch
            {
                2 => 3,
                >= 3 => 8,
                _ => 0
            };

            previewText.text = comboBonus > 0
                ? $"<b>ATTACK</b>\n{CurrentTotalValue} DMG (+{comboBonus})"
                : $"<b>ATTACK</b>\n{CurrentTotalValue} DMG";
        }
        else
        {
            if (assignedDice.Count == 0)
            {
                previewText.text = "<b>DEFEND</b>\n0 ARMOR (1-3)";
                return;
            }

            previewText.text = $"<b>DEFEND</b>\n{CurrentTotalValue} ARMOR";
        }
    }
}