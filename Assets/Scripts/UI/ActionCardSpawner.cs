using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class ActionCardSpawner : MonoBehaviour
{
    [Header("Equipped Abilities (Core + Chosen Skills)")]
    [SerializeField] private List<AbilityDefinition> equippedAbilities = new List<AbilityDefinition>();

    [Header("Prefab & Container")]
    [FormerlySerializedAs("actionSlotPrefab")]
    [SerializeField] private GameObject actionCardPrefab;

    [FormerlySerializedAs("slotsContainer")]
    [SerializeField] private Transform cardsContainer;

    private readonly List<GameObject> spawnedCards = new List<GameObject>();

    private void Start()
    {
        RebuildCards();
    }

    [ContextMenu("Rebuild Cards")]
    public void RebuildCards()
    {
        if (actionCardPrefab == null || cardsContainer == null)
        {
            Debug.LogWarning("ActionCardSpawner: Missing prefab or container reference.");
            return;
        }

        // Clear all container children (so old/test buttons do not remain)
        for (int i = cardsContainer.childCount - 1; i >= 0; i--)
        {
            GameObject child = cardsContainer.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }
        spawnedCards.Clear();

        // Generate a card for each ability in the list
        foreach (var ability in equippedAbilities)
        {
            if (ability == null) continue;

            GameObject cardObj = Instantiate(actionCardPrefab, cardsContainer);
            cardObj.name = $"{ability.displayName}Card";

            // Set ability name and dice rules on the card text
            TMP_Text label = cardObj.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.text = $"{ability.displayName.ToUpper()}\n({ability.GetDiceRuleText()})";
            }

            // Assign ability icon to the child Image named "AbilityIcon"
            Transform iconTransform = cardObj.transform.Find("AbilityIcon");
            if (iconTransform != null)
            {
                Image iconImage = iconTransform.GetComponent<Image>();
                if (iconImage != null && ability.icon != null)
                {
                    iconImage.sprite = ability.icon;
                    iconImage.enabled = true;
                }
                else if (iconImage != null)
                {
                    iconImage.enabled = false;
                }
            }

            // Optionally tint the background/frame if a display color is assigned
            Image bg = cardObj.GetComponent<Image>();
            if (bg != null && ability.displayColor != Color.white)
            {
                bg.color = Color.Lerp(Color.white, ability.displayColor, 0.2f);
            }

            // Automatically hook up tooltip from AbilityDefinition
            TooltipTrigger trigger = cardObj.GetComponent<TooltipTrigger>();
            if (trigger != null)
            {
                trigger.SetAbility(ability);
            }

            // Automatically hook up dice acceptance logic
            AbilityActionCard actionCard = cardObj.GetComponent<AbilityActionCard>();
            if (actionCard != null)
            {
                actionCard.SetAbility(ability);
            }

            spawnedCards.Add(cardObj);
        }

        AudioManager.Instance?.HookAllButtonsInScene();
    }

    public List<AbilityActionCard> GetActiveCards()
    {
        var list = new List<AbilityActionCard>();
        foreach (var go in spawnedCards)
        {
            if (go == null) continue;
            var card = go.GetComponent<AbilityActionCard>();
            if (card != null) list.Add(card);
        }
        return list;
    }
}