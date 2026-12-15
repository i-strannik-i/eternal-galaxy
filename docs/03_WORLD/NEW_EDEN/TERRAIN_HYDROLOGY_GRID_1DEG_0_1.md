# NEW EDEN — 1° terrain, water mask, drainage & catchment grid 0.1

**Status:** DESIGN DATASET 0.1 — first 1° refinement of the 2° macro grid. Not final planetary DEM; not imported into Unity.

## Grid
- Global grid: 1° × 1°, 360 × 180 = 64,800 cell centres.
- Centres: longitude −179.5°…+179.5°, latitude −89.5°…+89.5°.
- Land height in metres above mean sea level; sea surface 0 m; bathymetry stored separately as positive depth.
- Upper Basin Lake surface remains provisionally 900 m; lake-bed depth is not assigned.
- The same authored continental relief model and six longitudinal river profiles constrain the grid.

## Hydrology
- Six major river paths are rasterized as connected 8-neighbour channels.
- Channel cells carry river IDs and forced downstream D8 directions.
- Priority-Flood conditions the remaining land surface; D8 selects the steepest downhill neighbour elsewhere.
- Flow accumulation and first-pass basin IDs are propagated over the D8 graph.
- Basin summary: `NEW_EDEN_DRAINAGE_BASIN_RASTER_1DEG_0_1.csv`.

## Validation
- Land cells: 11801; channel cells: 248.
- Land elevation range: 13…2919 m.
- D8 sinks: 0; Priority-Flood unreachable land cells: 0.
- Cells processed in the acyclic D8 traversal: 11801; cells in a separate DAG check: 11801.
- Unassigned basin cells: 0; basin classes: 14.
- Maximum accumulation: 1110 cells.

## Limitations
This remains a deterministic procedural model, not measured elevation or bathymetry. A 1° cell is still roughly 111 km north-south and cannot resolve playable terrain, river widths, local floodplains or detailed coastlines. The water polygons remain overlay features rather than a topologically partitioned land/water coverage. Priority-Flood conditioned elevations are analysis values, not automatically the final terrain surface. The 900 m lake level and relief parameters remain provisional.

## Next
Review basin continuity and the lake outlet, resolve vector coastline topology, then refine selected regions to gameplay scale before generating final watershed and floodplain polygons.
