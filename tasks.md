# Our Market — Agent Implementation Tasks

> **Status legend:** `[ ]` not verified / not completed; `[x]` completed **and verified**; `BLOCKED:` reason in notes.  
> **Important:** No Unity repository was supplied when this checklist was created. Prior conversational progress is **not** proof of current project state. All boxes start unchecked until inspected and tested.  
> **Priority:** First functioning tomato-market vertical slice; future work is explicitly deferred.

## Current execution target

**Goal:** Build a playable, saved single-player produce-market loop: build shop → grow tomatoes → carry physical stack → stock a visibly slanted shelf → spawn a customer → checkout by proximity → earn money → fund upgrades.

## Audit / findings (fill after project inspection)

- Unity version: **Unknown — inspect**.
- Platform configuration: **Unknown — inspect**.
- Active input system: **Unknown — inspect**.
- Render pipeline: **Previously Built-In; verify**.
- Main scene path: **Unknown — inspect**.
- Existing working scripts/components: **Reported historically; verify**.
- Compilation status: **Not tested**.
- Prefab wiring status: **Not tested**.
- Current camera Inspector settings: **Unknown — inspect**.
- Known blockers: **No Unity project attached to this task list**.

### Phase 0 — Safe audit / baseline

- [ ] Open repository and inventory `Assets/Scenes`, `Scripts`, `Prefabs`, `Materials`, `UI`, `ProjectSettings`, `Packages`.
- [ ] Identify Unity Editor version and current packages; note compatibility issues.
- [ ] Inspect Git state and preserve a baseline; do not discard uncommitted changes.
- [ ] Verify primary market scene loads and scripts compile.
- [ ] Identify active player controller, camera controller, garden logic, carry stack, shelf and trigger zones.
- [ ] Identify obsolete duplicate interaction components and migration plan.
- [ ] Inspect `ShelfDisplayPoint` scale/rotation hierarchy and tomato arrangement.
- [ ] Record baseline gameplay tests and discrepancies; update audit section above.

**Exit gate:** Project baseline documented, no unexpected destructive changes, next task can be implemented safely.

### Phase 1 — Core proximity and physical item carrying

- [ ] Define `ItemDefinition` data shape with ID, visual prefab, value and stacking details (starting tomato).
- [ ] Build/reconcile reusable trigger modes: enter-once, dwell, continuous.
- [ ] Handle duplicate collider entries and player-specific dwell occupancy safely.
- [ ] Ensure movement controls work with existing input configuration.
- [ ] Preserve fixed-orientation smooth-follow camera and independently turning player.
- [ ] Add configurable screen framing to position player roughly 60% up from bottom.
- [ ] Implement/extend physical carrying logic with capacity 3 and visual count matching real data.
- [ ] Verify pickup stops at capacity; stacked items are non-physical visual children of carry anchor.
- [ ] Implement authoritative garden→player→shelf transfer operations, no item duplication.
- [ ] Test collection/deposit loop in Unity Play Mode; document results.

**Exit gate:** Three tomatoes collected visibly, deposited automatically, returned to garden and collected again; no manual E key.

### Phase 2 — Real tomato lifecycle and shelf geometry

- [ ] Implement crop state machine and safe state transitions.
- [ ] Configure initial plant dwell 0.4s, growth 15s, harvest dwell 0.25s.
- [ ] Create distinguishable growth stages and ready/harvest feedback.
- [ ] Replace unlimited test harvest source with bounded, renewable produce output.
- [ ] Respect carry capacity and retain uncollected ripe crop quantities.
- [ ] Implement 20-capacity tomato shelf with 0.15s deposit interval.
- [ ] Place shelf visuals in columns/rows using independent X/depth/rise offsets.
- [ ] Validate identical world-space rise between each row (test 5, 10, 15 and 20 tomatoes).
- [ ] Resolve inherited nonuniform scaling by using a unit-scaled display anchor or equivalent transform-safe logic.
- [ ] Model or assemble slanted tray geometry aligned with tomato positions and facing camera.
- [ ] Support logical+visual stock removal for future customer purchases.
- [ ] Test partial shelf stock, full shelf, player empty, and scene reload if saving is available.

**Exit gate:** Crops mature, player harvests them, shelf fills visibly in a uniform slope, quantities stay consistent.

### Phase 3 — Customers, store opening and checkout

- [ ] Model market-opening requirements (starter structure, tomato garden, shelf, counter, ≥1 stocked item).
- [ ] Implement entry/exit points and navigation paths suitable for customers.
- [ ] Implement customer state machine and spawn pacing.
- [ ] Ensure customer claims **actual available shelf stock**, with matching visual removal.
- [ ] Implement checkout queue with valid pending customers.
- [ ] Implement exact **one-customer-per-new-entry** checkout behavior.
- [ ] Allow current transaction to finish after player leaves.
- [ ] Require exit/reentry for the next customer; no delayed checkout from an empty-zone entry.
- [ ] Guard transaction against double payment and duplicate stock claims.
- [ ] Add basic register/coin/customer-exit feedback.
- [ ] Play-test opening → shopping → checkout → exit repeatedly.

**Exit gate:** A newly stocked market attracts customers, a sale consumes stock and creates revenue exactly once.

### Phase 4 — Economy and paid construction

- [ ] Centralize integer market money and validated debit/credit operations.
- [ ] Implement construction state machine (locked / available / partly funded / building / built).
- [ ] Add visible purchase-zone amount, cost and progress feedback.
- [ ] Activate after continuous 0.5s occupancy; reset unspent activation dwell on exit.
- [ ] Transfer coins at 0.05s intervals based on **original cost / 90 ticks**.
- [ ] Cap each payment to remaining cost and available money.
- [ ] Verify affordable 20, 50, 100, 300, 500, 1,000, 5,000 and 10,000 funding within 5s total.
- [ ] Preserve partial funding on exit or insufficient balance; rate unchanged by contributions already made.
- [ ] After fully paid, animate construction for ~1.5s and instantiate/enable built object.
- [ ] Prevent repeat spending on built projects; update unlock/progression data.
- [ ] Add configurable upgrades: carry limit, movement speed, garden/shelf capacity; reserve worker upgrades for later.
- [ ] Test rapidly entering/leaving zones and concurrent payment requests (simulation).

**Exit gate:** Fully funded projects build once, partial funding persists, balances remain correct.

### Phase 5 — Starter journey and progression

- [ ] Create clean-save undeveloped starting plot.
- [ ] Implement sequence: build shop → garden → first tomatoes → shelf → stock → checkout → open → first sale → next upgrade.
- [ ] Add short in-world guidance and unobtrusive goal indicators.
- [ ] Unlock customers only when required objects **and stock** are present.
- [ ] Handle returning players without replaying completed onboarding.
- [ ] Test clean-save new-player flow end to end without cheats or Editor interventions.

**Exit gate:** New player can naturally reach first completed customer sale from an empty plot.

### Phase 6 — Mobile UI, sound and polish

- [ ] Add small currency HUD and optional progression prompts.
- [ ] Build right-edge collapsible icon panel with Upgrades, Construction, Expansion, Friends and Settings.
- [ ] Make Expansion and Friends explicit future placeholders; do not simulate real networking.
- [ ] Add master/music/SFX controls and persistent settings.
- [ ] Add mobile joystick with touch-safe layout; preserve desktop play testing.
- [ ] Add pickup, shelf, crop, sale and construction visual/audio feedback.
- [ ] Upgrade placeholder assets to consistent original stylized low-poly models where feasible.
- [ ] Test readable UI and camera on representative iPhone aspect ratios.

**Exit gate:** First market gameplay is understandable, responsive and visually cohesive on mobile-oriented screen layouts.

### Phase 7 — Save/load and deployment validation

- [ ] Define versioned save schema and unique IDs for items/structures/stations.
- [ ] Save currency, crop state, shelf stock, carried stock, upgrades, partial funding, buildings, tutorial progression.
- [ ] Implement robust load on fresh or absent save, plus safe fallbacks for corrupt/incompatible data.
- [ ] Restore scene visuals exactly once, no duplicate shelves or tomatoes.
- [ ] Verify complete/partial purchases and customer stock after reload.
- [ ] Test new game, save/restart, repeated reload and profile resets.
- [ ] Validate mobile build settings and iPhone build if supported by environment.
- [ ] Document runtime performance and actual device/editor tests (do not invent unrun tests).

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
| Camera turn | Player rotates, camera orientation stays fixed | Not run |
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

## Agent handoff log

### 2026-12-13 — Initial planning documents
- Created `spec.md`, `CLAUDE.md`, and `tasks.md` from the agreed design conversation.
- No Unity source repository was attached or inspected; all implementation boxes intentionally unchecked.
- **Next:** Phase 0 audit of actual Unity project.

<!-- Keep appending dated entries: files changed, checks run, unresolved blockers, next task. -->
