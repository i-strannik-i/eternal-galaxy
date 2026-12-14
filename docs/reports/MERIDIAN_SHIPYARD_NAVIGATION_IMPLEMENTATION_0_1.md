# Meridian shipyard acquisition and logical navigation 0.1

Date: 2026-12-14

## Scope

Connected player ship acquisition and server-side logical navigation to the authoritative ship registry. Unity remains deferred.

## Implemented

### Shipyard acquisition
- Configurable offers under `Meridian:AcquisitionNavigation:ShipyardOffers`.
- Authenticated offer-list and purchase endpoints.
- Atomic purchase transaction: existing character Credits debit, offer stock decrement, server-generated ship ID, registry insertion and idempotent purchase receipt.
- Persisted stock is not replenished by restart; immutable offer identity/class/price/delivery location conflicts fail startup.
- No default offers, prices or stock values.

### Navigation
- Configurable directed route edges under `Meridian:AcquisitionNavigation:NavigationRoutes`.
- Authenticated request/status endpoints.
- Deterministic breadth-first path resolution and persisted route snapshots.
- Configured world-tick progression; ship is TRANSIT while underway and SPACE at final arrival.
- Owner, operational-state, station-flow and one-active-trip checks.
- Trusted ship location updates are rejected during active navigation.

## Important boundaries

- Purchase reuses the existing per-character New Eden Credits balance; no separate wallet or GC exchange-rate model was added.
- No default shipyard inventory or route/time values were invented. Omitting route configuration preserves the persisted graph; an explicit `ClearNavigationRoutes` flag is required to clear it.
- `TravelTicks` count server world-tick invocations; they are not physical travel times.
- NPC fleet traffic is not yet connected to this player navigation order service.
- No Unity movement, physical orbital simulation, fuel use, autopilot or ship model was implemented.

## Tests

Added `Server.Tests/MeridianAcquisitionNavigationTests.cs` covering purchase persistence/idempotency, stock/funds constraints, ownership, route execution, restart persistence and invalid navigation configuration. Extended the EGO overview integration test to verify navigation state is included without exposing another character's ships.

Tests have not been run. .NET restore/build, HTTP/runtime smoke tests and GitHub Actions were not run. Unity was not touched.

## Git safety

- Branch: `feature/meridian-shipyard-navigation-0-1`
- Base: `feature/meridian-npc-fleet-bootstrap-0-1`
- No PR or merge; no rebase.
- `main` and `integration/eternal-galaxy-unified-review` unchanged.
