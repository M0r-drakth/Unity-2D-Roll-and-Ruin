using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CursorManager : MonoBehaviour
{
    public static CursorManager Instance { get; private set; }

    [SerializeField] private Sprite cursorSprite;
    [SerializeField] private Vector2 cursorSize = new Vector2(64f, 64f);
    [SerializeField] private Vector2 hotspotOffset = Vector2.zero;

    private RectTransform cursorRect;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        Cursor.visible = false;
        CreateCursorUI();
    }

    private void CreateCursorUI()
    {
        GameObject canvasObj = new GameObject("CursorCanvas", typeof(Canvas));
        canvasObj.transform.SetParent(transform, false);

        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32767; // Always on top of everything

        GameObject imgObj = new GameObject("CursorImage", typeof(RectTransform), typeof(Image));
        imgObj.transform.SetParent(canvasObj.transform, false);

        Image img = imgObj.GetComponent<Image>();
        img.sprite = cursorSprite;
        img.raycastTarget = false; // Crucial: lets clicks pass through to buttons
        img.preserveAspect = true;

        cursorRect = imgObj.GetComponent<RectTransform>();
        cursorRect.pivot = new Vector2(0f, 1f); // Top-left corner = blade tip
        cursorRect.sizeDelta = cursorSize;
    }

    private void Update()
    {
        if (cursorRect == null || Mouse.current == null) return;
        cursorRect.position = Mouse.current.position.ReadValue() + hotspotOffset;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Cursor.visible = true;
        }
    }
}