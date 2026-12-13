# Meridian Authoritative Ship Registry 0.1

**Status:** server-side registry foundation implemented; integration with a real shipyard/inventory provisioning service and public EGO API remains pending.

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

- The repository does not yet contain a complete player shipyard/inventory provisioning workflow. The new trusted registration method is the integration seam, not a player-facing ship creation feature.
- No public EGO/API route is added in this step.
- No ownership transfer, corporation custody, rental/lease or insurance recovery workflow is implemented.
- No physical ship movement, autopilot, approach corridor execution or dynamic orbital position is implemented.
- LocationId is not rewritten during docking because the navigation service has not yet been integrated; StationPresence separately records station occupancy.
- NPC ship provisioning/traffic is not implemented here.
- Automated tests are added but have not been executed in this environment.

## Acceptance tests added

- canonical class registration and unknown-class rejection;
- docking uses the registered class rather than a client-provided class;
- account/character ownership enforcement;
- operational and in-space requirements;
- one active station flow per ship;
- registry/docking state synchronization through docking and departure;
- restart persistence and owner-scoped ship queries;
- trusted location changes blocked while a station flow is active.
