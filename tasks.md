# Our Market — Agent Implementation Tasks

> **Status legend:** `[ ]` not verified / not completed; `[x]` completed **and verified**; `BLOCKED:` reason in notes.  
> **Important:** No Unity repository was supplied when this checklist was created. Prior conversational progress is **not** proof of current project state. All boxes start unchecked until inspected and tested.  
> **Priority:** First functioning tomato-market vertical slice; future work is explicitly deferred.

## Current execution target

**Goal:** Build a playable, saved single-player produce-market loop: build shop → grow tomatoes → carry physical stack → stock a visibly slanted shelf → spawn a customer → checkout by proximity → earn money → fund upgrades.

## Audit / findings (Phase 0, 2026-12-13 — from repository files + last Unity `Editor.log`; Unity Editor not driven by agent)

- **Unity version:** `2021.3.21f1` (`ProjectSettings/ProjectVersion.txt`); installed at `C:/Program Files/Unity/Hub/Editor/2021.3.21f1-x86_64`.
- **Platform configuration:** product `Our Market`, company `DefaultCompany`, bundle version `1.0`, default orientation `4` (auto-rotate). Active build target not determined (stored in binary `Library/EditorUserBuildSettings.asset`). Build Settings scene list: only `Assets/Scenes/SampleScene.unity`. No iOS/Android setup verified.
- **Active input system:** legacy Input Manager (`activeInputHandler: 0`). Input System package **not** installed. `PlayerMovement` uses `Input.GetAxisRaw` — consistent.
- **Render pipeline:** Built-In confirmed (`GraphicsSettings m_CustomRenderPipeline: {fileID: 0}`; no quality-level pipeline overrides).
- **Packages (`Packages/manifest.json`):** test-framework 1.1.31, textmeshpro 3.0.6, ugui, timeline, AI module (NavMesh available), plus unneeded-for-now `com.unity.feature.2d`, `visualscripting`, `collab-proxy`. No third-party packages. No compatibility problems found; leave as is.
- **Main scene path:** `Assets/Scenes/SampleScene.unity` (only scene; spec's `MainMarket` name does not exist). Last saved 2026-10-25. No baked NavMesh, no lighting data asset.
- **Scene hierarchy (root objects):** `Main Camera` (orthographic, scene size 5, `CameraFollow`), `Player` (pos 0,1,0; `CharacterController` h2 r0.5 **and** `CapsuleCollider` h2 r0.5, `PlayerMovement`, `PlayerCarryStack`; child `CarryPoint` local 0,0.65,0), `MarketFloor` (Plane, scale 4 → 40×40, Mat_Grass), `Wooden_Shop_Floor` (cube 10×0.1×8, Mat_Wood), `Gardenbed` (cube at 10,0.3,1, scale 3,0.4,3, Mat_Dirt; child `TomatoHarvestZone` with `TomatoGarden` + kinematic RB + trigger box 1.5×2×1.5), `TomatoShelf` (cube at 0.2,1.65,−2, scale **2,2,0.7**, Mat_Wood; children `ShelfDisplayPoint` and `ShelfStockZone` with `TomatoShelf` + kinematic RB + trigger box 2×2×3), `CounterBase` + `CounterTop` (geometry only, no script), `Directional Light`. No Canvas/EventSystem/UI.
- **Prefabs:** `Assets/Prefabs/Tomato.prefab` — Unity sphere, scale 0.35, Mat_Tomato, non-trigger SphereCollider (disabled at runtime by carry/shelf code), root local pos y=1 (overwritten on spawn). Empty folders: `Audio`, `ScriptableObjects`, `Sprites`, `UI`. No tests folder/assemblies.
- **Scripts present (5):** `CameraFollow`, `PlayerMovement`, `PlayerCarryStack`, `TomatoGarden`, `TomatoShelf` (all in `Assets/Scripts`, global namespace). **Not present:** `Interactable.cs`, `ProximityInteraction.cs`, `GardenBedInteraction.cs` — no obsolete duplicate interaction components to retire. No missing-script references: all 5 scene `m_Script` GUIDs match existing `.cs.meta` files.
- **Compilation status: was failing, now compiles.** `Editor.log` (session ending 2026-12-13 22:29) reports `Assets\Scripts\CameraFollow.cs(1,2): error CS1024: Preprocessor directive expected`. Cause: stray text `#hi ` on line 1 of `CameraFollow.cs` (committed in `47af706`). Last successful `Assembly-CSharp.dll` is from 2026-11-11, older than current `CameraFollow.cs`. **Fixed 2026-12-13:** line 1 removed; batch-mode compile (`Unity.exe -batchmode -nographics -quit`) exited 0 with no `error CS`/`warning CS` lines and a fresh `Assembly-CSharp.dll` (23:35).
- **Prefab/scene wiring status:** References resolve in YAML (camera target → Player; carry `carryPoint` → CarryPoint, `tomatoPrefab` → Tomato; shelf `displayPoint` → ShelfDisplayPoint, `tomatoPrefab` → Tomato). **Stale serialized fields:** scene `CameraFollow` still stores old fields `offset (8,8,−8)` / `followSpeed 5` and none of the current fields, so current C# defaults apply at runtime; `TomatoShelf` stores stale `spacing: 0.38` and `rowHeight: 0.12` (overrides the 0.22 default), with `horizontalSpacing`/`depthSpacing` not serialized (defaults 0.25/0.18 apply). Scene must be reopened and re-saved after compile fix, and values set explicitly.
- **Current camera settings (effective at runtime):** orthographic; code forces size 3.5 (scene value 5 ignored); height 5, horizontalDistance 8, yaw 5°, lookAtHeight 1, followSmoothness 6 (exponential lerp). Rotation is computed from a constant offset → effectively fixed, does **not** follow player rotation (meets contract). Camera looks straight at player + 1 m, so player is screen-centered — **does not meet the ~60%-up framing requirement** yet. No framing offset field.
- **Existing behavior (code reading, not play-tested):**
  - Movement: world-axis WASD/arrows, normalized, `SimpleMove` (gravity), slerp rotation to move direction. Speed 4, turn 12.
  - Carry: list of instantiated Tomato GameObjects under CarryPoint; capacity 3; visual list *is* the inventory (no separate data model). Spacing 0.35 = tomato diameter. CarryPoint is at world y≈1.65 inside a 2 m capsule, so the lowest tomato is likely hidden inside the player mesh (unverified visually).
  - Garden: **unlimited** tomato source — adds one tomato every 0.4 s while in trigger and not full. No crop lifecycle/growth.
  - Shelf: deposits every 0.15 s, capacity 20, 5 per row, slanted index→(x,y,z) layout already implemented; no removal API for customers; shelf count is separate `int` plus visual list.
  - Checkout, customers, economy/money, construction, UI, save/load: **none exist**.
- **Discrepancies / bugs found:**
  1. Compile error in `CameraFollow.cs` (above) — blocks everything.
  2. **Duplicate trigger occupancy:** Player has both `CharacterController` and `CapsuleCollider`. Both fire trigger callbacks; `TomatoGarden`/`TomatoShelf` key timers by `PlayerCarryStack` and add `fixedDeltaTime` per `OnTriggerStay` call, so timers advance ~2× (harvest ≈0.2 s, stock ≈0.075 s), and exiting with one collider while the other is inside resets the timer. Phase 1 must count colliders per player (or remove the redundant CapsuleCollider). **Fixed 2026-12-13** (per-player collider counting; see handoff log). Confirmed in Play Mode before the fix: harvest 0.20 s, stock 0.08 s.
  3. **`ShelfDisplayPoint` nonuniform scale:** local scale (0.5,1,1) under shelf (2,2,0.7) → world scale **(1, 2, 0.7)**. Effective world offsets: X 0.25, rise 0.24, depth 0.126; tomatoes become stretched ellipsoids (world ≈0.35×0.70×0.245). Display point sits at shelf mid-height (world y 1.65), z≈−2.54, ~0.19 m in front of the shelf's front face; rows step +Z (back) so rows 2+ intersect the solid shelf cube. No slanted tray geometry exists. Fix in Phase 2 with a unit-scaled anchor. **Fixed 2026-12-14** — see Phase 2.
  4. Garden harvest is unlimited (spec forbids once production exists) — Phase 2.
  5. Spec's `MainMarket` scene name ≠ actual `SampleScene`; keep `SampleScene` unless owner wants a rename (GUID-safe rename via Editor).
- **Known blockers:** Agent cannot drive the Unity Editor GUI here, so no Play Mode/scene-load test was run this session. Batch-mode compile not attempted (Editor log already shows the failing compile). Baseline gameplay is unverified until the compile error is fixed and the owner (or a batch/Play Mode run) confirms.
- **Git baseline:** branch `Agent/Our_Market`, working tree clean at `98534b8` before audit; that commit is the safe checkpoint. Only `tasks.md` was changed in Phase 0. `Library/`, `Logs/`, `*.csproj`, `*.sln` are ignored.

### Phase 0 — Safe audit / baseline

- [x] Open repository and inventory `Assets/Scenes`, `Scripts`, `Prefabs`, `Materials`, `UI`, `ProjectSettings`, `Packages`. *(File inspection; see Audit.)*
- [x] Identify Unity Editor version and current packages; note compatibility issues. *(2021.3.21f1, Built-In, legacy input; no conflicts.)*
- [x] Inspect Git state and preserve a baseline; do not discard uncommitted changes. *(Clean tree at `98534b8`.)*
- [ ] Verify primary market scene loads and scripts compile. — Scripts **compile** (batch mode, 0 errors/warnings, after removing `#hi` from `CameraFollow.cs`). Scene opening + re-save in the Editor still pending owner check.
- [x] Identify active player controller, camera controller, garden logic, carry stack, shelf and trigger zones. *(See Audit hierarchy.)*
- [x] Identify obsolete duplicate interaction components and migration plan. *(None present; only redundancy is the extra Player `CapsuleCollider` — handle in Phase 1.)*
- [x] Inspect `ShelfDisplayPoint` scale/rotation hierarchy and tomato arrangement. *(World scale (1,2,0.7); see discrepancy 3.)*
- [ ] Record baseline gameplay tests and discrepancies; update audit section above. — Discrepancies recorded; [!] gameplay tests **not run** (compile error + no Editor access).

**Exit gate:** Project baseline documented, no unexpected destructive changes, next task can be implemented safely.

### Phase 1 — Core proximity and physical item carrying

- [x] Define `ItemDefinition` data shape with ID, visual prefab, value and stacking details (starting tomato). *(2026-12-14: `Assets/Scripts/Items/ItemDefinition.cs` (itemId, displayName, category, visualPrefab, stackHeight, saleValue) + `Assets/ScriptableObjects/Items/Tomato.asset` (id `tomato`, Tomato.prefab, stackHeight 0.35 = existing carry spacing, saleValue 5 — placeholder price, configurable). Also `ItemContainer` (capacity, optional item filter, LIFO, Changed event) and `ItemTransfer` (atomic TryMove / TryProduce / TryConsume). Verified in Editor via MCP: 12 logic checks + 10,000 random moves with conserved totals, all pass.)*
- [x] Build/reconcile reusable trigger modes: enter-once, dwell, continuous. *(2026-12-14: `Assets/Scripts/Proximity/ProximityZone.cs` — one component per trigger; events PlayerEntered/PlayerExited/Activated/Ticked, `TickCondition` hold, per-player timers, `maxTicksPerFrame` (1 = no bursts; raise for funding). Garden and shelf are now consumers; their own trigger code removed. Scene: ProximityZone added to `TomatoHarvestZone` (Continuous 0.4/0.4) and `ShelfStockZone` (Continuous 0.15/0.15); old `harvestInterval`/`depositInterval` fields removed. Verified in Play Mode — see Test checklist "Proximity modes".)*
- [x] Handle duplicate collider entries and player-specific dwell occupancy safely. *(2026-12-13: new `PlayerZoneOccupancy` counts colliders per player; `TomatoGarden`/`TomatoShelf` run timers once per player per frame in `Update`. Orphaned colliders (disabled/destroyed/teleported, no exit event) are pruned when they stop reporting `OnTriggerStay`. Verified in Play Mode via Unity MCP — see Test checklist "Double trigger". Player `CapsuleCollider` deliberately kept; zones no longer care how many colliders the player has.)*
- [x] Ensure movement controls work with existing input configuration. *(Config verified 2026-12-14: legacy Input Manager; `Horizontal`/`Vertical` axes map arrows + WASD; no input → no drift. Owner manually tested WASD on 2026-12-14: "worked fine". Arrow keys and diagonal speed not separately reported.)*
- [x] Preserve fixed-orientation smooth-follow camera and independently turning player. *(2026-12-14 Play Mode: player spun 180° then 90° and moved (3,0,2) via CharacterController; camera rotation delta 0.0000°, camera position converged to target offset with 0.0000 error; camera euler (26.57, 5, 0). No camera code changed.)*
- [x] Add configurable screen framing to position player below centre (~40% up from bottom, more world ahead; owner decision 2026-12-14, My Mini Mart-style camera feel — see spec §4.2). *(2026-12-14: `CameraFollow` rewritten — rotation = Euler(pitch, yaw, 0) only; zoom separate; framing = offset along camera up. Scene values set explicitly: pitch 50, yaw 5 (kept from previous setup), distance 20, ortho size 6 (was 3.5), FOV 35 (perspective only), playerScreenHeight 0.4, focusHeight 1, smoothness 6. Play Mode: player focus at viewport (0.5000, 0.4000) after moving; camera rotation delta 0.0000° through player spins; follow error 0.0000. Renders via Unity MCP camera capture (Temp/Captures, git-ignored). Values are starting points for owner tuning.)*
- [x] Implement/extend physical carrying logic with capacity 3 and visual count matching real data. *(2026-12-14: `PlayerCarryStack.Carried` is an `ItemContainer`; tomato GameObjects are views rebuilt by `ItemViewList` on every change. Visual positions unchanged: carried tomato i at CarryPoint local (0, Σ stackHeight = i×0.35, 0), measured error 0.00000.)*
- [x] Verify pickup stops at capacity; stacked items are non-physical visual children of carry anchor. *(Play Mode: harvest stops at 3/3; views are CarryPoint children with colliders disabled.)*
- [x] Implement authoritative garden→player→shelf transfer operations, no item duplication. *(Garden → `ItemTransfer.TryProduce`; player → shelf → `ItemTransfer.TryMove` (atomic). Shelf stock is `TomatoShelf.Stock`; display rebuilt from it with the unchanged layout formula and serialized values (rowHeight 0.12). Play Mode fill to 20: 21 harvested = 20 on shelf + 1 carried, data/view counts equal at every check.)*
- [x] Test collection/deposit loop in Unity Play Mode; document results. *(See Test checklist: double trigger, orphan cleanup, fill-to-20, proximity modes. Player moved by teleport / `CharacterController.Move`, not keyboard.)*

**Exit gate:** Three tomatoes collected visibly, deposited automatically, returned to garden and collected again; no manual E key.
**Exit gate status 2026-12-14: met.** All three carried tomatoes clear of the capsule after raising `CarryPoint` (local y 0.65 → 1.2; bottom tomato 0.025 m above head) and visible in an MCP camera render; deposit/return/re-collect verified in Play Mode; interactions are zone-only; owner confirmed WASD movement. Camera yaw set 5 → 0 (owner-approved) so the shop is square to the screen.

### Phase 2 — Real tomato lifecycle and shelf geometry

- [x] Implement crop state machine and safe state transitions. *(2026-12-14: `Assets/Scripts/Crops/CropPlot.cs` (plain C#): Empty → Planted → Growing → Ready → Regenerating (regrows) or Empty (replant), only via TryPlant / Advance / TryHarvestOne. Data in `CropDefinition` ScriptableObject (`Assets/ScriptableObjects/Crops/TomatoCrop.asset`); a new crop is a new asset, no code. Edit Mode logic checks (17 incl. 50 random cycles, 300 produced = 295 collected + 5 still ripe) all pass.)*
- [x] Configure initial plant dwell 0.4s, growth 15s, harvest dwell 0.25s. *(TomatoCrop.asset; harvest interval 0.2 s, yield 6, regrow 15 s — configurable. Play Mode: entered 6.886, planted 7.301 (+0.415 = 0.4 dwell + frame); Ready at 22.303 (15.0 s after planting); first harvest the same frame (dwell already met while standing).)*
- [x] Create distinguishable growth stages and ready/harvest feedback. *(`CropPlotView` on unit-scaled `GardenPlantView` (10, 0.5, 1): seedling → growing plant → green unripe fruit from 70% → red ripe tomatoes (one per ready item) with a gentle pulse. Placeholder primitives + new materials `Mat_Plant`, `Mat_TomatoUnripe`. Renders checked via MCP. Plant is small relative to the 3×3 bed — art pass later.)*
- [x] Replace unlimited test harvest source with bounded, renewable produce output. *(`GardenBed` replaces `TomatoGarden` on `TomatoHarvestZone` (ProximityZone now Dwell, delay 0; GardenBed reads presence time). `TomatoGarden.cs` deleted after confirming no scene/prefab references its GUID. Items are created only on maturity (6 per cycle). Play Mode: 6 harvested over two visits, then Regenerating; Ready again with 6 at +15.0 s.)*
- [x] Respect carry capacity and retain uncollected ripe crop quantities. *(Play Mode: carry 3/3 stopped harvest with 3 left on the plant (3 ripe views shown); deposited 3 on shelf, returned and collected the remaining 3.)*
- [x] Implement 20-capacity tomato shelf with 0.15s deposit interval. *(Done in Phase 1: fill-to-20 test and 0.15 s stocking interval verified; re-observed 51.330/51.481/51.632 in this run.)*
- [x] Place shelf visuals in columns/rows using independent X/depth/rise offsets. *(2026-12-14, owner approved shelf change: 5 per row, X 0.36, depth 0.28, rise 0.20. Deviates from spec defaults 0.25/0.18/0.22 because a tomato is 0.35 m wide: the defaults overlap neighbours. All Inspector-adjustable.)*
- [x] Validate identical world-space rise between each row (test 5, 10, 15 and 20 tomatoes). *(Play Mode: row-start world y 1.262/1.462/1.662/1.862 → every step +0.200 rise and +0.280 depth (±0.0005) at 5, 10, 15 and 20; views = stock at each; a 21st TryProduce refused.)*
- [x] Resolve inherited nonuniform scaling by using a unit-scaled display anchor or equivalent transform-safe logic. *(New root `TomatoShelfStation` (0.2, 0, −2, unit scale). Old shelf body renamed `ShelfCabinet` and reshaped to 2×0.9×1.3 (keeps its BoxCollider and Mat_Wood). `ShelfStockZone` moved under the station (unit scale, trigger box 3.6×2×2.2 in front/around). New `ShelfDisplayAnchor` (world scale 1,1,1, local +Z = back); old `ShelfDisplayPoint` deleted. Displayed tomatoes now world scale 0.35 spheres.)*
- [x] Model or assemble slanted tray geometry aligned with tomato positions and facing camera. *(`TomatoShelfStation/SlantedTray`: TrayBoard at 35.54° (= atan(rise/depth)), front lip, side lips, back riser; Mat_Wood, no colliders. Every tomato centre is 0.1750 above the tray surface (= radius); outer tomatoes 0.895 from centre vs lip 0.955. Render: Temp/Captures/shelf_full_20.png. Placeholder primitives — replace with a modelled tray in an art pass.)*
- [x] Support logical+visual stock removal for future customer purchases. *(Customers take stock with `ItemTransfer.TryMove(shelf.Stock, customer.Held)`; shelf views follow `Stock.Changed`. Play Mode: shelf 4→3→2→1→0 with views equal at every step.)*
- [x] Test partial shelf stock, full shelf, player empty, and scene reload if saving is available. — Partial (3), full (20, overflow refused) and player-empty-after-deposit pass in Play Mode; customers took 3 from the new shelf with shelf+held = 20 conserved. *(Phase 7: shelf stock saved/restored; shelf 3 + 1 tomato in a customer's hands saved as 4; one shelf object after every reload.)*

- [x] **Owner change 2026-12-14: always growing + per-fruit regrowth.** *(`GardenBed.autoPlant` (default on): the bed plants itself as soon as it exists and replants whenever empty; the plot advances every frame regardless of the player. `CropPlot`: after the first maturity each picked tomato starts its own 15 s regrow timer and ripens back individually (invariant ripe + regrowing = slots; picking clean → Regenerating; yield upgrades add growing slots). `CropPlotView` shows a swelling green tomato per regrowing slot. Edit Mode: 11 checks pass (pick 3 → 3 ripe + 3 regrowing; not back at 14.9 s, back at 15.1 s; staggered picks regrow separately; bonus slots; 20 000-step random run keeps the invariant and never exceeds 6 ripe). Play Mode: planted while the player stood elsewhere (0 players in zone), ripe with 6 while away; picked 3 → ready 3 / regrowing 3.)*

- [x] **Garden zone reaches every side (owner report 2026-12-14: only the right side seemed to register).** *(Old trigger reached only 0.75 m past the bed edge = 0.25 m past where the 0.5 m-radius player stops, so any approach not pressed against the bed missed it. Both `TomatoHarvestZone` boxes now cover the bed + 1.2 m on every side, 0.8 m on the side facing the other bed so the two never overlap (world x 7.3–12.7; z −1.3–3.7 and −6.3–−1.3). Play Mode: player 1.1 m off left/right/back/front and at all 4 corners → in zone; between the beds and 2.7 m off → not in zone. Earlier probe: pressed against each side → in zone on all 4.)*

**Exit gate:** Crops mature, player harvests them, shelf fills visibly in a uniform slope, quantities stay consistent.

### Phase 3 — Customers, store opening and checkout

- [x] Model market-opening requirements (starter structure, tomato garden, shelf, counter, ≥1 stocked item). *(2026-12-14: `CustomerSpawner` gates shopBuilt/gardenBuilt/shelfBuilt/checkoutBuilt (Inspector flags, true for now; construction will drive them in Phase 4/5) + `minStockToOpen` 1; opening latches. Play Mode: 3 s with empty shelf → open=False, 0 customers; opened 0.33 s after stock appeared.)*
- [x] Implement entry/exit points and navigation paths suitable for customers. *(Waypoint routes over open floor (no NavMesh baked; no package added): `Customers/SpawnPoint` (3,·,−8) → `ShelfSpot` (0.2,·,−3.35) ±0.6 m → `Checkout/QueueEntry` (−3,·,−3.3) → queue slots from `QueueFirstSlot` (−3,·,0.95) every 1.05 m toward −Z → `Exit1` (−6.2,·,0.95) → `Exit2` (−6.2,·,−8). Customers have no colliders (placeholder): the player can walk through them, and a customer who leaves without buying cuts diagonally across the queue line. [!] Revisit with NavMesh/avoidance when the shop layout is final.)*
- [x] Implement customer state machine and spawn pacing. *(`CustomerController`: WalkToShelf → TakeStock → WalkToQueue → WaitInQueue → Checkout → Exit → Done (despawn). Spawner: first after 1 s, then every 4 s, max 4, wants 1–2 (capped by unclaimed stock), only spawns while unclaimed shelf stock > 0. Empty shelf: waited 6.0 s (patience) then left without queueing. `Assets/Prefabs/Customer.prefab` (blue capsule, `Mat_Customer`).)*
- [x] Ensure customer claims **actual available shelf stock**, with matching visual removal. *(See stock removal above; held items shown above the customer's head via `ItemViewList`.)*
- [x] Implement checkout queue with valid pending customers. *(`CheckoutQueue` on `Checkout`; a customer is ready only when in WaitInQueue at slot 0. Line advances after each sale.)*
- [x] Implement exact **one-customer-per-new-entry** checkout behavior. *(`CheckoutStation` on `Checkout/CheckoutZone` (−3,1,3.15, behind the counter; ProximityZone EnterOnce). Play Mode: re-entry with customer 2 ready → served customer 2 only; customer 3 ready at 62.86 while the player stayed → not served 5.4 s later.)*
- [x] Allow current transaction to finish after player leaves. *(Play Mode: player left the moment the entry registered (station busy); sale completed 0.6 s after entry: $5, tx 1.)*
- [x] Require exit/reentry for the next customer; no delayed checkout from an empty-zone entry. *(Play Mode: player entered with empty queue and stayed while customers 1–4 queued; customer 1 READY for 24 s → 0 sales. Exit/re-entry cycles then served customers 3 and 4 one per entry.)*
- [x] Guard transaction against double payment and duplicate stock claims. *(Station clears its claim before paying (completion runs once); only ready slot-0 customers can be claimed; entry during a running sale serves nobody; `Wallet` refuses non-positive, overspend and overflow (6 checks pass). Totals: 4 stocked → 4 sold → $20 = 4 × $5, 4 transactions, shelf 0. [!] Entry-during-a-running-sale not exercised directly in Play Mode.)*
- [x] Add basic register/coin/customer-exit feedback. *(Placeholder: floating gold "+$5" above the register (`FloatingText`, self-destroys), money HUD top-left (`HUD/MoneyText`, `MoneyHud` reads `Wallet`, punch on gain), customers walk out and despawn. No sound yet (Phase 6).)*
- [x] Play-test opening → shopping → checkout → exit repeatedly. *(One Play Mode run via Unity MCP, 5 customers: 4 served across 4 entries, 1 empty-shelf leave; all despawned; console clean. Shelf stock for the test was added directly (`ItemTransfer.TryProduce`) instead of by a stocking trip; stocking itself was verified in Phase 1/2. Player moved by teleport.)*

- [x] **Owner change 2026-12-14: continuous checkout while staffed (replaces one-per-entry, see spec §9.2 / CLAUDE.md).** *(`CheckoutStation` now starts the next transaction whenever a player is in the zone and the head customer is ready. Play Mode, player stood at the counter without leaving: 5 transactions in a row (32.9 / 37.0 / 40.9 / 45.4 / 49.1 s — gaps are customer arrival, not stalls), 6 tomatoes → $30. Edge cases: head customer ready for 4 s with nobody at the counter → 0 transactions; player entered and left the moment the sale started → it completed 0.6 s later; next ready customer was not served in the following 6 s while away.)*
- [x] **Owner change 2026-12-14: cash pile on the counter.** *(`Assets/Scripts/Economy/CashPile.cs` on `Build_Counter/Built/Checkout/CashPile` (trigger box 1.5×2×2.2 at the counter's right end, ProximityZone Continuous 0.05 s, separate from the checkout zone). Sales `Deposit` there; bills (`Assets/Prefabs/Cash.prefab`, `Mat_Cash`, `Mat_CashBand`, one bill per $5, 2×2 stacked layers, max 40 shown) sit on `CashStackPoint` (unit scale). Walking into it moves money to the wallet in bundles (≥$5, ~20 ticks for a big pile) with a bill flying to the player; removal only after the wallet accepts. Play Mode: wallet stayed $0 through all 5 sales while the pile grew to $30; collected in 0.27 s → wallet $30, pile $0, 0 bills left. New onboarding step `CollectCash` after FirstSale ("Walk to the cash on the counter to collect it"); reached FirstUpgrade after collecting.)*

**Exit gate:** A newly stocked market attracts customers, a sale consumes stock and creates revenue exactly once.

### Phase 4 — Economy and paid construction

- [x] Centralize integer market money and validated debit/credit operations. *(Phase 3 `Wallet` (int; TryAdd/TrySpend refuse non-positive, overspend, overflow) owned by `MarketEconomy`; funding spends only through `Wallet.TrySpend`.)*
- [x] Implement construction state machine (locked / available / partly funded / building / built). *(2026-12-14: `Assets/Scripts/Construction/ConstructionProject.cs` (plain C#, `Restore` for saves: overpaid/finished data restores as Built, never replays a build). Edit Mode checks all pass, incl. locked refuses payment, unlock, restore clamping.)*
- [x] Add visible purchase-zone amount, cost and progress feedback. *(`ConstructionZone` marker: cream pad, "$paid / $cost" TextMesh facing the camera (dark brown after a readability fix), gold fill bar growing from the left. Play Mode: "$30 / $50", fill 0.60 after partial funding. Placeholder art.)*
- [x] Activate after continuous 0.5s occupancy; reset unspent activation dwell on exit. *(ProximityZone Continuous 0.5/0.05, maxTicksPerFrame 10. Play Mode: first payment +0.500/+0.501 s after entry; 9 in/out toggles of 0.3 s → 0 payments.)*
- [x] Transfer coins at 0.05s intervals based on **original cost / 90 ticks**. *(`ComputePerTick` = max(1, ceil(P/90)) in integer math; matches the formula for every P in 1..100,000. Play Mode $10,000: 90 payments, max gap 0.054 s.)*
- [x] Cap each payment to remaining cost and available money. *(P=95: per tick 2, last payment 1. $30 wallet on $50 → exactly 30 paid, wallet 0, never negative.)*
- [x] Verify affordable 20, 50, 100, 300, 500, 1,000, 5,000 and 10,000 funding within 5s total. *(Tick math (Edit Mode): 1.45 / 2.95 / 2.95 / 4.20 / 4.65 / 4.65 / 4.95 / 4.95 s; all P ≤ 100,000 finish within 90 ticks = 4.95 s. Play Mode measured from entry: $50 last payment +2.951 s, $10,000 +4.950 s; $500 span 4.150 s over 84 payments (+0.5 activation = 4.65 s).)*
- [x] Preserve partial funding on exit or insufficient balance; rate unchanged by contributions already made. *(Play Mode: $30 of $50 kept after leaving; re-entry paid the remaining 20 at the same $1/tick. Edit Mode: $500 project at $6/tick before and after partial funding.)*
- [x] After fully paid, animate construction for ~1.5s and instantiate/enable built object. *(Built object grows in from its ground pivot (ease-out-back) for buildDuration 1.5 s (Range 1–2), then exact scale; "Built" log 1.50 s after the last payment. First project: `Build_GardenBed2` ($50 pad at 10,·,−6.6) enables `Gardenbed2` + `GardenPlantView2` at (10, 0.3, −3.6); Play Mode: the new bed planted on its own (independent `CropPlot`).)*
- [x] Prevent repeat spending on built projects; update unlock/progression data. *(Building/Built refuse `FundTick`; the zone disables itself when fully paid and the marker hides. Fixed a found bug: Unity sends trigger messages to disabled scripts, so a disabled `ProximityZone` re-registered the player — it now ignores triggers while disabled (one entry per visit confirmed). Progression unlocks are Phase 5.)*
- [x] Add configurable upgrades: carry limit, movement speed, garden/shelf capacity; reserve worker upgrades for later. *(2026-12-14, owner chose in-world pads: `UpgradeDefinition` assets in `Assets/ScriptableObjects/Upgrades` (Carry +1 at $30/$80/$200; Speed +0.75 m/s at $40/$100/$250; Garden yield +2 per cycle on garden 1 at $60/$150) and `UpgradeZone` pads under `UpgradePads` at (6.6, ·, 3.6 / 1.1 / −1.4). Each level is funded by the same `ConstructionProject` rules; a player standing on the pad when a level completes must step off before the next level takes money; the last level shows MAX and disables the pad. New hooks: `PlayerMovement.AddMoveSpeed`, `CropPlot.AddYieldBonus` (ReadyStock capacity follows). Play Mode: Carry L1 at +1.96 s, then 2.5 s more standing → $0 taken; step off/on → L2 (4.47 s), L3 (3.82 s) → capacity 6, "Carry MAX", pad disabled, wallet exactly 1000−310; Speed partial $20/$40 kept away, finished on return → 4.75; Garden L1 → 8 per cycle, 8 ripe views, carry 6 harvested leaving 2. [!] Shelf capacity upgrade not offered: the tray is built for 20 (needs a longer tray first). Speed not felt with real keyboard input (value checked only). Money for tests added directly.)*
- [x] Test rapidly entering/leaving zones and concurrent payment requests (simulation). *(Rapid toggles above; Edit Mode co-funding: two $400 wallets on a $500 project → exactly 500 paid, 300 left.)*

**Exit gate:** Fully funded projects build once, partial funding persists, balances remain correct.

### Phase 5 — Starter journey and progression

- [x] Create clean-save undeveloped starting plot. *(2026-12-14: existing structures moved (world positions kept) under build pads, saved inactive: `Build_Shop` (pad 0,·,−6 → `Wooden_Shop_Floor`), `Build_Garden` (pad 7,·,1 → `Gardenbed` + `GardenPlantView`), `Build_Shelf` (pad 0.2,·,−3.6 → `TomatoShelfStation`), `Build_Counter` (pad −3,·,3.3 → `CounterBase`, `CounterTop`, `Checkout`). $10 each; starting money $40 (`MarketEconomy.startingMoney`); player start (0, 1, −8.5). Play Mode start: only grass, player, HUD ($40) and the Shop pad visible, 0 customers.)*
- [x] Implement sequence: build shop → garden → first tomatoes → shelf → stock → checkout → open → first sale → next upgrade. *(`Assets/Scripts/Progression/MarketProgression.cs`: steps BuildShop, BuildGarden, HarvestTomato, BuildShelf, StockShelf, BuildCounter, FirstSale, FirstUpgrade, Complete, judged from real state each frame (already-satisfied steps are skipped); a step's pad appears only when reached; a build counts only once its animation finishes. Upgrade pads (moved into the shop at x 3.8) and the Garden 2 pad appear after the first sale; FirstUpgrade completes on the first money spent there. Play Mode run 2: shop built 2.49 s, garden 4.95, planted 5.36, 3 picked by 20.4, shelf 23.23 (the 3 tomatoes were stocked while the shelf built, because the shelf pad overlaps its stocking zone, so StockShelf was skipped), counter 25.69, market open 25.69, first sale 33.42 ($10), first upgrade payment 33.94 → Complete.)*
- [x] Add short in-world guidance and unobtrusive goal indicators. *(`GuideView`: one-line goal at the top of the HUD (`HUD/GoalText`) and a small spinning gold diamond (`GuideMarker`) bobbing over the current pad/station; "Your market is open!" then hides after 4 s (checked: label and marker off). Pads now show a name ("Shop", "Garden 2"…) above the price; all pad markers raised 6 cm so they show on the shop floor. Not cancellable yet (no settings UI).)*
- [x] Unlock customers only when required objects **and stock** are present. *(Spawner gates are now set by progression from finished builds (`CustomerSpawner.SetGates`; scene flags default false) plus the existing ≥1 stock rule. Play Mode: "Market open" logged at the moment the counter finished, not before.)*
- [x] Handle returning players without replaying completed onboarding. *(Phase 7: the onboarding step is saved; reload with step Complete showed no guide text/marker and all pads in their finished state. A restored CollectCash step with an empty counter moves on by itself.)*
- [ ] Test clean-save new-player flow end to end without cheats or Editor interventions. — Two full Play Mode runs from the clean start with **no** added money, stock or growth (real 15 s crop, real customers, real funding); console clean. [!] Movement was done by teleporting the player (MCP cannot press keys), so an owner playthrough with the keyboard is still needed to tick this.

**Exit gate:** New player can naturally reach first completed customer sale from an empty plot.

### Phase 6 — Mobile UI, sound and polish

- [x] Add small currency HUD and optional progression prompts. *(Money HUD + onboarding goal text from Phases 3/5, now inside `HUD/SafeArea` (`SafeArea.cs` fits Screen.safeArea; re-applies on rotation/resize).)*
- [x] Build right-edge collapsible icon panel with Upgrades, Construction, Expansion, Friends and Settings. *(2026-12-14: `Assets/Scripts/UI/SidePanel.cs` on `HUD/SafeArea/SidePanel` builds its UGUI at start: collapse tab + 5 icons (118 px) on the right edge, page to their left. Upgrades/Build pages read the real UpgradeZone/ConstructionZone state every 0.25 s while open (level, $paid/$cost, locked, built); buying stays on the in-world pads. Play Mode: each page opens with only its rows (4/5/2/2/3), same icon closes, collapse hides icons and keeps the tab. Render: `Temp/Captures/phase6_build_page.png`. Icons are placeholder glyphs.)*
- [x] Make Expansion and Friends explicit future placeholders; do not simulate real networking. *("Coming soon" / "Not connected - offline only" text; no networking code.)*
- [x] Add master/music/SFX controls and persistent settings. *(`Assets/Scripts/Settings/GameSettings.cs` on `GameSystems` (PlayerPrefs keys `settings.masterVolume/musicVolume/sfxVolume`, defaults 1 / 0.5 / 0.8, saved on panel close, pause and quit). Play Mode: moving the 3 sliders set the values, PlayerPrefs, AudioListener.volume (master), music source (music × 0.35 mix) and SFX source; values restored after the test.)*
- [x] Add mobile joystick with touch-safe layout; preserve desktop play testing. *(`Assets/Scripts/UI/VirtualJoystick.cs` on `HUD/SafeArea/JoystickArea` (left half, lower 80 %): floating stick appears under the finger, 110-unit travel, 12 % dead zone, ignores a second finger; off on desktop unless `showOnDesktop`. `PlayerMovement.joystick` reference; same world mapping as WASD, analog speed. EventSystem + StandaloneInputModule added (legacy input). Play Mode with simulated pointer events: right → (1,0) clamped at 110, half up → (0,0.5), tiny drag → 0, second finger ignored, release hides; full forward push walked exactly 4.00 m/s along +Z. [!] Real touch on a device not tested.)*
- [x] Add pickup, shelf, crop, sale and construction visual/audio feedback. *(`Assets/Scripts/Audio/GameAudio.cs` on `GameSystems`. PLACEHOLDER SOUNDS synthesised in code (owner left the choice open; no audio files): pickup (pitch rises with stack), deposit, register ka-ching on sale, coin on cash collect, funding ticks (throttled 0.1 s), build-complete and upgrade arpeggios, UI click, and a calm 9.6 s music loop. Optional real-clip override for music. Visuals: bills fly to the player, "+$N" when the pile is swept, plus earlier floating text/pad fills/money punch. Play Mode: music looping, sale SFX playing, pitched one-shot source created. Sound quality not judged by ear — owner check.)*
- [ ] Upgrade placeholder assets to consistent original stylized low-poly models where feasible. — Not started (art pass; capsules/primitives remain).
- [ ] Test readable UI and camera on representative iPhone aspect ratios. — Only checked in the 1120×737 Editor Game view; needs device/Device Simulator check.

**Exit gate:** First market gameplay is understandable, responsive and visually cohesive on mobile-oriented screen layouts.

### Deferred polish backlog (owner requests — after a full working prototype)

- [ ] Onboarding instructions at the top of the screen: nicer look (panel/background, icon, typography, entry animation). Requested 2026-12-14; current version is plain white outlined UI Text (`HUD/GoalText`, `GuideView`).

### Phase 7 — Save/load and deployment validation

- [x] Define versioned save schema and unique IDs for items/structures/stations. *(2026-12-14: `Assets/Scripts/Save/SaveData.cs` (version 1, JsonUtility, enums stored by name). Stable IDs: projects shop / garden_bed_1 / tomato_shelf / checkout_counter / garden_bed_2; upgrades carry_limit / move_speed / garden1_yield; gardens garden_tomato_1/2 (`GardenBed.gardenId`); shelf shelf_tomato_1 (`TomatoShelf.shelfId`); item tomato. All checked unique in the scene.)*
- [x] Save currency, crop state, shelf stock, carried stock, upgrades, partial funding, buildings, tutorial progression. *(`Assets/Scripts/Save/SaveService.cs` on `GameSystems` → `persistentDataPath/ourmarket_save.json`; also counter cash, crop regrow timers + yield bonus, player position. Autosave every 5 s, on pause and on quit; temp-file write then copy. Customers are not saved: unpaid items in their hands go back to the shelf in the save.)*
- [x] Implement robust load on fresh or absent save, plus safe fallbacks for corrupt/incompatible data. *(Play Mode: no file → "new game"; garbage JSON → new game, file kept as `.bad-<time>`, one warning; version 99 → same. Restore methods clamp bad values: Edit Mode checks pass (overpaid project → built with paid = cost; negative paid → 0; negative money → 0; 99 ripe → clamped to slots).)*
- [x] Restore scene visuals exactly once, no duplicate shelves or tomatoes. *(Each system restores through its own data (ConstructionZone.RestoreSaved, UpgradeZone.RestoreSaved, CropPlot.Restore, Wallet.Restore, CashPile.Restore, items re-created once into empty containers); builds restore silently without animation/sound. After 2 reloads: 1 shop floor, 1 shelf, 1 checkout, carry views 4 = carried 4, ripe views = ripe count, 3 bills for $15, capacity 4 (upgrade not applied twice).)*
- [x] Verify complete/partial purchases and customer stock after reload. *(Session 1 (real play + $100 test money for the upgrade checks): 4 builds, carry L1 bought, speed 20/40, garden 2 12/50, carry 4, $53, $15 on counter, plot 2 ripe + 4 regrowing. Saved file = in-game snapshot except regrow timers advanced by the 6.6 s until quit. Reload: every value back as saved; speed stayed 4.0, partial payments resumable. Crop timers: Edit Mode round trip ripens on the same steps as the original over 10 s.)*
- [x] Test new game, save/restart, repeated reload and profile resets. *(Settings → "Reset progress" (two taps) deletes the save and reloads the scene: new game at $40, BuildShop, one GameAudio, music on. All test save files deleted afterwards so the owner starts fresh.)*
- [ ] Validate mobile build settings and iPhone build if supported by environment. — [!] This Unity install has **no iOS or Android Build Support module** (`IsBuildTargetSupported` false for both), and iOS builds need a Mac + Xcode. Player settings still defaults: company "DefaultCompany", bundle `com.DefaultCompany.Our-Market`, orientation AutoRotation (portrait/landscape is an owner decision, spec §18).
- [ ] Document runtime performance and actual device/editor tests (do not invent unrun tests). — Editor only so far; see Phase 6/7 notes. No device run.

**Exit gate:** Stable single-player, replayable tomato-market vertical slice.

### Phase 8 — Future shared-world systems (deferred)

- [ ] **DEFERRED:** Select backend/network stack and define shared authoritative transaction model.
- [ ] **DEFERRED:** Two-player sessions with separate avatars and real-time shared market.
- [ ] **DEFERRED:** Persistent cloud state, either player solo while partner offline.
- [ ] **DEFERRED:** Robust reconnect, conflict resolution, shared construction/customer/harvest safety.
- [ ] **DEFERRED:** Friends/invitations panel wired to actual online functionality.

### Phase 9 — Future content (record only)

- [ ] **DEFERRED:** Mailbox/notes, hidden presents, customized gifts, memory journal, surprise projects.
- [ ] **DEFERRED:** Two-person hand-carried oversized items, plus a solo-friendly path.
- [ ] **DEFERRED:** Worker roles, schedules, personalities and minimal assistance.
- [ ] **DEFERRED:** Chicken/animal feeding, lifecycles and eggs/meat resource loop.
- [ ] **DEFERRED:** Market expansion scene and pizza shop around 60–75% branch completion (threshold TBD).
- [ ] **DEFERRED:** Sims-like worker relationships, gossip and optional AI-powered dialogue.
- [ ] **DEFERRED:** Full story/backstory, expanded character customization.
- [ ] **DEFERRED:** Evaluate monetization; do **not** implement ads, IAP or pay-to-win now.

## Test checklist (update with actual results)

| Test | Expected | Result / evidence |
|---|---|---|
| Camera turn | Player rotates, camera orientation stays fixed | **Pass** 2026-12-14 (Play Mode, MCP): rotation delta 0.0000° after 180° + 90° player spins and a move; position follow error 0.0000. |
| 3-item carry | Exactly three visible tomatoes, then stop | Not run |
| Stock deposit | One inventory removed per shelf item added | Not run |
| Slanted rows | Constant rise each row, 20 visible items | Not run |
| Growth | Ready only after configured time | Not run |
| Customer sell | One existing shelf item consumed | Not run |
| Checkout repeat | Entry serves one; stay serves none; reentry serves next | Not run |
| Funding $500 | $6/tick; completion approximately 4.7 s | Not run |
| Partial funding | Persist when walking away/out of funds | Not run |
| Construction | 1–2 s after funding; built exactly once | Not run |
| Save/reload | All material state restores exactly once | Not run |
| Mobile | Touch controls and safe area functional | Not run |
| Double trigger (Player has CharacterController + CapsuleCollider) | Each zone counts the player once; harvest every 0.4 s, stock every 0.15 s | **Pass** 2026-12-13, Play Mode via Unity MCP. Before fix: harvest 0.20 s, stock 0.08 s (2× speed). After: harvest 0.41/0.40 s, 1 player / 2 colliders tracked; stock average 0.155 s (Editor in background at ~10 fps, so individual intervals snap to ~0.1 s frames). |
| Zone exit / orphan cleanup | Leaving a zone stops its action; disabled colliders don't leave stale occupancy | **Pass** 2026-12-13. Teleport (CC disable/enable) out of garden → 0 players/colliders/timers, no further harvest. Normal `CharacterController.Move` exit → cleared. Disabling `CapsuleCollider` inside garden → player still counted (1 collider), harvest continued at 0.40 s. |
| Collect → deposit → collect again | 3 tomatoes, deposit all, return and collect 3 again | **Pass** 2026-12-13 (teleport-driven, no keyboard input). Shelf 3/20 with 3 visuals; carry count matched at each step. |
| Proximity modes (temporary Play-Mode-only test zones + garden/shelf) | EnterOnce once per entry; Dwell once after delay, not on short visit; Continuous delay 0.5/interval 0.05 → tick 90 ≤ 5.0 s | **Pass** 2026-12-14. EnterOnce: 1 activation over 8 s stay; walk out + back in → exactly 1 more. Dwell 0.5: activated +0.5004 s, once; 0.061 s visit → none. Funding-shaped Continuous: tick1 +0.5001, tick2 +0.5505, tick90 +4.9501 s. Garden harvests +0.400/0.801/1.201; shelf deposits 0.152/0.149 apart (first at +0.318 because the MCP teleport call stalls the main thread ~0.3 s). A first version activated 0.016 s early (summed frame deltas); fixed by timing from the entry timestamp before this pass. 0 warnings/errors. |
| Data-backed carry/shelf, fill to 20 | Data count = view count always; positions unchanged; shelf stops at 20; nothing lost | **Pass** 2026-12-14, Play Mode via Unity MCP. 7 garden↔shelf trips: carry and shelf data = views at all 14 checks; shelf positions vs original formula max error 0.00000; shelf 20/20 with player keeping 1 (21 = 20 + 1); no further deposits while waiting at full shelf; 20 "Shelf stocked" logs; 0 warnings/errors. World row rise 0.24 m each row (local 0.12 × parent scale — unchanged, Phase 2 issue). |

## Agent handoff log

### 2026-12-13 — Initial planning documents
- Created `spec.md`, `CLAUDE.md`, and `tasks.md` from the agreed design conversation.
- No Unity source repository was attached or inspected; all implementation boxes intentionally unchecked.
- **Next:** Phase 0 audit of actual Unity project.

### 2026-12-13 — Phase 0 audit
- **Files changed:** `tasks.md` only (Audit section, Phase 0 checkboxes, this entry). No game files touched.
- **Checks run:** read all 5 scripts, `SampleScene.unity` YAML, `Tomato.prefab`, materials/meta GUIDs, `ProjectSettings` (version, input, graphics, build scenes, tags/layers), `Packages/manifest.json`, `Library/ScriptAssemblies` timestamps, `%LOCALAPPDATA%/Unity/Editor/Editor.log`, git status/log.
- **Not run:** Unity Editor, Play Mode, batch compile, any gameplay test.
- **Blockers:** compile error CS1024 in `Assets/Scripts/CameraFollow.cs` line 1.
- **Follow-up (same day):** removed line 1 `#hi` from `Assets/Scripts/CameraFollow.cs`; batch-mode compile succeeded (exit 0, no CS errors/warnings).
- **Next:** reopen `SampleScene` in Unity, confirm a clean compile and re-save the scene so stale serialized fields refresh; then a manual baseline play test (move, harvest 3, stock shelf). After that, Phase 1 starting with the duplicate-collider trigger occupancy fix.

### 2026-12-13 — Phase 1: duplicate trigger occupancy fix
- **Implemented:** `PlayerZoneOccupancy` (plain C# tracker: collider→player map, per-player collider count, stale-collider pruning). `TomatoGarden` and `TomatoShelf` now register enters/exits through it, refresh it from `OnTriggerStay` (no gameplay in Stay), and advance one timer per player per frame in `Update` using `Time.deltaTime`. Added `OnDisable` cleanup, `rb.sleepThreshold = 0` on zone bodies so Stay callbacks keep arriving, and no catch-up bursts after frame hitches. Serialized fields and Inspector wiring unchanged.
- **Files changed:** `Assets/Scripts/PlayerZoneOccupancy.cs` (+ `.meta`, new), `Assets/Scripts/TomatoGarden.cs`, `Assets/Scripts/TomatoShelf.cs`, `tasks.md`. No scene/prefab changes (scene not dirty).
- **Checks run (Unity 2021.3.21f1 Editor via Unity MCP):** compile clean (0 errors/warnings); Play Mode baseline reproduced the bug; Play Mode after fix: see Test checklist rows "Double trigger", "Zone exit / orphan cleanup", "Collect → deposit → collect again". A first version of the fix kept a stale occupant after a teleport; found in Play Mode and fixed with Stay-based pruning before this entry.
- **Not verified:** keyboard-driven walking (tests moved the player by teleport and `CharacterController.Move`); visual appearance; behaviour at 60 fps with the Editor focused (timing logic is frame-rate independent but was only observed at ~10 fps). No automated test assembly exists yet.
- **Next:** Phase 1 — `ItemDefinition` + central transfer operation (garden → player → shelf) so carried/shelf counts are data, not GameObject lists.

### 2026-12-14 — Phase 1: item data layer + data-backed carry/shelf
- **Implemented:** `ItemDefinition` + `Tomato.asset`; `ItemContainer`/`ItemTransfer` (commit `a2ddbc9`). `ItemViewList` view sync; `PlayerCarryStack`, `TomatoGarden`, `TomatoShelf` now hold/transfer data and rebuild visuals from it. Scene wiring: garden `producedItem` and shelf `acceptedItem` → `Tomato.asset`. Scene re-saved: stale fields dropped (`tomatoPrefab`, carry `stackSpacing`, shelf `spacing`, CameraFollow `offset`/`followSpeed`); CameraFollow and shelf spacing fields now serialized with the values already in effect (no behaviour change).
- **Project setting (commit `eed09ac`):** Domain Reload disabled on entering Play Mode — the reload was dropping the MCP connection.
- **Test procedure note:** an unfocused Unity 2021.3 Editor stops ticking Play Mode; set `Application.runInBackground = true` at runtime (Play session only) before timing tests. Minimizing the Editor also freezes Play Mode.
- **Checks run:** compile clean; Play Mode fill-to-20 test (Test checklist).
- **Not verified:** keyboard-driven movement; appearance.

### 2026-12-14 — Camera framing (owner-approved)
- **Implemented:** new `CameraFollow` (fixed pitch/yaw, separate zoom, player screen-height framing, `Snap To Target` context menu); spec §4.2 updated to the owner's My Mini Mart-style camera direction and 40%-from-bottom framing. Owner confirmed WASD movement works.
- **Verified:** Play Mode framing/rotation checks above; two MCP renders reviewed.
- **Observed, not changed (owner decision needed):** yaw 5° makes the shop look tilted against a My Mini Mart-style screen-aligned view (yaw 0 would align it); lowest carried tomato hidden inside the player capsule (CarryPoint too low) — carry-visual change, needs approval.

### 2026-12-14 — Yaw 0 + raised carry point (owner-approved)
- **Changed:** `CameraFollow.yaw` 5 → 0; `Player/CarryPoint` local position (0, 0.65, 0) → (0, 1.2, 0). Scene only; no code change.
- **Verified (Play Mode, MCP):** 3 carried tomatoes, bottoms at 2.605 / 2.955 / 3.305 vs capsule top 2.580 (all clear); camera rotation (50, 0, 0); render shows all 3; stocking regression OK (3 → shelf, data = views). Console clean.
- **Phase 1 complete.** Next: Phase 2 — crop state machine (Empty → Planted → Growing → Ready → Harvested) replacing the unlimited garden source.

### 2026-12-14 — Camera yaw −15° (owner request: "slightly off right" so the game reads as 3D)
- **Changed:** `CameraFollow.yaw` 0 → −15 (camera sits to the right, looking slightly left; world stays axis-aligned). Scene only. Compared yaw −20 / −12 / −15 orthographic and −15 perspective via MCP renders (Temp/Captures); previews reverted before saving.
- **Verified (Play Mode, MCP):** camera rotation (50, 345, 0) unchanged through player turn; player focus at viewport (0.5000, 0.4000); render at the garden shows side faces of the bed and all 3 carried tomatoes. Console clean.
- **Owner decision:** keep orthographic (perspective preview reviewed and declined). Recorded in spec §4.2.

### 2026-12-14 — Phase 1 status at stop
- **Done & verified:** duplicate-trigger fix, ItemDefinition/containers/transfer, data-backed carry + shelf, ProximityZone modes, camera fixed-orientation check, Play Mode loop tests.
- **Open:** keyboard movement (manual owner check); 60% screen framing — stopped before changing the camera (owner approval required; spec wording conflict, see report).
- **Next:** camera framing once approved; then Phase 1 exit gate with keyboard walk-through.

### 2026-12-14 — Owner changes before Phase 6 (crops, checkout, cash pile)
- **Changed:** `CropPlot.cs`, `CropPlotView.cs`, `GardenBed.cs`, `CheckoutStation.cs`, `MarketProgression.cs`; new `Economy/CashPile.cs`, `Prefabs/Cash.prefab`, `Materials/Mat_Cash.mat`, `Mat_CashBand.mat`; scene: CashPile under the counter, wired to CheckoutStation and MarketProgression. Docs: CLAUDE.md checkout contract + spec §7/§9.2 record the owner decisions; spec §12 + "Deferred polish backlog" hold the nicer onboarding-text request.
- **Verified:** Unity MCP reconnected after PC restart. Compiles clean; Edit Mode crop checks pass; one full teleport-only playthrough from an empty plot (auto-plant, ripening while away, per-fruit regrow, 5 continuous sales, cash collection, onboarding to FirstUpgrade) plus checkout edge cases. Console clean; Play Mode exited, test hooks removed.
- **Not verified:** keyboard feel of collecting cash (owner playthrough); `CheckoutStation` still has an unused serialized `economy` value in the scene (harmless).
- **Next:** Phase 6 — right-edge panel, settings, joystick, feedback.

### 2026-12-14 — Garden zone fix + Phase 6 UI/audio/joystick
- **Changed:** both `TomatoHarvestZone` triggers enlarged (all sides). New: `Assets/Scripts/UI/SidePanel.cs`, `UI/VirtualJoystick.cs`, `UI/SafeArea.cs`, `Settings/GameSettings.cs`, `Audio/GameAudio.cs`. Edited: `PlayerMovement.cs` (joystick), `ConstructionZone.cs` (DisplayName, build sound), `UpgradeZone.cs` (Definition, upgrade sound), `CheckoutStation.cs` (sale sound), `CashPile.cs` (coin sound, "+$N"). Scene: `GameSystems` (GameSettings, GameAudio), `EventSystem`, `HUD/SafeArea` (JoystickArea, MoneyText, GoalText, SidePanel).
- **Verified:** compile clean; Play Mode checks above; console clean; Play Mode exited.
- **Open:** art pass; iPhone aspect/safe-area check; real touch; owner listen-through of placeholder sounds.

### 2026-12-14 — Phase 7 save/load
- **Changed:** new `Save/SaveData.cs`, `Save/SaveService.cs`; restore hooks in `Wallet`, `ConstructionZone`, `UpgradeZone`, `CropPlot`, `GardenBed` (gardenId), `TomatoShelf` (shelfId), `CustomerController` (Shelf), `MarketProgression` (restored Complete hides guide; CollectCash with empty counter), `SidePanel` (Reset progress). Scene: SaveService on GameSystems with all lists wired; IDs set.
- **Verified:** see Phase 7 items. Console clean; Play Mode exited; test saves deleted.
- **Blocked:** mobile build modules not installed.

<!-- Keep appending dated entries: files changed, checks run, unresolved blockers, next task. -->
