# ROADMAP gap matrix — ETERNAL GALAXY
Controlling ROADMAP/STATE snapshot: docs/gate0-baseline-reconciliation-2026-12-17.
Code candidate: ae965f28300d41a07e1a12250c4a24d764dd28be.

| Gate / requirement | Evidence | Audit status | Следующее действие после сравнения аудитов |
|---|---|---|---|
| Gate 0 — baseline/governance | Stage C→Stage01 ancestry 20 ahead/0 behind; branch/PR overlay matrix; AG-00…AG-20 docs | PARTIAL | Выбрать совместимый baseline; no merge until independent review |
| Gate 1 — Helios/Triad + Meridian | 10 massive bodies, ephemeris, UTC ticker, 4 zones, 18 classes, virtual berths, docking API/tests | OPEN | Fresh-server Release acceptance on exact selected SHA; Issue #52 |
| Gate 2 — industry / first Kern | Stage A: one Kern from 14 synthetic deposits via Resource Ledger; 227/227 Server.Tests | SERVER VERIFIED for isolated profile | Reconcile player acquisition/production UI source to owner-confirmed APK; do not create UI |
| Gate 3 — own ship cargo route | Stage B: real ShipId, hold, batches, both directions, capacity wait/restart/idempotency; 228/228 tests | SERVER VERIFIED; UNITY NOT TESTED | Unity physical cargo route only if this gate remains in current Alpha scope; reuse existing route and server Ledger |
| Gate 4 — multiplayer | Stage C two Windows clients, avatar movement/direction, ship status, reconnect; 228/228 tests | LIMITED RUNTIME PASS | Real ship entity transform/state, AOI, interpolation, reconnect and load |
| Gate 5 — New Eden planet/world | 1° DEM CSV, importer, orbital/local terrain and city visual code; 8 cities + 5 settlement provisional registry; 1000 NPC target approved | PARTIAL; Stage04 vegetation/map DEFERRED | Clarify canonical city coordinates and implement/verify population only after deferral lifted; animal simulation not proven |
| Gate 6 — operations/security/hot update | HTTPS/auth, login rate limit, JSON atomic write, isolated backup/restore and migration gate reports | PARTIAL | Fresh-server deployment, monitoring, restore/rollback and live update acceptance |
| Gate 7 — Alpha RC | Gates 1,3,4,5,6 not fully closed on one accepted baseline | NO-GO | No release candidate approval yet |

## Superseded or non-repeatable tasks
- UI/UX Design 1.0 for Eschin and the approved 10-tab hierarchy: OWNER APPROVED. Do not redesign/re-audit.
- Player-facing production path in Eschin: OWNER CONFIRMED present and checked in APK. The old Stage 00/ROADMAP statement that the UI is missing and the assigned implementation task are superseded. Only reconcile exact APK/source SHA and end-to-end call chain; no new screen.
- Android Stage 05: OWNER ACCEPTED 16.12.2026. Do not repeat physical device acceptance. Old Stage05 report lacks exact owner APK SHA but this is an evidence-linkage issue, not permission to re-test.
- New Eden vegetation/map Stage 04: DEFERRED BY OWNER. Do not resume.
- New Eden population target 1000 NPC planet-wide: APPROVED. Existing provisional city registry population ranges must not override this target.
- TRANSPORTER: one universal cargo hull; use cargo modules, not duplicate hull classes.
- Meridian mass=0, virtual berths.
- Existing Ledger, NPC LOAD/UNLOAD, routes, ship registry, auth/session, backup/restore are not to be rebuilt without a reproduced defect.
