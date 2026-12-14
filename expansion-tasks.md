# Our Market — Expansion Implementation Tasks

> **Companion:** `expansion-spec.md`. Also read `spec.md`, `tasks.md`, `CLAUDE.md`.  
> **Starting assumption:** Owner reports a functioning basic tomato prototype and one store; this has **not** been verified from a current Unity repository.  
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

- [ ] Inspect Unity version, rendering pipeline, packages, active input system and build targets.
- [ ] Inspect `spec.md`, `tasks.md`, and current `CLAUDE.md`; identify implemented vs unverified MVP tasks.
- [ ] Preserve current working state with a Git checkpoint; do not discard uncommitted changes.
- [ ] Enumerate active scene(s), prefabs, script GUIDs, `PlayerCarryStack`, `TomatoGarden`, `TomatoShelf`, camera, customer/checkout, construction and save systems.
- [ ] Run compilation checks and enter Play mode if Editor available.
- [ ] Test tomato harvest → visible carry (3) → visible slanted shelf → purchase → checkout → money, where implemented.
- [ ] Check construction timing 0.5s + scaled 0.05s ticks, ≤5s funding if affordable, ~1.5s building.
- [ ] Record existing bugs/deviations, known working flows, test evidence and migration needs.

**Exit gate:** Baseline is preserved; known good mechanics remain; scope of generic refactor is grounded in real files.

## Phase B — Generic item and station foundation

- [ ] Implement stable `ItemDefinition`/catalog assets and IDs for tomato, corn, wheat, flour, feed, egg, milk, bread, butter, cheese.
- [ ] Implement generic `InventoryContainer` with allowed-item rules, capacities and unit counts.
- [ ] Implement `TryTransfer` with validated atomic source/destination deduction/addition and failure reasons.
- [ ] Implement generic physical item carry without breaking tomato 3-item stack, movement, or upgraded capacity.
- [ ] Implement one-item-type-per-stack policy for first expansion; no item loss when attempting mixed pickup.
- [ ] Configure per-product carry prefab, scale and stack offsets; use physical flour bags, milk bottles, egg representations.
- [ ] Refactor shelf logical stock into generic display shelf model with configurable product rules.
- [ ] Retain original constant-rise tomato rows and unit-scaled display-point alignment.
- [ ] Design `CropDefinition`, `RecipeDefinition`, `DisplayDefinition` and save state models (definitions separate from runtime state).
- [ ] Add legacy-tomato-data migration/adapters if existing saves require them.
- [ ] Create/edit test scenes or unit tests validating transfers at zero/full capacity, wrong types and repeated trigger callbacks.

**Exit gate:** Existing tomato loop passes while **the same generic systems** can represent a new crop or packaged good.

## Phase C — Corn crop and corn display (first new vertical slice)

- [ ] Create original/placeholder corn stalk models and mature cob model; set appropriate fixed-camera scale.
- [ ] Create `corn` item definition, corn plot prefab and stage visuals.
- [ ] Configure 22s grow, 4-cob yield as initial editable balance.
- [ ] Create corn construction zone with correct progression prerequisite and funding logic.
- [ ] Create distinct corn display prefab with tiered/oriented cob placement and shelf capacity 16.
- [ ] Implement physical harvest → carry → stock for corn through the generic APIs.
- [ ] Add corn to product demand and ensure customers take **real shelf stock** and pay exactly once.
- [ ] Save and load corn plot state, shelf count and unlock state.
- [ ] Test: 3-capacity carrying, plot's finite yield, shelf full, item mismatch, sold-out, reload, customer sale.

**Exit gate:** The player can build a corn plot, harvest visible corn, carry it, stock a corn-specific display, and sell corn.

## Phase D — Wheat → mill → flour

- [ ] Create wheat crop definition, wheat plot, stage visuals, wheat bundle carry model.
- [ ] Configure initial wheat crop (18s, 4 bundles per cycle) and harvest rules.
- [ ] Create `flour` item with physical sack prefab and shelf visual.
- [ ] Implement generic processing station input buffer / output buffer / recipe state / timer.
- [ ] Create grain mill prefab with distinct motion (rotating grinder/wheel) and input/output proximity zones.
- [ ] Configure recipe: 2 wheat bundles → 2 flour sacks in 6s (initial default).
- [ ] Support auto-start after enough ingredients and adequate output space; consume exactly once per batch.
- [ ] Add flour-specific dry shelf (12 capacity) and customer purchase integration.
- [ ] Add unlock dependencies and construction for wheat plot, grain mill, flour shelf.
- [ ] Persist raw wheat inputs, processing progress, output stock, flour displays and recipes.
- [ ] Test input insufficiency, interrupted collection, full output, rapid reentry, reload during processing, complete sale.

**Exit gate:** Wheat grows, is carried into a mill, becomes flour, is collected, visibly stocked and sold.

## Phase E — Flour → bread bakery

- [ ] Create original/placeholder oven model, simple bake animation/effect, and bread loaf prefab.
- [ ] Configure recipe 2 flour + water utility → 2 bread loaves in 8s (initial default; explicitly show utility input).
- [ ] Ensure the input hopper refuses wrong product types; flour disappears only on accepted transfer.
- [ ] Ensure oven handles buffered ingredients, one active recipe, and capped output.
- [ ] Create bread bakery display/shelf, capacity 12, with visible loaves and customer stock removal.
- [ ] Implement bakery unlock requirements, purchase zone, short construction animation and tutorial tip.
- [ ] Tune bread sale price and test net return against flour acquisition/production cost.
- [ ] Test physical chain wheat → flour → bread → customer → checkout → money, including save/load mid-bake.

**Exit gate:** Complete playable bread-production vertical slice integrated with the existing market.

## Phase F — Feed mill and chicken coop → eggs

- [ ] Create distinct feed mill and animal-feed bag item/prefab.
- [ ] Configure feed recipe 2 corn → 3 feed bags in 5s.
- [ ] Create coop, fencing, trough, nest, feeding zone and egg collection zone.
- [ ] Create chicken agent with bounded roaming and idle, hungry, eating, production and rest states.
- [ ] Implement real feed consumption from the trough, no free egg cycles without valid feed budget.
- [ ] Configure test defaults: 2 chickens, one bag supporting 3 eggs, 12s/egg/chicken, nest buffer 6.
- [ ] Add eggs as pickup/carry units, with carton/tray visuals when helpful, and make egg shelf capacity 12.
- [ ] Ensure animal output does not exceed nest buffer or carry limits and persists through reload.
- [ ] Create farm/coop/egg display construction zones and progression unlocks.
- [ ] Integrate customers buying eggs from actual stocked egg display.
- [ ] Test empty trough, full nest, wrong inventory input, animal pen confinement, feeding while offline, double collection, customer sales.

**Exit gate:** Corn becomes animal feed; feed powers visibly living chickens; eggs are collected, stocked and sold.

## Phase G — Cows → milk

- [ ] Create cow model, pasture/pen, feeding trough, milking/collection point and animations.
- [ ] Create cow animal definition with feeding, rest, roaming and production states.
- [ ] Use feed bags as an explicit consumed input; pause production when food is unavailable.
- [ ] Configure initial 1 cow, 1 feed bag → 2 milk bottles, ~18s/bottle and output buffer 6.
- [ ] Create carryable milk bottle visual, refrigerated milk display capacity 12, and sale value test data.
- [ ] Create cow area and milk cooler purchase zones and progression prerequisites.
- [ ] Ensure milk collection is non-graphic, friendly and proximity-driven.
- [ ] Implement real shelf stock sales and customer navigation to cooler.
- [ ] Persist animals/feed/milk progress and validate capped offline production.
- [ ] Test buffer full, trough empty, double pickup, players leaving/reentering, item mismatch and reload.

**Exit gate:** Feed enables milk production; player collects real milk and sells it from a specialized refrigerated shelf.

## Phase H — Dairy processor → butter and cheese

- [ ] Create `butter` and `cheese` item definitions and clearly distinct physical product prefabs.
- [ ] Create dairy processor/churn prefab with processing animation, ingredient/output stations and safe recipe selection UI.
- [ ] Configure butter recipe 2 milk → 1 butter packet in 7s.
- [ ] Configure cheese recipe 3 milk → 1 cheese block in 10s.
- [ ] Ensure changing selected recipe never discards accepted ingredients or corrupts an active batch.
- [ ] Create separate chilled butter and cheese displays with meaningful visual arrangements.
- [ ] Unlock processor and displays through existing physical purchase system.
- [ ] Integrate customers and sales; prevent sale without available visible stock.
- [ ] Test milk sold directly vs used in processing; batch blocking; output collection; recipe changes; reload in process.

**Exit gate:** Milk can be sold directly or converted into butter/cheese and sold through separate displays.

## Phase I — Store layout, tutorial, visual/audio and economics

- [ ] Organize first store into clear stations/aisles with enough space to navigate while carrying goods.
- [ ] Orient shelf faces and processing readouts toward fixed camera; preserve camera follow without player-driven rotation.
- [ ] Add compact world-space indicator for input needed, progress, output ready, hunger, stock full and completed purchases.
- [ ] Maintain functional right-edge collapsible panel: Upgrades, Construction, Expansion placeholder, Friends placeholder, Settings.
- [ ] Make product-specific shelves, machines, pens and plots look like one original cozy art direction.
- [ ] Add inexpensive satisfying feedback: pickup, processing, watering/growth, eggs, milk, coin burst, checkout and construction.
- [ ] Add new-department micro-tutorials, 1–3 steps each, without blocking ongoing market activity.
- [ ] Tune demand and worker-free gameplay so manual production remains manageable.
- [ ] Test all provisional recipes/prices/unlock costs for positive and comprehensible progression; log changes in balance data.
- [ ] Profile busy scene with customers, animals and processing stations; reduce physics/rendering costs where needed.

**Exit gate:** The larger market is navigable, readable, polished, and economically coherent with no dependence on worker automation.

## Phase J — Optional workers (assistance without idle-game takeover)

- [ ] Define worker unlock and upgrade data (count, speed, carry capacity, role, work rate).
- [ ] Create at least one stylized employee with name, small set of deterministic idles and walking animation.
- [ ] Implement assignable **stock assistant** role as first employee: move to source, pick up real goods, carry them, replenish assigned shelf.
- [ ] Implement item/job reservation so multiple agents cannot claim the same stock.
- [ ] Ensure workers respect capacity, obstructed paths, active triggers and station assignments.
- [ ] Ensure worker AI does not activate player-only construction or checkout triggers inadvertently.
- [ ] Add clear worker panel inside right-hand Upgrades section, with worker assignments/upgrade costs.
- [ ] Keep workers optional and limit unattended production; do not spawn unrestricted passive workers automatically.
- [ ] Add optional feeder or harvester role **only after** first stock assistant passes tests.
- [ ] Add simple personalities: favorite tasks, short idle chatter, break behavior, basic moods; no LLM calls.
- [ ] Save/load employee ownership, task assignment, position where appropriate and upgrade levels.
- [ ] Test 0 workers, 1 worker, multiple actors contending for same stock, blocked jobs, scene reload and mobile performance.

**Exit gate:** One cute worker visibly helps in a bounded way using the same inventory rules as the player, while manual play is still fun.

## Phase K — Persistence, regression and mobile handoff

- [ ] Version save data; migrate or safely load pre-expansion tomato saves.
- [ ] Persist all crops, recipes, item amounts, station buffers, active processes, animals, feed budgets, worker assignments, store funds and unlocks.
- [ ] Restore all visible carry/shelf/processing/animal objects **from** state, not by duplicating state on spawn.
- [ ] Implement capped offline elapsed-time progression, without generating output when feed/input/capacity is unavailable.
- [ ] Test repeated save/load, interrupted processes, mid-transaction exit and corrupted/missing save fallback.
- [ ] Test existing starter tutorial and tomato business from a brand-new save: no regression.
- [ ] Perform representative busy-scene and device tests where tools/hardware exist; otherwise mark clearly unverified.
- [ ] Confirm no compilation errors, null-reference spam, duplicated transactions, stuck customers or escaped animals.
- [ ] Update docs, asset inventory, user-visible feature walkthrough and known issues.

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

- Unity version and branch: _not yet inspected_
- Baseline commit/checkpoint: _not yet recorded_
- Current tomato prototype status: _owner-reported functional; unverified in repository_
- Implemented new chains: _none verified_
- Known blockers: _no current Unity repository attached to these documents_
- Last validated phase: _none_
- Next recommended first action: **Phase A audit**.
