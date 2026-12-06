using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button), typeof(Image), typeof(CanvasGroup))]
public class DiceInstance : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public int Value { get; private set; }
    public bool IsUsed { get; private set; }
    public bool IsSelected { get; private set; }

    [Header("Visuals")]
    [SerializeField] private Sprite[] diceFaces;
    [SerializeField] private TextMeshProUGUI valueText;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color selectedColor = new Color(1f, 0.85f, 0.3f, 1f);

    private Image diceImage;
    private Button button;
    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;
    private Canvas rootCanvas;

    private Transform trayParent;
    private int traySiblingIndex;
    private Vector2 originalAnchoredPosition;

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

        if (valueText == null)
        {
            valueText = GetComponentInChildren<TextMeshProUGUI>();
        }

        button.onClick.AddListener(HandleClick);
    }

    public void Roll()
    {
        Value = UnityEngine.Random.Range(1, 7);
        IsUsed = false;
        IsSelected = false;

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

        RestoreToTrayVisuals();
    }

    public void SetSelected(bool selected)
    {
        IsSelected = selected;
        diceImage.color = IsSelected ? selectedColor : normalColor;
    }

    public void Consume()
    {
        IsUsed = true;
        IsSelected = false;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 1f;

        if (trayParent != null && transform.parent != trayParent)
        {
            transform.SetParent(trayParent);
            transform.SetSiblingIndex(traySiblingIndex);
        }

        gameObject.SetActive(false);
    }

    public void ReturnToTray()
    {
        IsUsed = false;
        IsSelected = false;
        RestoreToTrayVisuals();
    }

    private void RestoreToTrayVisuals()
    {
        if (trayParent != null)
        {
            transform.SetParent(trayParent);
            transform.SetSiblingIndex(traySiblingIndex);
        }

        diceImage.color = normalColor;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 1f;
        gameObject.SetActive(true);
    }

    private void HandleClick()
    {
        if (IsUsed) return;
        OnDiceClicked?.Invoke(this);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (IsUsed) return;

        originalAnchoredPosition = rectTransform.anchoredPosition;

        if (!IsSelected)
        {
            OnDiceClicked?.Invoke(this);
        }

        if (rootCanvas != null)
        {
            transform.SetParent(rootCanvas.transform, true);
        }
        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 0.85f;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (IsUsed) return;
        rectTransform.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (IsUsed) return;

        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 1f;

        if (trayParent != null)
        {
            transform.SetParent(trayParent);
            transform.SetSiblingIndex(traySiblingIndex);
            rectTransform.anchoredPosition = originalAnchoredPosition;
        }
    }
}