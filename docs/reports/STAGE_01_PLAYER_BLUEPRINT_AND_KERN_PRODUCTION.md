# Stage 01 — player blueprint and Kern production workflow

**Status: PARTIAL / IMPLEMENTATION BLOCKED BY MISSING PLAYER-FACING CLIENT FLOW AND UNCONFIGURED BLUEPRINT SOURCE**  
**Date:** 2026-12-17  
**Base SHA:** `ae965f28300d41a07e1a12250c4a24d764dd28be`  
**Working branch:** `work/stage-01-player-blueprint-kern-flow-2026-12-17`

## 1. Scope and guardrails

This pass continues Issue #65 Stage 01 on the selected Stage 01 descendant baseline. It is limited to the existing `BP_INDUSTRIAL_KERN` v1 and its current New Eden RC production profile.

No BOM, resource, price, capacity, production-time, site, economy or migration values were changed. No parallel market, blueprint registry, ship registry, Resource Ledger or production pipeline was introduced. No Unity/Android UI redesign was performed. The approved ten-tab EGO structure and existing Market categories/actions remain canonical.

## 2. Baseline verification

The selected commit `ae965f28300d41a07e1a12250c4a24d764dd28be` is exactly 20 commits ahead of Issue #62 Stage C `f70913fcad16a657ed310ecd37ebb348038f9f75` and 0 behind it. Stage C is therefore an ancestor of the selected Stage 01 baseline, not a sibling overlay.

The Stage 01 branch already contains the existing Eskin Market work and universal TRANSPORTER catalog reconciliation. PR #57 must not be copied on top of this baseline again.

The new working branch was created from that exact commit. No main/integration branch was changed.

## 3. Confirmed server-side implementation

The following source exists on the selected baseline:

- `Server/ShipProductionEndpoints.cs` — authenticated `/characters/{id}/ship-production` endpoints for catalog, owned blueprints, NPC offers/purchase, player listings, preview, orders, order status and cancellation.
- `Server/AccountStore.ShipProduction.cs` — server-authoritative ownership validation, blueprint state transitions, BOM shortfall checks, Resource Ledger reservation/release/consume, queue advancement, restart-safe order state and single ShipId registration.
- `Server/ShipProductionCatalog.cs` — existing `BP_INDUSTRIAL_KERN` v1 and its current BOM/site binding.
- `Server.Tests/ShipProductionTests.cs` — server tests cover Kern BOM checks, cancellation/recovery, single registration, concurrency, ownership, market transfer and hosted-worker restart behaviour.

These facts establish source/test coverage in the repository. They do not establish that the current player can complete the flow through Unity/EGO.

## 4. Confirmed client-side gap

The selected Unity client contains:

- `Assets/Scripts/PlanetStart.Eskin.cs` — the approved ten EGO tabs. The Assets section exposes Kern routes/cargo and Meridian registry; the Development section exposes academy/map actions. There is no shipyard/production entry or production screen.
- `Assets/Scripts/PlanetStart.EskinMarket.cs` — the existing market supports equipment/materials/blueprints and Buy/Sell/My Orders, including NPC blueprint offer purchase and player blueprint listing purchase. It does not expose production catalog, blueprint inventory for production, site preview, build order creation, queue/status or cancellation.
- `Assets/Scripts/ArrivalServer.Market.cs` — market read/write client only. No client wrappers for the ship-production catalog, blueprint inventory/offers, preview or build-order endpoints were found in the selected client source.
- `Assets/Scripts/ArrivalServer.cs` — no ship-production client API methods were found.

Therefore the server production API is not currently connected to a complete player-facing EGO workflow on this baseline. This is the actual Stage 01 implementation gap; it is not an Eschin UI/UX design audit.

## 5. Blueprint acquisition blocker in the RC profile

The checked `Server/Data/new_eden_kern_alpha_rc.json` contains `Industry`, `Site` and `Cargo` sections, but no `ShipProduction` offer configuration.

In `Server/ShipProductionState.cs`, `ShipProductionOptions.Offers` defaults to an empty array. Existing test `EmptyOffersAreDisabledAndExplicitStockRestocksAndPersists` confirms that an empty offer configuration produces no NPC blueprint offers.

The existing market can transfer a player-listed blueprint, but that is not a guaranteed source for a new player. No configured NPC offer for `BP_INDUSTRIAL_KERN` is present in the inspected RC profile.

The production specification says standard blueprints should have a renewable NPC source, but it does not set the price/stock values. Those values must not be invented.

### Owner decision required

Clarify how a new player obtains the first `BP_INDUSTRIAL_KERN` blueprint in the RC profile:

1. a one-time free starter blueprint grant (distinct from the separately documented free starter ship policy); or
2. an NPC offer with owner-approved price and stock/restock values; or
3. reliance on a player-market listing, accepting that availability is not guaranteed.

This report does not select one of these alternatives or change the RC configuration.

## 6. Verification performed

- GitHub branch/commit ancestry comparison: completed; Stage C → Stage 01 is 20 commits ahead / 0 behind.
- Static source and configuration inspection: completed for the files listed above.
- Source code changes: none in this pass.
- .NET Release build: NOT RUN.
- Server.Tests: NOT RUN.
- Unity compilation/Play Mode: NOT RUN.
- Windows/Android runtime: NOT RUN.
- GitHub Actions: NOT run, prohibited by project instructions.
- Production migration/save changes: none.

The environment used for this pass does not provide a local project checkout, .NET SDK or Unity Editor/runtime. No test or runtime PASS is claimed.

## 7. Stage 01 status

| Acceptance item | Status |
|---|---|
| Server production API and canonical Kern BOM | SOURCE IMPLEMENTED |
| Server ownership, reservation, queue, cancellation and ShipId registration logic | SOURCE IMPLEMENTED |
| Existing server regression tests | SOURCE PRESENT; NOT RUN on this baseline |
| Player-facing production API client | NOT IMPLEMENTED |
| EGO entry point and production screen | NOT IMPLEMENTED |
| Guaranteed first Kern blueprint source in RC profile | BLOCKED — owner decision/configuration absent |
| Release build and full Server.Tests | NOT RUN |
| Unity production journey | NOT TESTED |

**Stage 01 remains PARTIAL.** Do not mark the stage complete until the missing player-facing client flow is implemented, a valid blueprint acquisition path is configured/approved, and the available build/test gates are executed. Unity runtime acceptance must be reported separately.

## 8. Next execution

After the owner decision on first-blueprint acquisition, implement only the missing EGO client integration against the existing endpoints and existing ten-tab structure. Keep the existing Market workflow intact. Then run Release build and full Server.Tests on the exact final SHA when a .NET 10 environment is available. Do not start Unity runtime before the server gate is verified.
