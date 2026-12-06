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
    private RectTransform diceContainer;

    protected virtual void Awake()
    {
        slotButton = GetComponent<Button>();
        slotButton.onClick.AddListener(HandleSlotClicked);
        EnsureDiceContainer();
    }

    protected virtual void Start()
    {
        ResetSlot();
    }

    private void EnsureDiceContainer()
    {
        if (diceContainer != null) return;

        GameObject containerObj = new GameObject("PlacedDiceRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        containerObj.transform.SetParent(transform, false);

        diceContainer = containerObj.GetComponent<RectTransform>();
        diceContainer.anchorMin = new Vector2(0f, 0f);
        diceContainer.anchorMax = new Vector2(1f, 0.45f);
        diceContainer.offsetMin = new Vector2(4f, 4f);
        diceContainer.offsetMax = new Vector2(-4f, 0f);

        HorizontalLayoutGroup layout = containerObj.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 4f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        if (previewText != null)
        {
            RectTransform textRect = previewText.rectTransform;
            textRect.anchorMin = new Vector2(0f, 0.42f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.offsetMin = new Vector2(6f, 0f);
            textRect.offsetMax = new Vector2(-6f, -4f);
        }
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.pointerDrag == null) return;

        DiceInstance draggedDie = eventData.pointerDrag.GetComponent<DiceInstance>();
        if (draggedDie == null) return;

        TryPlaceSpecificDice(draggedDie);
    }

    private void HandleSlotClicked()
    {
        if (diceTray != null && diceTray.SelectedDice != null && CanAcceptDice(diceTray.SelectedDice.Value))
        {
            TryPlaceSpecificDice(diceTray.SelectedDice);
            return;
        }

        if (assignedDice.Count > 0)
        {
            DiceInstance lastDie = assignedDice[assignedDice.Count - 1];
            lastDie.ReturnToTray();
        }
    }

    private void TryPlaceSpecificDice(DiceInstance die)
    {
        if (!CanAcceptDice(die.Value)) return;

        if (!assignedDice.Contains(die))
        {
            assignedDice.Add(die);
            OnDiceAccepted(die);
        }

        if (diceTray != null && diceTray.SelectedDice == die)
        {
            diceTray.ClearSelection();
        }

        die.AttachToSlot(this, diceContainer);
        UpdatePreview();
    }

    public void DetachDice(DiceInstance die)
    {
        if (assignedDice.Remove(die))
        {
            OnDiceRemoved(die);
            UpdatePreview();
        }
    }

    public abstract bool CanAcceptDice(int dieValue);
    protected abstract void OnDiceAccepted(DiceInstance die);
    protected abstract void OnDiceRemoved(DiceInstance die);
    public abstract void ResetSlot();
    protected abstract void UpdatePreview();
}