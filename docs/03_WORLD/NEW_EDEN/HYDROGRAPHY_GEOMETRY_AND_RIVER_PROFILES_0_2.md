# NEW EDEN — hydrography geometry and river profiles 0.2

**Status:** DESIGN DATASET 0.2. This work extends the approved spatial concept and coordinate draft 0.3. It is not final hydrological canon and has not been imported into Unity.

## Water geometry
The GeoJSON contains separate draft features for the Inner Sea of Eden, Upper Eden Basin Lake, Southern Sea of Auris and the schematic eastern outlet strait. Water polygons remain overlays on the continent outlines; formal GIS topology and exact shared coastlines are still pending.

## River longitudinal profiles
`NEW_EDEN_RIVER_LONGITUDINAL_PROFILES_0_1.csv` defines 29 ordered control stations for six rivers. The cumulative chainages were recalculated with great-circle segment distances after correcting four outlets:
- Eden main river: 4,421.2 km, ending in the Inner Sea.
- Veres western river: 6,190.7 km, outlet moved offshore to `(-93, -4)`.
- Veres southern river: 7,504.3 km, outlet moved offshore to `(-62, -26)`.
- Targon eastern river: 7,757.0 km, outlet moved offshore to `(101, -12)`.
- Targon western river: 3,573.7 km, outlet moved offshore to `(53, 7)`.
- Auris seasonal river: 2,737.0 km, reaching the Southern Sea overlay at `(43, -51)`.

All six profiles have non-increasing bed elevations downstream. The lengths are calculated from the authored control points, not surveyed river lengths.

## Raster integration
The six river lines were rasterized to connected 8-neighbour paths in the 2° terrain/hydrology grid. The 29 station cells match their authored bed elevations. Channel cells carry river IDs and downstream D8 directions. This makes the macro drainage graph continuous at the current grid resolution; it does not model channel width, discharge, tributaries, erosion or seasonal hydrology.

## Hydrological constraints
1. Every perennial river must remain connected to its stated outlet.
2. River bed elevation must not rise downstream except where an explicit lake/reservoir or engineered control is documented.
3. Main channels should follow terrain valleys; watershed divides must not be crossed accidentally.
4. Seasonal Auris channels may terminate in inland sinks in later regional detail; the current main channel is an illustrative outlet route.
5. The Inner Sea outlet must remain a navigable natural strait, not a land bridge.
6. Lakes and seas must be excluded from land elevation samples when generating final terrain masks.

## Remaining work
- Validate all water polygons against coastline and continent polygons using formal GIS topology checks.
- Review the provisional Upper Basin Lake surface level (900 m) and its outlet.
- Refine the 2° macro grid to 1° or finer before generating vector watershed boundaries.
- Add tributaries, wetlands, floodplains, and seasonal discharge metadata.
- Produce Unity-ready terrain and water masks only after world dimensions and map orientation are fixed.
