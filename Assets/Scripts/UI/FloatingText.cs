using TMPro;
using UnityEngine;

public class FloatingText : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI textMesh;
    [SerializeField] private float floatSpeed = 65f;
    [SerializeField] private float lifetime = 0.9f;
    [SerializeField] private float randomHorizontalSpread = 35f;

    private float elapsed;
    private Vector3 moveDirection;
    private Color startColor;

    public void Setup(string text, Color color)
    {
        if (textMesh == null) textMesh = GetComponentInChildren<TextMeshProUGUI>();
        textMesh.text = text;
        textMesh.color = color;
        startColor = color;

        float xOffset = Random.Range(-randomHorizontalSpread, randomHorizontalSpread);
        moveDirection = new Vector3(xOffset, floatSpeed, 0f);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        transform.position += moveDirection * Time.deltaTime;

        float alpha = Mathf.Clamp01(1f - (elapsed / lifetime));
        if (textMesh != null)
        {
            Color c = startColor;
            c.a = alpha;
            textMesh.color = c;
        }

        if (elapsed >= lifetime)
        {
            Destroy(gameObject);
        }
    }
}