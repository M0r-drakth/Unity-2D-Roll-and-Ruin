using System.Collections.Generic;
using UnityEngine;

public class DiceTray : MonoBehaviour
{
    [SerializeField] private List<DiceInstance> dicePool = new List<DiceInstance>();

    public DiceInstance SelectedDice { get; private set; }

    private void Awake()
    {
        foreach (var die in dicePool)
        {
            die.OnDiceClicked += HandleDiceSelected;
        }
    }

    private void Start()
    {
        // Tymczasowo do szybkiego przetestowania po kliknięciu Play
        RollAll();
    }

    public void RollAll()
    {
        SelectedDice = null;
        foreach (var die in dicePool)
        {
            die.Roll();
        }
    }

    private void HandleDiceSelected(DiceInstance clickedDie)
    {
        if (SelectedDice == clickedDie)
        {
            clickedDie.SetSelected(false);
            SelectedDice = null;
            return;
        }

        if (SelectedDice != null)
        {
            SelectedDice.SetSelected(false);
        }

        SelectedDice = clickedDie;
        SelectedDice.SetSelected(true);
    }

    public void ConsumeSelectedDice()
    {
        if (SelectedDice == null) return;
        SelectedDice.Consume();
        SelectedDice = null;
    }
}