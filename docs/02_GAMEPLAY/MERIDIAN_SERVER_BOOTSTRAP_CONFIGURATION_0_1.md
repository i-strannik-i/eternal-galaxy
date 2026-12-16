# Meridian server bootstrap configuration 0.1

Date: 2026-12-14

## Purpose

The server now has a startup-owned configuration path for Meridian virtual berths and the ORE warehouse capacity. This is a configuration mechanism, not a preselected station layout. No slot count, berth distribution or warehouse capacity is invented by the code.

## Configuration section

The ASP.NET Core configuration section is `Meridian`.

### Virtual berth manifest

Each entry under `Meridian:Berths` defines:
- `Id`: stable logical berth ID (letters, digits, hyphens and underscores; unique);
- `Zone`: one of `SMALL_MEDIUM`, `LARGE`, `HEAVY`, `CARGO_INDUSTRIAL`;
- `AcceptedShipClasses`: one or more canonical class IDs from the existing 18-class catalog;
- `Operational`: initial operational state for a newly created slot.

The server validates that each class belongs to the configured zone. Berths remain virtual slots; no dimensions, docking geometry, physical entrances, maneuvering volumes or swept-volume checks are introduced.

Configuration can be supplied through normal ASP.NET Core providers, including environment variables:
- `Meridian__Berths__0__Id`
- `Meridian__Berths__0__Zone`
- `Meridian__Berths__0__AcceptedShipClasses__0`
- `Meridian__Berths__0__Operational`

The numeric array indexes above are configuration key indexes only. They do not prescribe how many slots the station must have.

### ORE warehouse

`Meridian:Warehouse:OreCapacity` is optional. When supplied, it must be a positive integer and cannot be lower than the amount already stored. It can be supplied through `Meridian__Warehouse__OreCapacity`.

No default capacity is assigned. If omitted, the current persisted capacity is preserved; on a fresh store it remains unset and legacy ORE cargo waits safely for configuration. This option is specifically the legacy ORE capacity; it does not define a complete typed-item warehouse-volume catalog or capacity limits for every PU/GU/EA cargo ItemId. Those require the separate typed warehouse catalog gate and must not be inferred from this field.

## Startup and persistence behavior

- Configuration is validated before it is applied.
- An empty `Meridian` section is a no-op: no berth slots and no warehouse capacity are created.
- The berth manifest fingerprint and bootstrap schema version are persisted with the existing AccountStore data.
- Repeating startup with the same manifest is idempotent.
- Runtime out-of-service state is not reset when the manifest is unchanged.
- Manifest updates are additive/update-only. IDs omitted from a later manifest are not automatically deleted.
- A berth definition cannot be changed while that berth has a reservation or occupied ship; startup fails with a clear error rather than risking live station state.
- A configured warehouse capacity cannot be reduced below current inventory.
- Existing docking orders, reservations, ships, cargo and service work orders remain in the same persisted store.

## Explicitly not configured by this change

The user-approved station-wide logical ceiling remains up to 1,000 simultaneous ships. It is not a berth count. No exact berth count, per-zone allocation, warehouse capacity or NPC fleet population has been approved. Therefore this implementation deliberately does not seed a made-up berth manifest, warehouse value or NPC population.

The NPC fleet manifest/provisioning and the connection from shipyard/navigation to the trusted player ship registry are not part of this change. Natural-language EGO execution and Unity integration remain later work; Unity remains the final stage.

## Verification

Added automated test source for:
- empty configuration creating no default slots or capacity;
- manifest and warehouse configuration persistence across restart;
- idempotent startup preserving out-of-service state;
- additive manifest expansion;
- refusing to change a reserved berth;
- rejecting invalid zones and warehouse capacity.

The .NET build and tests were not run in this environment. Runtime startup with external environment configuration was not exercised. No CI workflow was triggered.
