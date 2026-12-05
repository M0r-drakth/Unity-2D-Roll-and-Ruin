using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public abstract class BaseActionSlot : MonoBehaviour
{
    [Header("References")]
    [SerializeField] protected DiceTray diceTray;
    [SerializeField] protected TextMeshProUGUI previewText;

    protected Button slotButton;

    protected virtual void Awake()
    {
        slotButton = GetComponent<Button>();
        slotButton.onClick.AddListener(HandleSlotClicked);
    }

    protected virtual void Start()
    {
        ResetSlot();
    }

    private void HandleSlotClicked()
    {
        if (diceTray == null || diceTray.SelectedDice == null) return;

        int dieValue = diceTray.SelectedDice.Value;
        if (!CanAcceptDice(dieValue)) return;

        OnDiceAccepted(dieValue);
        diceTray.ConsumeSelectedDice();
        UpdatePreview();
    }

    public abstract bool CanAcceptDice(int dieValue);
    protected abstract void OnDiceAccepted(int dieValue);
    public abstract void ResetSlot();
    protected abstract void UpdatePreview();
}