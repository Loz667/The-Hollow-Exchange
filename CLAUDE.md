# The Hollow Exchange: project guide for Claude

The Hollow Exchange is a roguelite shop game: a shopkeeper investigates each patron's problem, crafts gear, sends the patron into the Hollow and reads a Raven Report of how the descent went. This repository holds the Unity prototype.

## Read first

- `docs/BuildPrompt.md`: the full build plan, phases 0 to 16, seed content and expected test values. It is the specification.
- `docs/EfficientWorkingGuide.md`: how to work. Short version: one phase at a time, define "done" first, real wired features only, verify in proportion, never report a check as passed unless it was run, finish with what was delivered, what was verified and what is left.

## Project facts

- Unity project folder: `The Hollow Exchange Prototype/`. Unity version 6000.3.17f1.
- Assemblies: `HollowExchange.Data`, `.Core`, `.Debug` (namespace `HollowExchange.DebugHarness`), `.Editor` (editor only), `.Tests`, and from Phase 13 `.Presentation`.
- Code style: SOLID, plain C# for rules, thin MonoBehaviours, events not singletons, no magic strings, result objects (not exceptions) for refusals, small files with XML summaries.
- Input: the Unity Input System package only. Camera: third-person isometric. Visuals: greybox only. Render pipeline: HDRP (switched by the team's merge).
- Single programmer.

## Status

| Phase | What | Tests passing in total | Status |
| --- | --- | --- | --- |
| 0 | Skeleton | 4 | Verified |
| 1 | Data model and validation | 42 | Verified |
| 2 | Randomness and run state | 74 | Verified |
| 3 | State machine | 89 | Verified |
| 4 | Inventory, economy, rotating supplier | 131 | Verified |
| 5 | Knowledge ledger | 156 | Verified |
| 6 | Crafting | 189 | Verified |
| 7 | Patron and encounter generation | 216 | Verified |
| 8 | Descent simulator and Raven Report | 239 | Verified |
| 9 | Boons | 257 | Verified |
| 10 | Run end, meta-progression and save | 294 | Verified |
| 11 | Debug harness | 305 | Verified |
| 12 | Seed content and tests | 327 | Verified |
| 13 | Greybox shop, isometric camera and Input System | 344 | Verified |
| 14 | In-world investigation | 352 | Verified |
| 15 | In-world crafting, sending and report | 361 | Verified |
| 16 | Run loop and demo readiness | 379 | Tests pass; Windows build made, clean-machine test pending |
| 17 | Playtest feedback: UI scale, books, linking clues, retreats and returns, HDRP, more content | 429 (of 430: the team's Fellowship build-settings test fails) | Tests pass; not yet played |
| 18 | Vendor and refined ingredients, 3D bench close-up, 3D gear inspection | 451 (of 452: the same Fellowship test fails) | Tests pass; not yet played |

Next steps, in order:

1. Play whole runs in `Shop.unity` by hand (Phases 17 and 18 have not been seen running: the HDRP look, the book panels, the 1920x1080 UI scale, the bench and inspection close-ups and their camera poses, turning the gear, Tab notebook, returning patrons).
2. Rebuild the Windows player (the one in `Builds/Windows/` predates Phase 17), copy it to a machine without Unity and play a run there, then record the result here.
3. Record the demo video with the seeds in `docs/DemoSeeds.md`.

Update this table whenever a phase is verified.

## Compile and test from the command line

Unity must be CLOSED first: batch mode cannot open a project that is already open in the editor.

```
"C:\Program Files\Unity\Hub\Editor\6000.3.17f1\Editor\Unity.exe" -batchmode -projectPath "C:\Users\loren\Documents\GitHub\The-Hollow-Exchange\The Hollow Exchange Prototype" -runTests -testPlatform EditMode -testResults "C:\Users\loren\Documents\GitHub\The-Hollow-Exchange\The Hollow Exchange Prototype\Logs\TestResults.xml" -logFile "C:\Users\loren\Documents\GitHub\The-Hollow-Exchange\The Hollow Exchange Prototype\Logs\UnityTests.log"
```

- Do not add `-quit`: `-runTests` exits by itself.
- Read `Logs/TestResults.xml` for the counts (`total`, `passed`, `failed` on the `test-run` element) and `Logs/UnityTests.log` for compile errors (search for `error CS`).
- `Logs/` is ignored by git, so these files are never committed.
- If the editor path is wrong, find `Unity.exe` under `C:\Program Files\Unity\Hub\Editor\`.

With the editor OPEN (and not in Play mode) use the file triggers instead:
- Tests: write `Logs/RunTests.request`; read `Logs/TestRun.status` (and `Logs/CompileErrors.txt` on CompileFailed).
- Menu items: write `Logs/EditorCommand.request` with one menu path per line (for example `Hollow Exchange/Phase 12/Generate Seed Content`, then `Hollow Exchange/Phase 13/Build Shop Scene`); read `Logs/EditorCommand.status` (`EditorCommandTrigger`).

## Decisions already made (do not change without asking)

- Tags are assets (`TagDefinition`), not enums or strings. An insight rule is a group of any-of tags plus a minimum count, and each piece of evidence can satisfy only one rule of the same insight (`InsightMatcher`).
- `RecipeDefinition.UnlockInsight` is the source of truth for recipe locking. `CauseDefinition.DiagnosisInsight` is the source of truth for diagnosis. The validator checks the other side agrees.
- `RunDefinition` holds the rosters (insights, recipes, supplier ingredients, base ingredient, unlocks) so the validator can find unreachable content.
- Definitions are read-only. Tests and editor tools fill them through `internal` setup methods (`InternalsVisibleTo` in each assembly's `AssemblyInfo.cs`).
- Randomness: one run seed, five streams (`RandomPurpose`), derived with a fixed mixing function. `NextInt(min, max)` excludes max. A test pins the derived seeds; never change the derivation.
- `RunState.Gold` is the single source of truth for gold and `Economy` is its only writer. `NightIndex` (0-based) is also the patron index.
- State machine: Crafting can go back to Investigating. RunEnd is reachable only from NightEnd. Requesting a transition inside an `OnStateChanged` handler throws.
- Knowledge ledger: one per run, never reset between patrons. Evidence is passed as `EvidenceDefinition`, not an Id string. ProposeInsight ("connect the marked clues") accepts only collected evidence (otherwise `InvalidEvidence`), requires every linked clue to match one of the insight's rules (no extra or noise clues, so proposing everything is no shortcut), and unlocks the first not-yet-known insight in `RunDefinition.Insights` order that is satisfied. A refusal says why (no sign, one clue alone, a shared sign but something missing, clues that do not point the same way). `GetSigns()` groups collected clues by tag for the notebook. Unlocking confirms every collected (and later collected) evidence carrying any tag from that insight's rules. Recognised insights (from the profile, Phase 10) are passed to the constructor and only confirm evidence; they never unlock insights or recipes.
- Crafting: `Crafter` checks in order recipe in run, unlocked, selection, inventory; it consumes only when every check passes. The selection must be exactly the recipe's ingredients and counts (any order); `IsAcceptableSelection` is the marked substitution extension point. Stats are summed per ingredient times count and capped 0 to 100. No game-state gate: the UI decides when crafting is offered. The Crafter does not hold crafted items. Ingredient recipes (Phase 18): a recipe with `OutputIngredient` set adds `OutputCount` of it to the inventory instead of making gear; refined ingredients (Neutralising Extract, Spore Resin) are made this way and never sold. The diagnosis insight that unlocks a gear recipe also unlocks the ingredient recipe it needs (Chemical Damage: Neutralising Extract from Ironwood + Leather; Spore Rot: Spore Resin from Ironwood + Emberglass). Making an ingredient does not use the night's one gear craft. `FindRecipeFor(selection)` finds the recipe a bench selection matches (locked or not); the shop refuses a locked match without naming it. The validator counts an ingredient as obtainable when an ingredient recipe in the roster makes it from obtainable ingredients.
- Patrons: `PatronService` acts on entering NightStart, once per night index. A patron who turned back returns on a later night with the same encounter (new `Visit`): once `PatronCount` new patrons have arrived the longest-waiting returns at once; otherwise one who left at least `MinNightsAway` (2) nights ago returns on a PatronDraw `NextInt(0, 2) == 0`, or always after `ForcedReturnNights` (3). Otherwise a new patron (only while fewer than `PatronCount` have arrived), drawn with replacement from the pool minus waiting templates, excluding last night's template unless it is the only one (PatronDraw stream). The run is over only when every patron is finished (Victory checks finished patrons). Encounter draws use the EvidenceGeneration stream in this order: cause, one `NextInt(0, 2) == 0` per optional evidence, one noise, then a Fisher-Yates shuffle from the last position down. `Encounter.Cause` is internal; outside Core the cause is read only through `TryGetDiagnosedCause(ledger)`, which succeeds once the ledger holds the diagnosis insight (from any patron this run). `PatronInstance.InstanceId` is "templateId-nightIndex"; `Fate` is the returning-patrons extension point.
- Descent: `DescentSimulator` is pure. On a first visit, DescentVariance draws in this order: first generic hazard, second generic hazard from the rest of the pool (distinct unless the pool has one), then one `NextInt(-RoomVariance, RoomVariance + 1)` per room entered (drawn even when the variance is 0). A failed room stops the descent and costs 1 Resolve: at 0 the patron dies, otherwise they turn back (`PatronOutcome.Retreated`) and keep a `DescentProgress` (the rooms, rooms cleared, Resolve left, retreats). A return visit draws no generic hazards and starts at the room that turned them back with the Resolve they had left. Clearing every room is Triumph on a first visit, Survived after any retreat. Gold and Renown only when cleared; the failure clue is given on every failed descent. Depth (threshold increase) is the number of patrons finished, not the night. The knowledge bonus is run `KnowledgeBonus` + modifier, on cause rooms only, when the ledger snapshot holds the cause's diagnosis insight. Survived gold rounds halves up. Renown contribution per patron: survived (Triumph included) + Triumph + Discovery. `DescentService.Send` simulates and applies at once (gold, `PatronResult` for finished patrons only or `RecordRetreat`, clue evidence, `Fate`, `Progress`, `OnRavenReportReady`). A visit, a finished patron or an item can only be sent once.
- Boons: `BoonService` draws an offer on entering BoonPick from the Boons stream (partial Fisher-Yates `NextInt(i, eligible)`, then listed in pool order). Eligible = distinct pool boons minus non-stackables already taken. No offer, and no draws, when the run is already lost (`LivesRemaining == 0`). One pick per offer; picking is optional. Effects only through the `EffectType` switch: discount, knowledge bonus and resolve go to `RunModifiers`, GoldNow through `Economy.Earn`, GrantIngredient through `Inventory.Add`.
- Night end and run end: `NightEndService` acts on entering NightEnd, checking in this order: deaths >= Max (DefeatByDeaths, no rent), then rent (Bankruptcy if it cannot be paid in full; nothing is paid), then all patrons served (Victory), then soft-lock (DefeatSoftLocked). Rent is due every night, including the last. Soft-lock prices the missing ingredients of each unlocked gear recipe at the cheapest possible price (80% multiplier, discount applied); an ingredient the vendor does not sell counts only if an unlocked ingredient recipe makes it, priced as that recipe's inputs (one level deep). If the run goes on, the night index advances. At run end the profile records Renown (patron contributions always, plus the Victory bonus on a Victory), the run's unlocked insight Ids (recognition), runs played and won, and best patrons served, then saves once.
- Profile and unlocks: `PlayerProfile` is saved as JSON with `JsonUtility` through `ISaveStore` (`FileSaveStore` writes `profile.json` under `Application.persistentDataPath` by default). A missing or corrupt save gives a fresh profile, never an exception. `UnlockService.BuildRunStart()` turns purchased unlocks (an `EffectType` switch) and recognised Ids into `RunStartOptions` for `RunState`, `BoonService`, `PatronService` and `KnowledgeLedger`. Saved Ids that match no definition are ignored.
- Run session and harness: `GameManager` is the composition root (state machine, `ProfileService` over `FileSaveStore`, `UnlockService`) and starts each run as a `RunSession` built from `UnlockService.BuildRunStart()`. A UI moves the game only through the session's steps (`Begin`, `BeginInvestigation`, `RevealEvidence`, `GoToCrafting`/`BackToInvestigating`, `Craft`, `Send`, `GoToBoonPick`, `EndNight`, `NextNight`/`FinishRun`, `ReturnToHub`), which return refusals out of order. One crafted item per night, held by the session until sent. Services that listen to the state machine (`Supplier`, `PatronService`, `BoonService`, `NightEndService`) are `IDisposable`; the session disposes them when the run is replaced. The `DebugHarnessPanel` (IMGUI) holds no rules.
- Seed content: `SeedContentFactory` (Editor assembly) builds the build prompt's seed content through a provider, so tests use in-memory instances and the menu item Hollow Exchange > Phase 12 > Generate Seed Content saves assets under `Assets/Content/Seed/<Type>/<id>.asset`. Generating again updates the assets in place (GUIDs kept). A second item assigns `seed_run` to the bootstrap scene's GameManager. Evidence sources: each cause has one spoken and one inspected core clue, one optional inspected clue and a report clue; noise is inspected. Report clues carry tags (Pale Pools Below: Chemical; Humming Ore Vein: Resonance; Blue Mineral Sample and Resonant Crystal: Blue). Phase 17 content: six causes (Corrosive Pools, Resonant Cavern, Scalding Vents, Frostbound Halls, Gnawing Swarm, Spore Bloom), eight recipes, five generic hazards, five noise clues, six pool patrons (Mara, Borin, Sefa, Tamsin, Wick, Ivo) plus Brannoc by unlock, each with three causes, nine boons, five unlocks; 5 patrons per run, depth +4. Stats include Heat and Cold resistance. The content validates with no warnings.
- Shop presentation: `HollowExchange.Presentation` (Data, Core, Unity.InputSystem) holds no rules. `ShopInput` creates the actions in code (Move WASD/left stick, Interact E/south button, Pause Esc/Start, Debug F1 only; for close-ups the pointer position and delta, left mouse Click, and Look on the right stick). Stations are `Station` components implementing `IInteractable`; `InteractionSelector` picks the nearest enabled one in range on the floor plane (range inclusive, ties to the first in list order). `StationAvailability`: Counter NightStart/Investigating/Crafting; Supplier shelf, Crafting bench Investigating/Crafting; Door Crafting; Raven window RavenReport/BoonPick; Ledger desk MetaHub/NightEnd/RunEnd. A station without an `IStationAction` component returns a placeholder message; with one it needs its state and `CanUse`. The harness stays in the Shop scene for testing: hidden, no "Show harness" button, toggled by F1 (`HarnessPauseToggle`). IMGUI works under the Input System only setting. The room has visible back and right walls and invisible colliders on the front and left edges (the camera side), so the player cannot leave the floor (`ShopRoomTests`). `Shop.unity` is built by Hollow Exchange > Phase 13 > Build Shop Scene (HDRP Lit materials under `Assets/Content/Shop/Materials`, updated in place; a global volume `ShopVolumeProfile.asset` with fixed exposure and a gradient sky; an HD camera clearing to a flat colour; the directional light in lux). The builder no longer touches the build settings. The ledger desk has a greybox open book on it.
- UI (Phase 17): every IMGUI panel and label is drawn through `ShopGui` at a 1920x1080 reference (scaled to the screen, larger fonts). The hub, night end and run end are a red leather ledger and the notebook is a worn, stained tome (`BookStyle`, textures made in code, serif font); both are two-page `ShopPanel`s.
- In-world investigation: `ShopInvestigation` (plain C#) uses session steps only. The patron waits silently at the counter until talked to; the first talk greets them (a returning patron says so) and begins the investigation, and they leave their gear on the bench. Each later talk reveals one spoken clue not yet in the notebook, then "told you everything". Inspection (Phase 18): the gear stands on the bench's right end as a greybox model chosen by `GearName` (`GearModelBuilder`: shield, satchel, lantern, boots, gloves, breastplate, pick) with each inspection clue of the encounter (noise included) modelled on it by its `EvidenceDefinition.Mark` (`ClueMark`, presentation only; `ClueDetail`), alternating front and back. "Inspect the gear" opens `InspectionView`: the camera moves in (`CloseUpCamera`), the player turns the gear (mouse drag or right stick) and clicks a mark (left mouse, or a left-stick cursor and E); it goes into the notebook through `ShopInvestigation.Inspect` and a note says so. No markers: marks look the same found or not (hovering a found one says "noted"). The notebook is not a station: Tab (or the gamepad's north button, or the HUD button) opens it in any state but RunEnd. Each clue says which signs (tags) it shows; the right page lists signs with their clues and the deductions made. Presenters watch `Session.Encounter` change rather than `OnPatronArrived` (the first night's event fires before they could subscribe). The notebook panel calls the ledger's public API; while it is open the player cannot move and Pause closes it (`ShopInput.SetModal`). `StateHints` gives the HUD one line per state.
- In-world night loop: `ShopFlow` (plain C#) holds the shop's steps after the investigation (buy, open or leave the bench, craft, send, report to boon, pick or skip, next night or run end) through session steps and public service API. Panels derive from `ShopPanel` (one open at a time, movement locked, Pause closes it, closes itself once it cannot open) and are opened by `OpenPanelAction` on a station. Opening the bench while investigating moves to Crafting. The bench (Phase 18) is a close-up, `BenchView`: ingredient pots along the back (every base, roster, starting and refined ingredient, heaped by stock), a work board, and a recipe book page listing known recipes (gear first, then refined ingredients) with the gear's stats (`CraftedItem.Preview`) and "Lay it out". Clicking a pot lays one on the board (`BenchSelection`, presentation state; nothing leaves the stores until assembled); Assemble calls `ShopFlow.Assemble`. Close-up views are overlay `ShopPanel`s (`IsOverlay`) that take the Interact press (`ShopPanel.TakesInteract`). The shelf is now "the vendor". The door sends once an item is crafted. After sending, the patron walks out, the screen fades ("The night passes... Morning.") and the raven lands on the perch; the raven window opens the report, then the boon cards. Picking or skipping ends the night and the night-end panel opens by itself (the ledger desk reopens it). `ShopText` holds the text shared with the harness. Tags carry a presentation colour (`TagDefinition.Color`, set by the seed factory); the crafted item is the average of its output tags' colours, or grey without tags.
- Run loop and demo (Phase 16): the ledger desk opens the hub (MetaHub: profile stats, unlocks, "Open the shop for a new run"; every run has a random seed, and seeds are typed only in the F1 harness), the night-end panel or the run-end panel (Replay same seed, Back to the hub), whichever can open; night end and run end open by themselves (`ShopPanel.OpensItself`). Esc opens the pause menu (Resume, How to play, Quit; time scale 0 while open); the how-to-play panel also opens at launch while `RunsPlayed == 0`. No Abandon run (the state machine has no mid-night path to the hub). `FeedbackFlash` tints the screen briefly for an insight unlocked, gold earned or spent, and the report's outcome; no audio. Demo seeds are played by `DemoSeeds` (Editor) through the shop's own steps, documented in `docs/DemoSeeds.md` and pinned by `DemoSeedTests`. Hollow Exchange > Phase 16 > Build Windows Player builds only `Shop.unity` to `Builds/Windows/HollowExchange.exe` (git-ignored).
- Supplier (the vendor, Phase 18): reprices itself on entering NightStart. It always stocks the base ingredient and every roster ingredient (seed: Iron, Leather, Blue Mineral, Emberglass, Wolf Fur, Ironwood), in roster order; the only Supplier-stream draws are one multiplier per item, base first. Multipliers 80/100/120 percent. Stock quantity is unlimited. The discount is applied when a price is read, with whole-number maths and halves rounding up.

## Open questions (ask the user before the phase that needs them)

- None at the moment.

## Folder layout

Scripts are grouped by system. Each folder stays inside its assembly's root folder (the `.asmdef` stays where it is), so moving files between subfolders changes nothing about compilation. Namespaces stay as they are (`HollowExchange.Data`, `HollowExchange.Core` and so on); folder names do not have to match namespaces. New files go in the folder for their system; create the folder if it does not exist.

```
Assets/Scripts/
  Data/                    HollowExchange.Data.asmdef, AssemblyInfo.cs, DataAssembly.cs
    Common/                DefinitionBase, TagDefinition, StatType, StatValue, IngredientAmount
    Validation/            ValidationReport, ContentValidator
    Ingredients/           IngredientDefinition
    Evidence/              EvidenceDefinition, EvidenceSource, ClueMark
    Insights/              InsightDefinition, InsightRule, InsightMatcher
    Causes/                CauseDefinition, HazardDefinition
    Recipes/               RecipeDefinition
    Patrons/               PatronTemplate, DialogueLine
    Boons/                 BoonDefinition
    Unlocks/               UnlockDefinition
    Run/                   RunDefinition
  Core/                    HollowExchange.Core.asmdef, AssemblyInfo.cs
    Bootstrap/             GameManager
    StateMachine/          GameState, GameStateMachine
    Randomness/            IRandomSource, IRandomStreams, RandomPurpose, SeededRandomStreams, SystemRandomSource
    Run/                   RunState, RunModifiers, PatronOutcome, PatronResult
    Transactions/          TransactionResult, TransactionFailure (shared by inventory, economy and supplier)
    Inventory/             Inventory
    Economy/               Economy, GoldTransaction
    Supplier/              Supplier, SupplierOffer, SupplierPricing
    Knowledge/             KnowledgeLedger, EvidenceState, EvidenceCollectOutcome, InsightProposalOutcome, InsightProposalResult
    Crafting/              Crafter, CraftedItem, CraftResult, CraftFailure, RecipeStatus, RecipeAvailability, CostPreview, CostPreviewLine
    Patrons/               PatronService, PatronDraw, EncounterGenerator, Encounter, EncounterEvidence, PatronInstance
    Descent/               DescentSimulator, DescentService, DescentProgress, RavenReport, RoomResult, SendResult, SendFailure, StatText
    Boons/                 BoonService, BoonPickResult, BoonPickFailure
    Meta/                  NightEndService, RunEndRules, RunOutcome, RunSummary, PlayerProfile, ProfileService,
                           ProfileLoadStatus, ISaveStore, FileSaveStore, UnlockService, UnlockStatus,
                           UnlockPurchaseResult, UnlockPurchaseFailure, RunStartOptions
    Session/               RunSession, StepResult
  Debug/                   HollowExchange.Debug.asmdef, DebugHarnessPanel, DebugHarnessText, HarnessPauseToggle
  Editor/                  HollowExchange.Editor.asmdef
    Bootstrap/             BootstrapSceneBuilder
    Validation/            ContentValidationMenu
    Seed/                  SeedContent, SeedContentFactory, SeedContentMenu
    Shop/                  ShopSceneBuilder
    Demo/                  DemoSeeds
    Player/                WindowsBuild (not "Build/": .gitignore ignores any folder named Build)
    Testing/               TestRunTrigger, EditorCommandTrigger
  Presentation/            HollowExchange.Presentation.asmdef
    Input/                 ShopInput
    Player/                PlayerMover
    Camera/                IsometricCameraRig, CloseUpCamera
    Interaction/           IInteractable, InteractionSelector, InteractionDriver
    Stations/              Station, StationKind, StationAvailability, StationLabels, IStationAction,
                           TalkToPatronAction, OpenPanelAction, SendPatronAction, RavenWindowAction
    Investigation/         ShopInvestigation, GearDisplay, GearModelBuilder, ClueDetail, InspectionView
    Flow/                  ShopFlow
    Crafting/              ItemColour, CraftedItemDisplay, BenchView, BenchSelection, BenchJar, BenchTrayItem, BenchProps
    Raven/                 RavenPresenter
    Patrons/               PatronPresenter
    Panels/                ShopPanel, ShopText, NotebookPanel, SupplierPanel, ReportPanel,
                           BoonPanel, NightEndPanel
    Hud/                   ShopHud, StateHints
    Hub/                   HubPanel, RunEndPanel, HelpPanel, PauseMenu
    Feedback/              FeedbackColours, FeedbackFlash
    Ui/                    ShopGui (1920x1080 scaling), BookStyle (ledger and tome looks)
Assets/Tests/EditMode/     HollowExchange.Tests.asmdef
  Support/                 ContentTestBase, WorldTestBase, FixedRandomSource, MemorySaveStore
  Setup/                   AssemblyWiringTests
  Data/                    DefinitionBehaviourTests, InsightMatcherTests, WorldValidationTests
  Randomness/              RandomStreamsTests, FixedRandomStubTests
  Run/                     RunStateTests, RunModifiersTests
  StateMachine/            GameStateMachineTests
  Inventory/               InventoryTests
  Economy/                 EconomyTests
  Supplier/                SupplierTests, SupplierPricingTests
  Knowledge/               KnowledgeLedgerTests
  Crafting/                CrafterTests, CraftedItemTests
  Patrons/                 EncounterGeneratorTests, PatronDrawTests, PatronServiceTests
  Descent/                 DescentSimulatorTests, DescentServiceTests
  Boons/                   BoonServiceTests
  Meta/                    NightEndServiceTests, ProfileServiceTests, UnlockServiceTests
  Session/                 RunSessionTests
  Seed/                    SeedContentTests
  Demo/                    DemoSeedTests
  Presentation/            InteractionSelectorTests, StationAvailabilityTests, ShopInvestigationTests, ShopFlowTests, RunLoopTests, BenchTests
Assets/Content/Seed/       generated seed assets, one folder per definition type
Assets/Content/Shop/       generated shop materials
```

### Moving files safely

Every Unity file has a `.meta` file next to it holding its GUID. A file and its `.meta` must always move together, or Unity creates a new GUID and references break.

- Easiest: move files in Unity's Project window. Unity moves the `.meta` files itself.
- From the command line, with Unity CLOSED: `git mv` the file AND its `.meta`, and `git mv` each new folder's `.meta` too if you rename a folder. Never create `.meta` files by hand.
- After moving, open Unity (or run the batch test command), check there are no compile errors and that the test count is unchanged.

## Housekeeping

- `.csproj` files for `Fellowship.*`, `HollowExchange.Runtime` and `HFDownloader` in the Unity folder are stale files Unity generated earlier; git ignores them. The other programmer's single-commission slice (`Fellowship.*`) is a separate fallback and must not be mixed into this project.
- The old single-commission prototype (174 tests) is the fallback demo. Reuse code from it only by copying deliberately.
