# Meridian shipyard and navigation configuration 0.1

Date: 2026-12-14

## Purpose

Connect player ship acquisition and server-authoritative logical navigation to the existing Meridian ship registry. This is not a Unity flight implementation or a full orbital mechanics model.

## Startup section

Configuration root: `Meridian:AcquisitionNavigation`.

### Shipyard offers

Array: `ShipyardOffers`.

Each offer contains:

- `OfferId`: stable unique offer key;
- `ClassId`: canonical ID from the 18-class ship catalog;
- `PriceCredits`: positive price in the existing character Credits ledger;
- `InitialStock`: non-negative stock, applied only when the offer is first created;
- `DeliveryLocationId`: logical location where the purchased ship is registered.

The server creates no default offers. An empty list means no ships are available for purchase. Repeating startup does not replenish sold stock. Persisted offer class, price and delivery location are immutable; a conflicting configuration fails startup rather than silently changing the offer.

The purchase transaction is atomic under the AccountStore lock: it checks ownership, idempotency, stock and funds; debits the existing per-character Credits balance; decrements stock; generates the ship GUID; registers the ship; and saves the purchase receipt. The client supplies only request ID and offer ID, never ship ID, class, owner or location.

The implementation reuses the existing New Eden per-character Credits balance. It does not add a separate wallet, GC conversion or exchange rate.

### Navigation routes

Array: `NavigationRoutes`.

Each route contains:

- `RouteId`: stable unique directed edge ID;
- `FromLocationId`: exact origin location ID;
- `ToLocationId`: exact destination location ID;
- `TravelTicks`: positive number of server world-tick invocations for that edge.

Routes are directed. A reverse edge must be configured separately. No default routes or travel tick values are supplied. An omitted/empty route list preserves the previously persisted graph; set `ClearNavigationRoutes=true` to explicitly clear it. A non-empty configured list replaces the graph for future navigation requests; active orders retain their route snapshots. The route planner uses deterministic breadth-first search, selecting a path with the fewest edges and ordering equal choices by route ID.

A navigation request is accepted only for an operational player-owned ship in SPACE with no active station flow or active trip. The server snapshots the route, sets the ship's location kind to TRANSIT and advances the current edge through the configured number of world-tick invocations. On each completed edge, the authoritative location ID is updated. On final arrival, the ship returns to SPACE. Navigation state and ship registry are persisted together.

`TravelTicks` is a server simulation tick count, not a claim about seconds, physical distance, orbital time or fuel consumption. No fuel or route-risk model is introduced here.

## Authenticated APIs

- `GET /characters/{id}/shipyard/offers`
- `POST /characters/{id}/shipyard/purchases` with `{ "requestId": "<guid>", "offerId": "<configured-offer-id>" }`
- `POST /characters/{id}/ships/{shipId}/navigation` with `{ "requestId": "<guid>", "destinationLocationId": "<location-id>" }`
- `GET /characters/{id}/ships/{shipId}/navigation`

All routes require the existing Bearer account session. Character and ship ownership are resolved server-side. Request IDs are idempotent; reuse with a different payload/owner is rejected. The existing atomic `GET /characters/{id}/meridian/overview` read model now includes the latest navigation order alongside each owned ship's docking and service state.

## Boundaries and pending work

- No default offers, prices, stock, routes or travel times are selected.
- Existing Credits are used; a unified Galactic Credit wallet or cross-system account model is not introduced.
- NPC round-trip traffic still uses its existing lifecycle; NPC ships are not yet routed through this player navigation order service.
- Physical Unity movement, autopilot, orbital position/ephemerides, fuel, collision, station approach and animation remain deferred to the final Unity stage.
- This logical navigation layer does not resolve open scientific/model questions in the Helios star-system documentation.

## Verification

Automated tests were added for purchase atomicity/idempotency, stock and funds checks, ownership, route resolution, active-trip constraints and restart persistence. The .NET build/tests and runtime startup were not run in this environment.
