# NEW EDEN — hydrography topology & water masks 0.3

**Status:** DESIGN DATA / VALIDATION REPORT. Not approved final geography; not a Unity implementation.

## Work completed
- Six river axes are stored as `river_centerline` features and linked to the longitudinal profile dataset.
- All 29 profile stations are stored as GeoJSON points with coordinates, chainage, channel-bed elevation, flow regime and outlet.
- Inner Sea of Eden, Upper Basin Lake and Southern Sea of Auris are explicit water-mask features; water surfaces are separate from bed/bathymetry.
- Four river outlets were corrected to coastal water: Veres west `(-93, -4)`, Veres south `(-62, -26)`, Targon east `(101, -12)`, Targon west `(53, 7)`. Eden enters the Inner Sea at `(17, 18)`; the Auris seasonal stream reaches the Southern Sea overlay at `(43, -51)`.
- The six river paths were rasterized into connected 8-neighbour channel cells. The 2° grid contains 124 channel cells, with river IDs and downstream D8 directions.
- The 29 profile station cells match their authored bed elevations exactly in the raster. The six channel paths terminate in the intended water masks/ocean cells.

## Geometry checks performed
A lightweight coordinate-space check was run on the polygon rings:
- 14 polygon rings checked (four continents, seven island groups, three water bodies).
- No self-crossings were detected by the segment-intersection check.
- Water polygons still overlap the continent outlines as a draft overlay representation. The GeoJSON is not yet a topologically partitioned land/water coverage.
- No formal GIS validity, polygon clipping, shared-boundary, sliver, antimeridian or geodesic validation has been run.
- The eastern strait remains schematic and still needs an exact intersection test against the sea boundary.

## Raster drainage validation
- Global grid: 2° × 2°, 16,200 cells; 2,947 land cells.
- Priority-Flood reached all land cells.
- D8 routing has no unresolved sinks; all 2,947 land cells were included in the acyclic flow-accumulation traversal.
- Maximum upstream accumulation: 293 land cells.
- First-pass drainage assignments cover all land cells in 14 raster catchment classes: six major-river basins plus local/coastal residual groups and the upper-lake local catchment.
- These are raster assignments, not authoritative vector watershed boundaries. At 2° resolution, basin edges are generalized.

## Water-mask and elevation rules
1. The land surface grid carries explicit `surface_type` and water-body classification.
2. Ocean/sea surface reference is 0 m mean sea level; bathymetry is stored separately as positive depth.
3. The Upper Basin Lake has a provisional 900 m surface level. This is a working assumption pending lake-outlet review; lake-bed depth remains unset.
4. Water masks override continent polygons at grid cell centres. This is not a substitute for shared vector coastlines or shoreline-cell handling at finer resolution.
5. The 2° grid is for macro drainage inspection only, not final coastlines, river gameplay, floodplains or terrain import.

## Catchments and floodplains
The first-pass catchment raster follows the six river channels and assigns residual local drainage to broad coastal groups by continent/receiving water. See `NEW_EDEN_DRAINAGE_BASIN_RASTER_0_1.csv` and `DRAINAGE_BASINS_AND_FLOODPLAIN_PRIORITIES_0_2.md`.

Floodplain, wetland and tributary polygons have not been fabricated. They require a finer DEM, explicit shoreline topology, seasonal discharge assumptions and regional review.

## 1° refinement
A second grid was generated at 1° × 1° resolution (64,800 cells; 11,801 land cells). It contains 248 connected raster channel cells, all 29 profile station cells match their authored bed elevations, all six outlets fall in water cells, and all land cells receive a basin assignment. The D8 network has no unresolved sinks; maximum accumulation is 1,110 cells. This is still a macro-scale raster, not final playable terrain or authoritative vector basin geometry. See `TERRAIN_HYDROLOGY_GRID_1DEG_0_1.md`, `NEW_EDEN_TERRAIN_HYDROLOGY_GRID_1DEG_0_1.csv` and `NEW_EDEN_DRAINAGE_BASIN_RASTER_1DEG_0_1.csv`.

## Remaining limitations
- The three water polygons are overlays, not holes/clipped partitions in continent polygons. In particular, the Southern Sea coastline is not a shared, exactly matched land/water boundary.
- The eastern strait line still requires formal topology validation.
- The procedural DEM and bathymetry are not measured planetary data; the 900 m lake level and relief amplitudes remain provisional.
- No cities, roads, ports or other infrastructure have been added to the physical map.
- No images were generated or attached.
