using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button), typeof(Image), typeof(CanvasGroup))]
public class DiceInstance : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public int Value { get; private set; }
    public bool IsSelected { get; private set; }
    public BaseActionSlot CurrentSlot { get; private set; }
    public bool IsPlacedInSlot => CurrentSlot != null;

    [Header("Visuals")]
    [SerializeField] private Sprite[] diceFaces;
    [SerializeField] private TextMeshProUGUI valueText;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color selectedColor = new Color(1f, 0.85f, 0.3f, 1f);
    [SerializeField] private Color placeholderColor = new Color(0.1f, 0.12f, 0.15f, 0.45f);

    private Image diceImage;
    private Button button;
    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;
    private Canvas rootCanvas;

    private Transform trayParent;
    private int traySiblingIndex;
    private Vector2 traySize;
    private GameObject placeholder;

    public event Action<DiceInstance> OnDiceClicked;

    private void Awake()
    {
        diceImage = GetComponent<Image>();
        button = GetComponent<Button>();
        canvasGroup = GetComponent<CanvasGroup>();
        rectTransform = GetComponent<RectTransform>();
        rootCanvas = GetComponentInParent<Canvas>();

        trayParent = transform.parent;
        traySiblingIndex = transform.GetSiblingIndex();
        traySize = rectTransform.sizeDelta;

        if (valueText == null)
        {
            valueText = GetComponentInChildren<TextMeshProUGUI>();
        }

        button.onClick.AddListener(HandleClick);
    }

    public void Roll()
    {
        Value = UnityEngine.Random.Range(1, 7);
        IsSelected = false;
        CurrentSlot = null;

        bool hasSprites = diceFaces != null && diceFaces.Length >= 6 && diceFaces[Value - 1] != null;

        if (hasSprites)
        {
            diceImage.sprite = diceFaces[Value - 1];
        }

        if (valueText != null)
        {
            valueText.gameObject.SetActive(!hasSprites);
            valueText.text = Value.ToString();
        }

        ReturnToTray();
    }

    public void SetSelected(bool selected)
    {
        IsSelected = selected;
        diceImage.color = IsSelected ? selectedColor : normalColor;
    }

    public void AttachToSlot(BaseActionSlot slot, Transform slotContainer)
    {
        if (CurrentSlot != null && CurrentSlot != slot)
        {
            CurrentSlot.DetachDice(this);
        }

        SpawnPlaceholder();

        CurrentSlot = slot;
        IsSelected = false;
        diceImage.color = normalColor;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 1f;

        transform.SetParent(slotContainer, false);
        rectTransform.sizeDelta = new Vector2(44f, 44f);
        gameObject.SetActive(true);
    }

    public void ReturnToTray()
    {
        if (CurrentSlot != null)
        {
            BaseActionSlot prev = CurrentSlot;
            CurrentSlot = null;
            prev.DetachDice(this);
        }

        IsSelected = false;
        diceImage.color = normalColor;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 1f;

        if (trayParent != null)
        {
            transform.SetParent(trayParent, false);
            if (placeholder != null)
            {
                transform.SetSiblingIndex(placeholder.transform.GetSiblingIndex());
                ClearPlaceholder();
            }
            else
            {
                transform.SetSiblingIndex(traySiblingIndex);
            }
            rectTransform.sizeDelta = traySize;
        }

        gameObject.SetActive(true);
    }

    private void SpawnPlaceholder()
    {
        if (placeholder != null || trayParent == null) return;

        placeholder = new GameObject($"DiePlaceholder_{traySiblingIndex}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        placeholder.transform.SetParent(trayParent, false);
        placeholder.transform.SetSiblingIndex(traySiblingIndex);

        RectTransform phRect = placeholder.GetComponent<RectTransform>();
        phRect.sizeDelta = traySize;

        LayoutElement le = placeholder.GetComponent<LayoutElement>();
        le.preferredWidth = traySize.x;
        le.preferredHeight = traySize.y;

        Image img = placeholder.GetComponent<Image>();
        img.sprite = diceImage.sprite;
        img.preserveAspect = true;
        img.color = placeholderColor;
        img.raycastTarget = false;
    }

    private void ClearPlaceholder()
    {
        if (placeholder != null)
        {
            Destroy(placeholder);
            placeholder = null;
        }
    }

    private void HandleClick()
    {
        // Clicking a die inside a slot immediately returns it to the tray
        if (IsPlacedInSlot)
        {
            ReturnToTray();
            return;
        }

        OnDiceClicked?.Invoke(this);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        // If the die was in a slot, detach it when starting a drag
        if (CurrentSlot != null)
        {
            BaseActionSlot prev = CurrentSlot;
            CurrentSlot = null;
            prev.DetachDice(this);
        }

        if (!IsSelected)
        {
            OnDiceClicked?.Invoke(this);
        }

        SpawnPlaceholder();

        if (rootCanvas != null)
        {
            transform.SetParent(rootCanvas.transform, true);
        }

        rectTransform.sizeDelta = traySize;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 0.85f;
    }

    public void OnDrag(PointerEventData eventData)
    {
        rectTransform.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        // If the new slot's OnDrop did not accept this die, return it to the tray
        if (CurrentSlot == null)
        {
            ReturnToTray();
        }
    }
}