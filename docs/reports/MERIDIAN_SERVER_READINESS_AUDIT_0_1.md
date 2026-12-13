# Meridian server readiness audit 0.1

Date: 2026-12-14

## Scope and method

Static source/documentation audit of the Meridian server implementation on `feature/meridian-ego-station-overview-0-2` (source HEAD `3c5af2dbdc52835d3afed481a0dd875cb770b1ab`) and the reconciled documentation snapshot `docs/meridian-roadmap-status-reconcile-0-1` (HEAD `063858f0a485de9c0f01acec62b9bbd419fb7eb9`).

Reviewed:
- `Server/MeridianDocking.cs`
- `Server/MeridianOperations.cs`
- `Server/MeridianNpcFleet.cs`
- `Server/MeridianStationServices.cs`
- `Server/AccountStore.cs`
- `Server/Program.cs`
- `Server.Tests/MeridianDockingTests.cs`
- `Server.Tests/MeridianOperationsTests.cs`
- `Server.Tests/MeridianShipRegistryTests.cs`
- `docs/01_PRODUCT/ROADMAP.md`
- `docs/STATUS.md`
- Meridian implementation reports and baseline.

This is a static audit only. No .NET restore/build/test, HTTP runtime test, load test, persistence fault test, Unity compile, Play Mode, or Android build was executed. No runtime behavior is marked VERIFIED.

## Executive result

**The Meridian server source contains a coherent first logical implementation of docking, ship ownership, NPC station services, cargo workflow and a read-only EGO overview. It is not yet deployable as a working station.** The most important missing piece is production initialization: a fresh store starts with an empty berth registry, no NPC fleet population and no configured Meridian warehouse capacity. The current setup methods are internal trusted-system methods and are not wired to startup configuration or an administrative provisioning flow.

Consequently, a fresh server cannot accept any player or NPC ship for docking; the cargo route cannot finish unloading into Meridian; and no NPC fleet appears by default. These are configuration/bootstrap blockers, not Unity geometry problems.

## Findings

### F-01 — No production berth bootstrap; docking is unavailable on a fresh store
**Severity: BLOCKER**

Evidence:
- `StoreData.MeridianStation` defaults to a new empty `MeridianStationState`.
- `MeridianDocking.ConfigureBerth` is only reached through internal `AccountStore.ConfigureMeridianBerth`.
- The reviewed `Program.cs` does not expose a berth configuration endpoint or load a station berth manifest.
- Player and NPC docking both require a configured compatible berth. With an empty berth list, the docking core returns `no-compatible-berth-configured`.

Impact:
- A newly deployed server has zero usable virtual berths.
- No ship class can dock until a trusted bootstrap/configuration step is added.

Required next action:
- Add a versioned, validated station configuration/bootstrap that seeds stable virtual berth IDs and accepted class IDs on first initialization (or loads an explicit server-owned manifest).
- Make initialization idempotent and safe for existing saves. Do not invent a physical berth count or geometry; use only the approved logical-slot design and explicitly approved slot inventory.

### F-02 — Meridian warehouse capacity is unset and not provisioned
**Severity: BLOCKER for completed cargo delivery**

Evidence:
- `MeridianLogisticsState.StationOreWarehouseCapacity` is nullable and defaults to null.
- `ConfigureStationWarehouse` is reachable only through internal `AccountStore.ConfigureMeridianWarehouse`.
- No reviewed startup configuration or public operational setup path calls it.
- Outbound shipments deliberately enter `ARRIVED_AWAITING_STATION_CAPACITY` while capacity is null.

Impact:
- Planet-to-station cargo can reserve existing planetary stock and traverse the logical route, but it cannot be unloaded into the Meridian warehouse.
- The station cargo cycle remains incomplete on a fresh store.

Required next action:
- Add an explicit server-owned warehouse capacity setting and persistence/validation path. Do not choose a capacity without product approval. Keep shipments waiting safely until configured.

### F-03 — NPC fleet provisioning is internal-only and no production population is seeded
**Severity: HIGH**

Evidence:
- NPC vessel registration/provisioning is performed through trusted internal AccountStore methods.
- The reviewed startup path does not provision any NPC-owned Meridian vessels or load a fleet manifest.
- `MeridianNpcFleet.Advance` only advances NPC vessels already present in the persisted registry.

Impact:
- NPC station lifecycle code exists, but a fresh server has no NPC fleet traffic to exercise it.
- The station's NPC operations are not demonstrably alive in a production world.

Required next action:
- Define a server-owned, persistent NPC fleet manifest/population and deterministic provisioning policy. Keep population values configurable and do not invent a count without approval.

### F-04 — Player ship registry is not connected to a production ship acquisition/navigation flow
**Severity: HIGH**

Evidence:
- Player ship registration and location updates are internal trusted-system operations.
- `Program.cs` exposes ship read, docking, undocking, service and logistics endpoints, but no ship provisioning/registration endpoint.
- The existing docking API correctly accepts a ship ID and resolves owner/class from the server registry; it cannot work until another trusted gameplay subsystem inserts and updates those records.

Impact:
- The docking endpoints are not independently usable by a normal player account unless an existing shipyard/navigation subsystem calls the internal registry methods.
- The source audit did not find proof of that end-to-end integration.

Required next action:
- Connect the authoritative shipyard/purchase and navigation/location systems to the trusted registry methods. Do not expose client-controlled owner, class, location or operational state.

### F-05 — Current approach/departure is logical tick progression, not physical movement
**Severity: EXPECTED LIMITATION / FINAL INTEGRATION GATE**

Evidence:
- `MeridianNpcOperations.Advance` advances `RESERVED → APPROACHING → DOCKED` and `DEPARTING → DEPARTED` through server world ticks.
- Source comments explicitly state that physical Unity movement and real flight duration are not simulated.

Impact:
- The server can authoritatively record a docking lifecycle, but it does not yet move a visible ship through the station or synchronize a physical flight trajectory.
- This is consistent with the agreed order that Unity is the final stage; it must not be presented as a completed physical station.

Required next action:
- Preserve the current logical server contract. Implement and validate visual/physical client movement only at the final Unity integration stage, without reintroducing physical berth geometry or swept-volume checks.

### F-06 — Read-only EGO overview is present, but natural-language EGO execution is not
**Severity: MEDIUM / PLANNED GAP**

Evidence:
- `GET /characters/{id}/meridian/overview` is authenticated, character-scoped, read-only and assembled from one persisted-state read under one AccountStore lock.
- No natural-language parser, EGO planner, action confirmation flow or Unity EGO UI is present in the reviewed scope.

Impact:
- The endpoint is a sound data contract for the EGO station view, but it is not yet the player's complete natural-language control surface.

Required next action:
- After server bootstrap and live operations are usable, add the EGO intent/planning/execution layer. Keep consequential operations behind explicit player confirmation.

### F-07 — Documentation status is stale relative to the reconciled roadmap and source
**Severity: MEDIUM**

Evidence:
- The reconciled ROADMAP describes the docking core, NPC lifecycle, logistics and EGO overview API as implemented in source, with runtime acceptance pending.
- The Meridian row in `docs/STATUS.md` still says EGO/API integration is pending and describes physical berth fit/swept-volume validation as an outstanding item, despite the approved virtual-berth decision and the newer read-only overview endpoint.
- STATUS also predates the latest Meridian source/documentation commits.

Impact:
- A reader can incorrectly conclude that the EGO API does not exist and that physical berth validation is still required.
- The current project status does not distinguish source implementation from the bootstrap blockers identified in this audit.

Required next action:
- Reconcile the Meridian STATUS row against this audit: source implemented, production bootstrap not implemented, tests not run, runtime not verified, Unity deliberately deferred. Remove obsolete physical-geometry acceptance language.

## What is already sound in the reviewed source

- Virtual berths use stable IDs, canonical ship-class compatibility, operational state and reservation/occupancy state; no physical berth geometry is present.
- Docking request IDs are idempotent; reuse with a different payload is rejected.
- One active station flow per ship is enforced.
- The server checks ship ownership, canonical class, location and operational state before player docking.
- NPC and player ships use the same berth registry.
- Queue promotion selects the oldest queued request that can use a currently free compatible berth, avoiding a blocked heavy-class request preventing an independent compatible class from proceeding.
- Docking state and ship registry are stored together through the AccountStore persistence model.
- Player inspection work orders are bound to the exact ship/docking order; service progression checks ownership, docked state, berth occupancy/operation and vessel operational status.
- Player undocking is blocked while an inspection work order is not `READY_FOR_DEPARTURE`.
- Cargo requests are idempotent and reserve only existing stock; load/unload work orders gate warehouse stock changes.
- The EGO overview scopes ships, service records and shipments to the requested character and is read-only.

These are source-level observations, not proof of runtime correctness.

## Test coverage and verification state

Source tests cover:
- compatible berth reservation, idempotent retries, queueing and promotion;
- rejection of unsupported berth compatibility and protection of a reserved berth;
- NPC docking/departure and restoration of the previous ship location;
- cargo stock reservation, route progression and idempotent retry;
- player inspection progression and undocking block;
- EGO overview content and character isolation;
- ship registry ownership and trusted updates.

**Verification result: NOT RUN in this audit.** Test source exists, but no test execution or build result was available. No CI workflow was started.

## Recommended next implementation order

1. **Station bootstrap/configuration** — approved virtual berth manifest, idempotent initialization and safe save migration.
2. **Warehouse configuration** — server-owned capacity setting, no guessed capacity.
3. **NPC fleet provisioning** — persistent configurable manifest; no guessed population.
4. **Trusted shipyard/navigation integration** — ensure actual player-owned ships enter and update the registry.
5. **Server tests and runtime smoke tests** — restore/build/test, fresh-store startup, restart/reload, two ships competing for one slot, all supported ship classes, queue progression, player inspection/undocking, NPC round trip, cargo in both directions, and EGO ownership isolation.
6. **Only then** proceed to the final Unity integration stage.

## Git and safety

- Audit report only; no server source was changed.
- No PR was created and no branch was merged.
- `main` and `integration/eternal-galaxy-unified-review` were not changed.
- No GitHub Actions workflow was triggered.
- Unity files and the visual prototype branch were not touched.
