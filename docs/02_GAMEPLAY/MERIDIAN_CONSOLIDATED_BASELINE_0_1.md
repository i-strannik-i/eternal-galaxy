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

These are source-level implementation claims, not verified runtime behavior. The .NET SDK was unavailable in the prior working environment; automated tests/build have not been executed. No successful test result is claimed. No GitHub Actions run was triggered.

## 5. Ship specifications

The 18-class L×W×H dimensions in `docs/02_GAMEPLAY/SHIP_CLASS_DIMENSIONS_0_1.md` and its JSON companion are provisional baseline specifications assigned for future modeling. They are not measurements of existing ship assets. Because berths are virtual, these dimensions are not used by docking-slot allocation or geometric compatibility validation.

## 6. Visual model status

The separate branch `prototype/meridian-station-visual-blockout-0-1` contains a source-level Unity placeholder torus/blockout with four conceptual sectors, a central core and visual structural links/hall markers. It is not a finished station model, not an engineering model and does not prove ship fit or 1,000-ship capacity.

The visual prototype is on a divergent branch and is not included in the server feature branch. Unity compilation, scene opening, Play Mode, rendered inspection and Android/Windows builds have not been performed. Per the user's instruction, **Unity validation and visual integration are the final stage**, after server-side work is complete.

## 7. Remaining work and gates

1. Continue server-side station behavior and authoritative service contracts without adding physical berth geometry.
   - EGO station overview read endpoint is now implemented in source; client wiring remains deferred.
2. Define only the missing gameplay rules needed by the next server slice; do not invent capacities, prices, durations or NPC populations.
3. Execute .NET build and automated tests when a suitable local environment is available; until then mark validation pending.
4. Complete server-side station/EGO/logistics scope and acceptance planning.
5. Only then return to the separate visual branch, reconcile it against this baseline and perform Unity validation as the final stage.

## 8. Branch and integration safety

This documentation update is isolated on `docs/meridian-consolidated-baseline-0-1`. It does not merge or rebase the server or visual branches, create a PR, alter `main`/ `integration`, or run CI. The server feature branch remains the working implementation line; the visual prototype remains separate pending final-stage reconciliation.


## 9. Server acquisition and navigation addendum — 2026-12-14

The latest server feature branch is `feature/meridian-shipyard-navigation-0-1`, based on `feature/meridian-npc-fleet-bootstrap-0-1`.

- Player shipyard offers and purchases are now connected to the authoritative registry. A purchase atomically debits the existing character Credits balance, consumes configured stock, creates a server-generated ship ID and registers the vessel. No default offer, price or stock is populated.
- Player navigation is now a server-authoritative logical route service. It plans directed routes from configured edges, persists navigation orders and advances each route leg by configured server world-tick counts. No default route or travel tick value is populated.
- These are not physical Unity flight, orbital ephemerides, fuel use or 3D navigation. NPC round trips have not yet been routed through the player navigation service.
- Automated test source exists, but build/tests/runtime remain unverified. Unity remains the final integration stage.
- Configuration and API details: [MERIDIAN_SHIPYARD_AND_NAVIGATION_0_1.md](MERIDIAN_SHIPYARD_AND_NAVIGATION_0_1.md).
