# Meridian Authoritative Ship Registry 0.1

**Status:** server-side registry, trusted NPC fleet bootstrap, configurable player shipyard acquisition and logical navigation service implemented in source; validation and Unity movement integration remain pending.

## Purpose

The registry is the server's source of truth for ship identity, ownership, canonical class, broad world location, operational condition and Meridian station-presence state.

A player/EGO docking request supplies only:
- the authenticated character context, resolved from the bearer session by the server;
- the selected ship ID;
- an idempotency request ID.

The client does **not** supply owner ID, ship class, dimensions, station zone, operational condition or location. AccountStore resolves these from persisted server records before calling the docking core.

## Registry record

Each ship record stores:
- immutable ship ID;
- owner account ID and owner character ID;
- canonical class_id from SHIP_CLASS_DIMENSIONS_0_1.json;
- opaque stable location_id and broad location_kind;
- operational status (OPERATIONAL, DAMAGED, DISABLED, DESTROYED);
- station-presence status (NONE, QUEUED, RESERVED, APPROACHING, DOCKED, DEPARTING);
- active docking order ID, if any;
- registration and last-update timestamps.

Location kinds currently accepted by trusted server provisioning/movement code: SPACE, SURFACE, STATION, TRANSIT, STORED. Docking requests to Meridian require SPACE and OPERATIONAL.

The location ID is deliberately opaque. This registry does not invent physical coordinates, route segments or orbit positions. A future authoritative navigation/movement service owns those values.

## Trusted write boundary

- RegisterMeridianShipFromTrustedSystem is an internal server operation. It verifies account/character ownership and class ID, rejects duplicate ship IDs and persists the record.
- UpdateMeridianShipFromTrustedSystem is an internal server operation for trusted shipyard, navigation, repair or recovery systems. It cannot change a ship while a station flow is active.
- No public ship registration, ownership-transfer or location-mutation endpoint is exposed.
- The player docking method accepts a ship ID only and looks up ownership/class/state itself.
- Ship registry and docking state are serialized in the same AccountStore snapshot so each docking transition and the corresponding station-presence update are persisted together.

## Docking lifecycle synchronization

The registry mirrors the authoritative docking-order state:
- QUEUED → QUEUED
- RESERVED → RESERVED
- APPROACHING → APPROACHING
- DOCKED → DOCKED
- DEPARTING → DEPARTING
- DEPARTED or CANCELLED → NONE, with the active order ID cleared.

The docking core remains authoritative for request idempotency and prevention of multiple active flows for one ship. A repeated request ID returns the existing order; a different request ID while an order is active is rejected.

## Explicit limitations

- Player shipyard purchases now register ships directly into this registry through one atomic AccountStore transaction. The purchase consumes a configured offer and debits the existing character Credits balance; no second wallet is introduced. Offer stock/prices are configuration data, with no default offers.
- No public EGO/API route is added in this step.
- No ownership transfer, corporation custody, rental/lease or insurance recovery workflow is implemented.
- Server navigation now plans directed routes from configured edges, persists navigation orders and advances configured world-tick legs. This is logical movement only: no physical Unity ship movement, autopilot, approach corridor execution, orbital ephemeris or dynamic 3D position is implemented.
- Docking keeps the existing logical station-presence state separate from LocationId. Navigation changes LocationId only when a configured route leg completes; the ship is TRANSIT between legs.
- NPC vessels can be provisioned through the trusted server bootstrap manifest and enter the existing persistent NPC traffic/service lifecycle. The bootstrap does not choose a default fleet population.
- Automated tests are added but have not been executed in this environment.

## NPC fleet bootstrap

The server accepts an optional `Meridian:NpcFleet:Vessels` configuration array. Each vessel has a stable GUID, known NPC owner ID, canonical class ID and initial logical location ID. The manifest is preflighted before provisioning; duplicate IDs, unknown owners, unsupported classes and conflicts with existing registry identity fail startup. Reapplying the same manifest after restart is idempotent and does not reset a vessel's runtime mission progress. An empty manifest creates no NPC ships. No fleet count or class quota is assigned by default. See [NPC fleet bootstrap configuration](MERIDIAN_NPC_FLEET_BOOTSTRAP_CONFIGURATION_0_1.md).

## Acceptance tests added

- canonical class registration and unknown-class rejection;
- docking uses the registered class rather than a client-provided class;
- account/character ownership enforcement;
- operational and in-space requirements;
- one active station flow per ship;
- registry/docking state synchronization through docking and departure;
- restart persistence and owner-scoped ship queries;
- trusted location changes blocked while a station flow is active.


## Shipyard acquisition integration 0.1

- `GET /characters/{id}/shipyard/offers` returns the authenticated character's configured offers.
- `POST /characters/{id}/shipyard/purchases` accepts only `RequestId` and `OfferId`. The server validates ownership, price and stock; generates the ship ID; debits the existing character Credits balance; consumes stock; registers the ship at the configured delivery location; and stores an idempotent receipt in one persisted transaction.
- Offer price, canonical class and delivery location are immutable once seeded. Initial stock is applied only when the offer is first created and is not reset by restart. No offer or price is populated by default.
- The implementation reuses the existing per-character New Eden Credits ledger. It does not create a second wallet or exchange-rate model.

## Logical navigation integration 0.1

- `POST /characters/{id}/ships/{shipId}/navigation` requests a destination by location ID; `GET` returns the latest order.
- The server plans a deterministic breadth-first path through configured directed route edges. Reverse travel requires a separately configured reverse edge.
- Each route edge has a configured `TravelTicks` count. The world ticker advances the persisted order; the ship is marked TRANSIT while underway and returns to SPACE only at final arrival.
- Requests are idempotent by request ID and scoped to the authenticated owner/ship. Only one active trip per ship is allowed. Navigation cannot start while the ship is in a station flow or is not operational/in SPACE.
- No route edges or travel tick values are supplied by default. The values count server world-tick invocations, not validated real-world or orbital travel time.
- NPC fleet round trips are not yet executed through this player navigation order service. Unity physical movement, fuel consumption and orbital mechanics remain deferred.
