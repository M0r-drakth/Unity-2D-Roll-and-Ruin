using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public abstract class BaseActionSlot : MonoBehaviour, IDropHandler, IPointerClickHandler
{
    [Header("Slot UI")]
    [SerializeField] protected TextMeshProUGUI previewText;
    [SerializeField] protected RectTransform placedDiceContainer;

    protected readonly List<DiceInstance> assignedDice = new List<DiceInstance>();
    private DiceTray cachedDiceTray;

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

    public abstract bool CanAcceptDice(int dieValue);
    protected abstract void OnDiceAccepted(DiceInstance die);
    protected abstract void OnDiceRemoved(DiceInstance die);
    protected abstract void UpdatePreview();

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
        if (die == null || die.CurrentSlot == this) return false;

        if (!CanAcceptDice(die.Value)) return false;

        if (die.CurrentSlot != null)
        {
            die.CurrentSlot.DetachDice(die);
        }

        assignedDice.Add(die);
        die.AttachToSlot(this, placedDiceContainer);

        LayoutElement le = die.GetComponent<LayoutElement>();
        if (le == null) le = die.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = 40f;
        le.preferredHeight = 40f;

        OnDiceAccepted(die);
        UpdatePreview();
        return true;
    }

    public void DetachDice(DiceInstance die)
    {
        if (assignedDice.Remove(die))
        {
            OnDiceRemoved(die);
            UpdatePreview();
        }
    }

    public virtual void ResetSlot()
    {
        assignedDice.Clear();
        UpdatePreview();
    }
}