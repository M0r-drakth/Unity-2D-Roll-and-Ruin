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

        // Wyczyść wszystkie dzieci kontenera (żeby stare/testowe guziki nie zostawały)
        for (int i = slotsContainer.childCount - 1; i >= 0; i--)
        {
            GameObject child = slotsContainer.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }
        spawnedSlots.Clear();

        // Wygeneruj guzik dla każdej umiejętności z listy
        foreach (var ability in equippedAbilities)
        {
            if (ability == null) continue;

            GameObject slotObj = Instantiate(actionSlotPrefab, slotsContainer);
            slotObj.name = $"{ability.displayName}Slot";

            // Ustaw nazwę i zasady kości na tekście przycisku
            TMP_Text label = slotObj.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.text = $"{ability.displayName.ToUpper()}\n({ability.GetDiceRuleText()})";
            }

            // Opcjonalnie pokoloruj lekko tło/ramkę, jeśli ma przypisany kolor
            Image bg = slotObj.GetComponent<Image>();
            if (bg != null && ability.displayColor != Color.white)
            {
                bg.color = Color.Lerp(Color.white, ability.displayColor, 0.2f);
            }

            // Automatycznie podepnij tooltip z AbilityDefinition
            TooltipTrigger trigger = slotObj.GetComponent<TooltipTrigger>();
            if (trigger != null)
            {
                trigger.SetAbility(ability);
            }

            // Automatycznie podepnij logikę przyjmowania kości
            AbilityActionSlot actionSlot = slotObj.GetComponent<AbilityActionSlot>();
            if (actionSlot != null)
            {
                actionSlot.SetAbility(ability);
            }

            spawnedSlots.Add(slotObj);
        }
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