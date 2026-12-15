# Meridian NPC fleet bootstrap implementation 0.1

Date: 2026-12-14

## Scope

Implemented a safe, optional startup manifest for provisioning explicitly configured NPC vessels into the existing Meridian authoritative ship registry.

## Changes

- Added `Server/MeridianNpcFleetBootstrap.cs`.
- Added startup binding and invocation in `Server/Program.cs`.
- Added `Server.Tests/MeridianNpcFleetBootstrapTests.cs`.
- Updated the ship registry specification, ROADMAP and STATUS.
- Added `docs/02_GAMEPLAY/MERIDIAN_NPC_FLEET_BOOTSTRAP_CONFIGURATION_0_1.md`.

## Behavior

- Configuration key: `Meridian:NpcFleet:Vessels`.
- Each entry requires a stable GUID, known NPC owner ID, canonical ship class and initial logical location ID.
- Empty configuration creates no NPC ships.
- Full manifest validation and existing-record preflight occur before the first provisioning write.
- Same manifest is idempotent and does not reset mission progress.
- Conflicting existing identity fails startup.
- New NPC vessels use the existing trusted AccountStore provisioning method and enter the existing `ROUND_TRIP` lifecycle. They share the virtual berth inventory and station NPC service workflow with player ships.

No default population, class mix, arrival schedule, berth count or other unapproved gameplay values were invented.

## Shipyard/navigation integration boundary

The current repository has no complete player shipyard purchase/inventory workflow and no authoritative navigation service. The trusted registry registration and location-update methods are present as integration seams, but there is no real subsystem to connect them to yet. This implementation does not add a client-controlled ship creation/location API and does not claim the missing systems are complete.

## Verification

- Tests added; not run.
- .NET restore/build not run.
- HTTP/runtime startup not run.
- GitHub Actions not triggered.
- Unity compile, Play Mode and Android build not run.

## Git safety

- Branch: `feature/meridian-npc-fleet-bootstrap-0-1`
- Base: `feature/meridian-bootstrap-config-0-1`
- No PR created; no merge or rebase performed.
- `main` and `integration/eternal-galaxy-unified-review` unchanged.
