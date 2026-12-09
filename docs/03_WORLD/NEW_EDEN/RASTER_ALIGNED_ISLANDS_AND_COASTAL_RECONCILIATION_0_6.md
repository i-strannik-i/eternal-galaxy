# Raster-aligned island clusters and coastal reconciliation 0.6

**Status:** DERIVED TECHNICAL CANDIDATE / NOT APPROVED CANON.  
**Candidate:** `NEW_EDEN_LAND_WATER_PARTITION_CANDIDATE_0_6.geojson`.  
**Input grid:** `NEW_EDEN_TERRAIN_HYDROLOGY_GRID_1DEG_0_1.csv`.

## Work completed

The 1-degree raster land cells with region `ISLAND` were grouped by four-neighbour connectivity. Six connected components were found, containing 154 cells in total:

| Raster cluster | Cells | Longitude bounds | Latitude bounds |
|---|---:|---|---|
| 1 | 35 | -30.5 … -23.5 | 31.5 … 38.5 |
| 2 | 27 | -33.5 … -28.5 | 21.5 … 27.5 |
| 3 | 26 | 96.5 … 101.5 | -44.5 … -37.5 |
| 4 | 23 | 91.5 … 96.5 | -56.5 … -50.5 |
| 5 | 23 | 88.5 … 93.5 | -34.5 … -28.5 |
| 6 | 20 | -37.5 … -32.5 | 10.5 … 15.5 |

The candidate replaces the hand-drawn island-group polygons with six MultiPolygon features made from exact 1-degree cell footprints. This is a raster-aligned macro-scale shoreline representation, not a detailed coastline.

The DEM does not resolve seven separately identifiable connected island groups: it resolves six connected components. Therefore the candidate does not force an unsupported one-to-one mapping between the seven conceptual island-group names and six raster components. The seven-name conceptual inventory remains a separate world-design concern.

## Full-grid reconciliation

A point-in-polygon check was rerun for all 64,800 cell centres against the four derived continent polygons and six raster-derived island clusters.

| Measure | Result |
|---|---:|
| Raster land cells | 11,801 |
| Land centres inside candidate land | 11,801 |
| Land mismatches | **0** |
| Raster water/ocean cells | 52,999 |
| Water centres outside candidate land | 52,998 |
| Water mismatches | **1** |

The sole remaining mismatch is the Southern Sea cell centred at **19.5°E, 54.5°S**. Its centre falls inside the derived Aурis land polygon, but the four corners of its full 1-degree cell are not all inside that polygon. A full-cell hole would therefore cut across the coast and is not justified. This boundary conflict is recorded, not silently patched.

## Treatment of the previous island conflicts

- The proposed placements of island groups 4 and 5 were not retained as land geometry because they overlapped raster ocean cells.
- The proposed group 2 polygon also overlapped raster ocean cells.
- All raster island land centres are now represented by the six cell-derived clusters.
- No DEM elevations, surface classifications, D8 flow directions, flow accumulation values or drainage basin IDs were changed.

## Validation scope and limitations

- 64,800 cell centres checked.
- All 11,801 land cell centres are represented by candidate land.
- Exactly one water-cell centre remains inside land geometry.
- Island patches are exact 1-degree raster footprints; at this resolution coastlines are visibly quantized and unsuitable as final gameplay shoreline detail.
- This is a planar longitude/latitude point-in-polygon reconciliation, not an ellipsoidal geodesic validation or a full topological union of all global land and water polygons.

## Conclusion

The island/DEM reconciliation improved from 229 mismatches in candidate 0.3 to 125 in candidate 0.4, then to 26 in candidate 0.5, and now to **1** in candidate 0.6. The remaining conflict is the Southern Sea/Auris boundary cell. Candidate 0.6 is a technical proposal only; it does not approve the raster-derived coastlines as final canon.
