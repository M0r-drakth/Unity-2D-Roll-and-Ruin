using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ActionSlotSpawner : MonoBehaviour
{
    [Header("Equipped Abilities (Core + Chosen Skills)")]
    [SerializeField] private List<AbilityDefinition> equippedAbilities = new List<AbilityDefinition>();

    [Header("Prefab & Container")]
    [SerializeField] private GameObject actionSlotPrefab;
    [SerializeField] private Transform slotsContainer;

    private readonly List<GameObject> spawnedSlots = new List<GameObject>();

    private void Start()
    {
        RebuildSlots();
    }

    [ContextMenu("Rebuild Slots")]
    public void RebuildSlots()
    {
        if (actionSlotPrefab == null || slotsContainer == null)
        {
            Debug.LogWarning("ActionSlotSpawner: Missing prefab or container reference.");
            return;
        }

        // Clear all container children (so old/test buttons do not remain)
        for (int i = slotsContainer.childCount - 1; i >= 0; i--)
        {
            GameObject child = slotsContainer.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }
        spawnedSlots.Clear();

        // Generate a slot for each ability in the list
        foreach (var ability in equippedAbilities)
        {
            if (ability == null) continue;

            GameObject slotObj = Instantiate(actionSlotPrefab, slotsContainer);
            slotObj.name = $"{ability.displayName}Slot";

            // Set ability name and dice rules on the button text
            TMP_Text label = slotObj.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.text = $"{ability.displayName.ToUpper()}\n({ability.GetDiceRuleText()})";
            }

            // Optionally tint the background/frame if a display color is assigned
            Image bg = slotObj.GetComponent<Image>();
            if (bg != null && ability.displayColor != Color.white)
            {
                bg.color = Color.Lerp(Color.white, ability.displayColor, 0.2f);
            }

            // Automatically hook up tooltip from AbilityDefinition
            TooltipTrigger trigger = slotObj.GetComponent<TooltipTrigger>();
            if (trigger != null)
            {
                trigger.SetAbility(ability);
            }

            // Automatically hook up dice acceptance logic
            AbilityActionSlot actionSlot = slotObj.GetComponent<AbilityActionSlot>();
            if (actionSlot != null)
            {
                actionSlot.SetAbility(ability);
            }

            spawnedSlots.Add(slotObj);
        }

        AudioManager.Instance?.HookAllButtonsInScene();
    }

    public List<AbilityActionSlot> GetActiveSlots()
    {
        var list = new List<AbilityActionSlot>();
        foreach (var go in spawnedSlots)
        {
            if (go == null) continue;
            var slot = go.GetComponent<AbilityActionSlot>();
            if (slot != null) list.Add(slot);
        }
        return list;
    }
}