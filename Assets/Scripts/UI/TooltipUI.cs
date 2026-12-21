using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class TooltipUI : MonoBehaviour
{
    public static TooltipUI Instance { get; private set; }

    [Header("References")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;

    [Header("Offset")]
    [SerializeField] private Vector2 cursorOffset = new Vector2(18f, -18f);

    private RectTransform panelRect;
    private Canvas parentCanvas;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        panelRect = panel != null ? panel.GetComponent<RectTransform>() : null;
        parentCanvas = GetComponentInParent<Canvas>();
        Hide();
    }

    private void Update()
    {
        if (panel == null || !panel.activeSelf || panelRect == null) return;

        if (Mouse.current == null) return;
        Vector2 pos = Mouse.current.position.ReadValue() + cursorOffset;

        // Pilnujemy, żeby tooltip nie uciekł poza ekran
        float width = panelRect.rect.width * (parentCanvas != null ? parentCanvas.scaleFactor : 1f);
        float height = panelRect.rect.height * (parentCanvas != null ? parentCanvas.scaleFactor : 1f);

        pos.x = Mathf.Clamp(pos.x, 8f, Screen.width - width - 8f);
        pos.y = Mathf.Clamp(pos.y, 8f, Screen.height - height - 8f);

        panelRect.position = pos;
    }

    public void Show(string title, string body, Color titleColor)
    {
        if (panel == null) return;

        if (titleText != null)
        {
            titleText.text = title;
            titleText.color = titleColor;
        }

        if (bodyText != null)
        {
            bodyText.text = body;
        }

        panel.SetActive(true);
    }

    public void Hide()
    {
        if (panel != null)
        {
            panel.SetActive(false);
        }
    }
}