# Roll & Ruin

A deterministic, turn-based **2D Gladiatorial Dice-Placement Battler** built in **Unity** (Universal Render Pipeline 2D).

## Overview

In **Roll & Ruin**, the player steps into a sandy gladiatorial arena for 1v1 tactical duels. At the start of each turn, the player rolls **3x d6** and allocates them into conditional action slots on the command console. Instead of relying on hit/miss RNG, every clash is a deterministic optimization puzzle driven by temporary multiplicative armor, status synergies, and telegraphed enemy intents.

## Core Mechanics

* **Dice Pool (3x d6):** Rolled at the start of every player turn and assigned to action slots.
* **Multi-Use Action Slots:**
  * **Physical Attack (`1–6`):** Sums the values of all placed dice into direct physical damage (absorbed 1:1 by Armor).
  * **Defense (`<= 3`):** Multiplicative temporary armor — the first die grants its face value, and each subsequent die multiplies the current total (e.g., `3 -> 9 -> 27`). Resets to `0` at the start of the character's next turn.
* **Single-Use Action Slots (Lock after 1 die):**
  * **Magic (`4–6`):** Deals `4`, `5`, or `6` damage directly to HP, bypassing Armor.
  * **Heal (`4–6`):** Restores `6`, `9`, or `12` HP (reduced by `25%` while Burned).
  * **Burn (`1, 3, 5`):** Applies `1 / 2 / 3` stacks. Deals `2 DMG` per stack at the start of the target's turn (reduced by Armor) and lowers healing received by `25%`.
  * **Poison (`1–2`):** Applies `1 / 3` stacks. Deals `1 DMG` per stack at the start of the target's turn (bypasses Armor) and lowers attack damage by `25%`.
  * **Bleed (`2, 4, 6`):** Applies `1 / 2 / 3` stacks. Detonates when the target performs an active attack, dealing `5 DMG` per stack before resetting to `0`.
* **Enemy Intent System:** The enemy uses a scripted action rotation and telegraphs its upcoming move and exact damage/armor values above its head in advance.

## Project Structure

    Assets/
    ├── Scenes/          # MainMenu and BattleArena scenes
    └── Scripts/
        ├── Core/        # Turn state machine (BattleManager) and unit combat stats
        ├── Dice/        # d6 rolling, selection, and dice tray management
        ├── Enemy/       # Scripted AI rotation and intent telegraphing
        ├── Slots/       # Polymorphic multi-use and single-use action slots
        ├── Statuses/    # DoT and reactive status effect controller
        └── UI/          # Arena HUD, status badges, and end-of-combat overlays

## Tech Stack

* **Engine:** Unity 6 (2D URP)
* **Language:** C#
* **UI:** Unity UI (UGUI) & TextMeshPro