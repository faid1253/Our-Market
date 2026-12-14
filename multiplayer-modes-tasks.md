# Our Market — Multiplayer Modes Task List

> Source: `multiplayer-modes-spec.md`. Inspect actual repository and existing multiplayer first. **Co-development is priority; competition follows verified shared state.** Check only tested work.

## MOD-0: Shared game-domain baseline
- [ ] Identify live single-player market prototype, multiplayer code, account service, data ownership and persistence infrastructure.
- [ ] Separate local avatar controls, personal wallet/carry data, market inventory and backend-validated domain actions.
- [ ] Define unique player/market IDs, membership permissions, mode policy and server revision/atomic transaction model.
- [ ] Create recoverable backup and migration route for existing single-store save without duplicates.
- [ ] Choose documented networking/backend architecture compatible with Unity/iOS and independent partner sessions.

## MOD-1: Co-development (launch priority)
- [ ] Implement create shared market, invite friend by authenticated short-lived token, accept/revoke invite, join and leave session.
- [ ] Both players use one `SharedMarket` with shared treasury, crops, animals, shelves, machines, buildings, customers and workers.
- [ ] Player carries and personal upgrades are isolated and reliably replicated visually to partner.
- [ ] Show two avatars concurrently, sync transforms/animations, local camera never follows remote player.
- [ ] Validated simultaneous harvest, item transfers, machine deposits, animal feeding, shelf stocking and checkout.
- [ ] Both can fund one upgrade concurrently; 0.5s dwell, weighted tick payments, <=5s fully affordable, 1-2s reveal, no double charge.
- [ ] Player A can leave; Player B keeps working, commits purchases and returns later; both can leave and recover same saved world.
- [ ] Handle reconnect, app suspend/resume, duplicate requests, save failure and identity recovery.
- [ ] Right-side Friends panel provides create, invite, accept, online status, join and leave; appropriate messages for failed invites.
- [ ] Real two-client test, ideally two iPhones, with connection loss and different networks; record results.

## MOD-2: Competitive persistence and access
- [ ] Create isolated market per competitive participant; no shared treasury/resources between rivals.
- [ ] Protect rival's inventory and market state with backend authorization; test malicious/swapped IDs.
- [ ] Provide friend challenge and asynchronous verified comparisons with documented metrics.
- [ ] Keep cooperative market untouched by competition or migration, verify backups/mode selection.
- [ ] Add UI navigation for Competitive and Co-Development without duplicating gameplay logic.

## MOD-3: Fair live challenges
- [ ] Define versioned challenge template with equal starting conditions, durations, scoring, allowed upgrades, entry/reward rules.
- [ ] Implement challenger/acceptance flow; create separate temporary market instances for equal-start matches.
- [ ] Server owns timers and verified event-derived scores; client displays live updates and final results.
- [ ] Handle tie, forfeit, disconnect/reconnect, cancellation, timeout, and idempotent rewards.
- [ ] Add server-side rate/distance checks, replay/invalid score rejection and match audit log.
- [ ] Test two concurrent iPhones in separate markets with challenge progress and backend final score.

## MOD-4: Optional friendly partner challenges
- [ ] Implement opt-in short score events within co-development without dividing shared money or damaging market state.
- [ ] Add fair attribution, tie handling, clear start/end, display badges/cosmetics.
- [ ] Validate no duplicate transactions or resource farming exploits.

## MOD-5: Quality gates
- [ ] Tests cover distinct IDs for independent competitive shops and shared ID for cooperative world.
- [ ] Two-player simultaneous inputs never duplicate production, treasury, item stacks or checkouts.
- [ ] Solo co-developer can continue while partner offline without active peer-host.
- [ ] Competition events and metrics remain isolated from cooperative progression.
- [ ] Document hosting cost assumptions, test accounts, privacy/security safeguards, and on-device success.
- [ ] Report source file changes, tested versus blocked items, owner of next steps, and reproducible setup.
