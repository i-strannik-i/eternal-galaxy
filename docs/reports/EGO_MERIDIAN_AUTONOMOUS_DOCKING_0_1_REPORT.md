# EGO autonomous Meridian docking 0.1 — implementation report

Date: 2026-12-17  
Branch: `feature/ego-meridian-autonomous-docking-0-1`  
Base: `integration/flight-module-candidate-2026-12-15`  
Decision: EG-030 — EGO autonomously performs the complete docking workflow.

## Implemented

### 1. Autonomous lifecycle independent of EGO window

Added `Assets/Scripts/PlanetStart.MeridianAutonomy.cs`.

- The lifecycle is ticked from `PlanetStart.Update()` before scene/UI early returns. It therefore continues when the EGO registry window is closed and when the flight view is suspended for survey screens.
- While the player is signed in and has an active character, EGO polls the authenticated Meridian overview every 8 seconds.
- The observer selects owned ships whose authoritative `locationId` is exactly `MERIDIAN_APPROACH`, which are not in TRANSIT and are OPERATIONAL.
- If there is no active server docking order and no explicit post-departure suppression, EGO automatically calls the existing docking API. No player action is needed.

### 2. Idempotency and recovery

- A per-character/per-ship RequestId is stored in PlayerPrefs before the API call.
- The same RequestId is reused after timeout, connection loss, 5xx, or client restart until a later server overview confirms the active order.
- This matches the server docking core's RequestId idempotency contract; the server remains authoritative.
- Failed/uncertain calls are throttled (10 seconds for uncertain responses, 30 seconds otherwise) to avoid request storms.
- The client clears the pending RequestId only after the server overview exposes an active order, or after the ship leaves the Meridian approach zone.

### 3. EGO UI and undocking

- Removed the manual “Запросить слот” action. The EGO registry now reports automatic approach while the ship is in the Meridian approach zone.
- Existing manual player-requested undocking remains available for a DOCKED ship.
- A departure request persists a per-ship suppression flag before sending the command. This prevents EGO from immediately re-docking a ship after it has left the station but is still represented at `MERIDIAN_APPROACH`. Suppression is cleared when the authoritative ship location leaves the approach zone.
- The UI displays server-reported status, berth and queue position.

## Changed files

- `Assets/Scripts/PlanetStart.MeridianAutonomy.cs` — autonomous observer/orchestrator.
- `Assets/Scripts/PlanetStart.MeridianAutonomy.cs.meta` — Unity metadata.
- `Assets/Scripts/PlanetStart.cs` — lifecycle tick integrated before early returns.
- `Assets/Scripts/PlanetStart.Survey.cs` — removed manual docking request; retained explicit undocking.
- `DECISIONS.md` — EG-030 recorded.
- `docs/01_PRODUCT/ROADMAP.md` — Gate 1 substage updated.
- `docs/PROJECT_MANAGEMENT/PROJECT_DEVELOPMENT_STATE.md` and `docs/STATUS.md` — current state recorded.

## Source blob SHAs

- `PlanetStart.MeridianAutonomy.cs`: `c6958166ac097e625a73d11696d2ce8b21c9a811`
- `PlanetStart.cs`: `eb6e83734e05f100094b51476a11c0f9d8ab3ea3`
- `PlanetStart.Survey.cs`: `92b3f197364cd0f33c373b2458f8023ac6972881`
- `ArrivalServer.cs` (response parsing hardened in this branch): `0249764ca687f3943f0623250fa793e4466dd586`
- `Server.Tests/MeridianDockingTests.cs` (EGO overview ownership/active-order regression test): `e039fcf676515c483b88ddf45440779b6734d8c5`
- `Server/MeridianDocking.cs` (unchanged base): `f741b1af7812e5139eda4b53fdd4185fb12e65e5`

## Static verification performed

- Confirmed canonical approach identifier is `KernNetwork.Meridian = "MERIDIAN_APPROACH"`.
- Confirmed Unity API client reads `GET /characters/{id}/meridian/overview` and sends docking requests through the existing authenticated `POST /characters/{id}/ships/{shipId}/docking` route.
- Confirmed server docking core treats RequestId as idempotent and rejects a different active order for the same ship.
- Confirmed the authoritative server advances already-created requests; no server docking code was changed.
- Confirmed EGO client polling is invoked outside the EGO-window-only path and manual docking button code is removed.
- Confirmed per-ship suppression prevents automatic re-docking after a player-requested departure.
- Hardened overview/order response parsing: malformed successful payloads are not interpreted as an empty fleet; a successful but unreadable docking response is treated as ambiguous and retried with the same persisted RequestId.
- Added a server regression test for EGO overview: all ships of the current character are returned, active docking order is attached to the correct ship, idle ships have no active order, and another character's ship is not exposed.

## Not run / remaining acceptance

- No local Unity Editor or Android runtime is available in this environment. Unity compilation, Android APK build, emulator/BlueStacks test and visual runtime acceptance were **not run**.
- The new .NET regression test was added but not executed in this environment. Existing server tests cover request idempotency, persistence across AccountStore restart, duplicate active-order rejection and station lifecycle. No server runtime was changed.
- GitHub Actions were not run.
- This branch must be built and tested locally in Unity/BlueStacks before Gate 1 can be marked PASS. Required runtime scenario: Kern arrives at `MERIDIAN_APPROACH`; player does not touch the docking UI; EGO creates exactly one request; server log shows request and automatic state progression QUEUED → RESERVED → APPROACHING → DOCKED; client reconnects during the flow without creating a duplicate; EGO reports final DOCKED status. Then request undocking and verify no immediate re-dock until the ship leaves the approach zone.

## Safety boundaries

- No server docking, berth assignment, world tick, orbital physics, or ship ownership code changed.
- No merge, PR, main or integration branch changes.
- Gate 1 remains OPEN pending runtime acceptance.
