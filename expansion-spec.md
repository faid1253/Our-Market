# Our Market — Production, Animals, Workers & World Expansion Specification

> **Version:** 1.0 — 2026-12-14  
> **Type:** Additive specification for the **existing** `OurMarket` Unity project.  
> **Read with:** `spec.md`, `tasks.md`, `CLAUDE.md`, and `expansion-tasks.md`.  
> **Project status:** The owner reports an initial playable prototype with tomatoes and one store. This is user-reported, **not independently audited or verified**.  
> **Priority:** Deepen and polish the **first produce/grocery market**. New market branches, online co-op, and sophisticated AI social agents remain separately gated features.

## 0. Agent mandate and scope control

**Build a coherent farm-to-market production economy rather than a disconnected item catalog.** Each crop, animal, machine, product, and shelf must participate in an actual resource chain. The game must remain cute, tactile, movement-driven, and understandable on iPhone.

1. Audit the existing Unity project; do not overwrite or recreate working tomato logic, save files, camera, shelf, movement, or HUD.
2. Reconcile generic item, stock, recipes, and station architecture **before** adding ten hardcoded one-off MonoBehaviours.
3. Implement in vertical slices: crop/harvest → physically carry → input hopper → machine/processing → output pickup → product-specific display → customer purchase → checkout → currency/save.
4. Support a truthful simulation: no invisible inventory inflation, no free output without recipe inputs (except clearly designated starter supplies or water utility), no duplicate charges/items, and no customer paying twice.
5. Every new shelf and machine should have an original stylized 3D appearance, its own stocking/proximity points, product visuals, stock state, and progression prerequisites. Share code, not necessarily models.
6. Do not turn standard gameplay into a button-driven inventory UI. Menus may be used for deliberate recipe selection, settings, worker assignments, upgrades, notes, and invitations; ordinary handling stays proximity-based.
7. Respect existing agreements: fixed-orientation camera following player position; physical item stacks starting at 3; spend-on-standing upgrade zones (0.5s activation, 0.05s ticks, at most 5s funding when fully affordable, then 1–2s construction); one checkout customer per fresh zone entry; minimal automation; right-side panel.
8. Preserve the Built-In Render Pipeline unless the project itself establishes another configuration and the owner approves migration.
9. **Do not claim anything is implemented until assets, Inspector references, scene wiring, and play tests verify it.**
10. New work here supersedes the earlier *deferral* of farm expansion **only after the tomato-market foundation is verified**. Other pre-existing behavioral contracts remain in effect. If documents conflict, present the conflict and preserve existing working behavior until reviewed.

## 1. Game experience and core fantasy

The first market evolves from a humble tomato stand into a lively produce, dairy, poultry, and bakery marketplace. The player sees corn and wheat growing outdoors, collects produce in a physical stack, carries crops into dedicated machines, feeds animals using actual inventory, milks cows, collects eggs, grinds flour, bakes bread, and stocks visually distinct shelves. Customers browse stocked products, pay for items through the existing one-entry-per-customer checkout behavior, and earn money for expansions.

This is **not** a factory idle game. Players should interact with the world, carry goods, make meaningful choices, and take part in their market. Workers can help, but never silently automate all tasks by default. The shop layout should physically grow as areas unlock. Every new department should be an understandable small gameplay loop with visual inputs and outputs.

### 1.1 Core experience goals
- Physically present products at every point: growing, carrying, processing, display, and customer purchase.
- Progression unlocks increasingly interesting combinations rather than only increasing numbers.
- Product chains connect: `corn → animal feed → chickens/cows → eggs/milk`, `wheat → mill → flour → bakery → bread`, and `milk → dairy station → butter/cheese`.
- Customers request a product available on a recognized shelf. Sales deplete visible stock and provide actual revenue.
- Stations communicate states without requiring a full-screen menu: idle, needs input, processing, output ready, blocked, needs fuel/feed, etc.
- Keep assets original and coherent; *My Mini Mart* is a high-level genre reference, never an asset/UI/layout template.

## 2. First market departments and dependency graph

### 2.1 High-level production map

```text
SEEDS / STARTER STOCK
     |
     +--> TOMATO PATCH ------> TOMATO SHELF ------------------+
     |                                                        |
     +--> CORN FIELD -----> CORN SHELF                         |
     |         |                                              |
     |         +--> FEED MILL ---> ANIMAL FEED                 |
     |                                 |                      |
     |                           +-----+------+               |
     |                           |            |               |
     |                        CHICKENS       COWS             |
     |                           |            |               |
     |                          EGGS         MILK             |
     |                           |            |               |
     |                           v            +--> DAIRY      |
     |                       EGG SHELF             MACHINE    |
     |                                          |      |      |
     |                                        BUTTER CHEESE    |
     |                                          |      |      |
     +--> WHEAT FIELD ----> GRAIN MILL -> FLOUR |      |      |
     |                                         |      |      |
     |                                     FLOUR SHELF         |
     |                                         |               |
     |                                         v               |
     |                                     BAKERY OVEN         |
     |                                         |               |
     |                                        BREAD            |
     |                                         |               |
     +--------------------------------> BREAD SHELF -----------+
                                                               |
                                            CUSTOMER -> CHECKOUT -> REVENUE
```

Graph is illustrative. Make recipes declarative so new ingredients and products can be introduced without rewriting station classes.

### 2.2 Department content and order

| Stage | Department | Inputs | Outputs | Core station / display | Release status |
|---|---|---|---|---|---|
| 0 | Tomato market | Tomato plants | Tomatoes | Garden + tomato slanted shelf | Existing: audit/retain |
| 1 | Corn | Corn seed/growth | Corn cobs | Corn plot + corn display | Build first |
| 2 | Wheat / milling | Wheat seed/growth | Wheat → flour | Wheat plot + grain mill + flour shelf | Build after corn |
| 3 | Bakery | Flour (+ water utility) | Bread | Mixing station optional, oven + bread shelf | Build after flour |
| 4 | Poultry | Feed | Eggs | Coop, trough + egg shelf | Build after feed system |
| 5 | Dairy | Feed + cow production time | Milk | Pasture, trough, milking station + refrigerated milk display | Build after poultry core |
| 6 | Secondary dairy | Milk | Butter and/or cheese | Dairy processor + their product-specific shelves | Build after milk |
| 7 | Recipe expansion | Eggs/milk/flour/produce | Enhanced baked/prepared goods | Recipe-capable stations and display variants | Future extension within market |
| 8 | Meat systems | Animal-specific lifecycle, ethical/age framing | Meat products | Separate livestock processing design and refrigerated cases | **Defer**, do not add to MVP |
| 9 | Pizza shop and other business branches | Flour, cheese, tomatoes etc. | Pizza and branch products | Separate business scene/area | **Defer** |

Default release order is recommended rather than fixed forever; do not add too many production chains in a single untestable code change.

## 3. Generic item registry and physical carrying

### 3.1 ItemDefinition asset (ScriptableObject or equivalent)
Each item must have stable `itemId` (never use display name as a persistence key), display name, category, icon (only for UI labels), world/pickup prefab, carried visual prefab, shelf display prefab (may reuse), stack spacing/scale, sale value, allowed station tags, supported storage temperature if useful, and optional max stack configuration.

**Minimum initial catalog:**
`tomato`, `corn`, `wheat`, `flour`, `animal_feed`, `egg`, `milk`, `bread`, `butter`, `cheese`.

Important: **corn kernels, corn cobs, and animal feed must not accidentally be treated as the same item**. Wheat and flour are different items. Raw milk and packaged milk may remain one inventory item in MVP if the display visually communicates packaging; separate later if necessary.

### 3.2 Transactions
Implement validated operations such as `TryTransfer(source, destination, itemId, amount)` using an authoritative logical model, then update views. Transfers must be atomic in local play and architecturally ready for server-side authoritative execution later. The move must not occur if the destination is full, the source lacks stock, the type is invalid, or the game object is unavailable. Each transaction fires events for animation/UI/save.

### 3.3 Carrying rules
- **Starting player capacity = 3 physical items**; increase through personal upgrades.
- Carried inventory is visible above/on the player, using per-item models, consistent positions, and no gameplay physics on each carried item.
- Keep the current tomato stack working, then refactor to general item types with a regression test.
- For simplicity, first support **one item type per carried stack** and automatically refuse mixing without losing goods. Design data model to allow mixed types later if desired; don't silently merge visually different items.
- Pickup/stocking occurs by entering or dwelling in zones; never force a grid inventory menu.
- No disappearing held item without a corresponding successful transfer.
- Special heavy objects use a different future collaborative carry system, not an ordinary 3-item stack; no heavy-object implementation yet.

### 3.4 Presentation of liquids and loose grains
Use visible packaged game units: **milk bottle**, **flour sack**, **animal-feed bag**, **butter packet**, **cheese wheel/block**. These are physically carryable item representations; do not simulate loose flour particles as every item or milk as a sloshing rigidbody.

## 4. Crop system: tomatoes, corn and wheat

### 4.1 Data-driven crop definitions
Create `CropDefinition` linked to an `ItemDefinition`: seed/plot prefab, growth stage prefabs or mesh variants, growth duration, yield per cycle, harvest dwell, regrowth/replant requirement, watering requirements (optional later), maximum ripe backlog, harvest feedback, and save fields.

### 4.2 States and behavior
`Unbuilt → Empty → Planted → Growing → MatureReady → PartiallyHarvested → Regrowing/Empty`.

Harvest must respect stack capacity and available crop count. Crop generation and inventory addition must use a single transaction, with no infinite free harvesting unless explicitly marked as a temporary debug mode. The crop continues to mature while a player is elsewhere. Persist timestamps/remaining duration for offline progress; cap offline yield as a balancing safeguard.

### 4.3 Recommended tuning **(prototype defaults, adjust after playtest)**

| Crop | Grow time | Yield per cycle | Initial use | Suggested starting sale value |
|---|---:|---:|---|---:|
| Tomato | 15s | 3 | Direct shelf and recipes later | $4 |
| Corn | 22s | 4 | Direct shelf or feed mill | $5 |
| Wheat | 18s | 4 bundles | Mill to flour | $3 as raw produce (optional) |

No hardcoded global grow-time assumption. Each crop should have visual progression (seedling, growing, mature). Crop visuals should match their growth state.

### 4.4 Plot design
- Corn: recognizable tall green stalks with visible cobs, not tomato plants reskinned red/yellow.
- Wheat: golden stalk/bundle rows, compact scale suitable for camera framing.
- Tomato: preserve existing recognizable vines and harvest logic.
- Each plot has a separate world construction zone and harvesting footprint; player collision must be comfortable.
- New plots can be bought with the agreed weighted funding system.

## 5. Processing station framework

### 5.1 Common ProcessingStation
Create configurable input/output inventories, a recipe selector/assigned recipe, processing timer, operating states, blocked-output handling, animation, sound, proximity input/output zones, and save/restore. Use one generic framework with station-specific art/effects.

**Station state machine:** `Locked → ReadyForInput → WaitingForIngredients → Processing → OutputReady → OutputBlocked → Ready` (some states may be implicit). When inputs are accepted, ensure they are consumed **once** at batch start; outputs are produced **once** at completion and remain until collected. Do not consume partial recipes without explicitly providing a recoverable input buffer.

### 5.2 Suggested recipes and balance defaults (all configurable)

| Machine | Recipe inputs | Batch output | Duration | Notes |
|---|---|---|---:|---|
| Feed mill | 2 corn | 3 bags animal feed | 5s | Corn physically inserted, feed exits output stack |
| Grain mill | 2 wheat bundles | 2 flour sacks | 6s | Rotating grinder animation |
| Bakery oven | 2 flour sacks + water utility | 2 bread loaves | 8s | Water may be a free built-in utility for MVP, explicitly shown |
| Dairy processor: butter | 2 milk bottles | 1 butter packet | 7s | Select mode in side panel or station config |
| Dairy processor: cheese | 3 milk bottles | 1 cheese block | 10s | One recipe active per machine at a time |

A processing station is **not** a magical shelf. For example: wheat must physically enter the mill to make flour; flour must enter the oven to make bread. If the mill's output buffer is full, it must stop appropriately. All times and quantities are design starting points, not real-world claims.

### 5.3 Input/output mechanics
- Walk near input hopper while carrying a compatible ingredient; deposit one item every configured stocking interval (default 0.15s).
- Ingredients stay visibly in an input bin until enough for a batch.
- Machine starts automatically when its selected recipe is fully funded with ingredients and output capacity exists.
- Machine animation visibly changes during production (mill turns, oven glows, feed press moves, dairy churn rotates).
- Completed products appear on a physical output tray.
- Walk near output area to collect products into the physical carry stack until full; remaining outputs stay.
- Never auto-teleport input or output directly into a remote shelf.
- For multi-recipe machines, allow deliberate recipe choice via compact UI, but never require menus for routine item transfer.

### 5.4 Machine identity / visuals
Provide distinct models, material palettes, visible moving parts, sounds, and zone highlights for: feed mill, flour mill, oven, dairy churn/pasteurizer. A machine must have a collision body plus nonblocking trigger areas. Use simple modular Unity models first; upgrade to original Blender assets after integration. Align viewing surfaces with fixed camera.

## 6. Animal systems: chickens and cows

### 6.1 General welfare-oriented animal model
Animals are **living NPCs with needs and production cycles**, not static machines. Model `AnimalDefinition` and `AnimalInstance` with ID, species, assigned enclosure, feed needs, hunger/satiation, optional happiness/health, activity state, production cooldown, collectible output backlog, and persisted time. Keep tone cozy and non-graphic. No graphic slaughter. Realistic strict feeding biology is not required; use credible game abstractions.

Animal states: `Idle/Wandering → Hungry → Eating → Producing → OutputReady → Resting`. Hunger pauses or slows production when feeding requirements are unmet. Feeding and collection are proximity-driven. Animals should move around **within bounded pens** with simple idle/peck/graze/sleep animations. Use navigation/steering that does not escape enclosures.

### 6.2 Chickens and coop
- Construction unlocks chicken coop, feeding trough, nesting/egg area, and egg shelf.
- Feeding: physically bring animal-feed bags to the trough; each feed bag enables a configurable number of egg-production cycles.
- Production: after feeding, chickens lay eggs at a configured interval. Eggs appear in nests or egg-collection trays.
- Collect through proximity into visible physical egg stack; keep a small egg-carton visual only if carrying multiple loose eggs would be unclear, but unit count remains accurate.
- Egg shelving is a separate display with trays/cartons; shoppers actually remove eggs.
- Multiple chickens may be purchased; avoid rapid population growth or breeding during first pass.

**Prototype defaults:** 1 coop, 2 chickens, 1 feed bag permits 3 egg units, 12s per egg per chicken when fed, 6 eggs held in nest buffer, egg shelf capacity 12, egg sale value $9. Adjust through playtesting.

### 6.3 Cows and dairy
- Construct a compact dairy pasture/pen, trough, milk collection point, and refrigerated milk shelf.
- Cows must be fed before producing. Use feed bags from the same feed system initially; refine dietary variety later.
- Each fed cow produces milk bottles at a configurable interval; show simple milking action or collection point, no invasive realism required.
- Milk output persists until carried away, subject to buffer capacity.
- Players bring milk to its own chilled shelf or dairy processor.
- Cow has idle/grazing, approach-feeder, eating, resting, and production visual states.

**Prototype defaults:** 1 cow; 1 feed bag enables 2 milk bottles; 18s per bottle when fed; output buffer 6; milk shelf capacity 12; milk sale value $12. Adjust after economy tests.

### 6.4 Meat: deliberately later
The owner has envisioned meat from livestock as part of the broader market economy. **Preserve the design hook but defer implementation** until animal feeding, lifecycle and dairy/eggs systems are fun and stable. If added later, implement as an age-appropriate, non-graphic processing chain with explicit owner review of its tone, progression, and mechanics. Do not abruptly convert cute animals into graphic harvesting systems.

## 7. Product-specific displays and store shopping

### 7.1 Universal DisplayShelf with unique visual skins
Create reusable shelf inventory/stocking/customer-removal code. Bind one or more allowed item IDs. Each category gets a distinct **prefab/visual layout** and clear signage:

| Product | Shelf/display prefab concept | Visible arrangement | Suggested initial capacity |
|---|---|---|---:|
| Tomatoes | Angled wooden produce tray | 5-column constant-rise rows | 20 |
| Corn | Wooden corn bin or angled rack | Cobs aligned horizontally, tiered | 16 |
| Flour | Dry-goods shelving | Stacked sacks/bags | 12 |
| Animal feed | Storage bin (not necessarily customer-facing initially) | Bag stacks | 12 |
| Bread | Bakery display case | Loaves in rows, open top | 12 |
| Eggs | Egg rack | Individual eggs/cartons in tray sockets | 12 |
| Milk | Small refrigerated cabinet | Upright bottles | 12 |
| Butter | Chilled display | Wrapped packets | 12 |
| Cheese | Chilled deli display | Wedges/blocks | 12 |

Shelf capacities and stock visual placements are item/prefab-specific configuration rather than code duplication. Keep cabinet opening and shelf faces visible from the fixed camera.

### 7.2 Stock and sales truth
- Physical player stack → shelf stock exactly once.
- Each deposited unit creates/activates the correct visual.
- Customer sale reserves/depletes an actual unit; shelf visuals update accordingly.
- A customer cannot buy from an empty shelf.
- No backroom stock is invented unless an explicit storage system exists.
- Stock should survive save/load; rehydrating the visual scene must **not** re-add logical stock.
- Customer routing, prices and product demand can be configured per product. Start with a small, predictable demand profile and add personality later.

### 7.3 Pricing/balance (starting suggestions, not locked)
`tomato $4`, `corn $5`, `wheat $3`, `flour $11`, `bread $24`, `egg $9`, `milk $12`, `butter $30`, `cheese $36`. Make cost/reward progression coherent with ingredients and time. Do not price 2 flour into 2 bread so processing consistently loses money. Avoid overcomplicated inflation mechanics until a complete playtest.

## 8. Market progression and unlocks

### 8.1 Store progression order
1. Preserve first tomato stand gameplay and tutorial.
2. Unlock corn plot + corn shelf.
3. Unlock wheat plot, grain mill, and flour shelf.
4. Unlock bread oven + bread shelf.
5. Unlock corn-to-feed processing and chicken coop + egg shelf.
6. Unlock cow pasture + milk refrigeration.
7. Unlock dairy processor + butter and cheese displays.
8. Unlock optional recipes/decorations and workforce upgrades.

Dependencies should be represented as data, not hardcoded nested `if`s across multiple scripts. All physical constructions must use the agreed purchase zone and animation.

### 8.2 Construction rules (preserve precisely)
- Stand 0.5s to begin transfer.
- Pay every 0.05s.
- `paymentPerTick = max(1, ceil(originalCost/90))` integer currency units.
- Max affordable funding duration is 5s including 0.5s dwell.
- Partial funding persists across exits and save/reload.
- Construction then pops into place over ~1.5s (range 1–2s).
- Multiple players later contribute against one authoritative balance/state with no overpay.
- Purchases activate physical station models, triggers and tutorial progression.

### 8.3 New unlock prices: provisional
Corn plot $80; corn shelf $100; wheat plot $160; mill $300; flour shelf $180; oven $450; bread shelf $220; feed mill $350; coop $550; egg shelf $260; cow pen $950; milk cooler $450; dairy processor $1,200; butter display $350; cheese display $400. These are **test values**, not fixed policy. Check net profit and time-to-unlock before locking numbers.

### 8.4 Micro-tutorials
Each newly unlocked subsystem gets a 1–3 step environmental guide: build station → supply input → collect output → stock correct display. Avoid wall-of-text help. Market should remain open during these mini-tutorials.

## 9. Customer, checkout and demand extension

Maintain existing checkout semantics: **enter once → serve one waiting customer; leaving immediately is allowed; next customer requires a fresh exit/re-entry; waiting customer arriving after an empty entry is not automatically served**. Multi-item shopping can be introduced carefully; an initial customer can buy a single product unit. Customers choose only items that are stocked and reachable, walk physically to that display, then queue. Prices, demand weights and buying preferences are data-driven. A customer transaction must not consume stock twice or generate duplicate money.

Gradually increase demand as departments open. Avoid spawning more customers than an unautomated player can reasonably serve. Add varied customer models and micro-behaviors when the loop works. Store opening should remain gated by the initial shop, tomato garden, tomato shelf, checkout and available stock.

## 10. Workers: modest assistance first, social simulation later

### 10.1 Worker mechanics — current expansion, late phase
Add workers only **after** product chains work without assistance. They should be helpers, not total automation. Worker options through right-side **Upgrades** panel: worker count, worker speed, carry limit, assigned station/task, and proficiency. The owner wants employees with **cute individual routines and personalities**, even before sophisticated AI.

First roles: stock assistant, crop harvester, animal feeder, cashier assistant (only if explicitly assigned). Workers should:
- Move visibly through the world.
- Pick up, carry and deposit real goods; no inventory teleport.
- Respect station capacity and item types.
- Use simple job priority and task reservation to prevent two actors claiming the same batch.
- Have breaks/resting/social idles and recognizable names/appearances.
- Be gated behind unlock costs so early manual play remains meaningful.
- Not silently enable endless passive income with no player participation.

Start with **one optional stock assistant** (e.g. corn or tomato shelf) and expand only after reliable behavior. Player speed and carry-capacity upgrades remain personal; worker upgrades remain separately configurable. Ensure workers don't trigger player-only purchase zones or checkout entries accidentally.

### 10.2 Social personalities — future gated prototype
Worker personality attributes may include `sociability`, `workEthic`, `patience`, `friendliness`, `favoriteTasks`, and relationships. Begin with deterministic scripted dialogue and simple events; don't require online AI to make employees feel alive. Later add lightweight gossip, friendships, preferences, work conflicts and optional player dialogue choices.

### 10.3 AI-generated dialogue — research only unless approved
If exploring dynamic LLM-driven worker conversation later, first produce a design review covering API expense, privacy/consent, safe output filtering, offline fallback, latency, caching, conversation boundaries, child-appropriate dialogue, and rate limits. Do not send player messages or identifying data to external services by default. Do **not** connect an AI model or introduce ongoing API charges in this phase.

## 11. Multiplayer, solo progression, gifts and future branch plans

The shared co-op vision remains: either partner can play alone while the other is offline, or play together, in a persistent shared market. Current implementation should separate player-owned and market-owned data, support atomic inventory/currency transactions, and save versioned IDs. This specification does **not** authorize rushing network integration before expanded local gameplay is stable.

The future gift system includes letters/mailbox, hidden presents, surprise decorating projects, and a memory book; retain extension points, but do not implement until approved. Likewise, the future **market-expansion scene** may unlock a pizza shop after ~60–75% completion of the produce market and later other branches. Do not make a pizza shop now. Processing outputs such as flour, milk, cheese, and tomatoes should be designed so recipes could eventually be reused across branches.

## 12. Right-side UI and onboarding for extended content

Preserve the right-edge collapsible side menu: **Upgrades**, **Construction**, **Expansion (locked/placeholder)**, **Friends/Invites (placeholder until networking)**, **Settings** (music, SFX, master volume). Add product unlock progress, active station states, worker assignment menu when workers exist, and concise tips. No conventional inventory grid for produce. Show portable inventory capacity as a small number (e.g. `3/5`) if needed, while the real inventory remains visibly stacked on the character.

Machine state feedback should exist **in the world**, e.g. empty ingredient hopper indicator, rotating processing glyph, output badge, feeding trough indicator, hunger icon, and animated satisfied animals. Keep UI legible on mobile safe areas and ensure the right panel doesn't clash with virtual joystick. The player's camera remains fixed in orientation and follows position only.

## 13. Technical architecture and data model

Suggested components, adapt to actual codebase:

- `ItemDefinition` / `ItemCatalog` — stable catalog keyed by `itemId`.
- `InventoryContainer` — counted contents and allowed items; no separate rendered grid needed.
- `ItemTransferService` — validated atomic transfers and transaction events.
- `PlayerCarryStack` — logical carried content and synchronized rendered attachments; start capacity 3.
- `ProximityZone` — per-actor enter/dwell/continuous zones.
- `CropDefinition`, `CropPlot`, `CropGrowthState` — growing and harvesting.
- `RecipeDefinition` — ingredient counts, output counts, duration, station type.
- `ProcessingStation` — buffered inputs, processing, buffered outputs, saveable state.
- `AnimalDefinition`, `AnimalInstance`, `AnimalPen`, `FeedingTrough`, `AnimalOutputStation` — chicken/cow husbandry.
- `DisplayDefinition`, `DisplayShelf`, `DisplayLayout` — product-specific views and safe shop stock.
- `ProductDemandDefinition`, `CustomerAgent`, `CheckoutQueue` — actual stock purchase and payment.
- `EconomyService`, `ConstructionZone`, `UpgradeDefinition`, `ProgressionGraph` — central money and unlocks.
- `WorkerDefinition`, `WorkerAgent`, `WorkerJob`, `JobReservationSystem` — bounded helping behavior.
- `SaveGameData` with versioned, stable IDs for plots, machines, animals, shelves, workers and unlocks.

Use ScriptableObjects for **definitions**, not mutable runtime/saved inventory state. Runtime instances own their independent state. Use event-driven UI/visual updates. Avoid expensive global searches every frame, duplicate managers, and serialization of Unity scene object references as stable persistent IDs. Centralize business-state changes so online authority can later replace the local authority.

### 13.1 Save and elapsed-time rules
Persist each station's unique ID and per-instance state (input items, output items, active recipe, progress/time), every crop plot (state, remaining yield, timestamps), animal pen (animal IDs, feed stores, production progress and buffered goods), shelf stock, cash, upgrades and tutorial unlocks. On load, rebuild visuals from state **without duplicating items**. Offline production may advance timers up to a configurable cap and only if ingredients/feed/capacity logically allow it; never simulate unlimited free output.

### 13.2 Mobile and performance
Preserve iOS-first Built-In RP approach, avoid many active rigidbodies for carried/displayed items, use pooling for produce/customer visuals where practical, constrain animal navigation, cap concurrent customers/animals/workers, and profile on a target mobile device when available. Keep 60 FPS as a goal rather than a claimed guarantee. Use original/properly licensed assets and audio.

## 14. Quality, balance and safety constraints

- No direct copying of another game's art, UI, character likenesses, code, audio or maps.
- Maintain a comfortable and friendly visual treatment of livestock; avoid graphic meat processing.
- No monetization or pay-to-win infrastructure in this expansion.
- No externally powered AI NPC chat by default.
- Protect against negative inventory, negative money, duplication, unbounded free production, accidental trigger spam, invalid load data, missing assets, and unbounded offline growth.
- Identify whether current save format supports schema migrations; preserve old tomato-only saves through conversion or fallback.
- Don't silently turn the game into full idle automation.
- Avoid recipes whose costs consistently exceed obtainable sale returns; evaluate economy balance.

## 15. Expansion phase acceptance criteria

**Shared foundation:** Tomato prototype still functions; item catalog supports all new products without new per-item carry/shelf scripts; saved stock equals visuals.

**Corn/wheat:** Corn and wheat visibly grow, respect finite yield and inventory, can be carried, stocked or processed. No item duplication when full or reentering zones.

**Machines:** Correct recipe consumes inputs once, produces outputs once, visibly processes, blocks on full output, resumes safely after reload, and refuses incompatible item transfers.

**Bakery:** Wheat → flour → bread is physically traversable and profitable at test values; bread appears on its own shelf and customers can purchase it.

**Animals:** Feed quantity physically decreases; chickens visibly generate collectible eggs and cows collectible milk subject to feed and timing; animals remain in pens; products stock on their own displays; dry trough pauses output; buffered production persists safely.

**Dairy:** Milk can be sold directly or processed into butter/cheese; inputs/outputs, recipe selection and separate displays function.

**Customers/economy:** Products are purchased from real stock and generate one payment each via existing checkout semantics. Construction consumes actual currency and respects max funding duration.

**Workers:** At least one optional employee performs a bounded assigned job using real world movement and inventory transfers without duplicating materials, taking over the entire game, or interfering with user proximity zones.

**Persistence:** Local save/load preserves all new crops, machines, animals, shelves, products, worker assignments, currency and progress; old saves still open or have a documented migration path.

**Verification:** Unity compiles, all references are wired, gameplay is executed in Play mode where tooling supports it, and tested/unverified features are clearly distinguished.

## 16. Agent delivery contract

After every vertical slice, report changed files, new prefabs/scene objects, serialized asset IDs, Inspector wiring, test evidence and results, remaining bugs, balancing assumptions and next tasks. Keep the original `spec.md`/`tasks.md` for history; this expansion is additive. Update `expansion-tasks.md` checkboxes **only after validation**, not merely after code generation. If blocked from running Unity, provide compile/static checks available and identify Editor verification as incomplete.

**Target end state of this expansion:** A charming, fully playable **single grocery/produce market** with real tomato/corn/wheat farming, a mill and bakery, a feed mill, chickens and cows producing eggs and milk, a dairy processor for butter and cheese, product-specific visual shelves, customers buying real stock, useful but optional helper workers, and intact proximity controls, construction, camera, saving and UI. **Do not broaden the target to an additional pizza shop, advanced social AI, or networking until this market is stable.**
