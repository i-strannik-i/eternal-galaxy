# Helios/Triad v4.1 + Meridian 0.1 — implementation and post-change audit

**Date:** 2026-12-14  
**Branch:** `implementation/helios-meridian-working-system-0-1`  
**Base:** `audit/full-project-reconciliation-0-1` @ `827b0163c4d359abd119c79381c03f307cba1568`  
**Scope:** canonical orbital data, server ephemeris, Meridian zones and virtual docking, second audit. No main/integration changes, no PR/merge, no GitHub Actions.

## 1. Canonical decisions

1. **Selena-II:** preserve 34.44 Earth days and the approved masses (Elysium 1.15 M⊕, Selena-II 0.015 M⊕). Set (a=470,493.1902618) km = 0.003145052720739 AU. Keep (e=0.048), (i=5.1°), node 45°, argument of periapsis 120°.
2. **Mass conversion:** use 1 M⊕ = 3.003496654350276×10⁻⁶ M☉, with AU=149,597,870.7 km and Julian year=365.25636 days. This removes the small inconsistency caused by the old rounded 3.003×10⁻⁶ factor.
3. **Aegis / «Грань»:** same active body. Aegis Hill radius is 14.56373956 AU using the pericentre convention. The old MD value 19.365 AU is rejected.
4. **Meridian orbit:** geosynchronous, circular, prograde, equatorial relative to Elysium; radius 47,475.9766 km from centre, altitude 40,786.4266 km, period 26.6667 h. Meridian has zero mass and is excluded from gravitational calculations.
5. **Historical labels:** «Грань» is an alias for Aegis. IV/V remain archive-only labels, not additional v4 bodies. «Пепел» is not silently mapped to Pyros.
6. **Belts/comets:** Belt 2 is the Aegis co-orbital Trojan population; tested L4/L5 particles librate. Belt 4's high-e tail crosses the Aegis/Trojan radial domain, so it is a dynamically evolving scattered population. Comet elements are osculating at epoch J0.0, not guaranteed immutable ellipses.
7. **Meridian docking:** four functional zones: SMALL_MEDIUM, LARGE, HEAVY, CARGO_INDUSTRIAL. All 18 ship classes have a mapping. Virtual slots are allocated per active docking request and released after cancellation/departure. Global simultaneous-ship cap remains 1,000. No physical berth-fit calculation or per-class quota.

## 2. N-body validation

Independent Newtonian point-mass integration used ten massive bodies (three stars, six planets, Selena-II), kick-drift-kick leapfrog / velocity-Verlet, 0.00025 Julian-year fixed step, 3,000 Julian years (12 million steps). The relative energy error remained bounded: minimum −1.52722166×10⁻⁵, maximum +8.42×10⁻¹¹, final −8.78146854×10⁻⁶. A 0.0005-year run was also compared with the 0.00025-year run.

| Pair/body | Semimajor axis range (AU) | Eccentricity range |
|---|---:|---:|
| A/B relative orbit | 0.149999997–0.150002301 | 0.012000–0.012622 |
| AB–C relative orbit | 84.94208–85.03497 | 0.039624–0.040764 |
| Pyros | 0.677677–0.681083 | 0.001652–0.017037 |
| Elysium | 1.119641–1.122458 | 0.003918–0.013097 |
| Boreas | 1.849768–1.850251 | 0.021750–0.024458 |
| Rubin | 0.2199999–0.2200006 | 0.003935–0.004135 |
| Aura | 0.949976–0.950017 | 0.018895–0.019111 |
| Aegis | 257.2233–263.4112 | 0.021803–0.050991 |
| Selena-II | 0.00306677–0.00320331 | 0.008567–0.110060 |

Selena-II's distance from Elysium remained 422,171.16–503,791.04 km. Elysium's pericentre Hill radius is 0.00975696245 AU = 1,459,620.81 km; Selena's maximum distance is 0.3452 Hill radii. No escape or collision was observed.

Aegis remained at 250.039–267.976 AU from the system barycentre and completed more than one nominal orbital period (~2,858.3 years). Nominal Trojan resonant angles remained bounded: L4 +56.14…+60.38°, L5 −61.46…−58.26°. Tested edge representatives also remained bounded. Chiron-Prime's semimajor axis remained 411.94–416.48 AU and eccentricity 0.1388–0.1542; its radial range stayed outside Aegis's radial domain.

**Limits:** this is a 3,000-year stability check, not a million-year secular proof. It does not validate every one of the tens of thousands of belt particles. Belt 4's specified high-e tail overlaps Aegis/Trojan radial space by design and must be treated as a scattered dynamic population. The high-e comets are crossing tracers and may be scattered.

## 3. Server model and Meridian changes

- Added `Server/Data/helios_triad_v4_1.json` as the canonical versioned data source.
- Added `Server/HeliosSystemEphemeris.cs`: data-driven barycentric ephemeris; one relative orbit for A/B and one for AB–C; planets and Selena-II; comet and notable-belt tracers; massless Meridian geosynchronous position. J0.0 is mapped to 2026-12-14T00:00:00Z, the system clock runs 1:1 with UTC, the existing 15-second `NewEdenWorldTicker` refreshes the snapshot, and authenticated `GET /system/helios` exposes it read-only to EGO/client.
- Added `HeliosSystemEphemerisTests.cs` for entity counts, mass-weighted barycentric offsets for both stellar pairs, common pair periods, Selena period, Meridian zero-mass/geosynchronous orbit, UTC epoch refresh, finite positions at 3,000 years and Aegis Hill radius.
- Updated Meridian class-zone mapping and validation to include CARGO_INDUSTRIAL.
- Updated docking service to allocate a temporary virtual berth when no compatible configured berth is free. Dynamic berths are removed on cancellation/departure and persist across AccountStore restart. Existing named berths remain supported. Tests were added for all 18 classes, dynamic allocation/release/restart, and the 1,000 active-ship ceiling.

The runtime ephemeris is a deterministic hierarchical Kepler model using correct barycentric relative orbits. The independent N-body calculation is the stability validator; it is not integrated per frame. The station is a kinematic zero-mass child of Elysium and never enters the massive-body set.

## 4. End-to-end project status

| Layer | Status after this branch |
|---|---|
| Helios/Triad canonical data and numerical stability check | DATA FIXED / 3,000-YEAR NUMERICAL CHECK PASSED |
| Server ephemeris, UTC ticker and authenticated snapshot endpoint | WIRED / .NET BUILD AND TESTS NOT RUN |
| Meridian four zones and virtual docking logic | SOURCE UPDATED / TESTS NOT RUN |
| Meridian fresh-server acceptance | NOT DONE |
| Meridian warehouse capacity and typed cargo volume catalog | NOT CONFIGURED |
| Route graph and travel-time rules | NOT CONFIGURED |
| New Eden typed deposits/mining/processing/components | Issue #51 / NOT DONE |
| First local Kern production | NOT DONE |
| Kern cargo trip to Meridian | NOT DONE |
| Unity visuals, station/ship models and physical movement | FINAL STAGE / NOT DONE |

Cargo quantities remain integer PU/GU/EA. No global PU/GU/EA-to-m³ conversion is introduced. Each item must receive an explicit `volume_m3_per_unit` in the item catalog before cargo capacity is enforced. Existing route legs and LOAD/UNLOAD semantics are not changed.

## 5. Verification boundaries and next gate

- Numerical N-body calculations were executed in the analysis environment.
- The new C# code and tests were **not** compiled or executed in this session.
- No Unity build, fresh server run, persistence restart acceptance, GitHub Actions, PR or merge was performed.
- Next gate: Release build + targeted/full Server.Tests; then fresh-server checks for UTC ticker and authenticated `/system/helios` endpoint, plus Meridian docking for all 18 classes, dynamic slot release, persistence restart and the 1,000-ship ceiling. After that, connect the snapshot to the client EGO, configure warehouse/routes, then execute Issue #51 and produce the first Kern locally.
- The first Kern must exist on New Eden before any cargo delivery from it to Meridian. Unity remains the final stage.
