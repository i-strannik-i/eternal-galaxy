# Meridian server bootstrap implementation 0.1

Date: 2026-12-14

## Scope

Implemented the first safe server-startup configuration step identified in `MERIDIAN_SERVER_READINESS_AUDIT_0_1.md`.

This change adds a versioned configuration mechanism for the approved virtual-berth model and optional ORE warehouse capacity. It intentionally does not choose an unapproved slot count, berth distribution, warehouse capacity or NPC fleet population.

## Changes

### Server source

- Added `Server/MeridianBootstrap.cs`:
  - strongly typed ASP.NET Core configuration model;
  - validation for stable unique IDs, canonical ship class IDs and class-to-zone compatibility;
  - positive optional ORE warehouse capacity validation;
  - deterministic berth-manifest fingerprint;
  - persisted bootstrap schema/status snapshot.
- Updated `Server/Program.cs`:
  - reads the `Meridian` configuration section;
  - applies bootstrap before registering the AccountStore and before the host starts;
  - invalid configuration fails startup instead of silently running with a partial station setup.
- Updated `Server/AccountStore.cs`:
  - applies the configured berth manifest under the existing store lock;
  - persists manifest fingerprint and bootstrap version in the existing player-store JSON;
  - same manifest is idempotent;
  - unchanged definitions preserve runtime out-of-service state;
  - additions are supported;
  - changes to reserved/occupied slots are rejected;
  - omitted IDs are not deleted automatically;
  - optional warehouse capacity is persisted through the existing logistics state and cannot be reduced below current inventory;
  - empty configuration is a no-op and creates no slots or capacity.

### Tests

Added `Server.Tests/MeridianBootstrapTests.cs` for:
- no fabricated default berth slots or warehouse capacity;
- persistence and idempotent restart;
- preservation of out-of-service state;
- additive manifest expansion;
- protection of a reserved berth from reconfiguration;
- rejection of invalid zone and capacity values.

### Documentation

- Updated `docs/01_PRODUCT/ROADMAP.md` under Meridian 5.2.
- Updated the Meridian row and added a bootstrap status section in `docs/STATUS.md`.
- Added `docs/02_GAMEPLAY/MERIDIAN_SERVER_BOOTSTRAP_CONFIGURATION_0_1.md` describing configuration keys and safe update behavior.

## Important limits

- No actual production berth manifest is populated: the exact number and allocation of virtual slots have not been approved.
- No warehouse capacity value is populated: no value has been approved.
- The 1,000-ship value remains a station-wide logical ceiling, not a berth count.
- NPC fleet population/provisioning is not implemented by this change.
- Player shipyard/navigation integration with the trusted ship registry remains pending.
- No physical berth geometry or Unity code was added.
- Natural-language EGO execution and Unity UI remain pending.

A fresh server with no `Meridian` configuration will still have zero configured berths and an unset warehouse capacity. This is intentional and prevents the code from inventing gameplay values. The bootstrap path is ready to consume the approved manifest and capacity once those values are supplied.

## Verification

- Source and documentation were reviewed after editing.
- Automated tests were added but **not run**.
- .NET restore/build and HTTP/runtime startup tests were **not run**.
- No GitHub Actions workflow was triggered.
- No Unity compile, Play Mode or Android build was run.

## Git safety

- Branch: `feature/meridian-bootstrap-config-0-1`
- Base: `audit/meridian-server-readiness-0-1`
- Source and documentation changes are isolated on this branch.
- No PR was created; no merge or rebase was performed.
- `main` and `integration/eternal-galaxy-unified-review` were not changed.
- No other branch was modified.
