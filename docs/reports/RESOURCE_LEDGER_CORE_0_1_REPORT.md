# Resource Ledger Core 0.1 — implementation report

- Repository: `i-strannik-i/eternal-galaxy`
- Branch: `feature/resource-ledger-core-0-1`
- Base branch: `fix/kern-followup-and-navigation-tests-0-1`
- Base SHA: `b6cb9a6616576dc5b3eaada7d196daa55854801d`
- Scope: shared ledger primitives, guarded legacy migration implementation, persistence model, tests and documentation.
- This branch is isolated; no PR or merge was created.

## Implemented

### Shared ledger core
- Added `ResourceLedgerState` to root `AccountStore.StoreData`.
- Balances are keyed by ItemId + owner type + owner ID + location ID.
- Each balance stores resource category, quantity, reserved quantity, unit (EA/PU) and revision.
- Added idempotent CREDIT, RESERVE, RELEASE, CONSUME, CONSUME_RESERVED and TRANSFER operations.
- RequestId is bound to a payload hash; exact retries do not mutate balances, changed payloads are rejected.
- Transfers validate the source before mutating either side.
- Added ledger invariant validation for negative balances, invalid reservations, malformed keys and unsupported units.

### Legacy migration
- Added a read-only preflight for existing New Eden citizen, district, quarry-buffer, warehouse, workshop-input and cargo-batch records.
- Legacy Ore/Alloy are preserved as `LEGACY_ORE_MIX` and `LEGACY_ALLOY_MIX`; no material composition is guessed.
- Legacy stock quantities retain their original EA unit.
- Non-ACCEPTED cargo batches are represented as separate ledger balances at status-derived logical locations and retain their original batch IDs and metadata.
- ACCEPTED cargo batches are not credited a second time because their quantities are already represented in warehouse/workshop-input stock.
- Negative balances, unknown cargo states, unsupported cargo resource IDs and invalid batch records stop preflight before source mutation.
- Migration builds a detached ledger candidate and validates it before replacing the in-memory ledger and zeroing migrated legacy balances.
- Migration is guarded: it refuses to run unless the caller confirms a verified backup and an installed compatibility adapter.
- Migration version, source checksum and resulting-ledger checksum are persisted in StoreData; repeat invocation is idempotent and detects later ledger tampering.

## Deliberately not activated

The migration is **not called from AccountStore.Read/startup** and no existing save was migrated. The current New Eden economy and logistics handlers still use legacy fields. Activating migration before those handlers are routed through a compatibility adapter would split the source of truth and could break old market/workshop/cargo flows. The next implementation step is the adapter and routing existing reads/writes through the ledger; only after that should AccountStore create and verify a backup and invoke migration under its existing lock.

No ship production, blueprint market runtime, processing runtime, EGO handlers or Unity work was added.

## Tests

Added:
- `Server.Tests/ResourceLedgerTests.cs` — idempotency, conflicting RequestIds, reservations, consumption, release, transfer atomicity, invariant rejection and JSON persistence.
- `Server.Tests/ResourceLedgerMigrationTests.cs` — owner/location preservation, ACCEPTED-batch exclusion, repeat migration, backup/adapter gates, unknown status, negative-balance rejection and post-migration ledger checksum verification.

**Execution status:** tests and build were not run. The available environment has no `.NET SDK` (`dotnet --version` returned command not found). No test pass is claimed. No GitHub Actions workflow was triggered.

## Next step

Implement the compatibility adapter across `NewEdenEconomy`, `NewEdenLogistics`, AccountStore and Meridian cargo integration. Add a real backup/restore path and then enable the guarded migration with restart and rollback tests. Production of `INDUSTRIAL_KERN` remains blocked until this is verified.

## Safety boundaries

- `main` and `integration` were not changed.
- No PR or merge was created.
- No GitHub Actions were manually triggered.
- Unity was not touched.
