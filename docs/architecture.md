# Echoes of Celestya prototype architecture

[Back to the README](../README.md)

**What survives a retry?** The hero, the deck including rewards, and the enemy lineup stay the same. Health, mana, card piles, and enemy intents start over. The scene boundary explains why.

```text
Game  (stays loaded throughout the run)
├── GameFlowSystem          Switches panels and requests music changes
├── GameSession             Holds options and the current RunState
├── EncounterSystem         Chooses the enemy lineup
├── BattleSceneController   Loads and unloads Battle
└── RewardSystem            Offers cards and records the player's choice

Battle  (loaded once per attempt)
├── MatchSetupSystem        Initializes the fight from the run or scene defaults
├── BattleFlowSystem        Tracks PLAYING, VICTORY, or DEFEAT
├── ActionSystem            Resolves actions and their reactions in order
├── CardSystem              Owns the draw pile, hand, and discard pile
├── IHandPresenter          Displays the hand through the selected presenter
└── Combat systems          Manage turns, mana, damage, healing, and statuses
```

The trees in this guide group components by responsibility. For the exact GameObject hierarchy, open [Game](../Assets/Scenes/Game.unity) or [Battle](../Assets/Scenes/Battle.unity) in Unity.

## Following a run

```mermaid
flowchart TD
    Menu["Game · Menu and options"] --> Hero["Select a hero"]
    Hero -->|Create RunState| Map["World map"]
    Map -->|Choose a battle| Encounter["Roll and store the enemy lineup"]
    Encounter -->|Load Battle additively| Fight["Battle · Combat"]
    Fight -->|Defeat| Retry["Retry with the stored lineup"]
    Retry -->|Reload Battle| Fight
    Fight -->|Victory and Continue| Rewards["Game · Choose a reward"]
    Rewards -->|Add the card and mark the battle complete| Map
```

1. [GameFlowSystem](../Assets/_Scripts/Systems/GameFlowSystem.cs) switches between menu, options, hero selection, map, and reward panels. [GameSession](../Assets/_Scripts/Systems/GameSession.cs) holds the energy and counterattack settings. Selecting a hero creates a [RunState](../Assets/_Scripts/Models/RunState.cs) with a snapshot of those settings.
2. [MapUI](../Assets/_Scripts/UI/MapUI.cs) calls `IsBattleAvailable(index)` whenever the map opens. The first battle starts unlocked. Each subsequent battle requires completion of the previous one. Completed battles stay closed.
3. [BattleSceneController](../Assets/_Scripts/Systems/BattleSceneController.cs) checks availability again. [EncounterSystem](../Assets/_Scripts/Systems/EncounterSystem.cs) picks one to three enemies within the configured limits. The same enemy type can appear more than once. The controller stores the battle index and lineup in the run, loads `Battle` alongside `Game`, and calls [MatchSetupSystem.SetupBattle](../Assets/_Scripts/Systems/MatchSetupSystem.cs).
4. [BattleFlowSystem](../Assets/_Scripts/Systems/BattleFlowSystem.cs) displays the result. **Retry** reloads `Battle` using the saved lineup and current deck. The opening hand can change because the new attempt draws cards again.
5. **Continue** unloads `Battle` and opens the reward panel in `Game`. [RewardSystem.SelectReward](../Assets/_Scripts/Systems/RewardSystem.cs) adds the chosen card to the deck, calls `CompleteCurrentBattle()`, and returns to the map. **Picking the reward unlocks the next battle.**

### Testing Battle on its own

Open `Battle` directly in the Unity Editor. When there is no `GameSession`, `MatchSetupSystem` uses the hero, enemies, and counterattack setting assigned in the scene, plus the defaults in [EnergySettings](../Assets/_Scripts/Models/EnergySettings.cs). The result button reloads the scene. To test rewards or map progression, start from `Game`.

## Who owns the data?

| Lifetime | Owner | Examples |
|---|---|---|
| Project | [ScriptableObject definitions](../Assets/_Scripts/Data/) and [assets](../Assets/Data/) | `HeroData.Deck` defines the starting deck. `CardData` describes a card. |
| Session | `GameSession` in `Game` | [BattleOptionsUI](../Assets/_Scripts/UI/BattleOptionsUI.cs) updates the settings used for the next run. |
| Run | `GameSession.CurrentRun` | `CurrentDeck`, `CurrentEnemies`, `CurrentEncounter`, `BattleCompleted`, and the settings copied at hero selection. |
| Battle attempt | [CardSystem](../Assets/_Scripts/Systems/CardSystem.cs), [ManaSystem](../Assets/_Scripts/Systems/ManaSystem.cs), and [CombatantView](../Assets/_Scripts/Views/CombatantView.cs) | Card piles, available mana, health, and status stacks. |

### Why two copies of the same card can be played separately

Imagine a hero who starts with Fireball and Shield, then chooses a second Fireball as a reward.

```text
HeroData.Deck             [Fireball, Shield]
                                │ copy the list at hero selection
                                ▼
RunState.CurrentDeck      [Fireball, Shield]  +  Fireball reward
                                │ create one Card per entry at battle setup
                                ▼
CardSystem                [Card A, Card B, Card C]
                              │       │       │
                              │       └───────┼──► Shield CardData
                              └───────────────┴──► Fireball CardData
```

`RunState` copies the list and keeps references to the original assets. Adding a reward leaves `HeroData.Deck` intact. Editing a shared `CardData` asset would affect every user of that asset.

[Card](../Assets/_Scripts/Models/Card.cs) instances A and C have separate identities. Playing A leaves C in the hand if both were drawn. This is why a presenter must identify a card by its runtime instance, even when two cards have the same title and artwork.

## How a card moves through combat

### Drawing and discarding

`CardSystem` owns the piles and delegates presentation through [IHandPresenter](../Assets/_Scripts/Interfaces/IHandPresenter.cs). The **Hand Presenter** field in `Battle` selects the implementation. See [Switching hand presenters](../README.md#switching-hand-presenters) for setup. The diagram below follows [NativeHandPresenter](../Assets/_Scripts/Presenters/NativeHandPresenter.cs).

```text
CardSystem
└── IHandPresenter
    └── NativeHandPresenter
        ├── Draw
        │   ├── CardViewCreator creates a CardView for this Card
        │   ├── CardVisual renders the title, cost, description, and art
        │   └── HandView arranges the cards along a spline
        └── Discard
            ├── HandView removes the matching view
            ├── onRemoved adds the Card to CardSystem's discard pile
            └── The presenter animates the view, then destroys it
```

The callback matters because the card enters the discard pile before its animation finishes. Both playing a card and ending the turn use this path.

### Playing a targeted damage card

[NativeCardPointer](../Assets/_Scripts/Views/NativeCardPointer.cs) checks whether the player can interact. The player can pick up a card even when mana is low. On release, [ManualTargetSystem](../Assets/_Scripts/Systems/ManualTargetSystem.cs) identifies the enemy and the pointer checks the cost. Cards with automatic targeting require a drop in the play zone.

```mermaid
sequenceDiagram
    participant P as NativeCardPointer
    participant C as CardInteractionService
    participant A as ActionSystem
    participant S as CardSystem
    participant V as NativeHandPresenter
    P->>C: Play(card, enemy)
    C->>A: Perform(PlayCardGA)
    A->>S: PlayCardPerformer
    S->>V: Discard(card, onRemoved)
    V-->>S: onRemoved(card)
    Note over S,V: Wait for the discard animation
    S->>A: AddReaction(SpendManaGA)
    S->>A: AddReaction(PerformEffectGA)
```

[ActionSystem](../Assets/_Scripts/General/ActionSystem/ActionSystem.cs) runs one root action at a time. For each [GameAction](../Assets/_Scripts/General/ActionSystem/GameAction.cs), it processes `PRE` reactions, runs the registered coroutine and its reactions, then processes `POST` reactions. Each reaction completes its own cycle before the next sibling starts.

The sequence above queues the cost and the effect. The tree below shows how the engine resolves them for a single damage effect.

```text
PlayCardGA
├── SpendManaGA                ManaSystem updates the available mana
└── PerformEffectGA            EffectSystem asks the effect for an action
    └── DealDamageGA           DamageSystem applies damage to the target
        └── KillEnemyGA        Only if the enemy dies
            └── Victory        Only if the last enemy was removed
```

[EffectSystem](../Assets/_Scripts/Systems/EffectSystem.cs) uses the effect's `GetGameAction` method. [DealDamageEffect](../Assets/_Scripts/Effects/DealDamageEffect.cs) calculates the amount, [DamageSystem](../Assets/_Scripts/Systems/DamageSystem.cs) applies it, and `EnemySystem` handles enemy removal.

## End of turn and enemy intents

[EndTurnButtonUI](../Assets/_Scripts/UI/EndTurnButtonUI.cs) starts `EnemyTurnGA`. Its phases coordinate several systems.

| Phase | What happens |
|---|---|
| Before enemy actions | [HeroSystem](../Assets/_Scripts/Systems/HeroSystem.cs) removes one stack of the hero's attack debuff and queues a full hand discard. |
| For each living enemy | [EnemySystem](../Assets/_Scripts/Systems/EnemySystem.cs) queues burn damage, if present, followed by the prepared intent. An enemy that dies from burn skips its intent. |
| Preparing the next intents | Surviving enemies that started the turn with an attack buff lose one stack. The system then prepares the next intents. |
| After enemy actions | `HeroSystem` queues any hero burn damage and a five-card draw. `ManaSystem` requests an energy refill according to the run settings. |

```mermaid
flowchart TD
    Definition["EnemyIntentData · type and icon"] --> Option["EnemyIntentOption · values and targeting"]
    Option --> Select["EnemySystem chooses an available option"]
    Select -->|Option available| Intent["EnemyIntent · prepared action"]
    Select -->|Valid options exist but none can be used| Wait["Wait"]
    Intent --> Display["EnemyView shows the intent"]
    Wait --> Display
    Display --> Execute["ExecuteEnemyIntentGA checks the enemy and battle state"]
```

[EnemyIntentData](../Assets/_Scripts/Data/EnemyIntentData.cs) can be shared across enemies. Each [EnemyIntentOption](../Assets/_Scripts/Data/EnemyIntentOption.cs) supplies the enemy-specific values. The resulting [EnemyIntent](../Assets/_Scripts/Models/EnemyIntent.cs) is the action the player sees before the enemy acts. An enemy needs at least one valid option. An empty or invalid configuration raises an error during selection.

[Perks](../Assets/_Scripts/Models/Perk.cs) use the same reaction mechanism. For example, [OnEnemyAttackCondition](../Assets/_Scripts/PerkConditions/OnEnemyAttackCondition.cs) listens for `AttackHeroGA`. A counterattack requires an executed attack, a living attacker and hero, and a battle still in progress.

## Card Controller Pro integration

[CCPHandPresenter](../Assets/_Scripts/Integrations/CCP/CCPHandPresenter.cs) implements the same draw and discard contract as the native presenter. Use [Battle](../Assets/Scenes/Battle.unity) to test card input, animations, costs, effects and discards.

```text
CardSystem
└── IHandPresenter
    ├── NativeHandPresenter          Spline layout and native pointer input
    └── CCPHandPresenter             GameObject cards and CCP input
        ├── HandGroup                Arranges the fan and runs StraightenHoverAnimation
        ├── PlayZone → DropArea      CardDropZone identifies PlayGroup as the destination
        └── CCPCard prefab           One view per drawn Card
            ├── CCP.Card             Handles input and animation
            ├── CCPCardBinding       Holds the runtime Card and its presenter
            └── CardFace
                └── CardVisual       Renders the same data as the native hand
```

[CCPCardProfile](../Assets/_Scripts/Integrations/CCP/CCPCardProfile.cs) defines two shared interaction profiles. Create a game `CardData` asset for each card design. The presenter picks the profile at draw time.

| Card requirement | Shared profile | Confirmation |
|---|---|---|
| No manual target | `CCP_Auto` | `Use` calls `OnUsed` with `PlayGroup` when dropped on `DropArea`. |
| Player picks an enemy | `CCP_Target` | `TargetedUse` calls `OnTargetedUseAny`. The profile finds `EnemyView` through the target’s `CardTarget` component. |

Both callbacks call [CardInteractionService.TryPlay](../Assets/_Scripts/Systems/CardInteractionService.cs). It checks the hand, interaction state, mana and target before dispatching `PlayCardGA`. Both profiles disable **Auto Destroy On Use**. On success, the presenter handles the discard animation. If confirmation fails after CCP has removed the view, `RecoverAfterUse` checks the runtime hand on the next frame and restores the view at its original index if the card is still in hand.

With **Default Focus** off, the presenter receives navigation when the hand contains cards and the EventSystem has no selection. The first directional input focuses the last card. CCP handles subsequent moves. `EndTurnButtonUI` releases its own selection even when the game rejects the click, so keyboard navigation can resume after the enemy turn.

## Where to make a change

| Goal | Start here |
|---|---|
| Change the enemies offered on the map | Edit the `EncounterSystem` pool in `Game`. For standalone tests, edit the `MatchSetupSystem` enemy list in `Battle`. |
| Change battle unlock rules | Update `RunState.IsBattleAvailable`. Both the map and the scene loader consult it. |
| Add a card using existing effects | Create a `CardData` asset and reference it in a hero deck or the reward pool. |
| Add an effect | Implement an [effect](../Assets/_Scripts/Effects/) that creates a [game action](../Assets/_Scripts/GameActions/). If the action type is new, register its coroutine in the owning system and detach it in `OnDisable`. |
| Change how cards look or move | See [CardVisual](../Assets/_Scripts/Views/CardVisual.cs) for the contents and the active presenter for motion. |
