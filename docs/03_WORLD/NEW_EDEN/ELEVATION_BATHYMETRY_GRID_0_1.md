# NEW EDEN — elevation & bathymetry grid 0.1

**Status:** DESIGN DATASET 0.1 — first procedural height/depth field derived from the coordinate geometry 0.3. Not an approved final terrain model and not imported into Unity.

## Dataset
- Source geometry: `NEW_EDEN_PHYSICAL_MAP_0_3.geojson`.
- Data file (working artifact): `new_eden_elevation_bathymetry_0_1.csv`.
- Global regular grid: 2° × 2° cell spacing; sample coordinates are cell centres.
- Coordinate order: longitude, latitude; longitude −179°…+179°, latitude −89°…+89°.
- Land values are elevation in metres above the reference sea level; ocean values are negative depth in metres.
- Columns: `longitude_deg, latitude_deg, surface_type, region, elevation_m_or_depth_m`.

## Terrain intent encoded
- Eden: elevated north-eastern mountain arc, foothills, a lower central valley/basin, and a lower southern plain toward the Inner Sea.
- Veres: moderate inland uplands and lower river corridors.
- Targon: dominant north–south central mountain spine, with lower western/eastern regions.
- Auris: broad low-relief steppe interior and modest coastal uplands.
- Ocean: deep open basins with shallower continental shelves; a broad southern shelf is represented around Auris.

## Important limitations
This is a deterministic, hand-authored procedural starting field, not a measured planetary DEM. The 2° grid is deliberately coarse and suitable only for macro-scale planning. Coastline rasterization follows the draft 0.3 polygons, so shoreline cells are approximate. River valleys are not yet hydrologically carved, the Inner Sea, Upper Basin Lake and Southern Sea are now represented as separate draft water polygons in the source GeoJSON, and no erosion, tectonics, soil, or local terrain detail is simulated. The grid must be validated against the river network and coastlines before it becomes canonical.

## Next data work
1. Convert overlay water polygons into a topologically partitioned land/water coverage, including explicit coastline boundaries.
2. Refine the elevation grid to 1° or finer after the macro topography is approved.
3. Derive drainage basins and enforce downhill river profiles.
4. Add named mountain ranges, passes, plateaus, plains, and shelf/deep-ocean regions.
5. Export a Unity-friendly heightmap format only after coordinate orientation and world scale are fixed.
