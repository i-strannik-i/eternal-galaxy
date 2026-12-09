# NEW EDEN — terrain, water mask & D8 drainage grid 0.2

**Status:** DESIGN DATASET 0.2 — procedural macro grid, not a final terrain model and not imported into Unity.

## Grid and conventions
- Global grid: 2° × 2°, 180 × 90 = 16,200 cell centres.
- Centres: longitude −179°…+179°, latitude −89°…+89°.
- Land elevation is metres above mean sea level.
- Ocean/sea surface is 0 m; bathymetry is stored separately as positive depth.
- Upper Basin Lake is provisionally assigned a 900 m water surface. This is a working assumption, not approved canon; lake-bed depth is unassigned.
- Water masks override continent polygons at cell centres. This is a raster classification rule, not a vector coastline partition.

## Terrain and drainage
The macro-relief is deterministic and hand-authored by continent. Six river longitudinal profiles constrain the elevation of broad river-valley corridors. The corrected Veres and Targon river outlets now terminate beyond the continent outlines in coastal water. A Priority-Flood conditioning pass fills local depressions for drainage analysis. D8 routing selects the steepest downhill neighbour, with east-west distances adjusted by latitude. Accumulation counts upstream land cells, including the cell itself.

## CSV fields
`longitude_deg, latitude_deg, surface_type, region, surface_elevation_m, bathymetry_depth_m, conditioned_elevation_m, flow_direction_d8, flow_accumulation_cells`
- `surface_type`: land, ocean, water (sea), lake.
- `surface_elevation_m`: land height, 0 m sea surface, or provisional lake surface.
- `bathymetry_depth_m`: approximate depth below sea surface; blank for lake pending a separate lake-bed model; 0 for land.
- `conditioned_elevation_m`: Priority-Flood conditioned land surface used for flow routing; blank on water.
- `flow_direction_d8`: compass direction to the downstream neighbour; `SINK` if no downhill target was found.
- `flow_accumulation_cells`: upstream land-cell count including the cell itself.

## Validation
- Grid cells: 16,200; land cells: 2947.
- Unconditioned land elevation range: 33…2877 m.
- Maximum upstream accumulation: 241 cells.
- Land cells without a drainage target: 0.
- Land cells not reached by Priority-Flood: 0.
- Land cells processed in the flow-accumulation DAG: 2947; unprocessed: 0.

## Limitations
This is a coarse, procedural macro-relief field, not a measured DEM or geologically simulated surface. One 2° cell spans about 220 km north-south. Bathymetry is a coarse shelf-to-basin approximation from grid distance to land. Priority-Flood conditioning may raise depressions; the conditioned field must not silently replace unconditioned terrain. The provisional 900 m lake level, relief amplitudes and river-corridor widths need review. The raster does not create authoritative watershed polygons, tributaries, discharge, erosion, seasonal flooding or navigation data. No cities, roads, ports or Unity terrain were added.

## Next
Review river/lake controls and the conditioned surface, then refine to 1° or finer before deriving watershed polygons and floodplain extents.
