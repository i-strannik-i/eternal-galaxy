# NEW EDEN — CITY & POPULATION FRAMEWORK 0.1

**Status:** DESIGN PROPOSAL — city network and per-location distribution are not approved; planet-wide target of 1,000 NPC is APPROVED  
**Scope:** Eight planned cities, five regional settlements, population accounting and the first implementation boundary.

## 1. Purpose

This document establishes a consistent starting framework for designing the population of New Eden. It does not claim that the cities or their populations already exist in the running game.

The physical planet remains the source of spatial constraints. City anchors are regional references only; final city footprints, districts and construction sites must be checked against the new land/water topology, terrain, river valleys, flood risk, climate and local resources.

## 2. Planned urban network

The existing city registry contains eight candidate cities, two on each continent:

| Continent | City | Main role |
|---|---|---|
| Eden | Новая Эдем | Regional centre and starting colony |
| Eden | Астерион | Separate planetary capital |
| Veres | Лиорен | Science, biotechnology, medicine and ecological research |
| Veres | Селвар | Port, river/maritime trade and processing |
| Targon | Кардон | Mining, geology, beneficiation and metallurgy |
| Targon | Вейр | Engineering, machinery, energy and heavy repair |
| Auris | Меридия | Agriculture, livestock, food processing and agrologistics |
| Auris | Соларис | Maritime trade, port, ship repair, fishing and shipbuilding |

The capital remains separate from the starting colony. Strategic infrastructure is planned as public/state infrastructure under the approved New Eden government direction.

## 3. Planet-wide population target (APPROVED)

The approved target for New Eden is **1,000 NPC across the entire planet**. This is a planet-wide total, not a target for each city or settlement.

No population allocation between the eight candidate cities, five candidate settlements, rural areas or other planetary locations has been approved. Do not infer or assign per-city figures from the former planning bands.

**Superseded:** all earlier per-city and per-settlement ranges in the hundreds of thousands, including the former combined planning envelope, are withdrawn and must not be used for design, simulation, balancing or implementation. The candidate city/settlement list remains a spatial and organizational proposal only.

## 4. Population is more than a number

Each city/settlement population state must be represented by:

- total residents;
- age cohorts (children, working-age adults, seniors);
- household count and average household size;
- employment by sector and unemployment;
- available housing and occupancy;
- births and deaths over the simulation period;
- incoming and outgoing migration;
- food, water, energy and essential-goods demand;
- education, healthcare and other public-service load;
- resident satisfaction and environmental pressure (later phase).

A city's population cannot grow beyond the practical capacity of housing, water, food, jobs and services without producing visible shortages and consequences.

## 5. Population accounting

For each simulation period:

population_next = population_current + births - deaths + arrivals - departures

All flows are explicit inputs to the accounting step. The first implementation must not silently invent demographic rates or migration. Rates and policy modifiers will be configurable later, once the baseline world timeline and development stage are agreed.

The initial code foundation should:
1. hold stable city/settlement identifiers and metadata;
2. load provisional city definitions from data;
3. store a population snapshot;
4. apply an explicit population flow safely;
5. reject negative counts and invalid definitions;
6. keep design targets separate from live population state.

## 6. Development stages

- **Stage A — World topology:** build the physical planet from the approved/candidate geography and validate land, water, relief and climate layers.
- **Stage B — Regional suitability:** test each city anchor against terrain, water, flood risk, coast access, resources and ecological constraints.
- **Stage C — City plans:** define boundaries, districts, housing, public services, industrial areas and transport interfaces.
- **Stage D — Population baseline:** assign residents across the planetary network within the approved total of 1,000 NPC; per-location distribution requires a separate decision.
- **Stage E — Simulation:** implement births, deaths, migration, employment, housing and supply constraints with server-authoritative persistence.
- **Stage F — Runtime integration:** connect city population to economy, logistics, NPC activity and player-facing world state.

## 7. Current implementation boundary

The new Unity code foundation is data-oriented and deliberately small. It provides city definitions and population accounting primitives only. It does **not** yet generate city buildings, spawn residents, simulate daily routines, calculate city economies, or persist population on a server.

No city coordinates are promoted to final construction sites by this proposal. The current candidate GeoJSON and 1-degree terrain grid remain regional planning references.

## 8. Acceptance criteria for the next stage

- All eight city IDs and five settlement IDs are stable and unique.
- The aggregate New Eden population target remains 1,000 NPC planet-wide; no city-specific allocation is invented or inferred.
- Candidate geographic anchors remain separate from final build sites.
- Population changes reconcile exactly through births, deaths and migration, while the aggregate planetary total is checked against the approved target.
- Housing, water, food, jobs and services are represented as capacity constraints before autonomous growth is enabled.
- No population system is called implemented until runtime tests and persistence tests pass.
