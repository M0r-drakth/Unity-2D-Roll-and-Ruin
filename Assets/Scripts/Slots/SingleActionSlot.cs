using UnityEngine;

public enum SingleSlotType
{
    Magic,
    Heal,
    Burn,
    Poison,
    Bleed,
    Cleanse
}

public class SingleActionSlot : BaseActionSlot
{
    [Header("Single-Slot Config")]
    [SerializeField] private SingleSlotType slotType;

    public bool IsOccupied { get; private set; }
    public int PlacedDieValue { get; private set; }

    public override bool CanAcceptDice(int dieValue)
    {
        if (IsOccupied) return false;

        return slotType switch
        {
            SingleSlotType.Magic => dieValue >= 4,
            SingleSlotType.Heal => dieValue >= 4,
            SingleSlotType.Burn => dieValue % 2 == 1,
            SingleSlotType.Poison => dieValue == 1 || dieValue == 2,
            SingleSlotType.Bleed => dieValue % 2 == 0,
            SingleSlotType.Cleanse => dieValue >= 1 && dieValue <= 6,
            _ => false
        };
    }

    protected override void OnDiceAccepted(DiceInstance die)
    {
        IsOccupied = true;
        PlacedDieValue = die.Value;
    }

    protected override void OnDiceRemoved(DiceInstance die)
    {
        IsOccupied = false;
        PlacedDieValue = 0;
    }

    public int GetCalculatedEffectAmount()
    {
        if (!IsOccupied) return 0;

        return slotType switch
        {
            SingleSlotType.Magic => PlacedDieValue,
            SingleSlotType.Heal => PlacedDieValue == 4 ? 6 : (PlacedDieValue == 5 ? 9 : 12),
            SingleSlotType.Burn => PlacedDieValue == 1 ? 1 : (PlacedDieValue == 3 ? 2 : 3),
            SingleSlotType.Poison => PlacedDieValue == 1 ? 1 : 2,
            SingleSlotType.Bleed => PlacedDieValue == 2 ? 1 : (PlacedDieValue == 4 ? 2 : 3),
            SingleSlotType.Cleanse => PlacedDieValue <= 2 ? 1 : (PlacedDieValue <= 4 ? 2 : 5),
            _ => 0
        };
    }

    public override void ResetSlot()
    {
        assignedDice.Clear();
        IsOccupied = false;
        PlacedDieValue = 0;
        UpdatePreview();
    }

    protected override void UpdatePreview()
    {
        if (previewText == null) return;

        string title = GetSlotTitle();

        if (!IsOccupied)
        {
            previewText.text = $"<b>{title}</b>\n({GetDefaultRequirement()})";
            return;
        }

        int amount = GetCalculatedEffectAmount();
        string effectLabel = slotType switch
        {
            SingleSlotType.Magic => $"{amount} TRUE DMG",
            SingleSlotType.Heal => $"+{amount} HP",
            SingleSlotType.Cleanse => amount >= 5 ? "FULL CLEANSE" : $"-{amount} ALL STACKS",
            _ => $"+{amount} STACKS"
        };

        previewText.text = $"<b>{title}</b>\n{effectLabel}";
    }

    private string GetSlotTitle()
    {
        return slotType switch
        {
            SingleSlotType.Magic => "MAGIC",
            SingleSlotType.Heal => "HEAL",
            SingleSlotType.Burn => "BURN",
            SingleSlotType.Poison => "POISON",
            SingleSlotType.Bleed => "BLEED",
            SingleSlotType.Cleanse => "CLEANSE",
            _ => ""
        };
    }

    private string GetDefaultRequirement()
    {
        return slotType switch
        {
            SingleSlotType.Magic => "4-6",
            SingleSlotType.Heal => "4-6",
            SingleSlotType.Burn => "1, 3, 5",
            SingleSlotType.Poison => "1-2",
            SingleSlotType.Bleed => "2, 4, 6",
            SingleSlotType.Cleanse => "ANY",
            _ => ""
        };
    }
}