# New Eden Planetary Surface Implementation 0.1

**Status:** implementation plan; source data contains unapproved candidates.  
**Working branch:** `feature/new-eden-planetary-world-1-0`  
**Scope:** the complete planet, not the arrival valley.

## Goal

Build one coherent planetary world model that covers all longitudes and latitudes. The arrival valley is one region sampled from this model. It must not define the planet's dimensions, terrain distribution, ecology, or development scope.

## Existing technical foundation

- `Assets/Resources/World/NEW_EDEN_TOPOLOGY_MASK_0_5DEG_0_1.json`: global 720 × 360 topology mask at 0.5° resolution. Its land/water partition is a candidate and is not approved canon.
- `Assets/Scripts/World/Topology/NewEdenPlanetTopologyPreview.cs`: spherical preview that renders ocean, southern sea, inland water, lakes, and land in mobile-compatible mesh chunks. It deliberately uses a constant radius and does not infer elevation.
- `Assets/Scripts/World/Topology/NewEdenTerrainGridAsset.cs`: data model for the 1° DEM/hydrology macro-grid (360 × 180 cells).
- `docs/03_WORLD/NEW_EDEN/GEOGRAPHY.md`, `ATLAS.md`, `BIOMES.md`, physical-map and hydrology specifications: design references; proposals and candidate datasets must retain their current approval status.

## Implementation sequence

### P0 — Planet-wide source reconciliation

1. Verify the source lineage and schema of the 0.5° topology mask, physical-map GeoJSON, 1° DEM/hydrology grid, and drainage data.
2. Run reproducibility, coverage, connectivity, coast/DEM reconciliation, basin and river audits.
3. Keep approved concepts, proposals, candidate partitions, and relocation candidates explicitly separate. Do not silently promote candidates to canon.
4. Record unresolved geographic conflicts before geometry generation.

### P1 — Planetary surface and macro-relief

1. Build the whole sphere from the global topology, not from the local `PlanetStart` height function.
2. Join each surface region to the appropriate DEM/hydrology macro-cell using the documented coordinate convention.
3. Render ocean bathymetry, continental shelves, land elevations, major mountain systems, plateaus, plains, and large basins only where source data supports them.
4. Preserve the distinction between macro-grid and local detail. Do not upscale 1° values and describe the result as surveyed local terrain.
5. Chunk geometry for mobile-compatible index buffers and bounded memory; define a planet/region/chunk LOD strategy before adding fine detail.

### P2 — Planet-wide hydrology and climate regions

1. Connect river channels, lakes, watersheds, floodplains, and coastal outlets to the same global coordinate frame.
2. Derive broad climate bands from latitude, elevation, and the simplified approved seasonal model.
3. Assign the documented biome families across all continents and islands; avoid uniform random distribution.

### P3 — Regional ecology and settlement network

1. Define ecological regions and species ranges using biome, water, elevation, and season.
2. Place the documented cities and settlements only after physical-site screening; preserve their proposal status until approved.
3. Enforce the planet-wide population target of 1000 NPC, not 1000 per city or region.
4. Connect settlements with roads, air routes, ports, and logistics nodes according to the existing design documents.

### P4 — Local detail as a derived layer

The arrival valley and every later local area must be generated from the planetary coordinate/region model. Local vegetation, rocks, weather effects, and wildlife are detail layers attached to a region's biome and environmental data. They are not independent world definitions.

## Acceptance gates

- Global topology covers the complete sphere with no unclassified cells or unintended gaps.
- Candidate geography is never labelled approved without an explicit decision.
- DEM, water masks, drainage basins, and river channels agree within documented tolerances or have recorded exceptions.
- Macro-relief is continuous at region/chunk boundaries and respects coastlines and water bodies.
- All planet regions use one stable coordinate system and deterministic IDs.
- The 1000-NPC target is enforced globally.
- Unity compile, Play Mode, visual inspection, and Android performance are reported separately; source-level checks are not runtime verification.

## Explicit non-goals for this pass

- No new arbitrary continent coordinates, planet radius, gravity, or astronomical day length.
- No detailed global weather simulation, ocean-current model, or complex meteorology.
- No more isolated starter-valley vegetation additions as a substitute for planetary work.
- No APK release or merge to `main` as part of this foundation pass.
