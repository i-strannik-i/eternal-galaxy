# Meridian EGO station overview API 0.1

Date: 2026-12-13

## Scope

Added a server-side read model so EGO can retrieve a coherent overview of the player's Meridian-related state without issuing separate ship, docking, inspection and cargo requests.

## Endpoint

`GET /characters/{id}/meridian/overview`

- Requires the existing Bearer account session.
- Character ID must belong to the authenticated account.
- Returns the character's registered ships.
- Each ship entry includes its active docking order (if any) and only that ship's player inspection work orders.
- Includes only this character's cargo shipments and related cargo work orders.
- Does not expose NPC-owned vessels, other characters' ship records, inspection records or cargo work orders.
- Read-only; it does not reserve berths, dispatch cargo, request inspections or start departures.

## Consistency

The AccountStore method builds the overview under one lock and from one persisted-state read. This avoids assembling a dashboard from separate reads that could observe different world ticks.

## Tests

Added a test covering:
- the overview returns the registered ship and active docking order;
- service and logistics sections are present;
- another character under the same account receives no ships from the first character;
- an account that does not own the character receives `character-not-found`.

The test and .NET build were **not run** in this environment. HTTP runtime smoke tests were not run. No GitHub Actions workflow was triggered.

## Scope boundaries

- No natural-language parser, EGO UI or Unity integration was added.
- No new gameplay rules, station capacities, berth counts, cargo quantities, prices or NPC population values were introduced.
- Virtual berths remain logical slots; no physical geometry was added.
- Unity remains the final integration stage.

## Git safety

Changes are isolated on `feature/meridian-ego-station-overview-0-2`, based on `docs/meridian-consolidated-baseline-0-1`. No PR or merge was created; `main` and `integration` were not changed.
