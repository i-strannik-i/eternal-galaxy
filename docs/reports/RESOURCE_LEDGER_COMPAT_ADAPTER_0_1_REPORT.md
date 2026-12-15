# Resource Ledger Compatibility Adapter 0.1 — implementation report

- Repository: `i-strannik-i/eternal-galaxy`
- Branch: `feature/resource-ledger-compat-adapter-0-1`
- Base: `feature/resource-ledger-core-0-1`
- Base SHA: `f9d6ea62735bdcd1c9076d03e9a5f56dc7fbe583`
- Scope: first compatibility layer between the Resource Ledger and existing New Eden economy code.
- No PR or merge was created.

## Implemented

### New Eden economy projection
Added `Server/ResourceLedgerLegacyAdapter.cs`.

When migration version 1 is already present:
- Personal `Ore` / `Alloy` values are projected from the character's `LEGACY_ORE_MIX` / `LEGACY_ALLOY_MIX` balances.
- District market stock is projected from the district-owned ledger balances.
- Workshop input is projected from its ledger balance.
- Existing New Eden economy rules continue to calculate market prices, permit fees, refining and workshop consumption against a temporary projection.
- After the operation, the adapter computes balance deltas on a detached ledger copy. It replaces the live ledger only after every delta and invariant check succeeds.
- Legacy inventory projection fields are cleared before persistence; they do not become a second saved source of truth.
- AccountStore.Eden now uses this path when `ResourceLedgerMigrationVersion >= CurrentVersion`.

### Logistics read projection
The logistics snapshot path can read quarry-buffer and workshop-warehouse quantities from ledger balances. This is currently a read projection only; logistics writes and cargo lifecycle have not yet been routed through the adapter.

### Migration checksum correction
The migration checksum is a baseline snapshot, not a checksum expected to remain constant forever. A persisted migration ledger revision now distinguishes:
- an unchanged ledger at the exact migration revision, where checksum comparison detects edits;
- later revisions created by legitimate ledger transactions, which must not be rejected as tampering.

## Tests added

- `ResourceLedgerLegacyAdapterTests.cs`: four tests covering market buy/sell projection and commit, failed economy action, detached-copy rollback when a later delta fails, and logistics inventory projection.
- `ResourceLedgerMigrationTests.cs`: seven tests, including repeat migration after normal post-migration ledger transactions.
- The existing core ledger tests remain in the branch.

**Execution status:** no tests or build were run. `dotnet --version` returned `command not found` in the available environment. No passing test result is claimed.

## Not yet implemented — migration remains disabled

The adapter is not complete. The following still use legacy fields:
- quarry production and buffer writes;
- cargo batch reservation, dispatch and transport-state transitions;
- DELIVERED → ACCEPTED warehouse receipt;
- warehouse → workshop-input transfer and batch partial-transfer accounting;
- New Eden logistics world tick;
- Meridian cargo outbound/inbound integration and station warehouse stock.

Consequently:
- no startup migration hook was added;
- no existing save was migrated;
- no live backup/restore test was performed;
- production orders and ship material consumption remain blocked.

The guarded migration must not be enabled until all listed writes and transitions have a single ledger-backed implementation and rollback tests.

## Safety boundaries

- `main` and `integration` were not changed.
- No PR or merge was created.
- No GitHub Actions workflow was manually triggered.
- Unity was not touched.
