using UnityEngine;

public class FloatingTextSpawner : MonoBehaviour
{
    public static FloatingTextSpawner Instance { get; private set; }

    [Header("Prefab")]
    [SerializeField] private FloatingText floatingTextPrefab;
    [SerializeField] private Transform spawnParent; // e.g. your Canvas

    [Header("Unit Anchors")]
    [SerializeField] private RectTransform playerAnchor;
    [SerializeField] private RectTransform enemyAnchor;
    [SerializeField] private Vector3 spawnOffset = new Vector3(0f, 70f, 0f);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (spawnParent == null) spawnParent = transform;
    }

    public static void Spawn(bool isPlayer, string text, string hexColor)
    {
        if (Instance == null || Instance.floatingTextPrefab == null) return;

        RectTransform anchor = isPlayer ? Instance.playerAnchor : Instance.enemyAnchor;
        if (anchor == null) return;

        if (!ColorUtility.TryParseHtmlString("#" + hexColor, out Color color))
        {
            color = Color.white;
        }

        FloatingText instance = Instantiate(Instance.floatingTextPrefab, Instance.spawnParent);
        instance.transform.position = anchor.position + Instance.spawnOffset;
        instance.Setup(text, color);
    }
}