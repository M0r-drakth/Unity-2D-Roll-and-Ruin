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

    public void RollNewTurn() => RollAll();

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
        if (clickedDie.IsPlacedInSlot) return;

        AudioManager.Instance?.PlayDiceSelect();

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

    public void ClearSelection()
    {
        if (SelectedDice != null)
        {
            SelectedDice.SetSelected(false);
            SelectedDice = null;
        }
    }

    public DiceInstance GetDiceAt(int index)
    {
        if (index < 0 || index >= dicePool.Count) return null;
        return dicePool[index];
    }
}