## 1. Game Overview
* **Title:** Roll & Ruin
* **Genre:** 2D Turn-Based Dice-Placement Battler
* **Theme & Atmosphere:** Dark-fantasy 1v1 arena duel set in a ruined stone courtyard lit by flickering torches. Low-contrast, moody backgrounds keep the armored combatants, dice, and ability cards crisp and readable.
* **Platform & Tech Stack:** PC — Unity 6 (2D URP), C#, UGUI, TextMeshPro, Unity Input System.
* **Core Pitch:** Instead of hit/miss RNG, players roll **3d6** every turn and allocate them as deterministic energy into data-driven ability cards. Players balance physical/magical/true damage, armor, healing, cleansing, and status synergies against enemies driven by real-time conditional AI and reactive passives.

---

## 2. Gameplay & Combat Loop

### Turn Flow (`BattleManager`)
1. **Battle Initialization:**
   * Player (`Hero`, default `100 Max HP`) and Enemy (loaded from `EnemyDefinition`) are initialized with full HP, `0 Armor`, and cleared statuses.
   * Enemy reactive passives and custom death SFX are registered; AI rotation and rule cooldowns reset.
   * A new timestamped combat log file is started.
2. **Player Turn Start:**
   * Turn-start statuses trigger sequentially on the player (with individual VFX/SFX and tick delays).
   * If the player survives, all action cards reset and the **Dice Tray** rolls **3 × d6**.
   * The `End Turn` button becomes interactable.
3. **Planning Phase (Dice Allocation):**
   * Players assign dice freely via:
     * **Drag & Drop** onto an ability card.
     * **Click-to-select** a die, then **click** a target card.
     * **Keyboard Shortcuts:** Hover over a card and press **`1`**, **`2`**, or **`3`** to assign/return the corresponding die.
   * Clicking a placed die immediately returns it to the tray (leaving a dimmed placeholder sprite while placed).
4. **Player Resolution (`End Turn`):**
   * Occupied ability cards resolve sequentially from left to right.
   * For each card: **Cast VFX/SFX** → optional **Projectile** flight → **Effect Execution & Status Application** → **Hit VFX/SFX**.
5. **Enemy Turn:**
   * Turn-start statuses trigger sequentially on the enemy.
   * If alive, `EnemyAIController` evaluates its **real-time conditional rules** and **default rotation** to choose and execute its move sequence.
6. **Victory / Defeat:**
   * When either unit reaches `0 HP`, death SFX plays. After a short delay (`endScreenDelay`), background music fades out, the Victory/Defeat stinger plays, and the Result Overlay appears (`Restart` / `Main Menu`).

---

## 3. Game Systems & Mechanics

### 3.1 Ability System (`AbilityDefinition` & `AbilityExecutor`)
All player and enemy actions are defined as modular **ScriptableObjects** supporting multiple chained effects (`AbilityEffectStep`).

* **Card Types:**
  * **Single-Use Cards:** Lock after **1 die** is placed. Can map exact die values or ranges to specific power/stack outcomes (`powerByDie`, `stackByDie`).
  * **Multi-Use Cards:** Accept multiple dice per turn (optional `maxDiceCount`, where `0` = unlimited). Values combine via **Sum** or **Multiply**, with optional **Combo Bonuses** (`minDiceCount` → `+bonusValue` and/or `×multiplier`).
* **Dice Requirements (`DiceRequirementType`):**
  * `Any` (1–6)
  * `Range` (`minDieValue` – `maxDieValue`)
  * `SpecificValues` (exact allowed array, e.g., odd/even)
* **Effect Types (`AbilityEffectType`):**
  * `Damage` (Physical, Magical, or True)
  * `Armor` (grants temporary armor, capped by `maxArmor`, default `50`)
  * `StripArmor` (removes enemy armor directly)
  * `Heal` (restores HP, modified by `incomingHealMultiplier`)
  * `Cleanse` (removes a percentage of total active debuff stacks, ordered by `cleansePriority`)
  * `ApplyStatus` (applies buffs/debuffs with optional die-value scaling)
* **Damage Types (`DamageType`):**
  * **Physical (`#F2A33A`):** Absorbed 1:1 by Armor.
  * **Magical (`#5CA8E6`):** Mitigated by Armor (distinct visual/log color).
  * **True (`#FFFFFF`):** Bypasses Armor completely and hits HP directly.

### 3.2 Status Effect System (`StatusDefinition` & `StatusController`)
Statuses are data-driven ScriptableObjects indexed in `StatusDatabase`.

* **Trigger Timings (`StatusTriggerTiming`):**
  * `TurnStart`: Executes sequentially at the start of the owner's turn (e.g., **Burn**, **Poison**, **Regeneration**).
  * `OnActiveAttack`: Detonates before an outgoing `Damage` effect lands (e.g., **Bleed**).
  * `Passive`: Modifies math continuously while active (e.g., **Clarity**).
* **Stacking & Decay:**
  * Configurable `maxStacks` (`0` = unlimited), `decayPerTrigger`, or `clearAllOnTrigger`.
  * `isDebuff` and `cleansePriority` determine how **Cleanse** removes stacks.
* **Passive Modifiers:**
  * `outgoingDamageMultiplier` (scales outgoing damage, e.g., Poison weakening attacks).
  * `incomingHealMultiplier` (scales incoming healing, e.g., Burn reducing healing received).
  * **Clarity:** Hardcoded interaction reducing newly applied debuff stacks by **50%** (`FloorToInt`). If reduced to `0`, the debuff is blocked completely.

### 3.3 Dynamic Enemy AI & Passives (`EnemyDefinition`, `EnemyAIController`)
Enemies do **not** telegraph future intents in advance (`enemyIntentText` is intentionally hidden in `BattleHUD`), because decisions are evaluated in real time on the enemy's turn.

* **Default Action Sequence (`rotation`):** Ordered list of `EnemyMoveSet` turns (each containing one or more `AbilityDefinition` actions executed sequentially).
* **Conditional AI Rules (`EnemyConditionalRuleDefinition`):** Checked by **highest priority first** before falling back to the default rotation. Each rule supports a `cooldownTurns` timer:
  * `None`
  * `SelfHPBelowPercent` / `SelfHPAbovePercent`
  * `SelfHasAnyDebuff` / `SelfDebuffStacksAtLeast`
  * `TargetHPBelowPercent`
* **Reactive Passives (`ReactivePassive`):** Trigger automatically when taking damage, with `maxUses` and a linked `abilityToTrigger`:
  * `BelowHpPercent`: Triggers when projected HP drops to or below the threshold.
  * `OnLethalDamage`: Prevents death (clamps HP to `1`) and triggers the passive ability (e.g., *Second Wind*).

---

## 4. UI, UX & Controls

* **Main Menu (`MainMenu`):**
  * **Play** (loads `TestFight`), **Instructions**, **Options** (Master / SFX / Music volume sliders saved in `PlayerPrefs`), and **Quit**.
* **Battle Screen (`TestFight`):**
  * **Top Bar:** Turn Banner (`YOUR TURN` / `ENEMY TURN` / `VICTORY!` / `DEFEAT`), Pause button, and scrollable **Combat Log** (rich-text in-game + plain-text export to `Application.persistentDataPath/CombatLogs`).
  * **Unit HUDs (Player & Enemy):** Status Icon row (with stack count & dynamic tooltips), Unit Name positioned directly above the bar, **Delayed HP Bar** (white drain effect on damage, instant fill on heal) with centered `CurrentHP/MaxHP` text, and conditional Armor Badge (visible only when `Armor > 0`).
  * **Bottom Console:** Dice Tray (`3 × d6`), dynamically spawned Ability Cards (`ActionCardSpawner`: icon, name, dice rule, live effect preview, hover tooltips), and `End Turn` button.
* **Pause Menu (`Esc`):** Resume, How to Play, Options, Restart Fight, Return to Main Menu, Quit.
* **Dynamic Tooltips (`TooltipUI` & `TooltipFormatter`):** Follow the cursor clamped to screen bounds, automatically highlighting keywords (`Physical DMG`, `Magical DMG`, `True DMG`, `Armor`, `HP`, `debuff stacks`, and all registered status names from `StatusDatabase`).

---

## 5. Audio & Visual Feedback

* **Audio Manager (`AudioManager`):** Persistent singleton across scenes managing Music, SFX, and UI AudioSources, volume persistence (`PlayerPrefs`), scene-based music switching, fade-outs on battle end, pitch jitter, and automatic button click hooking (skipping dice and action cards).
* **Combat VFX (`CombatFX`, `ProjectileVFX`, `VfxOffset`):** Canvas-space spawning for cast VFX, parabolic arc projectiles (`projectileSpeed`, `projectileArc`), hit VFX, and status apply/trigger VFX. Custom offsets per prefab via `VfxOffset`.
* **Unit Feedback (`UnitVisualFX`, `FloatingTextSpawner`):** Hit shake (scaled by damage), color flash (red/white/blue/green/gold), and upward-drifting floating combat text (`-DMG`, `BLOCKED`, `+ARMOR`, `+HP`, passive triggers).

---

## 6. Technical Architecture

### Key Script Structure (`Assets/Scripts/`)
    Assets/
    ├── Editor/           # Custom Inspectors & Property Drawers for Abilities, Enemies, Statuses
    └── Scripts/
        ├── Abilities/    # AbilityDefinition (SO), AbilityExecutor (static runner)
        ├── Cards/        # BaseActionCard (input/drag/keyboard), AbilityActionCard (math/preview)
        ├── Core/         # AudioManager, BattleManager, CombatFX, UnitCombat, UnitVisualFX
        ├── Dice/         # DiceInstance (drag/placeholder/sprites), DiceTray (pool/selection)
        ├── Enemy/        # EnemyAIController, EnemyDefinition (SO), EnemyConditionalRuleDefinition (SO)
        ├── FX/           # ProjectileVFX, VfxOffset
        ├── Statuses/     # StatusController, StatusDatabase (SO), StatusDefinition (SO)
        └── UI/           # ActionCardSpawner, BattleHUD, CombatLog, DelayedHPBar, FloatingText,
                          # MainMenuController, OptionsPanelController, PauseMenuController,
                          # StatusIconUI, TooltipFormatter, TooltipTrigger, TooltipUI