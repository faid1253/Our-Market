# Our Market — Product & Technical Specification

> **Status:** Design specification; not a claim that features are implemented (see tasks.md for verified status).  
> **Project:** `OurMarket` (existing Unity project)  
> **Last revised:** 2026-12-14  
> **Release direction:** iPhone first, Android later; single-player vertical slice first, persistent two-player shared market later.

## 1. Product vision

**Our Market** is an original, cozy, stylized 3D market-building game with simple movement-driven interactions, physical item carrying, visible stock, satisfying construction, and eventual asynchronous and synchronous two-person co-op. A player starts with an undeveloped plot, builds the initial market, grows and harvests tomatoes, carries physical stacks of produce, stocks a slanted display shelf, sells produce to customers, and reinvests earnings in the store.

Use *My Mini Mart* only as a genre/movement-loop reference. Do not copy its distinctive art, UI, characters, level layouts, sounds, names, or code. The game's long-term identity is a market that two people can build together and leave personal surprises in, even when they play at different times.

**MVP success statement:** From a clean save, a player can build the starting shop, grow tomatoes, carry up to three visible tomatoes, stock a slanted shelf, open for customers, sell through automatic checkout, earn money, and fund additional construction in under five seconds when fully affordable. The loop persists through quitting/reloading.

### 1.1 Product principles

1. **Proximity first:** Routine interactions occur by entering, dwelling in, or staying in world zones. No E-key/touch interaction buttons required for collecting, harvesting, stocking, building, or checkout. Menus remain for choices, settings, invitations, and writing notes.
2. **Physical inventory:** Ordinary carried goods are visible on the player, not stored primarily in a conventional UI inventory grid. Capacity starts at **3** and increases through personal upgrades.
3. **Hands-on gameplay:** Keep automation minimal. Employees eventually assist rather than eliminate farming, carrying, stocking, building, and selling.
4. **Visual truth:** Displayed produce quantity and state reflect logical inventory. Stock does not materialize from nowhere.
5. **Original cozy presentation:** Miniature 3D low-poly/toy-like style, warm materials, rounded silhouettes, soft lighting, short feedback animations.
6. **Shared-world-ready:** Keep player-owned state distinct from shared market state; implement authoritative transactions when online multiplayer arrives.
7. **Finish a vertical slice:** Future branches, animal production, social workers, gifts, and monetization must not delay the first functional tomato market.

## 2. Existing project: inspect before changing

The user already has a Unity project and has previously worked with these scripts/objects; **verify current files and connections rather than presuming they exist or work**:

- Unity Built-In Render Pipeline, 3D scene `MainMarket` (name/path subject to inspection), `MarketFloor`, `Player` capsule with `CharacterController`, directional light, `Main Camera`.
- `PlayerMovement.cs`, `CameraFollow.cs`, `PlayerCarryStack.cs`, `TomatoGarden.cs`, `TomatoShelf.cs`; possible older `Interactable.cs`, `ProximityInteraction.cs`, `GardenBedInteraction.cs`.
- Tomato prefab initially a red sphere; garden/proximity harvest zone; wooden shelf and stock zone; visible carry stack and shelf tomatoes.
- Latest known shelf placement intent: 20 capacity, 5 per row; independent X/depth/rise offsets to create a **constant-rise slanted arrangement**. Beware unwanted scale from `ShelfDisplayPoint` under a nonuniformly scaled parent.
- Camera went through multiple iterations. **Current design intention:** fixed orientation, smooth position follow, slightly slanted elevated camera, shelves facing its front; player rotates independently. Inspect actual Inspector values rather than applying stale defaults.

Check Unity version, scripting API compatibility, installed packages, active input handling, references, scene wiring, duplicate scripts, and compiler errors. Save or version-control a known-good checkpoint before editing.

## 3. MVP gameplay journey

1. **Start on a small undeveloped grassy plot.** Display short, integrated prompts rather than a lengthy story cutscene.
2. **Construct a starter shop** using a highlighted world purchase zone.
3. **Unlock/create tomato garden** and plant/grow tomatoes.
4. **Harvest tomatoes** by dwelling near ready produce; add actual available stock to the player's visible stack, initially max three.
5. **Build a slanted tomato shelf** and **stock it** by standing near its stocking zone; deposited tomatoes appear physically in angled rows.
6. **Build a checkout counter.** Customer spawning remains disabled until required structures are constructed **and** a product is stocked (configurable threshold, default ≥1 tomato).
7. **Open market:** customers spawn, navigate to a stocked shelf, take actual shelf stock, queue, and wait.
8. **Checkout:** while a player stands in the checkout zone, waiting customers are served one after another in queue order; a started transaction finishes even if the player leaves (owner decision 2026-12-14, see §9.2).
9. **Collect revenue** from the cash pile on the counter by walking to it, fund upgrades and construction zones, expand tomato-production capacity and store footprint.
10. **Save and reload** without item duplication, lost construction, or state regression.

## 4. Controls and camera

### 4.1 Controls
- Keyboard/CharacterController during development; mobile virtual joystick for iPhone. Determine whether project uses legacy Input Manager or Input System; do not break existing movement.
- Character turns to movement direction; movement should be responsive, normalized diagonally, and grounded.
- Routine gameplay **has no manual interact action**. An input panel may be used for settings, deliberate purchases from an upgrade overview, gifts/notes, and invitations later.
- Player collider/trigger design must reliably work with CharacterController and not generate duplicate entry events.

### 4.2 Fixed follow camera
- Camera **follows player world position** smoothly but **never turns/orbits based on player facing**.
- **Primary reference (owner decision 2026-12-14):** the camera *feel* of idle-arcade mobile store games, mainly *My Mini Mart* — a steep, high three-quarter view looking down over the store from the front, the store roughly aligned to the screen, zoomed out enough to read several stations at once, smooth follow, never rotating. Use it for angle/zoom/framing feel only; originality rules in §1 still apply.
- Stylized elevated view looking from the front/bottom of market toward its back/top (shelves face toward camera). Steep three-quarter angle (default pitch ~50°), not fully top-down. Camera yaw −15° (positioned slightly to the right) so objects read as 3D while the world stays axis-aligned. **Orthographic projection (owner decision 2026-12-14, after comparing a perspective preview)**; perspective remains supported in code but is not used.
- **Player screen framing (owner decision 2026-12-14, resolves earlier conflict):** player sits **below screen centre, default ~40% of screen height up from the bottom**, so **more world is visible ahead** (toward the back/top of the market). Configurable 0.1–0.9. Implemented as a position offset along the camera's up axis; `LookAt(player)` centring does not meet the intent.
- Expose pitch, yaw, distance, orthographic size / perspective FOV (zoom), player screen height, focus height and follow smoothness. Angle is separate from zoom. Inspector values are authoritative after Unity serializes fields.
- Only camera **position** should respond to target translation; camera rotation should remain fixed during gameplay.
- Address camera occlusion when relevant; do not turn camera to compensate for backward-facing shelves.

## 5. Interactions: reusable framework

Design event-driven proximity handling (not scanning all interactables each frame):

| Mode | Activation | MVP examples |
|---|---|---|
| Enter-once | New player entry into zone; no auto-repeats until exit/reentry | Available; not used since checkout became continuous (2026-12-14) |
| Dwell | Player continuously present for small threshold | Plant and harvest |
| Continuous | After optional delay, repeat discrete action ticks while inside | Construction funding, shelf stocking, cash collection; checkout serves while occupied |
| Pickup | Eligible world resource enters inventory when close, with guardrails | Harvest pickups |

- Use per-player occupancy/timers; avoid duplicate detection from child colliders.
- Enter/exit cleanup must handle disable/destruction and scene unload.
- Respect eligibility, capacity, stock, cooldowns, and completion state.
- A kinematic Rigidbody on trigger GameObjects may be used where necessary for physics callbacks; verify actual Unity collision/trigger requirements with the current setup.
- Show clear, unobtrusive zones via floor decals, glowing pads, floating price/progress markers.

## 6. Item definitions and physical carrying

### 6.1 Data and visuals
- Generic `ItemDefinition` (ScriptableObject or equivalent): stable item ID, name, prefab, stack spacing, optional scale, value, category, allowed destinations.
- Generic inventory quantities are the source of truth; visual prefabs are spawned/pooled views of those quantities.
- Physical display above/behind the player's capsule at `CarryPoint`; local positions stack vertically; prevent colliders from interfering with movement.
- Capacity begins at **3 items**. Increase via personal carry upgrades without rewriting inventory logic.
- Default items (tomato first) visibly stack and can be deposited automatically. No traditional produce inventory grid.
- Handle item types beyond tomatoes later: fruits, vegetables, eggs, flour, prepared goods.
- Preserve correctness when pickup/deposit animations run; transfer items logically exactly once.

### 6.2 Heavy goods (deferred)
- Oversized objects require two players holding the item together by hand at distinct grips, synchronized motion and release; not part of ordinary stack.
- Essentials must remain possible solo by slower carry, hired helper, or alternate progression path. **Future only.**

## 7. Tomatoes and garden

- Tomato growth state machine: `Empty → Planted → Growing → Mature/Ready → Harvested/Regenerating` (implement with explicit valid transitions).
- **Owner decision 2026-12-14:** building a garden bed plants it; from then on the plant **always grows on its own** (no player presence needed). Ripe tomatoes that are picked **regrow individually**: if 3 of 6 are picked, those 3 start regrowing at once while the other 3 stay ripe for later.
- Starter prototype timings: planting dwell **0.4 s**; growth **15 s**; harvest dwell **0.25 s**; collect rate/configurable quantity. Plants regenerate or replant as configured; initial tomatoes are renewable.
- Clearly distinct visuals for empty soil, seedling, growing plant, ripening, ready. Temporary models okay if explicit.
- Each cycle produces a bounded, real quantity. Collect only ready available quantity; preserve remaining quantity when carry stack fills.
- Provide satisfying short movement of item visual from plant to carry stack.
- No unlimited tomato generation after production logic is introduced, and no premature harvesting.
- Crop growth time/state must persist and restore reliably. Offline elapsed-time growth is an optional MVP extension, but if enabled use timestamp-based state and avoid double awards.

## 8. Produce shelves and slanted visual rows

- Stock by standing inside shelf zone; default **0.15 s per item**; remove one eligible carried item, add exactly one shelf item, update visuals.
- Initial capacity **20**, default **5 tomatoes per row**.
- **Constant slanted rise, not flat rows:** `column = index % columns`; `row = floor(index / columns)`; `x = (column - (columns-1)/2) * horizontalSpacing`; `z = row * depthSpacing`; `y = row * rowRise`. Defaults: X `0.25`, depth `0.18`, rise `0.22`. All values adjustable.
- Use a **unit-scaled display anchor**, with local +Z toward **back** of shelf. Avoid nonuniform scale inherited from shelf body; if needed, calculate positions via `TransformPoint`/world-space placement.
- Real angled wooden tray with lip/side supports should visually align with displayed tomatoes, and front faces fixed camera.
- Remove/animate displayed item when customer takes stock. Shelf logical counts, displayed count, and customer holding item must agree.
- No item may be created or destroyed logically during a transfer; debug assertions or integration checks should catch duplication.

## 9. Customers and checkout

### 9.1 Spawning
- No customer arrivals until **shop + garden + tomato shelf + checkout are built and at least one tomato is stocked**; all gates configurable.
- Customer states: `Spawn → WalkToShelf → Select/TakeStock → WalkToQueue → Wait → Checkout → Exit → Despawn`.
- Use navigation with appropriate paths/obstacle handling; no clipping or wandering off-scene. Handle empty shelves gracefully.
- Customers purchase actual stock, not fabricated inventory; price and quantity from item definitions.

### 9.2 Checkout contract (important)
- **Owner decision 2026-12-14 (replaces the earlier one-customer-per-new-entry rule):** while the player stands in the checkout zone, customers are served **continuously, in queue order**, one transaction at a time, as each reaches the front of the line. No exit/re-entry is needed between customers.
- Player **can leave immediately**; a transaction that has started completes automatically. While nobody is in the zone, no new transaction starts; customers wait.
- **Payment becomes a physical cash pile on the counter** (its own visual asset), not an instant balance change. The player collects it by walking near it (proximity, no button); only then does the money enter the balance. Uncollected cash stays on the counter and can never be lost or counted twice.
- Prevent double sale, duplicate pay, and negative product quantities; co-op will eventually require authoritative ownership.
- Feedback: short register animation/sound, coin effect, revenue text, customer exit.

## 10. Economy, construction and upgrades

### 10.1 Wallets
- MVP: one reliable central market balance, integer currency.
- Future: **shared treasury + personal wallets** (revenue split undecided; don't hardcode a rule). Shared funds for business; personal funds for speed/carry/cosmetics/gifts. Design separation now but defer complex implementation.

### 10.2 Weighted automatic funding — agreed exact behavior
- Walk onto price marker, stay **0.5 s activation delay**, then contribute **every 0.05 s**.
- Any fully affordable cost completes **funding within 5.0 s total**, including activation delay; not counting construction animation.
- Funding window after delay = 4.5s = **90 ticks**. Compute for original price `P`:

  `amountPerTick = max(1, ceil(P / 90))` (integer math; avoid float for currency)

  `payment = min(amountPerTick, remainingCost, availableMoney)`

- Calculate rate from **original full price** even if partially funded. Stop when player has no money or leaves; **keep partial contributions** and continue later. Never overcharge or make a balance negative.
- On fully funded, stop accepting payment, play **~1.5s construction animation** (configurable **1–2s**), then swap placeholder to built object and enable gameplay.
- Show amount contributed, price, remaining cost and progress in world. Example cost $500 → $6/tick, funding ~4.7 s total when uninterrupted.
- All monetary operations centralized and transaction-safe. Multiple players later may co-fund the same project without duplication.

### 10.3 Upgrade types
- Store: new gardens/shelves, crop speed, shelf capacity, customer capacity, checkout, shop footprint.
- Personal: player movement speed, physical carry limit.
- Workers (later): worker count/speed/efficiency/carrying.
- Data-driven upgrade definitions/prerequisites and world state; meaningful purchases visibly alter the market.

## 11. Initial market environment and onboarding

- Grass land, wooden starter shop, garden plot, slanted display, checkout counter, customer entrance/exit/path, construction markers.
- In-world guide follows progression: Build shop → grow tomatoes → harvest and carry → build shelf → stock → build counter → open → first sale → upgrade.
- Keep prompts short, contextual, cancellable where safe; no lengthy narrative or locked cutscenes.
- Market should expand physically as upgrades complete. Avoid creating all stages as fully built on initial scene load.

## 12. User interface

- **Right edge collapsible icon panel** during gameplay. Sections: **Upgrades** (worker amount/speed, player speed, carry limit, store options), **Construction**, **Market Expansion** (future branches; placeholder), **Friends/Invites** (future online; placeholder), **Settings** (master/music/SFX volumes).
- Keep center of scene clear; mobile joystick left side; honor safe areas, readable icons/touch targets.
- HUD shows money, essential hints, progress; in-world zones display prices and filling progress. UI must subscribe to actual state rather than keep independent fake counts.
- UI screens can be used for composing notes/gifts later; don't force movement-only interaction for text editing.
- **Deferred polish (owner request 2026-12-14, do after a full working prototype):** make the onboarding instructions at the top of the screen look nicer (currently plain white outlined text). Tracked in tasks.md → "Deferred polish backlog".

## 13. Art/audio feel

- Cute, original low-poly/toy-scale 3D, rounded geometric modeling, honey-colored wood, rich soil, soft green grass, bright red tomatoes, gentle shadows.
- Placeholder cubes/spheres during initial implementation are acceptable **only if the finished vertical slice is readable**.
- Use consistent prefabs and materials, original or licensed models, soft plant/carry/stock bounce, short register/coin/build feedback.
- Target a steady modern iPhone experience (60 FPS preferred where feasible); avoid heavyweight assets and unnecessary per-frame scans.
- No copying third-party copyrighted game art/sounds.

## 14. Save and future networking boundary

- Save **stable IDs and state**, not runtime GameObject references: currency, built structure IDs, partial funding, garden state/timestamps, shelf quantities, upgrades, tutorial progress, player carry quantities.
- Version save schema; clean new-game and corrupt/missing-save handling; restore visual representations exactly once.
- Multiplayer later: two-person shared persistent market, either can play alone; when both online, live synchronized actions. Authoritative server/cloud transactions for harvest, stocking, upgrades, customer payments, gifts. Avoid racing updates or local-save overwrites.
- Do not claim real online co-op exists until actually built, integrated, and tested.

## 15. Future roadmap — RECORD ONLY, DO NOT IMPLEMENT IN MVP

### 15.1 Shared-life features
- Mailbox for asynchronous messages; little notes; gifts hidden in market; wrapped presents, surprises, secret decoration projects; memory book with milestones. Receiving/discovery by proximity; writing via menu.
- Both players can make progress while the other is offline (requires cloud persistence when implemented).

### 15.2 Business branches
- After around **60–75%** of one branch progression (threshold undecided), expansion map/scene unlocks another distinct business such as a **pizza shop** with its own workflows and stations. Later bakery/flower shop/other retail. Do not build these now.

### 15.3 Animal production chain
- Produce feeds chickens/other livestock; animals have needs/lifecycle and generate eggs/meat; player/worker feeding; future recipes and linked economies. Not part of initial tomato loop.

### 15.4 Characters, workers and narrative
- Workers have cute daily routines and personalities, gradually advanced toward Sims-like relationships, gossip, social reactions and choice-driven dialogue. Optional future AI-generated dialogue; not in MVP.
- Optional backstory and opening narrative left undefined. Preserve room for a later story.
- Heavy two-person carrying as above.
- Optional monetization/pay-for-advantages was mentioned as a distant possibility **only**. No monetization, ads, IAP, premium currency, or pay-to-win in this build.

## 16. Suggested architecture (adapt to project, avoid overengineering)

- `PlayerMovement`, `CameraFollow`, `PlayerCarryStack`, `PlayerProgression`.
- ItemDefinition assets, `ItemTransferService`/validated transfer operations.
- `ProximityZone` with independent entry/dwell/continuous behavior.
- `CropDefinition`, `GardenBed`, `CropGrowthController`.
- `ProduceShelf`, `ShelfVisualLayout`, shelf stock state.
- `CustomerSpawner`, `CustomerController`, `CheckoutQueue`, `CheckoutStation`.
- `EconomyService`, `ConstructionZone`, `UpgradeDefinition`, `MarketProgression`.
- `MarketState`, `SaveService`, `HUDController`, `RightSideMenu`.

Keep persistent state independent of scene views and use explicit, testable interfaces between systems. Do not install networking packages until the MVP's core gameplay is verified.

## 17. Acceptance criteria / definition of done

**Player/camera:** Player moves, rotates independently; camera follows smoothly with fixed orientation; framing is biased toward view ahead; shelf fronts visible; no falling through floor.

**Garden/carry:** Crops go through visible lifecycle; ready tomatoes harvested once; quantity bounded; visible carried items equal inventory count; max capacity 3 initially; return and harvest again.

**Shelf:** Proximity deposit every configured tick; shelf stock never exceeds 20;player carried count declines once per deposit; shelf visual tomatoes match stock; uniform rise per row regardless of previous row; customer removal updates display.

**Customers:** Spawn only after opening requirements; buy available tomato stock, queue and exit; cannot sell nonexistent stock.

**Checkout:** While the player stays in the zone, every ready customer is served in queue order with no re-entry; a started sale completes after the player leaves; nothing starts while nobody is there; payment lands on the counter as cash and reaches the balance only when collected; no duplicate income (owner decision 2026-12-14).

**Funding:** 0.5s activation; 0.05s ticks; max 5s total funding when affordable and uninterrupted; partial contributions persist; 1–2s construction after fully funded; no overdrafts or double payments.

**Persistence:** Reload retains market, garden, shelf, money, player carry, upgrades, partially funded zones and tutorial stage, with matching visuals; new save works.

**Build quality:** Unity project compiles, scenes/prefabs are wired, no critical console errors, no interaction duplication, readable UI, Android/iOS path remains feasible. Only claim runtime/device tests that actually ran.

## 18. Change control / unresolved choices

- Do not silently decide the shared/personal revenue split, exact final character art, business expansion gate, mobile portrait/landscape layout, or backend vendor. Propose defaults and keep choices configurable until approved.
- Camera tuning remains subjective; current code/Inspector settings are the starting point. The key contract is **fixed world orientation**, slanted camera, and ~60%-up framing.
- Distinguish *desired* features from *verified implemented* features in all progress reports.
