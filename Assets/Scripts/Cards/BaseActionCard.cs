using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public abstract class BaseActionCard : MonoBehaviour, IDropHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Card UI")]
    [SerializeField] protected TextMeshProUGUI previewText;
    [SerializeField] protected RectTransform placedDiceContainer;

    protected readonly List<DiceInstance> assignedDice = new List<DiceInstance>();
    private DiceTray cachedDiceTray;
    private bool isPointerOver;

    protected virtual void Awake()
    {
        if (placedDiceContainer == null)
        {
            GameObject containerObj = new GameObject("PlacedDiceContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            containerObj.transform.SetParent(transform, false);

            placedDiceContainer = containerObj.GetComponent<RectTransform>();
            placedDiceContainer.anchorMin = new Vector2(0f, 0f);
            placedDiceContainer.anchorMax = new Vector2(1f, 0.55f);
            placedDiceContainer.offsetMin = new Vector2(4f, 6f);
            placedDiceContainer.offsetMax = new Vector2(-4f, -2f);

            HorizontalLayoutGroup layout = containerObj.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            if (previewText != null)
            {
                RectTransform textRect = previewText.GetComponent<RectTransform>();
                textRect.anchorMin = new Vector2(0f, 0.5f);
                textRect.anchorMax = new Vector2(1f, 1f);
                textRect.offsetMin = new Vector2(4f, 0f);
                textRect.offsetMax = new Vector2(-4f, -4f);
            }
        }
    }

    private void Update()
    {
        if (!isPointerOver || Keyboard.current == null) return;

        int dieIndex = -1;
        if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame)
            dieIndex = 0;
        else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame)
            dieIndex = 1;
        else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame)
            dieIndex = 2;

        if (dieIndex == -1) return;

        if (cachedDiceTray == null)
            cachedDiceTray = FindFirstObjectByType<DiceTray>();

        if (cachedDiceTray == null) return;

        DiceInstance die = cachedDiceTray.GetDiceAt(dieIndex);
        if (die == null) return;

        // If this die is already on this card, return it to the tray
        if (die.CurrentCard == this)
        {
            AudioManager.Instance?.PlayDiceSelect();
            die.ReturnToTray();
            return;
        }

        // Otherwise, assign it to this card's dice slot
        if (TryAssignDice(die))
        {
            AudioManager.Instance?.PlayDiceSelect();
            cachedDiceTray.ClearSelection();
        }
    }

    public abstract bool CanAcceptDice(int dieValue);
    protected abstract void OnDiceAccepted(DiceInstance die);
    protected abstract void OnDiceRemoved(DiceInstance die);
    protected abstract void UpdatePreview();

    public void OnPointerEnter(PointerEventData eventData)
    {
        isPointerOver = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isPointerOver = false;
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.pointerDrag == null) return;

        DiceInstance die = eventData.pointerDrag.GetComponent<DiceInstance>();
        TryAssignDice(die);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (cachedDiceTray == null)
        {
            cachedDiceTray = FindFirstObjectByType<DiceTray>();
        }

        if (cachedDiceTray == null || cachedDiceTray.SelectedDice == null) return;

        DiceInstance die = cachedDiceTray.SelectedDice;
        if (TryAssignDice(die))
        {
            cachedDiceTray.ClearSelection();
        }
    }

    private bool TryAssignDice(DiceInstance die)
    {
        if (die == null || die.CurrentCard == this) return false;

        if (!CanAcceptDice(die.Value))
        {
            NotifyRejected(die.Value);
            return false;
        }

        if (die.CurrentCard != null)
        {
            die.CurrentCard.DetachDice(die);
        }

        assignedDice.Add(die);
        die.AttachToCard(this, placedDiceContainer);

        LayoutElement le = die.GetComponent<LayoutElement>();
        if (le == null) le = die.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = 40f;
        le.preferredHeight = 40f;

        OnDiceAccepted(die);
        UpdatePreview();
        return true;
    }

    protected virtual void NotifyRejected(int dieValue)
    {
        CombatLog.Add($"<color=#FF6B6B>Cannot use die {dieValue} on this card.</color>");
    }

    public void DetachDice(DiceInstance die)
    {
        if (assignedDice.Remove(die))
        {
            OnDiceRemoved(die);
            UpdatePreview();
        }
    }

    public virtual void ResetCard()
    {
        assignedDice.Clear();
        UpdatePreview();
    }
}