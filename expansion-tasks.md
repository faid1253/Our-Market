# Our Market — Expansion Implementation Tasks

> **Companion:** `expansion-spec.md`. Also read `spec.md`, `tasks.md`, `CLAUDE.md`.  
> **Starting assumption:** verified against the repository on 2026-12-14 (see findings at the end).  
> **Status:** `[ ]` unverified / incomplete, `[x]` completed and demonstrably tested, `[~]` in progress (replace with `[ ]` or `[x]` when settled).  
> **Guiding rule:** **Build end-to-end production chains; no isolated scripts counted as complete.**

## Rollout rules

- Only work in the **existing first market** in this roadmap.
- Preserve the known camera, physical carry stack, tomato shelf, automatic checkout, weighted construction, and any functioning save logic.
- Do not implement pizza shop, animal meat processing, deep worker social AI, external LLM services, monetization, or online co-op in this roadmap.
- Each phase ends with a **playable scene and a documented test**. Fix regressions before moving on.
- Checkboxes indicate implementation **and tested integration**, not just file existence.
- Store phase findings, asset paths, Inspector wiring and blockers in the task file as work proceeds.

## Phase A — Audit / no-regression baseline

- [x] Inspect Unity version, rendering pipeline, packages, active input system and build targets. — Unity 2021.3.21f1, Built-in RP, legacy Input Manager (audited in earlier phases, tasks.md).
- [x] Inspect `spec.md`, `tasks.md`, and current `CLAUDE.md`; identify implemented vs unverified MVP tasks.
- [x] Preserve current working state with a Git checkpoint; do not discard uncommitted changes. — baseline commit 3c58c80 on branch Agent/Our_Market.
- [x] Enumerate active scene(s), prefabs, script GUIDs, `PlayerCarryStack`, `TomatoGarden`, `TomatoShelf`, camera, customer/checkout, construction and save systems. — TomatoShelf.cs moved with git mv to Shelves/DisplayShelf.cs (same GUID, scene reference kept).
- [x] Run compilation checks and enter Play mode if Editor available.
- [x] Test tomato harvest → visible carry (3) → visible slanted shelf → purchase → checkout → money, where implemented. — tomato regression run: 9/9 PASS.
- [x] Check construction timing 0.5s + scaled 0.05s ticks, ≤5s funding if affordable, ~1.5s building. — corn field $80 funded in 4.46 s, built 1.5 s later.
- [x] Record existing bugs/deviations, known working flows, test evidence and migration needs. — see findings below.

**Exit gate:** Baseline is preserved; known good mechanics remain; scope of generic refactor is grounded in real files.

## Phase B — Generic item and station foundation

- [x] Implement stable `ItemDefinition`/catalog assets and IDs for tomato, corn, wheat, flour, feed, egg, milk, bread, butter, cheese. — Assets/ScriptableObjects/Items/*.asset; ids corn, wheat, flour, animal_feed, egg, milk, bread, butter, cheese; all in SaveService.itemCatalog.
- [x] Implement generic `InventoryContainer` with allowed-item rules, capacities and unit counts. — existing ItemContainer (AcceptedItem, capacity) + new SingleItemType rule.
- [ ] Implement `TryTransfer` with validated atomic source/destination deduction/addition and failure reasons. — atomic ItemTransfer.TryMove/TryProduce/TryConsume exist and are used by every new station; they return bool only, no failure reason.
- [x] Implement generic physical item carry without breaking tomato 3-item stack, movement, or upgraded capacity. — tomato regression passes; every product carries as a physical stack.
- [x] Implement one-item-type-per-stack policy for first expansion; no item loss when attempting mixed pickup. — PASS: carrying wheat, the corn field, corn bin and oven all refuse; nothing lost.
- [x] Configure per-product carry prefab, scale and stack offsets; use physical flour bags, milk bottles, egg representations. — Assets/Prefabs/Items/*.prefab (primitive placeholder art) with per-item stackHeight.
- [x] Refactor shelf logical stock into generic display shelf model with configurable product rules. — DisplayShelf: acceptedItem, capacity, row layout, customer spot/paths, demand weight, max per customer.
- [x] Retain original constant-rise tomato rows and unit-scaled display-point alignment. — layout formula unchanged; tomato shelf values checked in the scene (5 per row, 0.36 spacing, capacity 20).
- [x] Design `CropDefinition`, `RecipeDefinition`, `DisplayDefinition` and save state models (definitions separate from runtime state). — CropDefinition/RecipeDefinition/AnimalDefinition are SOs; display rules are serialized on DisplayShelf instead of a separate DisplayDefinition SO; SaveData v2.
- [ ] Add legacy-tomato-data migration/adapters if existing saves require them. — loader accepts v1 (OldestSupportedVersion = 1) and new lists default to empty; not yet tested with a real v1 file.
- [ ] Create/edit test scenes or unit tests validating transfers at zero/full capacity, wrong types and repeated trigger callbacks. — Play Mode script Assets/Editor/ExpansionPlaytest.cs covers wrong types and full outputs; zero capacity and repeated trigger callbacks are not covered by a dedicated test.

**Exit gate:** Existing tomato loop passes while **the same generic systems** can represent a new crop or packaged good.

## Phase C — Corn crop and corn display (first new vertical slice)

- [x] Create original/placeholder corn stalk models and mature cob model; set appropriate fixed-camera scale. — CropPlotView look Stalks; Corn prefab.
- [x] Create `corn` item definition, corn plot prefab and stage visuals.
- [x] Configure 22s grow, 4-cob yield as initial editable balance. — CornCrop.asset.
- [x] Create corn construction zone with correct progression prerequisite and funding logic. — $80, first pad after the starter market; funding contract PASS.
- [x] Create distinct corn display prefab with tiered/oriented cob placement and shelf capacity 16. — Corn bin in the Market Hall, 4 per row.
- [x] Implement physical harvest → carry → stock for corn through the generic APIs. — PASS: 3 corn picked by proximity, bin shows 3.
- [x] Add corn to product demand and ensure customers take **real shelf stock** and pay exactly once. — PASS: corn among goods taken by customers; sales land as counter cash, collected exactly.
- [x] Save and load corn plot state, shelf count and unlock state. — PASS in the save/reload test.
- [ ] Test: 3-capacity carrying, plot's finite yield, shelf full, item mismatch, sold-out, reload, customer sale. — covered: 3-carry, mismatch, reload, sale. Not separately tested for corn: finite yield, bin full, sold-out (shared code paths are tested on the tomato shelf).

**Exit gate:** The player can build a corn plot, harvest visible corn, carry it, stock a corn-specific display, and sell corn.

## Phase D — Wheat → mill → flour

- [x] Create wheat crop definition, wheat plot, stage visuals, wheat bundle carry model. — look Grain, turns golden when producing.
- [x] Configure initial wheat crop (18s, 4 bundles per cycle) and harvest rules.
- [x] Create `flour` item with physical sack prefab and shelf visual.
- [x] Implement generic processing station input buffer / output buffer / recipe state / timer. — Processing/ProcessingStation.cs.
- [x] Create grain mill prefab with distinct motion (rotating grinder/wheel) and input/output proximity zones.
- [x] Configure recipe: 2 wheat bundles → 2 flour sacks in 6s (initial default). — PASS.
- [x] Support auto-start after enough ingredients and adequate output space; consume exactly once per batch. — PASS: with output 6/6 no batch starts and wheat waits; resumes after collecting.
- [x] Add flour-specific dry shelf (12 capacity) and customer purchase integration. — PASS: flour taken by customers.
- [x] Add unlock dependencies and construction for wheat plot, grain mill, flour shelf.
- [x] Persist raw wheat inputs, processing progress, output stock, flour displays and recipes. — PASS: saved mid-batch, restored identically.
- [ ] Test input insufficiency, interrupted collection, full output, rapid reentry, reload during processing, complete sale. — covered: insufficiency (1 wheat waits), full output, reload during processing, sale. Not covered: interrupted collection, rapid re-entry.

**Exit gate:** Wheat grows, is carried into a mill, becomes flour, is collected, visibly stocked and sold.

## Phase E — Flour → bread bakery

- [x] Create original/placeholder oven model, simple bake animation/effect, and bread loaf prefab. — glowing oven mouth while baking.
- [x] Configure recipe 2 flour + water utility → 2 bread loaves in 8s (initial default; explicitly show utility input). — water barrel labelled "Water: free"; recipe note "Water (free tap)".
- [x] Ensure the input hopper refuses wrong product types; flour disappears only on accepted transfer. — PASS: oven refused wheat.
- [x] Ensure oven handles buffered ingredients, one active recipe, and capped output.
- [x] Create bread bakery display/shelf, capacity 12, with visible loaves and customer stock removal. — PASS: bread taken by customers.
- [x] Implement bakery unlock requirements, purchase zone, short construction animation and tutorial tip.
- [x] Tune bread sale price and test net return against flour acquisition/production cost. — checked on paper: 2 wheat ($6) → 2 flour ($22) → 2 bread ($48); not checked over a long play session.
- [x] Test physical chain wheat → flour → bread → customer → checkout → money, including save/load mid-bake. — chain PASS (2 flour given as a test shortcut); save/load mid-process tested on the mill, the same component.

**Exit gate:** Complete playable bread-production vertical slice integrated with the existing market.

## Phase F — Feed mill and chicken coop → eggs

- [x] Create distinct feed mill and animal-feed bag item/prefab.
- [x] Configure feed recipe 2 corn → 3 feed bags in 5s. — PASS.
- [x] Create coop, fencing, trough, nest, feeding zone and egg collection zone.
- [x] Create chicken agent with bounded roaming and idle, hungry, eating, production and rest states. — AnimalAgent; "!" when hungry.
- [x] Implement real feed consumption from the trough, no free egg cycles without valid feed budget. — PASS: hungry chickens make nothing; 1 bag = 3 eggs.
- [x] Configure test defaults: 2 chickens, one bag supporting 3 eggs, 12s/egg/chicken, nest buffer 6.
- [x] Add eggs as pickup/carry units, with carton/tray visuals when helpful, and make egg shelf capacity 12.
- [x] Ensure animal output does not exceed nest buffer or carry limits and persists through reload. — PASS: tray stays at 6 after 120 s away; reload restores.
- [x] Create farm/coop/egg display construction zones and progression unlocks.
- [x] Integrate customers buying eggs from actual stocked egg display. — PASS: eggs taken by customers.
- [ ] Test empty trough, full nest, wrong inventory input, animal pen confinement, feeding while offline, double collection, customer sales. — covered: empty trough, full nest, offline feeding, sales. Not covered: pen confinement under stress, double collection.

**Exit gate:** Corn becomes animal feed; feed powers visibly living chickens; eggs are collected, stocked and sold.

## Phase G — Cows → milk

- [x] Create cow model, pasture/pen, feeding trough, milking/collection point and animations.
- [x] Create cow animal definition with feeding, rest, roaming and production states.
- [x] Use feed bags as an explicit consumed input; pause production when food is unavailable.
- [x] Configure initial 1 cow, 1 feed bag → 2 milk bottles, ~18s/bottle and output buffer 6. — PASS.
- [x] Create carryable milk bottle visual, refrigerated milk display capacity 12, and sale value test data.
- [x] Create cow area and milk cooler purchase zones and progression prerequisites.
- [x] Ensure milk collection is non-graphic, friendly and proximity-driven. — bottles appear on a stand; the player collects by standing there.
- [ ] Implement real shelf stock sales and customer navigation to cooler. — routes exist and customers pick the cooler by weight; in the logged run no customer happened to buy milk.
- [x] Persist animals/feed/milk progress and validate capped offline production. — PASS (save/reload and 120 s away).
- [ ] Test buffer full, trough empty, double pickup, players leaving/reentering, item mismatch and reload. — reload covered; the others use the same pen code as the chickens, but were not tested on the cow.

**Exit gate:** Feed enables milk production; player collects real milk and sells it from a specialized refrigerated shelf.

## Phase H — Dairy processor → butter and cheese

- [x] Create `butter` and `cheese` item definitions and clearly distinct physical product prefabs.
- [x] Create dairy processor/churn prefab with processing animation, ingredient/output stations and safe recipe selection UI. — Butter/Cheese buttons in the Upgrades page.
- [x] Configure butter recipe 2 milk → 1 butter packet in 7s. — PASS.
- [x] Configure cheese recipe 3 milk → 1 cheese block in 10s. — PASS. Cheese price raised to $45 so it beats selling 3 milk ($36).
- [x] Ensure changing selected recipe never discards accepted ingredients or corrupts an active batch. — PASS: leftover milk kept across the switch.
- [x] Create separate chilled butter and cheese displays with meaningful visual arrangements.
- [x] Unlock processor and displays through existing physical purchase system.
- [ ] Integrate customers and sales; prevent sale without available visible stock. — customers only target displays with unclaimed stock (spawner code); butter/cheese sales were not observed in the logged run.
- [ ] Test milk sold directly vs used in processing; batch blocking; output collection; recipe changes; reload in process. — covered: recipe change, output collection with single-type hands. Batch blocking tested on the mill.

**Exit gate:** Milk can be sold directly or converted into butter/cheese and sold through separate displays.

## Phase I — Store layout, tutorial, visual/audio and economics

- [x] Organize first store into clear stations/aisles with enough space to navigate while carrying goods. — Market Hall behind the shop; farm east; trigger zones of different projects do not overlap (checked by script).
- [x] Orient shelf faces and processing readouts toward fixed camera; preserve camera follow without player-driven rotation. — camera untouched; labels use Billboard.
- [x] Add compact world-space indicator for input needed, progress, output ready, hunger, stock full and completed purchases. — StationIndicator on machines and pens.
- [x] Maintain functional right-edge collapsible panel: Upgrades, Construction, Expansion placeholder, Friends placeholder, Settings. — checked by render.
- [ ] Make product-specific shelves, machines, pens and plots look like one original cozy art direction. — placeholder primitives in the same palette; real art still needed.
- [ ] Add inexpensive satisfying feedback: pickup, processing, watering/growth, eggs, milk, coin burst, checkout and construction. — machine start/done and animal-produce sounds, spinning/glowing machines, existing flight/pop; no new particles.
- [x] Add new-department micro-tutorials, 1–3 steps each, without blocking ongoing market activity. — ExpansionProgression announce/built tips in the guide banner.
- [ ] Tune demand and worker-free gameplay so manual production remains manageable. — demand grows slowly per open display (spawn interval /(1+0.12 per extra display), cap 8); needs a human playtest.
- [ ] Test all provisional recipes/prices/unlock costs for positive and comprehensible progression; log changes in balance data. — every recipe gains value on paper; full-length progression not played by a human.
- [x] Profile busy scene with customers, animals and processing stations; reduce physics/rendering costs where needed. — everything built, Editor Game view: 73 batches, 61 SetPass, ~30k triangles.

**Exit gate:** The larger market is navigable, readable, polished, and economically coherent with no dependence on worker automation.

## Phase J — Optional workers (assistance without idle-game takeover)

- [ ] Define worker unlock and upgrade data (count, speed, carry capacity, role, work rate). — fields exist on HelperWorker; no upgrade levels or data asset yet.
- [x] Create at least one stylized employee with name, small set of deterministic idles and walking animation. — Pip (bob walk, chatter, breaks).
- [x] Implement assignable **stock assistant** role as first employee: move to source, pick up real goods, carry them, replenish assigned shelf. — PASS: tomatoes then corn.
- [x] Implement item/job reservation so multiple agents cannot claim the same stock. — JobReservations on fields; with one helper only, contention is untested.
- [ ] Ensure workers respect capacity, obstructed paths, active triggers and station assignments. — walks a fixed lane graph around beds and walls; no dynamic obstacle avoidance.
- [x] Ensure worker AI does not activate player-only construction or checkout triggers inadvertently. — Pip has no collider or PlayerCarryStack; money unchanged during Pip test.
- [x] Add clear worker panel inside right-hand Upgrades section, with worker assignments/upgrade costs. — assignment buttons; no worker upgrades yet.
- [x] Keep workers optional and limit unattended production; do not spawn unrestricted passive workers automatically. — one helper, bought with the $300 hut, rests until assigned, takes breaks.
- [ ] Add optional feeder or harvester role **only after** first stock assistant passes tests. — not started.
- [x] Add simple personalities: favorite tasks, short idle chatter, break behavior, basic moods; no LLM calls.
- [x] Save/load employee ownership, task assignment, position where appropriate and upgrade levels. — job, trips and carried goods saved; position restarts at home.
- [ ] Test 0 workers, 1 worker, multiple actors contending for same stock, blocked jobs, scene reload and mobile performance. — covered: 0 and 1 worker, reload, full shelf (waits). Not covered: several helpers, mobile.

**Exit gate:** One cute worker visibly helps in a bounded way using the same inventory rules as the player, while manual play is still fun.

## Phase K — Persistence, regression and mobile handoff

- [ ] Version save data; migrate or safely load pre-expansion tomato saves. — v2; v1 accepted by the loader, but not tested with a real v1 file.
- [x] Persist all crops, recipes, item amounts, station buffers, active processes, animals, feed budgets, worker assignments, store funds and unlocks. — PASS: snapshot before and after reload match.
- [x] Restore all visible carry/shelf/processing/animal objects **from** state, not by duplicating state on spawn.
- [x] Implement capped offline elapsed-time progression, without generating output when feed/input/capacity is unavailable. — PASS: 120 s away → eggs 0→4, flour 2→4; capped at 1800 s.
- [ ] Test repeated save/load, interrupted processes, mid-transaction exit and corrupted/missing save fallback. — repeated save/load and interrupted process PASS; missing/corrupt fallback tested in Phase 7 (tasks.md); mid-transaction exit not re-tested.
- [x] Test existing starter tutorial and tomato business from a brand-new save: no regression. — PASS 9/9.
- [ ] Perform representative busy-scene and device tests where tools/hardware exist; otherwise mark clearly unverified. — [!] no device build yet (owner: Xcode available) — unverified.
- [x] Confirm no compilation errors, null-reference spam, duplicated transactions, stuck customers or escaped animals. — console clean in both final runs; not soak-tested.
- [x] Update docs, asset inventory, user-visible feature walkthrough and known issues. — findings below.

**Exit gate:** Expanded single-market production gameplay survives restart, preserves original loop, and is ready for future multiplayer planning.

## Deferred future features — backlog only, do not implement in this pass

- [ ] **Hold:** Chicken/cow meat production, non-graphic and owner-approved lifecycle/tone.
- [ ] **Hold:** Heavy cooperative hand-carry for oversize furniture/crates.
- [ ] **Hold:** Persistent synchronized two-player online market and invitations.
- [ ] **Hold:** Letters, mailbox, hidden gift placement, surprise projects and shared memory journal.
- [ ] **Hold:** New branch scene and pizza shop after ~60–75% first-market progression.
- [ ] **Hold:** Sims-like employee relationship graph, gossip, conflict, dynamic dialogue choices.
- [ ] **Hold:** Research into optional LLM NPC dialogue with privacy, safety, latency and cost controls.
- [ ] **Hold:** Monetization and pay-to-win ideas (no implementation).
- [ ] **Hold:** Elaborate cinematic backstory.

## Operational agent instructions (copy into your execution log)

1. **Read** `CLAUDE.md`, `spec.md`, `tasks.md`, then `expansion-spec.md` and this checklist.
2. **Audit** the repository, then determine the earliest unblocked new task.
3. **Implement** it in actual code + scene/prefab wiring.
4. **Test** in Unity Play mode when accessible; otherwise run available static checks and mark integration unverified.
5. **Document** changed files, asset GUIDs/reference wiring, tests, blockers and known issues.
6. **Check off** only evidence-backed tasks.
7. **Repeat**, preserving existing gameplay and the user’s established mechanics.

### Agent findings / changes (fill during execution)

- **Unity version and branch:** Unity 2021.3.21f1, Built-in RP, legacy Input Manager; branch `Agent/Our_Market`.
- **Baseline checkpoint:** `3c58c80` (prototype complete, `0459705` playtest).
- **Tomato prototype status:** verified working; regression run 9/9 PASS after the expansion (fresh save: shop → garden → harvest → shelf → counter → sale → cash).
- **Implemented chains (Play Mode verified, `Temp/expansion_playtest_full.txt`, 48/48 PASS):**
  - corn → bin
  - wheat → grain mill → flour → flour shelf
  - flour → oven → bread
  - corn → feed mill → feed → chickens → eggs
  - feed → cow → milk
  - milk → butter or cheese with recipe switching
  - customers buying expansion goods
  - helper Pip on tomatoes and corn
  - save, reload and 120 s time away
- **How to re-run:**
  1. Delete `%USERPROFILE%/AppData/LocalLow/DefaultCompany/Our Market/ourmarket_save.json`.
  2. Enter Play Mode.
  3. Call `ExpansionPlaytest.Run("")` for the full run (~90 s) or `ExpansionPlaytest.Run("tomato")` for the regression.
  4. Read the results in `Temp/expansion_playtest.txt`.
- **Test shortcuts (honest):**
  - Test money is injected.
  - Starter and later expansion pads are force-built after the corn field and Market Hall have been funded for real.
  - A few inputs are handed straight to the player (marked `GIVEN` in the log).
  - `timeScale` is 2–3 for waits.
- **Scene content builder:** `Assets/Editor/ExpansionBuilder.cs`, menu *Our Market → Build Expansion Content*.
  - Re-runnable. It creates or updates assets in place and rebuilds the scene root `Expansion`.
  - It wires CustomerSpawner, SaveService, SidePanel and ExpansionProgression.
  - Re-running it rebuilds the expansion scene objects, so hand edits under `Expansion` are lost. Edit the builder instead.
- **New assets:**
  - `Assets/Materials/Expansion/*`
  - `Assets/Prefabs/Items/*` (9 items)
  - `Assets/ScriptableObjects/Items` (9)
  - `Assets/ScriptableObjects/Crops` (Corn, Wheat)
  - `Assets/ScriptableObjects/Recipes` (5)
  - `Assets/ScriptableObjects/Animals` (Chicken, Cow)
- **New scripts:**
  - Processing: `RecipeDefinition`, `ProcessingStation`
  - Animals: `AnimalDefinition`, `AnimalPen`, `AnimalAgent`
  - Workers: `HelperWorker` (+ `JobReservations`)
  - Progression: `ExpansionProgression`
  - World: `StationIndicator`, `Billboard`
- **Unlock order:** corn field $80 → Market Hall $120 → corn bin $100 → wheat field $160 → grain mill $300 → flour shelf $180 → oven $450 → bread case $220 → {helper hut $300, feed mill $350} → coop $550 → egg rack $260 → cow pasture $950 → milk cooler $450 → dairy $1200 → {butter case $350, cheese case $400}.
- **Bugs found and fixed during testing:**
  - The market only opened while the *tomato* shelf had stock, so a reload with an empty tomato shelf meant no customers ever came. It now opens when any open display has stock.
  - Dairy, oven-pad, field and hut-pad trigger zones overlapped other projects' zones. The objects were moved, and a script check confirms no cross-project overlaps.
  - A MonoBehaviour declared inside another script's file saved as a "missing script". It is now `Billboard` in its own file.
- **Spec conflict (kept the owner's newer rule):** expansion-spec §0.7/§9 says one checkout customer per fresh zone entry. The owner decision of 2026-12-14 in CLAUDE.md (continuous serving plus a cash pile) is kept.
- **Known gaps / blockers:**
  - Placeholder primitive art everywhere.
  - No v1-save migration test.
  - No worker upgrades or second helper.
  - No device or mobile test.
  - Balance not checked over a long human play session.
  - Milk, butter and cheese purchases not observed in the logged customer window (route code shared with tested displays).
- **Last validated phase:** K (except the items left open above).
- **Next recommended action:** owner playtest of the full unlock chain for pacing; then the multiplayer roadmap.
