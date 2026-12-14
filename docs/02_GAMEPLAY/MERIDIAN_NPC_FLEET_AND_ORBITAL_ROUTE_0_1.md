# MERIDIAN NPC FLEET & PHYSICAL ORBITAL ROUTE 0.1

**Status:** SERVER SOURCE IMPLEMENTED IN PART / RUNTIME VALIDATION PENDING — NPC fleet lifecycle and station inspection/clearance exist in source; Unity movement remains deferred.  
**Date:** 13 December 2026  
**Base:** `feature/meridian-npc-orbital-logistics-0-1` at `1876183e50f73992eecca34129991ec7892aa352`.

## 1. Scope

This slice prepares the next implementation stage: NPC-owned vessels must use the same authoritative Meridian docking/berth system as player ships, and Unity must render/execute the physical orbital approach and departure rather than instantly changing only server-side logical state.

The planetary connection remains part of the same transport chain:

`New Eden workshop warehouse → regional air-logistics node → main spaceport → orbital cargo terminal → Meridian cargo terminal`.

The existing ORE stock ledger and persistent shipment workflow remain authoritative. This document does not create a second inventory or replace that route.

## 2. Existing implementation verified in source

- `Server/MeridianDocking.cs` owns compatible-berth assignment, queueing, reservations, docking/departure state transitions and the logical 1,000 active-ship ceiling.
- `Server/MeridianShipRegistryState` currently records player-owned vessels with account/character ownership, canonical class, broad location, operational condition and station-presence state.
- `Server/MeridianOperations.cs` advances player docking requests under stable NPC dispatcher and dock-operator role IDs. It does not own NPC vessels.
- `Server/AccountStore.AdvanceWorld` runs the deterministic server world tick and persists changed state.
- `Assets/Scripts/PlanetStart.Orbit.cs` contains the current local Unity orbital reference points:
  - New Eden body: `(117, -130, 393)`; approach reference: `(70, 5, 392)`.
  - Meridian station reference: `(0, 9, 305)`; docking approach point: `(0, 9, 281)`.
  - Freight buoy M-02: `(55, 11, 236)`.
  - Existing orbit gates: `(0,0,54)`, `(13,6,116)`, `(1,11,179)`.
- The current Meridian Unity object is assembled from primitive geometry. Its visual presence does not establish a validated internal access aperture, collision corridor, berth geometry or physical ship clearance.
- The current cargo route's regional air hub, main spaceport and orbital cargo terminal are logical server nodes; their physical Unity locations are not established by this document.

## 3. NPC fleet ownership model required

NPC vessels must not be represented as player-owned ships with fabricated player accounts or character IDs.

The next server implementation must introduce an explicit ownership discriminator:
- `PLAYER`: account and character ownership are mandatory and checked by authenticated EGO endpoints.
- `NPC`: stable NPC owner/organization ID is mandatory; account and character ownership are absent.

NPC vessel registration and state mutation remain trusted server operations. No public client endpoint may register an NPC vessel, change its owner, class, location or operational state.

Each NPC vessel record must contain:
- stable ship ID;
- owner kind and stable NPC owner ID;
- canonical ship class ID from the existing 18-class catalogue;
- broad location kind and stable location ID;
- operational condition;
- current mission/traffic intent;
- active docking order ID and station-presence state;
- last transition time and persistence metadata.

Do not invent a fleet size or a class allocation. The existing `NPC-HELIOS-ORBITAL-FREIGHT-01` role is a logical NPC role, not proof that a physical carrier vessel has already been provisioned. The first active NPC vessels must be created through an explicit trusted provisioning/configuration step using an approved class and mission.

## 4. Autonomous NPC vessel lifecycle

The intended authoritative state flow is:

1. NPC traffic scheduler selects an eligible NPC vessel and mission.
2. Navigation service verifies its current location, operational state and valid route.
3. Vessel receives a station-arrival intent and requests a berth through the same Meridian docking core.
4. Meridian traffic dispatcher assigns a compatible free berth or leaves the vessel queued.
5. The Unity movement controller follows server-issued route/approach targets; client-side visuals do not grant docking authority.
6. Server confirms arrival/alignment and commits `DOCKED` only after the physical movement controller reports the validated docking condition.
7. Dock operator and station service roles execute the configured service/cargo workflow.
8. Scheduler requests departure; berth remains occupied until server confirms departure clearance and physical exit.
9. Server commits `DEPARTED`, releases the berth and updates the vessel's authoritative location.

Retries must be idempotent. One ship cannot hold two active station orders. Busy, reserved, unavailable or incompatible berths cannot be double-assigned. NPC and player traffic share the same berth inventory and station-wide logical capacity limit.

A service duration, traffic rate, fleet population or route time must be configuration data, not a hard-coded invented constant. If no approved value exists, the service remains explicitly unconfigured.

## 5. Physical Unity orbital route

The first physical movement scope should be the existing local orbital scene, not a new astronomical model.

Use the current `OrbitalDestinations`, approach references, `DockPoint`, `FreightPoint` and orbit gates as source data. Do not recalculate or silently replace these positions. They are local Unity scene coordinates, not physical orbital elements or real-world distances.

Required Unity route stages:
- spawn/restore vessel at its authoritative current location;
- navigate to a validated station holding/approach point;
- follow a controlled approach corridor to the station's actual internal entry interface;
- align with the assigned internal berth;
- confirm docking to the server;
- reverse the sequence for departure and restore the vessel to its approved destination.

The existing `DockPoint` may be used as an approach reference only. It must not be treated as a proven physical entrance or berth until the station geometry audit identifies the actual aperture and internal berth target.

The route controller must:
- consume server-approved route/order/berth data;
- use ship-class hull envelopes from `SHIP_CLASS_DIMENSIONS_0_1.json`;
- enforce speed, braking, turning and clearance limits from validated movement profiles;
- stop safely on lost authorization, lost server connection, obstacle/clearance failure or berth reservation loss;
- never mark a vessel docked solely because a client timer elapsed;
- interpolate visual motion without allowing client state to override server authority.

No ship models currently exist. A temporary proxy may be used only as a clearly labeled test representation and must use the canonical class envelope; it is not a final ship model.

## 6. Planetary route integration

The current planet-to-Meridian ORE route remains the material-accounting source of truth. The next physical integration must map logical hand-offs to real transport actors and terminals only after their Unity objects and positions are defined.

Do not invent:
- the regional air hub's geographic position;
- the main spaceport's physical coordinates;
- orbital terminal coordinates;
- flight durations, schedules, fuel use or carrier capacities;
- cargo container dimensions or station warehouse capacity.

The physical route must preserve the existing reservation/deduction/delivery rules and must not create resources when a transport visual is spawned.

## 7. Acceptance gates

### Server
- NPC-owned ship registration rejects missing/invalid NPC identity and duplicate ship IDs.
- Player EGO APIs cannot query, mutate or command NPC-owned vessels as if they were player property.
- NPC vessels request and release berths through the shared docking core.
- NPC and player vessels compete for the same compatible berths and station capacity.
- Queueing, retries, persistence/restart and dispatcher assignment are covered by automated tests.
- A service cannot begin before docking is committed; departure cannot release a berth before clearance.

### Unity
- Scene opens and compiles in the pinned project version.
- Orbital route is visualized and physically traversed by a proxy hull.
- Class-envelope clearance and collision checks are validated for the configured test class.
- Server state and Unity transform remain synchronized through approach, dock and departure.
- Interrupted movement safely recovers without duplicate reservations or ghost occupancy.

### Planet ↔ orbit
- A real transport actor links the existing planetary cargo ledger to a configured physical terminal chain.
- Inventory conservation is verified end to end.
- Logical placeholders are not reported as physically built terminals.

## 8. Explicit non-claims

At this foundation stage:
- no production NPC fleet population is configured; the trusted startup manifest can provision explicitly configured NPC vessels, but no default fleet size or class mix is selected;
- autonomous NPC docking/undocking is implemented as logical server state transitions, not yet validated in a running server;
- no Unity autopilot or physical orbital corridor has been implemented;
- no internal station entrance/berth has passed geometric clearance validation;
- no regional air hub, main spaceport or orbital cargo terminal has been physically placed;
- no fleet population, per-class fleet quotas, route times, fuel rates or cargo capacities are approved;
- the station's 1,000-ship value remains a logical upper bound, not proven physical capacity.

**Completed server slices:** NPC ownership, trusted NPC-vessel provisioning and autonomous logical request/service/departure scheduling are implemented. Player shipyard acquisition and a configurable server-side logical navigation service are also connected to the authoritative registry. **Next server integration slice:** route NPC round-trip missions through the same configured navigation graph. After server validation, Unity remains the final integration stage for physical ship movement and station approach.


## 9. Server implementation progress 0.1

The following server source changes now implement the first NPC-fleet slice:
- `MeridianShipRecord` has an explicit `OwnerKind` discriminator (`PLAYER` / `NPC`), NPC owner ID and persistent mission fields. Existing player records retain the `PLAYER` default when deserialized from older store files.
- Docking orders persist owner kind and NPC owner identity. Idempotency checks include owner identity.
- `AccountStore.ProvisionMeridianNpcVesselFromTrustedSystem` provisions a trusted NPC-owned vessel only for a known NPC identity, canonical ship class and supported `ROUND_TRIP` mission. It does not expose a public client provisioning endpoint.
- `MeridianNpcFleet.Advance` creates an NPC docking request through the same `MeridianDocking.Request` and shared berth inventory used by players. It advances the mission through arrival, docking, a service hand-off boundary, departure and completion.
- The existing station world tick advances the NPC fleet after the shared docking operation tick. NPC vessel location is persisted at Meridian and restored to its previous space location after departure.
- Player-owned ship list/get/docking/undocking methods explicitly require `OwnerKind == PLAYER`; NPC vessels cannot be treated as player property through EGO endpoints.
- Four automated tests were added for NPC round-trip, player ownership isolation, shared berth contention and trusted provisioning persistence.

**Important limitation:** `SERVICE_HANDOFF` is a scheduling boundary only. It does not repair, refuel, transfer cargo or execute security checks. The lifecycle is logical server state; it does not move Unity transforms or prove physical approach/entry/berth clearance. Tests and compilation have not been run.

## 10. Validation gate

Before adding physical Unity movement, run the server build and test suite in a supported .NET environment and correct any failures. Then inspect the station blockout and define a real controlled entry aperture, approach corridor and internal berth target. The current `DockPoint` remains only a local scene reference, not a validated physical entrance. A Unity proxy hull can then be driven using the canonical class envelope and server-issued docking order, with the server retaining final authority over the docked state.


## 11. Station service workflow 0.2 — server source

NPC-owned ships no longer leave the station immediately after a generic service hand-off. On confirmed logical docking, the fleet scheduler creates one persistent service work order bound to the exact docking order. The workflow is:

`QUEUED → TECHNICAL_INSPECTION → SECURITY_CLEARANCE → READY_FOR_DEPARTURE`.

- `NPC-MERIDIAN-TECH-01` owns the technical inspection stage.
- `NPC-MERIDIAN-SECURITY-01` owns departure clearance.
- Each world tick checks that the vessel is still NPC-owned by the recorded owner, the docking order is still DOCKED, the exact berth remains occupied by that order and operational, and the vessel remains OPERATIONAL.
- A failed check blocks the service work order and NPC mission. The berth remains occupied; there is no automatic unsafe release.
- The service work order, assigned NPC role IDs and state are stored in AccountStore and survive restart.
- Fleet departure is requested only after READY_FOR_DEPARTURE.

This first service implementation is deliberately narrow: it provides operational inspection and departure clearance. It does not claim repair, refuelling, cargo loading/unloading, insurance, or a full law-enforcement simulation. No service rate, duration, fuel quantity, repair cost or cargo capacity was invented. The current transitions are deterministic world-tick stages, not measured physical work times.

## 12. Unity-last sequencing

All server-side lifecycle, ownership, station dispatch, inspection/clearance, persistence, EGO-facing command/API contracts and planetary cargo accounting should be completed and reviewed before Unity route execution. Unity is the final integration stage: validate the actual station entry geometry, create a proxy hull from the canonical class envelope, traverse approach/entry/berth/departure, and reconcile transforms with server-authoritative docking state. No Unity work is started in this server slice.


## 13. Player EGO inspection service contract 0.3

The same station inspection and departure-clearance service is available to player-owned ships through authenticated EGO-facing server endpoints:

- `POST /characters/{id}/ships/{shipId}/services/inspection` with `{ "requestId": "<guid>" }` creates or idempotently returns a service work order.
- `GET /characters/{id}/ships/{shipId}/services` returns only service records belonging to that authenticated character and ship.
- A request is accepted only when the ship belongs to the authenticated character and its authoritative docking order is already DOCKED.
- The technical service NPC and security NPC progress the work order through technical inspection and departure clearance. Reusing the same request ID with the same owner/ship returns the existing order; conflicting reuse is rejected.
- On READY_FOR_DEPARTURE, the player's ship remains docked. EGO/player must issue the separate undocking request; the service system does not autonomously depart a player vessel.
- NPC and player vessels therefore share the same service roles and work-order state machine, while player data visibility remains ownership-filtered.

This is a narrow inspection workflow, not a repair/fuel/cargo marketplace. Natural-language intent parsing, EGO presentation and Unity interaction remain part of the final client integration stage.


## 14. Meridian cargo dispatcher work orders 0.4

The existing ORE ledger now uses persistent station cargo work orders instead of crediting/debiting station stock merely because a route reaches its terminal:

- **Planet → Meridian:** the existing New Eden workshop stock is reserved at request time. The logical route advances to the Meridian cargo terminal. If the station warehouse has no configured/available capacity, the shipment remains ARRIVED_AWAITING_STATION_CAPACITY. Once capacity is available, the cargo dispatcher creates an UNLOAD work order. Only completion credits the station warehouse.
- **Meridian → planet:** station ORE is reserved/deducted at request time. A LOAD work order assigned to the station cargo dispatcher must complete before the route starts. At the New Eden workshop, delivery is credited only if the existing workshop warehouse has capacity.
- Cargo work orders are persistent and bound to shipment ID and character ID. Their dispatcher is NPC-MERIDIAN-CARGO-01. The player's logistics snapshot includes only work orders for shipments belonging to that character.
- Work-order state is QUEUED → IN_PROGRESS → COMPLETED. If station capacity changes before unload completion, the work order is blocked for capacity and the shipment returns to the capacity-wait state; it can be scheduled again when capacity is configured.
- The world tick advances only work orders that existed at the beginning of that tick, so a newly created work order cannot complete immediately.

This is an authoritative logical cargo-handling workflow, not a physical cargo animation or NPC carrier flight. No physical carrier class, payload capacity, container dimensions, route duration, fuel cost or terminal coordinates are assumed. The existing warehouse stock remains conserved; no cargo is generated by dispatch or presentation.


## 15. Server shipyard and logical navigation integration 0.1

The player ship registry is now connected to a configurable shipyard purchase path and a server-authoritative logical navigation service.

- Shipyard offer configuration is under `Meridian:AcquisitionNavigation:ShipyardOffers`. A purchase consumes configured stock and the existing character Credits balance, generates a server-side ship ID and registers the vessel atomically. No offer, price or stock is populated by default.
- Navigation routes are directed edges under `Meridian:AcquisitionNavigation:NavigationRoutes`. A request resolves a deterministic path and persists it. Each edge advances by its configured number of server world-tick invocations; the ship location changes only on authoritative leg completion.
- These services are server-side logical systems. They do not claim physical flight, orbital ephemerides, fuel use, Unity transforms or NPC fleet route integration.
- The detailed contract and configuration rules are in [MERIDIAN_SHIPYARD_AND_NAVIGATION_0_1.md](MERIDIAN_SHIPYARD_AND_NAVIGATION_0_1.md).
