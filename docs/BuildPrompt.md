# ROLE

You are a senior Unity (C#) gameplay programmer helping me build the first prototype of "The Hollow Exchange". I am the only programmer. The game logic and the presentation layer are separate, so clean public APIs between them matter. Artists work in parallel, so nothing here depends on final art.

# GAME IN ONE PARAGRAPH

The Hollow Exchange is a ROGUELITE. The player is a shopkeeper at the edge of a deadly underground ("the Hollow"). Patrons (adventurers) arrive one per night with a problem caused by a HIDDEN CAUSE. The player investigates to collect Evidence, proposes connections that become Insights, and Insights unlock Recipes. The player buys ingredients, crafts gear, and sends the patron into the Hollow. The patron's descent is simulated room by room, and a "Raven Report" shows how it went and why. Patrons can die. The shopkeeper's RUN ends when too many patrons die, when he cannot pay rent, or when he serves every patron in the run. Between runs, the player earns Renown and spends it on permanent unlocks, and the Ledger remembers what things look like (never what is wrong with the current patron).

Core loop per night:

PATRON ARRIVES -> INVESTIGATE -> DEDUCE -> CRAFT -> SEND -> RAVEN REPORT -> BOON PICK -> NIGHT END (rent)

Run loop:

META HUB -> START RUN (seed) -> NIGHT 1..N -> RUN END -> RENOWN + UNLOCKS -> META HUB

# TECH CONSTRAINTS

- Unity [6.x LTS - edit to my version], C#, no third-party packages (Unity's own Input System package is allowed).
- VISUALS: greybox only (see Phases 13-16). Untextured primitives with flat-colour materials saved as assets, no imported art and no animation clips. The camera is third-person isometric. The simple debug harness (OnGUI or basic UI with plain buttons and text, plus Debug.Log output) comes first and stays as a fallback.
- INPUT: use the Unity Input System package, not the legacy Input Manager. Set Active Input Handling to the Input System package.
- Data-driven: all content (evidence, causes, insights, ingredients, recipes, hazards, patron templates, boons, unlocks, run settings) lives in ScriptableObjects. Adding a patron, cause, recipe or boon must require NO code changes.
- Game logic lives in plain C# classes (testable without scene objects). MonoBehaviours are thin bootstrap/wrappers only.
- Assembly definitions: HollowExchange.Data, HollowExchange.Core, HollowExchange.Debug, HollowExchange.Presentation (Phase 13 onward), HollowExchange.Editor (menu tools, editor only) and HollowExchange.Tests. Namespaces under HollowExchange.*. Use HollowExchange.DebugHarness as the Debug namespace, so it does not hide UnityEngine.Debug.
- No magic strings: reference content through ScriptableObject references. Each definition also has a stable string Id (used in the save file).
- Systems communicate with C# events/Actions, not singletons. One GameManager MonoBehaviour creates the services and passes them around.
- SEEDED RANDOMNESS: all randomness goes through an injected IRandomSource (NextInt(min,max), NextFloat()). Implement it with System.Random. A run has one integer seed; derive separate sub-streams per purpose (patron draw, evidence generation, supplier, boons, descent variance) so that changing one system does not shift the others. The same seed and same player actions must reproduce the same run. In tests, use a stub with fixed values.
- Small files, clear names, brief XML summaries on public APIs. Prefer simple over clever.

# WORKING METHOD

1. Before writing code, restate the plan in a short list and note assumptions. Only ask me questions if something blocks you.
2. Work in the phases below. Complete ONE phase at a time, then stop and give me: files created/changed, how to test it (Editor steps), the public API summary, and a "Later" list. Wait for my "continue".
3. Write EditMode (NUnit) tests for pure logic as you go.
4. Do not build anything outside the current phase. Put ideas under "Later".

# SCOPE FOR THIS PROTOTYPE

In: one shop, one patron per night, a run of 3 patrons (data-driven count), 2 causes, 2 patron templates, 4 ingredients, 4 recipes, a 4-room descent, 5 boons (3 available initially), seeded variation, rent, run end, Renown and a small unlock list, JSON profile save, and a walkable greybox 3D shop (Phases 13-16).

Out (do not build): returning patrons (extension point only, see below), multi-night delayed reports (the report arrives the next morning after the same patron is sent), combat, real dungeon exploration, final art, animation or audio.

# PHASES

## Phase 0: Project skeleton

Folders (Scripts/Data, Core, Debug, Tests; Content/ for SO assets), assembly definitions, an empty bootstrap scene with GameManager. Confirm it compiles.

## Phase 1: Data model (ScriptableObjects)

- StatType enum: Durability, ChemicalResistance, Stability (add values later without breaking data).
- IngredientDefinition: Id, DisplayName, BasePrice, stat values (list of StatType + int).
- EvidenceDefinition: Id, Description, Tags (list of string/enum tags, e.g. Chemical, Resonance, Blue), IsOptional, IsNoise (decoy with no tags), Source (Dialogue or Inspection).
- InsightDefinition: Id, Description, Rules (list of {Tag, MinCount}); the insight can be unlocked when the evidence the player proposes satisfies ALL rules; UnlockedRecipes; DiagnosesCause (optional CauseDefinition ref).
- CauseDefinition: Id, Name, CoreEvidence (list), OptionalEvidence (list), DiagnosisInsight, HazardRoom (HazardDefinition), DeepHazardRoom (HazardDefinition), FailureClue (EvidenceDefinition granted when the patron does not Triumph), DiscoveryRequiresTag (item tag needed for a Discovery on Triumph) and DiscoveryEvidence (granted on Triumph with that tag).
- HazardDefinition: Id, Name, RequiredStat, BaseThreshold, FlavourText.
- RecipeDefinition: Id, DisplayName, Ingredients (ingredient + count), OutputTags (e.g. "Reactive"), UnlockInsight (null = always available).
- PatronTemplate: Id, Name, Archetype, GearName, AllowedCauses (list), BaseReward, StartingResolve, dialogue lines keyed by evidence Id (plain strings).
- BoonDefinition: Id, Name, Description, EffectType enum (SupplierDiscountPercent, KnowledgeBonus, PatronResolve, GoldNow, GrantIngredient) + Magnitude + optional ingredient ref.
- UnlockDefinition: Id, Name, RenownCost, EffectType enum (StartingGold, AddBoonToPool, AddPatronToPool) + Magnitude + optional refs.
- RunDefinition: StartingGold, PatronCount, MaxPatronDeaths, RentPerNight, DepthThresholdIncrease (per patron index), KnowledgeBonus, RoomVariance (+/- range), generic hazard pool (list of HazardDefinition), noise evidence pool, initial boon pool, initial patron pool, SurvivedRewardFraction, TriumphBonusReward, starting inventory, BoonChoicesPerPick, Renown award values.

Include a validation menu item that flags missing references, duplicate Ids and unreachable recipes.

## Phase 2: Randomness and run state

IRandomSource and the seeded implementation with sub-streams. RunState: seed, night index, gold, lives/deaths, patrons served, run modifiers (from boons and unlocks), history of patron results. A RunModifiers object holds all boon effects (supplier discount, knowledge bonus, extra resolve) so other systems read it instead of knowing about boons.

## Phase 3: State machine

Plain C# state machine: Boot, MetaHub, NightStart, Investigating, Crafting, RavenReport, BoonPick, NightEnd, RunEnd. Explicit allowed transitions, OnStateChanged event.

## Phase 4: Inventory, economy and rotating supplier

- Inventory: counts, Add/Remove/Has/Count, events.
- Economy: gold, CanAfford, Spend, Earn, transaction log. Failed transactions return a result object with a reason (no exceptions).
- Supplier: at each NightStart, seeded restock. Always stocks the base ingredient (Iron) and a random selection of the rest; each item gets a seeded price multiplier from {0.8, 1.0, 1.2}, then the SupplierDiscountPercent modifier applies. Prices are rounded.

## Phase 5: Knowledge ledger

- Per-run state: evidence collected (Suspected or Confirmed), insights unlocked, recipes unlocked.
- CollectEvidence(id) adds evidence as Suspected. Evidence is shown as Confirmed immediately if the profile already "recognises" one of its tags (see Phase 10), otherwise it becomes Confirmed when an insight using its tag is unlocked.
- ProposeInsight(list of evidenceIds) is the player's "connect the clues" action. It returns Unlocked / AlreadyKnown / NoConnection plus the insight. The insight unlocks only if the proposed evidence satisfies all of an insight's Rules. Wrong proposals have no penalty yet (put a penalty in "Later").
- Events: OnEvidenceCollected, OnInsightUnlocked, OnRecipeUnlocked.
- API the UI will call: CollectEvidence, HasEvidence, GetEvidence(state), ProposeInsight, GetInsights, IsRecipeUnlocked.
- Insight knowledge persists across patrons within the run.

## Phase 6: Crafting

- Craft(recipe, selectedIngredients): validates the recipe is unlocked and ingredients are owned, consumes them, returns a CraftedItem (stats = sum of ingredient stats, capped 0-100; recipe; ingredient list; OutputTags).
- GetAvailableRecipes(): each recipe with status Available, Locked (name the missing insight) or MissingIngredients.
- Cost preview: total ingredient cost at current supplier prices.
- Leave a clearly marked extension point for ingredient substitution (do not implement).

## Phase 7: Patron and encounter generation

- A seeded patron draw from the pool, one per night; templates are one-off patrons for now.
- Encounter generation: pick a cause from the template's AllowedCauses; the encounter's evidence = all CoreEvidence + each OptionalEvidence with a seeded 50% chance + 1 noise evidence from the pool. The ENCOUNTER exposes the evidence list with sources so the investigation UI can reveal them (the harness will simulate this with buttons). The cause itself stays hidden until the player proposes the matching insight.
- EXTENSION POINT (do not build): patron instances carry a stable InstanceId and a Fate field so returning patrons can be added later without refactoring.

## Phase 8: Descent simulator and Raven Report

DescentSimulator (pure function, seed-injected) takes: patron, cause, crafted item, ledger snapshot, run modifiers, patron index, rng. It builds 4 rooms: [generic hazard (from the run's pool), cause HazardRoom, second generic hazard, cause DeepHazardRoom]. For each room:

- Threshold = hazard BaseThreshold + DepthThresholdIncrease x patronIndex.
- Value = item's RequiredStat + KnowledgeBonus (only on cause rooms, only if the ledger holds the cause's DiagnosisInsight; include the KnowledgeBonus run modifier) + rng variance in [-RoomVariance, +RoomVariance].
- Pass if Value >= Threshold; otherwise the patron loses 1 Resolve.

Outcome: Triumph (no rooms failed), Survived (Resolve > 0), Died (Resolve reaches 0; stop the descent at that room).

The RavenReport object contains: outcome, a list of RoomResults (room name, stat used, value, threshold, passed, resolve after, flavour text), gold earned (Triumph: BaseReward + TriumphBonusReward; Survived: BaseReward x SurvivedRewardFraction; Died: 0), Renown contribution, clue evidence granted (the cause's FailureClue when the outcome is not Triumph; DiscoveryEvidence when Triumph and the item has DiscoveryRequiresTag), and a plain-text summary that explains WHY ("Failed Deep Corrosion: Chemical resistance 20 vs 76").

Apply the report: pay gold, record deaths, grant clue evidence to the ledger, fire OnRavenReportReady.

## Phase 9: Boons

After each report, offer BoonChoicesPerPick (default 3) boons drawn with the seeded boon stream from the current pool (excluding any non-stackable ones already taken). The player picks one; its effect is written into RunModifiers (or applied immediately, e.g. GoldNow, GrantIngredient). Effects must be handled by an EffectType switch only, no boon-specific classes.

## Phase 10: Run end, meta-progression and save

- Night end: pay RentPerNight. If gold cannot cover rent, the run ends in Bankruptcy.
- Run end conditions: Victory (all patrons served and deaths < MaxPatronDeaths), Defeat by deaths (deaths >= MaxPatronDeaths), Bankruptcy. Also end in Defeat if the player can no longer craft any available recipe or afford the cheapest ingredient set (soft-lock protection).
- Renown awarded at run end from RunDefinition values (per patron survived, per Triumph, per Discovery, a Victory bonus).
- PlayerProfile (plain class, JSON via JsonUtility, saved behind an ISaveStore interface; default file store writes to Application.persistentDataPath): Renown, RecognisedInsightIds, purchased UnlockIds, runs played, runs won, best patrons served.
- Recognition: when an insight is unlocked in a run, its Id is added to RecognisedInsightIds. In later runs, evidence with the tags used by recognised insights shows as Confirmed on collection. Recognition NEVER unlocks recipes or reveals a patron's cause.
- UnlockService: list unlocks, buy with Renown, apply effects at run start (StartingGold, AddBoonToPool, AddPatronToPool).

## Phase 11: Debug harness

Button-only panel that plays a full run: MetaHub (show Renown, unlocks, buy) -> Start Run (seed field, random or fixed) -> per night: show patron and problem text -> buttons to reveal each evidence item -> select evidence and press Propose Insight -> list recipes and statuses -> supplier list with Buy buttons -> Craft -> Send -> show the full Raven Report with room-by-room results -> boon pick buttons -> night end and rent -> next night or Run End screen. Display gold, deaths, night, seed and modifiers as plain text. Add a "Replay same seed" button.

## Phase 12: Seed content and tests

Create an editor menu item that generates all seed assets below. NUnit tests for: insight rule matching, recipe locking, crafting stat math, economy rejection reasons, supplier determinism for a seed, encounter generation determinism, descent outcomes (cases below), boon effects, rent and run-end conditions, and profile save/load round trip.

## Phase 13: Greybox shop, isometric camera and Input System

- New assembly HollowExchange.Presentation (references Data, Core and Unity.InputSystem). It contains no game rules: it only calls the public APIs of Core and listens to events. Stations implement a small IInteractable interface, so adding a station means adding a component.
- Editor menu item that builds the Shop scene from primitives, with flat-colour material assets saved under Content/: floor, counter, crafting bench, supplier shelf, notebook desk, raven window with a perch, door and ledger desk. The shop is open at the front so the camera never has a wall in the way. Station labels are drawn with IMGUI over world positions.
- Camera: fixed third-person isometric (about 35 degrees pitch, 45 degrees yaw), orthographic, smooth follow of the player. The player does not rotate the camera.
- Player: capsule with a CharacterController, moving relative to the camera. Input System actions are created in code in one wrapper class (Move: WASD and left stick; Interact: E and gamepad south button; Pause: Esc and Start). No .inputactions asset and no legacy UnityEngine.Input.
- The nearest enabled IInteractable in range is highlighted and shows a prompt such as "E: Talk to patron".
- Plain C# with tests: InteractionSelector (nearest in range, ties, none in range) and StationAvailability (which stations are enabled in which game state).
- Verify early that IMGUI panels work under the new Input System. If they do not, use UI Toolkit (built into Unity 6) for the panels.
- Can start after Phase 3 (needs the state machine only).

## Phase 14: In-world investigation

- The patron is a capsule with a name label that arrives at the counter at NightStart and shows its problem text.
- Talking to the patron reveals dialogue evidence. Small glowing cubes on the gear on the counter reveal inspection evidence.
- The notebook desk opens a panel: evidence (Suspected or Confirmed), tick boxes, a Propose Insight button and the result message.
- HUD: night, gold, deaths, seed and a one-line hint for the current state.
- Needs Phases 5, 7 and 11. A night plays from the patron's arrival to a recipe unlocking, entirely in the shop.

## Phase 15: In-world crafting, sending and report

- Supplier shelf with today's stock, prices and Buy buttons.
- The bench lists recipes with status and cost and has a Craft button. The crafted item appears on the bench, coloured by its tags.
- The door sends the patron out.
- The raven (a small cube) arrives at the window the next morning; interacting with it opens the room-by-room Raven Report with its explanation.
- Boon cards, then a night-end rent summary.
- Needs Phases 6, 8, 9 and 11. The whole nightly loop plays in the shop.

## Phase 16: Run loop and demo readiness

- Ledger desk as the meta hub: Renown, unlocks, seed field and a Start Run button.
- Run-end screen with a "Replay same seed" button, a how-to-play overlay and a pause menu.
- Simple colour flashes as feedback. No audio.
- Windows build tested on a clean machine, plus a short list of fixed seeds that reliably show a Triumph, a Survived and a Died outcome (for a demo video).
- Needs Phases 10 and 11. A first-time player can finish a run unaided.

If time runs short, cut in this order: Phase 16 polish, then the Phase 15 boon cards (fall back to the harness panel).

# SEED CONTENT

Stats: Durability (D), ChemicalResistance (C), Stability (S).

Ingredients (D/C/S, price): Iron 40/0/0 $10; Leather 20/10/0 $5; Neutralising Extract 10/70/0 $15; Blue Mineral 20/30/50 $25.

Evidence (tags):

- Corrosion Pitting (Chemical, Dialogue/Inspection), Strap Decay (Chemical), Blue Residue (Chemical, Blue, optional)
- Hairline Cracks (Resonance), Vibration Hum (Resonance), Blue Mineral Dust (Resonance, Blue, optional)
- Noise: Scuffed Leather, Mud Stains (no tags)

Insights:

- Chemical Damage: rule {Chemical >= 2}; unlocks Neutralised Gear; diagnoses Corrosive Pools.
- Resonant Instability: rule {Resonance >= 2}; unlocks Stabilised Gear; diagnoses Resonant Cavern.
- Mineral Affinity: rule {Blue >= 1} and {Chemical >= 1 OR Resonance >= 1} (express as rules with an "any of" tag group, or as two insights if simpler); unlocks Reactive Gear.

Recipes: Reinforced Gear = Iron + Leather (always available, cost $15, stats D60 C10 S0); Neutralised Gear = Iron + Neutralising Extract (needs Chemical Damage; D50 C70 S0); Stabilised Gear = Iron + Blue Mineral (needs Resonant Instability; D60 C30 S50); Reactive Gear = Iron + Blue Mineral + Neutralising Extract (needs Mineral Affinity; D70 C100 S50; output tag "Reactive").

Causes:

- Corrosive Pools: core Corrosion Pitting + Strap Decay; optional Blue Residue; hazard "Acid Seep" (Chemical, threshold 55); deep hazard "Corroded Depths" (Chemical, 60); FailureClue: "Pale Pools Below"; DiscoveryRequiresTag Reactive; DiscoveryEvidence: "Blue Mineral Sample".
- Resonant Cavern: core Hairline Cracks + Vibration Hum; optional Blue Mineral Dust; hazard "Shaking Gallery" (Stability, 45); deep hazard "Singing Vault" (Stability, 50); FailureClue: "Humming Ore Vein"; DiscoveryRequiresTag Reactive; DiscoveryEvidence: "Resonant Crystal".

Generic hazards: "Rockfall" (Durability, 35), "Collapsing Ledge" (Durability, 40).

Patron templates: Mara (ranger, gear "Shield", resolve 3, base reward 60, allowed causes: Corrosive Pools, Resonant Cavern); Borin (miner, gear "Pick", resolve 3, base reward 55, allowed causes: Resonant Cavern, Corrosive Pools).

RunDefinition: StartingGold 80, PatronCount 3, MaxPatronDeaths 2, RentPerNight 8, DepthThresholdIncrease 8, KnowledgeBonus 10, RoomVariance 4, SurvivedRewardFraction 0.5, TriumphBonusReward 20, BoonChoicesPerPick 3, starting inventory 1 Iron + 1 Leather. Renown: +2 per patron survived, +1 per Triumph, +3 per Discovery, +5 on Victory.

Boons: Haggler (SupplierDiscountPercent 20), Deep Pockets (GoldNow 30), Spare Iron (GrantIngredient Iron x2) in the initial pool; Sharp Eyes (KnowledgeBonus +5) and Hardy Patrons (PatronResolve +1) locked behind unlocks.

Unlocks: Veteran Shopkeeper (cost 5, StartingGold +20); Sharp Eyes Training (cost 6, adds Sharp Eyes to the boon pool); Hardy Patrons Charm (cost 8, adds Hardy Patrons to the boon pool).

# EXPECTED TEST VALUES (RoomVariance forced to 0, patron index 0, Resolve 3, ledger holds the cause's diagnosis insight)

Corrosive Pools:

- Reinforced Gear (D60 C10): Rockfall pass; Acid Seep 10 + 10 bonus = 20 vs 55 fail; Collapsing Ledge pass; Corroded Depths 20 vs 60 fail -> Resolve 1 -> Survived, not Triumph; grants FailureClue.
- Neutralised Gear (D50 C70): Rockfall pass; 80 vs 55 pass; Ledge 50 vs 40 pass; 80 vs 60 pass -> Triumph.
- Reactive Gear (D70 C100): Triumph, and a Discovery is granted (tag Reactive).
- Stabilised Gear (D60 C30 S50) against Corrosive Pools: C 30 + 0 bonus (wrong diagnosis) vs 55 fail; deep fail -> Survived with Resolve 1.

Depth scaling: Reinforced Gear against Corrosive Pools at patron index 3 (+24): Rockfall 59 vs D60 pass; Acid Seep fail; Collapsing Ledge threshold 64 vs D60 fail; Corroded Depths fail -> Died at the last room (Resolve 0).

Also test the Resonant Cavern equivalents with Stabilised (S50 + 10 bonus = 60 vs 45 pass) and Reactive.

# DELIVERABLES AT EACH PHASE

- Code that compiles with no warnings introduced by you.
- A short "How to test" section (Editor steps).
- Public API summary for the presentation layer.
- A "Later" list of ideas you deliberately did not build (include: returning patrons, multi-night delayed reports, wrong-proposal penalties, ingredient substitution, richer boons, deeper tiers and a boss descent).

Start now with the plan restatement and Phase 0.
