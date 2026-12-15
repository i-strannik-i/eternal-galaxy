# Meridian NPC fleet bootstrap configuration 0.1

Date: 2026-12-14

## Purpose

This adds a startup-owned configuration path for seeding explicitly approved NPC vessels into the existing authoritative Meridian ship registry. It does not choose a default fleet population.

## Configuration

Use the ASP.NET Core configuration section `Meridian:NpcFleet:Vessels`. Each array entry contains:

- `ShipId`: stable, explicitly supplied GUID;
- `OwnerNpcId`: an existing registered New Eden or Meridian NPC identity;
- `ClassId`: canonical ID from the 18-class ship catalog;
- `LocationId`: opaque initial logical location identifier, normally the approved Helios orbital location for a vessel intended to approach Meridian.

Environment-variable example keys:

- `Meridian__NpcFleet__Vessels__0__ShipId`
- `Meridian__NpcFleet__Vessels__0__OwnerNpcId`
- `Meridian__NpcFleet__Vessels__0__ClassId`
- `Meridian__NpcFleet__Vessels__0__LocationId`

The numeric index is only an ASP.NET configuration array index. It does not prescribe fleet size.

## Startup and persistence

- An omitted or empty vessel list is a no-op; no NPC ships are created.
- The complete manifest is validated before provisioning begins.
- Existing registry identities are preflighted before the first write.
- Repeating the same manifest is idempotent. Existing NPC mission progress is not reset.
- Reusing an existing ship GUID with a different owner, class or mission is a startup error.
- Provisioning uses the existing trusted AccountStore NPC registration method. The created vessel receives the existing `ROUND_TRIP` mission and joins the shared NPC docking/service lifecycle.
- There is no public client endpoint for NPC ship creation or mutation.

## Values deliberately not supplied

No default fleet count, ship-class mix, arrival schedule, NPC-owned ship names, berth count, warehouse capacity, service duration or travel duration is assigned. These values require approved game configuration.

The station's 1,000-ship ceiling remains a logical maximum for all simultaneous station occupants; it is not an NPC fleet target.

## Subsequent player shipyard/navigation integration

A later server branch, `feature/meridian-shipyard-navigation-0-1`, now connects player acquisition and logical navigation to the registry. See [MERIDIAN_SHIPYARD_AND_NAVIGATION_0_1.md](MERIDIAN_SHIPYARD_AND_NAVIGATION_0_1.md). Shipyard offers and directed route edges remain unconfigured by default; no prices, stock or travel tick values are invented. The NPC bootstrap described in this document remains separate: configured NPC vessels use the existing NPC round-trip lifecycle and have not yet been routed through the player navigation service.

## Verification

Automated tests were added for empty configuration, idempotent startup/restart, preservation of existing mission state, duplicate GUID rejection, conflicting identity rejection, unknown NPC owners and invalid ship classes.

The .NET build/tests and runtime startup were not run in this environment. No GitHub Actions workflow or Unity validation was started.
