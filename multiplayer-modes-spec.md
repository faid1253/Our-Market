# Our Market — Multiplayer Modes: Co-Development & Competitive

> Additive to `multiplayer-spec.md` and `expansion-spec.md`. 2026-12-14 design. Defines requested **co-development** and **competitive** experiences. Mode semantics must be separate from the transport technology; not proof of implementation.

## 1. Modes and player-facing promise
The start screen / right-side Friends & Invites panel lets a user choose **Co-Development** (default shared market) or **Competitive** (independent businesses + friendly contests). Modes share underlying farming, item stacks, machines, animals, shelves, customers, workers and construction systems; they must not duplicate production code. **One player's cooperative market is never automatically converted into or overwritten by a competitive market.**

### Mode A — Co-Development (primary)
- **Market model:** One persistent `SharedMarket` owned by two invited members, with a single shared business treasury, crop/animal/machine/shelf stock, construction progress, customers, building unlocks and shop progression. Personalized player carry stack, cosmetics, player upgrades and future personal wallet remain separate.
- **Access:** Either authorized player can play alone while partner is offline; both can join live and interact simultaneously. Cloud/backend persistence does not depend on a peer host remaining online. Both can work on same plot. No mandatory two-player block for critical progress.
- **Roles:** Equal market permissions by default, with future configurable roles/confirmation gates. For expensive or destructive actions, consider mutual approval as an optional toggle, not required for first release. Track who contributes to upgrades as nonexclusive history, not separate ownership.
- **Shared economy:** Revenue enters the shared treasury initially; personal-wallet split is a future configurable policy. Construction price is funded with agreed 0.5s activation, 0.05s payment ticks, max 5s if affordable and ~1.5s construction. Both players may fund simultaneously, server serializes and caps all payments.
- **Workflow:** Divide responsibilities organically: one grows/harvests tomatoes or corn, the other stocks/checks out/mills/feed animals. Visible carried items and remote movement replicate; each client controls only their own avatar and camera.
- **Events and milestones:** Count collective harvests, unlocks, shop value and branch development. Optional co-op goals and a shared journal; no requirement to race against each other.
- **Social extras (post-core):** mailbox, hidden gifts, notes, surprise projects, scrapbook, optional cooperative photo moments. Authorized players decide privacy. Deferred until core multiplayer stable.
- **Exit/continuation:** Leaving a session doesn't remove membership or delete the market. When both leave, save durable committed state. On rejoin, resolve crops/machines/animals by authoritative timestamps and bounded advancement, not client clock guesses. Protect against duplicating inventory and construction payments.

### Mode B — Competitive (independent businesses)
- **Market model:** Each player has a separate `CompetitiveMarket` / own business instance and economy: unique plot, inventory, crops, animals, machines, shelving, customers, workers, upgrades, personal progress, treasury and unlocks. Competitors cannot directly modify each other's shops or siphon funds.
- **Entry:** Invite/challenge known friend. Support a casual asynchronous rivalry (compare milestones/verified metrics) and an opt-in timed synchronous challenge with both connected. Do **not** require public matchmaking for MVP.
- **Fairness:** For timed challenges, define symmetric starting templates, equal budget/unlocks/available station recipes, seed/resource rules, shop size and level caps. Support a separate *equal-start challenge market* so long-lived progression does not make scoring inherently unfair. This temporary market is isolated from permanent shared/cooperative market. Session boundaries and reset policy explicit.
- **Core challenge examples:** 5-minute revenue sprint, most verified profit, fastest completion of an equal-cost build, best sustainable throughput of wheat→flour→bread, largest number of customer orders completed, best combined customer satisfaction, corn→feed→eggs productivity.
- **Metrics:** Gross sales, actual profit (revenue less spend), orders served, customer satisfaction, resource efficiency and completion time. Calculate authoritative score from committed transaction/event log. Forbid client-supplied scores. Clarify which metric each challenge uses and show live scoreboard and final results; support ties/forfeits/disconnect policy.
- **Rewards:** Initially cosmetic ribbons, trophies, reputation/achievement, decorations or optional non-pay-to-win tokens. No reward that lets one player invade or damage another market or unbalance future competitions. Avoid gambling or paid wagering.
- **Online interaction:** During a challenge, competitors can see a simplified opponent dashboard and optionally a read-only spectator view of their market. Do not require rendering two entire market scenes simultaneously on each iPhone. Live player transforms within their own instance only. Networking must not accidentally spawn a competitor inside the other's isolated market.
- **Friendliness and privacy:** Explicit opt-in comparison; friend-only availability; no destructive sabotage, griefing, negative chat, theft of produce, or permanent loss caused by opponent actions. Future leaderboards require moderation/privacy controls and account recovery.
- **Saved progression:** Permanent independent competitive markets persist between sessions, if enabled. Temporary equal-start challenge instances expire according to a documented schedule. Competition results live in separate records linked to participant IDs and ruleset version, not the co-development market.

## 2. Friendly competition **inside** Co-Development (optional)
Allow private short challenges between partners while still collaborating: most tomatoes carried to shelves in 90s, fastest individually harvested crop bundle, most customer checkouts in 3 minutes. Scores are player-attributed, but **funds/resources remain shared** and challenge activity must never interrupt checkout, fund overpay, or spawn duplicate products. Explicit start/end, same eligibility conditions, tie handling; reward cosmetic achievements, not division of the shared treasury. Implement after Mode A stable; not a third ownership mode.

## 3. Backend and architecture
- Domain enums/value objects: `MarketMode { CoDevelopment, Competitive }`; `CompetitionFormat { AsyncComparison, TimedDuel, CoOpFriendlyChallenge }`; `MarketMembership`, `MarketInstance`, `ChallengeRules`, `ChallengeSession`, `ScoreEvent`, `ScoreSummary` (names adaptable).
- `MarketService` routes validated actions by marketId and permitted membership; **all markets** reuse authoritative state transitions for crop, inventory, production, animal feed, checkout, construction and workers. Mode adds business policy and access/score rules, not parallel codebases.
- Ensure a `playerId` has distinct session/presence, `marketId` identifies a market, and `competitionId` identifies a challenge. Never derive authorization solely from client-given IDs. Verify authenticated membership on every command; impose action rate limits and server-side distance/cooldown validation.
- Co-development: both authorized players write to one `marketId`. Competitive: participants write to their own *distinct* marketIds and the challenge service reads verified score events from both. Add `challengerId`, `opponentId`, `challengeRulesVersion`, `startAt`, `endAt`, `status`, `winner/tie` as server records.
- Data isolation: no cross-market inventory access. Store personal and market currency separately; signed payment events and idempotency keys. Isolate challenge reward claims to avoid twice-awarded rewards.
- Networks: choose Unity-supported package/backend stack after actual project audit, ensure iOS and Editor compatibility. A simple peer-host Relay session alone cannot provide authoritative persistent progress with zero host online. Use server-validated authoritative commands plus durable storage, or document a supported hybrid service with guarantees.
- UI: right-hand Friends tab: **Co-Develop** [Join/Create Shared Market; Invite Partner; Online Status; Visit Shared Market] and **Compete** [Challenge Friend; Practice Race; Results; Rules]. First-time start screen offers appropriate entry with plain-language explanation. Give a distinct visual mode label in UI, but don't create confusing duplicate HUDs.
- Save migration: existing prototype single-market saves migrate safely to one selected owner/shared market after explicit choice; do not import same money/stock into multiple markets. Backup and reversible migration mechanism.

## 4. Baseline challenge rule example (configurable, proposed not final)
`RevenueSprint_5m_v1`: two equal-start shops; same starter tomatoes, shelf capacity 20, carry capacity 3, unlocked stations, same customer arrival parameters; 300-second authoritative match timer; score is **net profit** over the match (revenue minus approved spend, account for refunds) or gross sales if deliberately selected; server tracks sales and funding. No pay-to-win, no purchasable competitive boosts. Winner highest verified score, tie on equal score. Missing player can forfeit after configurable disconnect grace window; recovery within window can rejoin without resetting inventory. Freeze match at end, record immutable result. **Do not copy these sample numbers as finalized balancing**; expose in challenge definition.

## 5. Tests / acceptance criteria
- Two authorized accounts can join the same co-development market, harvest concurrently, share shelf and treasury state and correctly resume after one leaves.
- Player 1 can play alone and build while Player 2 is offline; Player 2 later observes every committed change. No loss of garden/machine/animal progression.
- Competitive mode produces two **different** marketIds and isolated physical inventory/production/economies; playing a contest does not mutate shared co-development market.
- Controlled equal-start challenge starts both at same configuration; timer, all scores and outcomes derive from backend, not local client clock.
- Repeated request IDs, double-trigger checkout, simultaneous crop pickup, client-disconnect/reconnect and multiple construction payments never duplicate funds/items/scores.
- Opponent can't call market methods against rival; unauthorized join and market ID guesses rejected by server.
- Save/restore keeps competition results separate, with no accidental automatic co-op data migration.
- All core interactions work with mobile joystick and proximity, not an extra E button.

## 6. Release priority
1. Reliable shared domain/persistence and Mode A co-development (2-player invite-only) on two phones.
2. Separate competitive business state plus asynchronous comparisons / verified challenges.
3. Fair equal-start live timed competitions and scoreboards.
4. Optional friendly co-op micro-challenges.
5. Gifts, deeper NPC social/AI workers, branches and optional advanced competition types later.
