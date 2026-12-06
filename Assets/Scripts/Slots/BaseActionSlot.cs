using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public abstract class BaseActionSlot : MonoBehaviour, IDropHandler
{
    [Header("References")]
    [SerializeField] protected DiceTray diceTray;
    [SerializeField] protected TextMeshProUGUI previewText;

    protected Button slotButton;
    protected readonly List<DiceInstance> assignedDice = new List<DiceInstance>();

    protected virtual void Awake()
    {
        slotButton = GetComponent<Button>();
        slotButton.onClick.AddListener(HandleSlotClicked);
    }

    protected virtual void Start()
    {
        ResetSlot();
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.pointerDrag == null) return;

        DiceInstance draggedDie = eventData.pointerDrag.GetComponent<DiceInstance>();
        if (draggedDie == null || draggedDie.IsUsed) return;

        TryPlaceSpecificDice(draggedDie);
    }

    private void HandleSlotClicked()
    {
        // 1. Jeśli gracz ma zaznaczoną kość na tacce i pasuje ona do tego slotu -> włóż ją
        if (diceTray != null && diceTray.SelectedDice != null && CanAcceptDice(diceTray.SelectedDice.Value))
        {
            TryPlaceSpecificDice(diceTray.SelectedDice);
            return;
        }

        // 2. W przeciwnym razie, jeśli w slocie są kości -> wyjmij ostatnią z powrotem na tackę
        if (assignedDice.Count > 0)
        {
            RemoveLastDice();
        }
    }

    private void TryPlaceSpecificDice(DiceInstance die)
    {
        if (!CanAcceptDice(die.Value)) return;

        assignedDice.Add(die);
        OnDiceAccepted(die);

        if (diceTray != null && diceTray.SelectedDice == die)
        {
            diceTray.ConsumeSelectedDice();
        }
        else
        {
            die.Consume();
        }

        UpdatePreview();
    }

    protected void RemoveLastDice()
    {
        if (assignedDice.Count == 0) return;

        int lastIndex = assignedDice.Count - 1;
        DiceInstance returnedDie = assignedDice[lastIndex];
        assignedDice.RemoveAt(lastIndex);

        OnDiceRemoved(returnedDie);
        returnedDie.ReturnToTray();
        UpdatePreview();
    }

    public abstract bool CanAcceptDice(int dieValue);
    protected abstract void OnDiceAccepted(DiceInstance die);
    protected abstract void OnDiceRemoved(DiceInstance die);
    public abstract void ResetSlot();
    protected abstract void UpdatePreview();
}