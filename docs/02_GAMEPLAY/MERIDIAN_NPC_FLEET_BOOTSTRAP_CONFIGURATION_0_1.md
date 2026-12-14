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

## Player shipyard/navigation integration status

The authoritative player ship registry exposes trusted internal registration and location-update seams. The repository does not yet contain a complete player shipyard purchase/inventory workflow or an authoritative navigation service. This change does not invent either subsystem and does not claim that they are connected. The future integration must call the trusted registry operations from those server-owned systems; clients must continue to submit only ship IDs for docking and must not be allowed to self-assign ship class, ownership or location.

## Verification

Automated tests were added for empty configuration, idempotent startup/restart, preservation of existing mission state, duplicate GUID rejection, conflicting identity rejection, unknown NPC owners and invalid ship classes.

The .NET build/tests and runtime startup were not run in this environment. No GitHub Actions workflow or Unity validation was started.
