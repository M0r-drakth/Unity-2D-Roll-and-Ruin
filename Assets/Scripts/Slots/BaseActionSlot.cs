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

    protected virtual void Awake()
    {
        slotButton = GetComponent<Button>();
        slotButton.onClick.AddListener(TryPlaceSelectedDice);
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

    private void TryPlaceSelectedDice()
    {
        if (diceTray == null || diceTray.SelectedDice == null) return;
        TryPlaceSpecificDice(diceTray.SelectedDice);
    }

    private void TryPlaceSpecificDice(DiceInstance die)
    {
        int dieValue = die.Value;
        if (!CanAcceptDice(dieValue)) return;

        OnDiceAccepted(dieValue);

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

    public abstract bool CanAcceptDice(int dieValue);
    protected abstract void OnDiceAccepted(int dieValue);
    public abstract void ResetSlot();
    protected abstract void UpdatePreview();
}