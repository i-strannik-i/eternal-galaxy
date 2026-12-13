# Meridian documentation reconciliation 0.1

Date: 2026-12-13

## Scope

Reconciled the current Meridian station scope against the latest user decisions and the server implementation branch. No gameplay code, Unity assets or scene files were changed.

## Decisions made explicit

- Station is a stationary toroidal megastation; all ships dock inside it.
- No external docking platforms.
- Berths are virtual logical slots only. Physical dimensions, clearance envelopes and geometric fit checks are out of scope.
- Station-wide logical ceiling: up to 1,000 simultaneous ships; not a demonstrated physical capacity.
- EGO is the player command interface; NPC/server systems execute operations.
- Unity validation and visual integration are the final stage.

## Documents updated

- Added `docs/02_GAMEPLAY/MERIDIAN_CONSOLIDATED_BASELINE_0_1.md` as the concise scope source of truth.
- Added a baseline pointer and clarification to `docs/01_PRODUCT/ROADMAP.md`.
- Added a current Meridian status note to `docs/STATUS.md`.

## Findings retained

Server implementation remains on `feature/meridian-npc-fleet-lifecycle-0-1`; visual blockout remains on the separate `prototype/meridian-station-visual-blockout-0-1` branch. The branches were not merged. The visual blockout is source-level only and has not been opened or validated in Unity.

Server code includes virtual docking slots, NPC fleet lifecycle, inspection/security clearance, EGO endpoints and ORE cargo dispatch. Build and automated tests remain unexecuted/unverified; no passing result is claimed.

## Git verification

The documentation branch was created from `feature/meridian-npc-fleet-lifecycle-0-1`. Compare after the documentation commits: 3 commits ahead, 0 behind; changed files are exactly the two status/roadmap documents and the new consolidated baseline. No PR was created. No merge, rebase, main/integration update or CI run was performed.

## Next stage

Continue server-side work under the consolidated baseline. Keep Unity and visual-branch reconciliation for the final stage.
