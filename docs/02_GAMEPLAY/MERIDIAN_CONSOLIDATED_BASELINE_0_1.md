# Meridian — consolidated approved baseline 0.1

Date: 2026-12-13  
Status: DESIGN BASELINE; server acquisition/navigation addendum dated 2026-12-14; NOT A RUNTIME ACCEPTANCE.

This document is the current concise source of truth for the Meridian station scope. It reconciles the station foundation, server implementation notes, current roadmap and the user's latest decisions. Older sections remain historical evidence and must not override this baseline.

## 1. Approved station concept

- Meridian is a stationary toroidal megastation.
- All ship classes, including KBT, carriers and dreadnoughts, are housed **inside** the station. No external docking platforms or docking arms.
- Four functional internal areas remain the approved conceptual grouping: small/medium ships; large ships; heavy ships; cargo/industrial.
- The large and heavy areas are adjacent but operationally independent.
- A central command core and multiple independent structural links are part of the concept.
- NPC personnel operate the station. Their work must be functional, not decorative.
- The station-wide logical ceiling is **up to 1,000 ships simultaneously**. This is a maximum target, not a required population and not a physically demonstrated capacity.
- Players do not walk out of their ships. Ship switching and station interaction are mediated by EGO.

## 2. Docking model — latest decision

**Berths are virtual logical slots.** They are not physical geometry.

A berth record needs a stable ID, accepted ship class IDs, operational availability, reservation/occupancy state and the owning docking order. The server:
- accepts an idempotent docking request;
- queues it if no compatible slot is available;
- reserves one free compatible slot through the NPC dispatcher;
- prevents a busy, reserved or out-of-service slot from being assigned again;
- releases the slot after completed departure or valid cancellation;
- persists station state.

Do not add physical berth dimensions, approach envelopes, swept volumes, aperture clearance, hangar geometry checks or physical class-fit calculations to this virtual-slot system. Do not invent berth counts or per-class quotas.

## 3. EGO and NPC responsibility

The player expresses an intent through EGO. EGO requests and monitors operations. Server systems and NPC station roles perform the authoritative work. EGO must not fabricate availability, inventory, credits or completed operations.

NPC roles already represented in server source include traffic dispatch, dock operations, cargo dispatch, orbital freight, technical service and security. Player and NPC vessels use the shared authoritative docking inventory; player-facing APIs remain ownership-scoped.

## 4. Current server-source implementation

The successive server branches `feature/meridian-npc-fleet-lifecycle-0-1`, `feature/meridian-bootstrap-config-0-1`, `feature/meridian-npc-fleet-bootstrap-0-1` and `feature/meridian-shipyard-navigation-0-1` contain source for:
- authoritative ship registry and canonical 18-class catalog;
- virtual berth slots, reservations, queues and docking/departure lifecycle;
- a station-wide logical ceiling of 1,000 active ships;
- persistent NPC vessel provisioning and autonomous logical arrival/service/departure lifecycle;
- NPC technical inspection and security departure clearance;
- authenticated EGO docking, undocking and inspection endpoints;
- persistent ORE cargo dispatch between the existing New Eden workshop/orbital logistics nodes and Meridian;
- an authenticated, atomic EGO station overview endpoint combining the character's ships, active docking orders, inspection work orders and cargo logistics snapshot.

Server-side source and local Release tests were verified on feature/ship-production-blueprint-market-0-1 at fcbbf89: targeted Meridian/Resource Ledger/Ship Production 130/130; full Server.Tests 187/187; Release build 0 warnings and 0 errors. These results are recorded in Issue #50 and were not rerun during the full audit. They do not prove live-host configuration or physical Unity behavior. No GitHub Actions run was triggered.

## 5. Ship specifications

The 18-class L×W×H dimensions in `docs/02_GAMEPLAY/SHIP_CLASS_DIMENSIONS_0_1.md` and its JSON companion are provisional baseline specifications assigned for future modeling. They are not measurements of existing ship assets. Because berths are virtual, these dimensions are not used by docking-slot allocation or geometric compatibility validation.

## 6. Visual model status

The separate branch `prototype/meridian-station-visual-blockout-0-1` contains a source-level Unity placeholder torus/blockout with four conceptual sectors, a central core and visual structural links/hall markers. It is not a finished station model, not an engineering model and does not prove ship fit or 1,000-ship capacity.

The visual prototype is on a divergent branch and is not included in the server feature branch. Unity compilation, scene opening, Play Mode, rendered inspection and Android/Windows builds have not been performed. Per the user's instruction, **Unity validation and visual integration are the final stage**, after server-side work is complete.

## 7. Remaining work and gates

1. The server-side docking/NPC/EGO/navigation contracts are implemented in source; do not redesign them or add physical berth geometry.
   - EGO station overview read endpoint is implemented in source; client wiring remains deferred.
2. Define only the missing gameplay rules needed for the production manifest; do not invent capacities, prices, durations or NPC populations.
3. Release build and automated tests are already reported at SHA fcbbf89 (130/130 targeted, 187/187 full). Rerun only if server source changes; fresh-host/live configuration acceptance remains pending.
4. Define the approved Meridian orbital placement (currently open in HELIOS_SYSTEM.md), then fill only approved production configuration for virtual berth IDs/classes/zones, warehouse capacity, NPC fleet and navigation route edges; empty configuration must continue to create no slots or capacity.
5. Run fresh-host startup/docking/restart/LOAD/UNLOAD/EGO overview acceptance with the real configuration.
6. After the working Helios/Meridian layer, resume New Eden typed geology/industry (Issue #51), build the first Kern locally, then enable its real cargo trip to Meridian.
7. Unity is the final integration stage after server-side Helios/Triad, Meridian, New Eden production and typed cargo are accepted: reconcile the separate visual blockout, finish the station/ship visuals and physical movement, then validate Android/Windows. Virtual berths remain logical.

## 8. Branch and integration safety

This documentation update is isolated on `docs/meridian-consolidated-baseline-0-1`. It does not merge or rebase the server or visual branches, create a PR, alter `main`/ `integration`, or run CI. The server feature branch remains the working implementation line; the visual prototype remains separate pending final-stage reconciliation.


## 9. Server acquisition and navigation addendum — 2026-12-14

The latest audited server line is `feature/ship-production-blueprint-market-0-1` at `fcbbf89dd9c2ecdd1cfee0d858e66948e1c156e8`; it contains the earlier Meridian docking/NPC/shipyard/navigation work.

- Player shipyard offers and purchases are now connected to the authoritative registry. A purchase atomically debits the existing character Credits balance, consumes configured stock, creates a server-generated ship ID and registers the vessel. No default offer, price or stock is populated.
- Player navigation is now a server-authoritative logical route service. It plans directed routes from configured edges, persists navigation orders and advances each route leg by configured server world-tick counts. No default route or travel tick value is populated.
- These are not physical Unity flight, orbital ephemerides, fuel use or 3D navigation. NPC round trips have not yet been routed through the player navigation service.
- Release build and local tests were reported at fcbbf89: 130/130 targeted and 187/187 full Server.Tests. No live server with a populated production manifest has been accepted. Unity remains a separate final integration stage.
- Configuration and API details: [MERIDIAN_SHIPYARD_AND_NAVIGATION_0_1.md](MERIDIAN_SHIPYARD_AND_NAVIGATION_0_1.md).


## 10. Audit reconciliation — 2026-12-14

The previous statements that build/tests had not been executed are historical and are superseded by the Issue #50 Release results above. An empty configuration does not preallocate physical or logical berth records; the docking service now creates one virtual berth per active docking order, up to the station-wide ceiling of 1,000 ships. The station can accept all 18 canonical ship classes without class quotas or physical-fit simulation. Warehouse capacity remains unset, so cargo storage/transfer is not yet live-accepted. The separate visual blockout is not a finished Unity station. EG-022 remains the execution dependency: validate Helios/Triad, complete Meridian server acceptance, then New Eden typed production and local Kern manufacture.


## 11. Orbital position and operational virtual docking — 2026-12-14

- Canonical orbit: geosynchronous circular prograde orbit over the Elysium equator; radius 47,475.9766 km from the planet centre; altitude 40,786.4266 km; period 26.6667 h. The orbit follows the planet's 18° axial tilt. This is derived from the approved v4 planet mass, radius and rotation.
- Meridian has zero gravitational mass. It is represented as a kinematic station attached to Elysium's ephemeris and is excluded from all massive-body calculations.
- Four functional zones: `SMALL_MEDIUM`, `LARGE`, `HEAVY`, `CARGO_INDUSTRIAL`. All 18 ship classes have one canonical zone mapping. Transporters, miners and industrial hulls use `CARGO_INDUSTRIAL`.
- Berths are logical virtual slots. If no compatible configured slot is free, the docking service allocates a temporary virtual slot for the active docking order. The slot is released on cancellation/departure. The global cap remains 1,000 simultaneous ships. There is no physical berth-fit or hull-dimension simulation and no per-class capacity quota.
- Named configured berths remain optional overrides; an empty manifest no longer prevents docking.
- Warehouse capacity, typed cargo volume metadata, NPC fleet stock and route-edge travel durations remain unconfigured. Therefore docking is the first operational station layer, not yet complete cargo-logistics acceptance.
- Server source changes and tests are in branch `implementation/helios-meridian-working-system-0-1`; .NET build/test and fresh-server acceptance are pending.