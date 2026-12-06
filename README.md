# Roll & Ruin

A tactical 1v1 turn-based **Dice-Placement Arena Battler** built in **Unity 6 (URP 2D)**. Each turn, you roll 3d6 and allocate them across additive, multiplicative, and conditional action slots to outmaneuver an Arena Champion with telegraphed intents.

## Core Mechanics

* **Dice Allocation & Rearrangement:** Roll **3 d6 dice** at the start of every turn. Drag and drop dice into slots or rearrange/retrieve placed dice freely before clicking **End Turn**.
* **Multi-Slots (No Die Limit per Turn):**
  * **Physical Attack (`1–6`):** Deals physical damage equal to the **sum** of all placed dice.
  * **Defense (`1–3`):** Grants temporary Armor (resets at the start of your next turn). The first die grants its face value, and each subsequent die **multiplies** the current total (`3 -> 9 -> 27`).
* **Single-Slots (Max 1 Die per Turn):**
  * **Magic (`4–6`):** Deals **4, 5, or 6 True DMG**, bypassing enemy Armor completely.
  * **Heal (`4–6`):** Restores **6, 9, or 12 HP** (up to **100 Max HP**).
  * **Burn (`1, 3, 5`):** Applies **1, 2, or 3 stacks** (max **5**). Deals **2 DMG per stack** at turn start (absorbed by Armor), decays by 1 per turn, and reduces healing received by **25%**.
  * **Poison (`1–2`):** Applies **1 or 3 stacks** (max **5**). Deals **1 True DMG per stack** at turn start, decays by 1 per turn, and reduces outgoing attack damage by **25%**.
  * **Bleed (`2, 4, 6`):** Applies **1, 2, or 3 stacks** (max **4**). Detonates when the afflicted unit performs an active attack, dealing **5 True DMG per stack** and resetting to 0.
  * **Cleanse (`1–6`):** Purges active debuffs from the player prior to attack resolution (**-1 stack** on 1–2, **-2 stacks** on 3–4, or **Full Cleanse** on 5–6).

## Combatants & AI

* **Player Gladiator:** 100 Max HP, 3d6 dice pool per turn.
* **Arena Champion:** 100 Max HP, deterministic 3-turn intent rotation (`Attack: 6 DMG` -> `Defend 5 + Bleed 1` -> `Heavy Attack: 9 DMG`) telegraphed in advance.

## Project Structure

```text
Assets/
├── Scenes/
│   └── SampleScene.unity
└── Scripts/
    ├── Core/
    │   ├── BattleManager.cs
    │   └── UnitCombat.cs
    ├── Dice/
    │   ├── DiceInstance.cs
    │   └── DiceTray.cs
    ├── Enemy/
    │   └── EnemyAIController.cs
    ├── Slots/
    │   ├── BaseActionSlot.cs
    │   ├── MultiActionSlot.cs
    │   └── SingleActionSlot.cs
    ├── Statuses/
    │   └── StatusController.cs
    └── UI/
        └── BattleHUD.cs