# ETERNAL GALAXY — reconciliation of current gates 0.2.20

**Date:** 2026-12-15  
**Base:** `integration/flight-module-candidate-2026-12-15` @ `6f481e816b7b85e06ef461e63255fcf9eda041d6`  
**Working branch:** `docs/current-gates-0-2-20-2026-12-15`  
**Scope:** reconcile the current ROADMAP and project state against the latest integrated candidate and its evidence. Documentation only; no code, runtime configuration, user saves, Actions, main, or integration branch changed.

## Executive status

The Flight Test 0.2.20 candidate combines the flight line with module-production recovery. Its report records 226/226 server tests, 24/24 topology tests, Unity Play Mode offline and local-server scenarios, and a Windows x64 build. The ARM64 APK was built and signature/manifest checked. This is a strong integration candidate, **not a release acceptance**.

The current critical path is no longer the merge conflict resolution itself. It is to prove that the integrated server starts as a working Helios/Meridian system with an explicit, validated operational configuration, then prove the first Kern is produced from actual New Eden resources, and only then validate a real cargo route. Visual acceptance of the whole planet remains a separate required gate.

## Evidence and exact boundaries

| Area | Evidence on current candidate | Status / missing proof |
|---|---|---|
| Flight + module integration | PR #55 head `6f481e816b7b85e06ef461e63255fcf9eda041d6`; integration report says eight conflicts resolved and Server/Server.Tests content matches the flight source snapshot. | **INTEGRATED CANDIDATE.** Keep PR #55 Draft until all runtime and mobile gates pass. |
| Server tests | 226 passed, 0 failed, 0 skipped in Release, reported on the integrated candidate. | **PASS REPORTED.** No new execution performed by this documentation change. |
| Topology | 24/24 tests; DEM and masks compared with control data. | **PASS REPORTED** for the data candidate only; this does not approve unapproved geography or planetary visual quality. |
| Unity | Offline and local-server Play Mode scenarios reported PASS; local server was loopback/Development. | **PASS REPORTED** for those scenarios. It is not proof of persistent remote multiplayer operation. |
| Android | ARM64 APK 0.2.20, version code 23, package `com.eternalgalaxy.neweden.flighttest`, signature v2; SHA-256 `D19E03BCF2A084167C715277D61D58D101B92CAA587365DF805CA14BC64C6B1A`. | **BUILD VERIFIED, DEVICE INSTALL NOT VERIFIED.** ADB update attempt failed with a closed connection; BlueStacks remained on 0.2.19. |
| GitHub Actions | Four candidate workflows were created, but GitHub rejected runs before jobs started due to billing/spending-limit state. | **BLOCKED BEFORE EXECUTION.** Do not describe this as code/test failure or as a green CI run. Owner must restore Actions billing/limits before CI evidence exists. |
| Helios / Meridian | Candidate includes ephemeris, UTC snapshot, class-zone catalog, dynamic virtual berths, and tests. Existing bootstrap intentionally has empty named-berth and warehouse defaults. | **SOURCE + TESTS REPORTED; FRESH-SERVER OPERATIONAL ACCEPTANCE OPEN.** Dynamic virtual berths avoid inventing a berth count. Warehouse capacity and NPC fleet provisioning still require explicit approved runtime configuration; cargo must not silently bypass capacity. See Issue #52. |
| New Eden industry / first Kern | Typed deposits, extraction, refining/alloy recipes and component production code/tests are present in the candidate. | **NOT ACCEPTED AS A REAL PRODUCTION CHAIN.** No evidence yet that the production site is configured with canonical deposits and addresses and that a Kern was actually built from resources extracted in-world. Synthetic direct credits do not satisfy this gate. See Issue #51. |
| Planet visual fidelity | 0.2.3 report confirms 13 settlement flyovers and procedural local terrain. The report itself says source DEM is 1 degree and local terrain/buildings/waterways are procedural; visual bible acceptance remains open. | **PARTIAL.** Do not mark the whole planet complete. The planet must match the approved visual bible across representative regions, not only the 13 flyover anchors. |

## Ordered work — do not skip dependencies

### Gate A — operational Helios / Meridian server (Issue #52)

1. Start a fresh isolated server from the integrated candidate with a clean test store and the canonical Helios v4.1 data.
2. Verify authoritative world clock and authenticated read-only system snapshot against the same epoch.
3. Exercise all 18 ship classes through the four functional zones. Berths remain virtual slots: no geometry, dimensions, physical entrance or mass contribution for Meridian.
4. Verify dynamic slot allocation/release, 1,000 active-ship ceiling, waiting behavior for request 1,001, cancellation, undocking, persistence and restart.
5. Apply an explicit, versioned Meridian warehouse configuration only where the project data supplies approved capacities. If no approved capacity exists, preserve safe wait-on-capacity behavior and report the exact missing decision; do not invent a number or lose cargo.
6. Verify NPC fleet provisioning only from an explicit manifest of existing NPC identities and canonical ship classes. Empty manifest must not create free ships.
7. Publish the exact configuration, startup logs, test-store snapshot checks, command transcript, commit SHA and remaining limitations in a separate branch/report. Keep production migration disabled.

**Exit condition:** fresh-server test proves a working Helios/Meridian service, with docking state and cargo preserved over restart. Issue #52 remains open until this is demonstrated.

### Gate B — first Kern produced on New Eden (Issue #51)

Only after Gate A:

1. Reconcile the minimum deposit set with the approved physical map and existing resource catalogue.
2. Configure finite deposits, extraction sites, production addresses, equipment, staffing/shifts and storage using explicit ItemIds and units.
3. Trace every BOM input from an actual deposit through extraction, refining, alloy production and component manufacture using the one Resource Ledger.
4. Buy/use the existing consumable blueprint and build order. Do not inject components directly, convert legacy ORE/ALLOY into typed materials, or create a parallel inventory.
5. Register exactly one produced `INDUSTRIAL_KERN` in the existing ship registry. Verify zero leftover reservations, idempotency, shortage/cancellation/restart and ownership.
6. Publish SHA, Release build, full tests and a ledger trace with before/after balances.

**Exit condition:** the first Kern exists because the planet produced it from mined and processed resources, not because a test helper credited components.

### Gate C — real cargo logistics

Only after a produced Kern exists:

- Use that produced ship as the carrier.
- Move one identified typed batch from the planetary source through the existing route/NPC LOAD/UNLOAD workflow to Meridian.
- Reconcile the same batch ID and quantity at source, ship, station and destination after retries, capacity waits and restart.
- Do not use a test-created ship or test-created cargo as evidence of the player production loop.

### Gate D — New Eden visual acceptance

Keep this independent from server gates, but do not claim planet completion until it passes:

- Review the full approved visual bible and physical map before changing geography.
- Perform a continuous overview flight and representative low-altitude flights across all four continents, including mountain, river/wetland, coast and dry/climate-transition regions, city and settlement approaches.
- Compare screenshots against the documented biome, terrain, water, vegetation, atmosphere, seasonal and settlement requirements.
- Replace repetitive placeholder terrain and procedural-only waterways where they conflict with the approved documents.
- Record each route, coordinates, camera altitude, device/build, frame rate and before/after images. Android performance must be measured on a physical ARM64 device.

## Release / merge policy

- PR #55 remains Draft; PR #54 remains an audit record. Neither status is a release approval.
- Do not merge to `main` or change the protected integration line without the owner's separate approval.
- Do not enable production migration or touch real user saves.
- Do not spend Actions budget while the billing gate is blocked.
- A successful local test suite is evidence for its exact SHA and environment only; it is not proof of Android device acceptance or live multi-user operation.

## Current next action

Execute Gate A on the integrated candidate. Do not return to visual polish, cargo delivery, or new ship classes ahead of the station/system acceptance and the first produced Kern.

## Documentation discrepancy found and corrected in this branch

The Meridian bootstrap implementation validates four zones, including `CARGO_INDUSTRIAL`, while the prior bootstrap configuration document listed only three. The document has been corrected to list all four. The same document now explicitly states that `Meridian:Warehouse:OreCapacity` is legacy ORE capacity only; it is not a typed PU/GU/EA warehouse-volume catalog and cannot be treated as complete station cargo capacity. This is a documentation correction, not a runtime code change.
