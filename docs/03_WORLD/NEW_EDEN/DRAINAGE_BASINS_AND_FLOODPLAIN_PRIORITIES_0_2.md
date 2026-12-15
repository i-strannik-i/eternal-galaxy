# NEW EDEN — drainage basins & floodplain priorities 0.2

**Status:** DESIGN DATASET 0.2 — first-pass raster catchment assignment. Not final vector watershed geography.

## Raster catchment result
The 2° terrain/hydrology grid routes all 2,947 land cells through a complete D8 network. A separate 1° refinement now routes 11,801 land cells and rasterizes 248 major-channel cells; all 29 profile stations match their bed elevations. Six major river paths are connected to their water outlets. The first-pass catchment classification assigns all land cells to 14 classes:
- Six named river catchments: Eden main river; Veres west and south; Targon east and west; Auris seasonal.
- Eden Inner Sea coastal residual and Upper Basin Lake local catchment.
- Auris Southern Sea coastal residual.
- Other coastal drainage groups for Eden, Veres, Targon, Auris and the island groups.

Cell counts by class are recorded in `NEW_EDEN_DRAINAGE_BASIN_RASTER_0_1.csv` and `NEW_EDEN_DRAINAGE_BASIN_RASTER_1DEG_0_1.csv`; per-cell basin IDs are stored in the 2° and 1° terrain/hydrology grids.

## Floodplain priorities
- Eden: Upper Basin Lake outlet, central river valley, and southern low-gradient reach approaching the Inner Sea.
- Veres: lower western and southern river reaches and their delta/coastal plains.
- Targon: eastern plateau foothills and lower valley; narrow western coastal fans and floodplains.
- Auris: seasonal channels, temporary wetlands and low coastal plains; humid-coast river mouths.

These are priorities for later spatial delineation, not mapped floodplain polygons.

## Method and limitations
Basin IDs are propagated upstream through the D8 flow graph. Cells reaching one of the six rasterized major channels inherit that river's basin ID; cells draining directly to water are grouped into local/coastal residual classes. This is a first-pass raster classification at 2° resolution. It does not define authoritative vector divides, tributaries, floodplain extents, seasonal inundation, or hydrodynamic discharge.

The 900 m Upper Basin Lake surface is provisional. The water polygons remain overlays rather than a topologically partitioned land/water coverage. A 1° or finer DEM and formal GIS topology are required before producing final watershed and floodplain polygons.

## Datasets
- `NEW_EDEN_DRAINAGE_BASIN_RASTER_0_1.csv` — catchment class summary.
- `NEW_EDEN_TERRAIN_HYDROLOGY_GRID_0_2.csv` — per-cell terrain, D8 and basin assignment.
- `TERRAIN_HYDROLOGY_GRID_0_2.md` — grid method and validation limits.
