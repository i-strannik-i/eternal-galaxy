# NEW EDEN — hydrography topology & water masks 0.3

**Status:** DESIGN DATA / VALIDATION REPORT. Not approved final geography; not a Unity implementation.

## Work completed
- Normalized the six river axes in the GeoJSON as `river_centerline` features and linked each to its longitudinal profile dataset.
- Added all 29 profile stations as GeoJSON Point features with coordinates, chainage, channel-bed elevation, flow regime and outlet.
- Marked the Inner Sea of Eden, Upper Basin Lake and Southern Sea of Auris as explicit water-mask features. Water surface and bed/bathymetry are separate concepts; water must not be assigned terrain elevation as if it were land.
- Added a compact water-body registry in `NEW_EDEN_WATER_MASK_0_1.csv`.

## Geometry checks performed
A lightweight coordinate-space check was run on all polygon rings in the current GeoJSON:
- 14 polygon rings checked (four continents, seven island groups, three water bodies).
- No self-crossings were detected in those rings by the segment-intersection check.
- Water/land vertex tests report overlaps between the three water polygons and their containing/coastal continent outlines. This is expected for the current *overlay* representation of inland/coastal water, but it means the GeoJSON is not yet a topologically partitioned land/water coverage.
- No formal GIS validity, polygon clipping, shared-boundary, sliver, antimeridian or geodesic validation has been run.

## River-profile consistency
- Six river centerlines and 29 profile stations are present in the GeoJSON.
- The CSV profile chainages increase downstream and the channel-bed elevations are non-increasing toward the outlets.
- This is an authored macro-scale design dataset, not a hydrodynamic solution. The profiles have not yet been checked against the raster/DEM surface, local slopes, tributaries, or catchment boundaries.

## Water-mask and elevation rules
1. The land surface grid must carry an explicit `surface_type` / water-mask classification.
2. Ocean and sea surface reference is 0 m mean sea level; bathymetry is stored separately as positive depth below the water surface (or a clearly documented negative elevation convention), never confused with land height.
3. Inland lakes need their own water-surface elevation. It must be set from the lake outlet and drainage model; do not assume 0 m.
4. Cells intersecting the Inner Sea, lake or Southern Sea must not remain classified as ordinary land. Shoreline cells need an explicit mixed/shoreline rule at the chosen grid resolution.
5. The current 2° macro grid is too coarse for final coastlines, rivers, floodplains or gameplay terrain.

## Catchments and floodplains — next design layer
The intended primary drainage regions are:
- Eden: north-eastern divide → upper lake basin → main valley → southern lowland → Inner Sea.
- Veres: western drainage basin and southern drainage basin, each terminating at its own coastal delta.
- Targon: central north–south divide; short western catchments and longer eastern catchments.
- Auris: seasonal interior catchment(s) draining toward the Southern Sea, plus independent humid-coast catchments.

Catchment boundaries, tributaries, wetlands and floodplain polygons are deliberately not fabricated in this pass. They require a DEM with explicit water masks and a drainage-direction pass. The next dataset should derive basin polygons from the elevation surface, then add floodplains around low-gradient river reaches.

## Known limitations
- The three water polygons are currently overlays, not holes/clipped partitions in continent polygons. In particular, the Southern Sea coastline is not yet a shared, exactly matched land/water boundary.
- The eastern strait line is schematic and still needs an exact intersection test against the sea boundary.
- No cities, roads, ports or other infrastructure have been added to the physical map.
- No images were generated or attached.
