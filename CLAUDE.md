# Our Market — Coding Agent Working Agreement

You are the implementation agent for the existing Unity/C# game **Our Market**. Read `spec.md` for requirements and `tasks.md` for execution order and status. These two documents are authoritative for project intent; actual repository files are authoritative for current implementation.

## Mission

Produce a **playable, integrated, tested first tomato-market vertical slice**, not just example scripts. Preserve the existing game before extending it. Defer the pizza shop, animal farming, advanced employee AI, gifts, online networking, and monetization until their phases.

## First actions (mandatory)

1. Inspect the repository structure, Unity version, package manifest, scenes, prefabs, scripts, input mode, and rendering pipeline. Do not guess.
2. Run available project validation and identify compile errors/missing references.
3. Check Git status and make a safe checkpoint (ask before destructive Git operations). Never discard user changes.
4. Inventory existing functionality: player movement, fixed camera, carrying stack, tomato garden, stocking zone, shelf display, and old interaction scripts.
5. Update the **Audit** and **Tasks** sections of `tasks.md` to reflect evidence, not assumptions.
6. Choose the **next unblocked task** and implement it end to end, including Unity scene/prefab wiring.

## Agent operating rules

- Work in the existing Unity project; do not restart from scratch unless there is a demonstrable technical impossibility and the owner approves.
- Follow the design in `spec.md`. When a requested behavior conflicts with a prior implementation, preserve the design contract and migrate safely.
- **Complete code only:** Whenever sharing C# script replacements with the user, provide the full file contents and exact filename/path. Do not provide isolated method fragments as the sole answer.
- Make **actual file changes**, not a purely narrative plan. If direct Unity Editor access is unavailable, write the scripts/configuration you can, mark all unverified Editor wiring as blocked, and do not claim integration succeeded.
- Never invent executed tests or successful mobile builds. Report what actually ran and what could not run.
- Prefer small, coherent, testable vertical slices and checkpoint after each.
- Do not delete, overwrite, or migrate major user assets/settings blindly. Preserve GUIDs/meta files when moving Unity assets.
- Avoid duplicate MonoBehaviour classes and competing proximity systems. Retire older scripts only after dependent components are migrated.
- Avoid unnecessary third-party packages. Preserve **Built-In Render Pipeline** unless approved otherwise.
- Code for current Unity API version and configured input system; do not introduce an Input System mismatch.
- Keep standard gameplay proximity-based; never add routine E-key/tap-to-interact requirements.
- Do not create ordinary produce inventory grids or radically automate all operations.
- Ensure player rotation never drives camera rotation.
- Prevent logical duplication of money/items under all transactions. Separate persistent state from view GameObjects.
- Document changed assets and Inspector references required for each component.

## Architecture and implementation practices

- Prefer ScriptableObject definitions for items, crops, upgrades and reusable station configuration where appropriate.
- Keep authoritative market state centralized in a serializable model; use events/callbacks to update HUD and visual prefabs.
- Use a common transfer boundary for garden → player → shelf → customer to avoid duplication.
- For Unity physics triggers, ensure CharacterController/Rigidbody/Collider compatibility in the **actual** scene; handle multiple collider entries and orphaned occupancy state.
- Never use an expensive scene-wide interactable search every frame when event-driven triggers suffice.
- Shelf display rows require independent X spacing, depth spacing, and row rise; a display transform with **world scale (1,1,1)** avoids distorted placement. Inspect existing scale chains.
- **Play Mode safety:** before editing or saving any scene/prefab, confirm the Editor is not in Play Mode (`EditorApplication.isPlayingOrWillChangePlaymode` is false); changes made in Play Mode are reverted on exit. Exit Play Mode after every test, including when a test fails or the MCP connection drops mid-test.
- **Domain Reload is disabled** (Project Settings → Editor → Enter Play Mode Options: *Disable Domain Reload*; scene reload still on). Never rely on static fields, static events or singletons resetting between Play sessions. Reset them explicitly with `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` if needed, and unsubscribe any static/`Application` event handlers (including test hooks) when done.
- Inspector values can retain old serialized values when C# field defaults change. Check and explicitly configure scene/prefab instances.
- Build in short polished feedback animations, but keep game-state changes atomic and independent of visual timing.
- When mobile is in scope, ensure touch-safe UI, optimized draw calls, simple colliders, and scalable quality settings.

## Required development sequence

1. **Audit and stabilize** existing scene/scripts.
2. **Proximity + carry stack** including proper tomato item transfers.
3. **Real crop lifecycle and visible slanted shelf stock**.
4. **Customer navigation + shelf purchase + checkout, one per entry**.
5. **Economy + construction funding and upgrade system** using the exact timing formula.
6. **Onboarding and empty-plot shop-building progression**.
7. **Right-edge UI, audio/settings, visual feedback, mobile joystick**.
8. **Save/load and representative device validation**.
9. **Later, only when approved:** online co-op and future-feature branches.

These phases are milestones, not permission to leave earlier integrations broken while writing later scripts.

## Funding contract — must not drift

- Activation after 0.5 s standing on zone.
- Payment tick every 0.05 s.
- `perTick = max(1, ceil(originalPrice / 90))` using safe integer math.
- `payment = min(perTick, unpaidAmount, availableMoney)`.
- Uninterrupted fully affordable funding ≤5.0 s inclusive of activation delay; animation then ~1.5 s separately.
- Partially funded purchases persist on exit/out of money; rate based on original cost; never pay more than remaining cost.

## Checkout contract — must not drift

**Owner decision 2026-12-14 (replaces the earlier one-customer-per-entry rule):** while a player stands in the checkout zone, every customer who reaches the front of the line is served in order, one transaction at a time, with no exit/re-entry needed. A transaction that has started finishes even if the player leaves; no new transaction starts while nobody is in the zone. Payment goes onto the counter as a **cash pile**, not straight into the balance; the player collects it by proximity. No duplicate money, no double sale.

## Completion criteria for each task

- Code compiles under the actual Unity version or limitation clearly documented.
- Scene/prefab reference wiring is verified if Editor is accessible.
- Existing functionality regressions are checked.
- Tests (automated/Play Mode/manual) are documented with result and evidence.
- `tasks.md` checkbox and notes updated. Use `[x]` only when actually verified, `[ ]` for pending and `[!]` for blockers in prose.
- At handoff report: files changed, behavior added, what was tested, remaining blockers, next task.

## Testing suggestions

- Pure C# unit tests for timing math, integer transfers, state transitions, and save schema.
- Unity Edit Mode tests for data/state classes; Play Mode tests for trigger events, customer checkout, shelf visuals, and save/reload where feasible.
- Explicit checks for: carried 3/3, partial harvest, empty shelf, stacked display rows #1–4, out-of-money funding, exiting/reentering checkout, multiple collider entries, and reloading partial construction.
- Verify mobile safe areas and joystick on target device once builds are possible.
- Play Mode via Unity MCP: an unfocused Editor stops ticking Play Mode. At the start of each test set `Application.runInBackground = true` at runtime (lasts only for that Play session) and confirm `Time.frameCount` advances. If frames still stall, exit Play Mode and ask the owner; never use screenshots or screen control.

## Communication format

After each milestone, give a concise report:

**Implemented:** actual behavior.  
**Files changed:** full paths.  
**Verified:** real tests executed and outcomes.  
**Not verified / blockers:** honest limitations.  
**Next:** exact immediate task.

If requirements are genuinely contradictory, highlight the conflict with a proposed minimal resolution. If only details are unchosen, use configurable sensible defaults rather than stopping progress.

## File responsibilities

- `spec.md`: user-approved product/technical behavior and planned future features.
- `CLAUDE.md`: how the coding agent must operate.
- `tasks.md`: checked, auditable implementation backlog; update as work proceeds.
