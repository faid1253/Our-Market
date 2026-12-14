# Our Market: agent rules

Read SPEC.md for the full vision. Current goal: first playable tomato market.

## Scope
- IN: shop building, tomato growing, carrying, slanted shelves, customers,
  checkout, money, upgrades.
- OUT (do not start): pizza shop, animals, NPC relationships, monetization, multiplayer.

## Rules
- Work on branch agent/tomato-market. Commit after each working milestone.
- Preserve existing systems (PlayerMovement, CameraFollow, PlayerCarryStack,
  TomatoShelf, TomatoGarden). Improve them; don't rewrite unless broken.
  Ask before changing camera feel, carry stack visuals, or shelf placement.
- Unity 2021.3. Keep scripts small: one job per script.
- After every change: check the Unity console for errors, enter Play mode,
  and verify the feature works. A task is not done until it is tested in Play mode.
- Log progress, blockers, and unfinished work in PROGRESS.md.
