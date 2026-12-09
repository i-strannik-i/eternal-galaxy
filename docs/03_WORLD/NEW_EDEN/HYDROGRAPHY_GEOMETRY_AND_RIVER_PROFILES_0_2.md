# NEW EDEN — hydrography geometry and river profiles 0.2

**Status:** DESIGN DATASET 0.2. This work extends the approved spatial concept and the coordinate draft 0.3. It is not final hydrological canon and has not been imported into Unity.

## Water geometry added
The GeoJSON map now includes separate draft water features:
- Inner Sea of Eden — enclosed inland-water polygon.
- Upper Eden Basin Lake — lake polygon in the upper basin.
- Southern Sea of Auris — broad southern marine polygon with a shallow-shelf planning intent.
- Eastern outlet strait of the Inner Sea — schematic centerline.

The features are separate from continent land polygons and carry their own `feature_type` and draft status. Shoreline intersections and polygon topology still require GIS validation; this pass establishes explicit named water bodies in the data model.

## River longitudinal profiles
`NEW_EDEN_RIVER_LONGITUDINAL_PROFILES_0_1.csv` defines 29 ordered control stations for six rivers:
- Eden main river: source highlands → upper basin → central valley → Inner Sea.
- Veres western and southern rivers: descending inland courses to separate coastal outlets.
- Targon eastern and western rivers: descend from the central divide toward opposite coasts.
- Auris seasonal river: steppe interior toward the Southern Sea.

Each station has longitude, latitude, cumulative approximate distance from source, bed elevation, flow regime, and outlet. Elevations descend monotonically downstream in this draft profile. Distances use a local equirectangular approximation and are not surveyed river lengths.

## Hydrological constraints
1. Every perennial river must remain connected to its stated outlet.
2. River bed elevation must not rise downstream except where an explicit lake/reservoir or engineered control is documented.
3. Main channels should follow terrain valleys; watershed divides must not be crossed accidentally.
4. Seasonal Auris channels may terminate in inland sinks in later regional detail; the current main channel is an illustrative outlet route.
5. The Inner Sea outlet must remain a navigable natural strait, not a land bridge.
6. Lakes and seas must be excluded from land elevation samples when generating final terrain masks.

## Remaining work
- Validate all water polygons against coastline and continent polygons using GIS topology checks.
- Carve river valleys into the elevation grid and reconcile source elevations with the macro terrain.
- Add tributaries, drainage basin polygons, wetlands, floodplains, and seasonal flow metadata.
- Refine the coarse 2° elevation/bathymetry grid after macro-scale drainage is accepted.
- Produce Unity-ready terrain and water masks only after world dimensions and map orientation are fixed.
