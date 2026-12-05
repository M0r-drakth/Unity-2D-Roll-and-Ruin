using System;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button), typeof(Image))]
public class DiceInstance : MonoBehaviour
{
    public int Value { get; private set; }
    public bool IsUsed { get; private set; }
    public bool IsSelected { get; private set; }

    [Header("Visuals")]
    [SerializeField] private Sprite[] diceFaces; // Przypisz 6 sprite'ów (indeks 0 = oczko 1, indeks 5 = oczko 6)
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color selectedColor = new Color(1f, 0.85f, 0.3f, 1f);

    private Image diceImage;
    private Button button;

    public event Action<DiceInstance> OnDiceClicked;

    private void Awake()
    {
        diceImage = GetComponent<Image>();
        button = GetComponent<Button>();
        button.onClick.AddListener(HandleClick);
    }

    public void Roll()
    {
        Value = UnityEngine.Random.Range(1, 7);
        IsUsed = false;
        IsSelected = false;

        if (diceFaces != null && diceFaces.Length >= 6)
        {
            diceImage.sprite = diceFaces[Value - 1];
        }

        diceImage.color = normalColor;
        gameObject.SetActive(true);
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
        gameObject.SetActive(false);
    }

    private void HandleClick()
    {
        if (IsUsed) return;
        OnDiceClicked?.Invoke(this);
    }
}