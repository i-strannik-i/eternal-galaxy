# NEW EDEN — drainage basins & floodplain priorities 0.1

**Status:** DESIGN PROPOSAL. Conceptual catchment register only; no basin boundaries or floodplain polygons have been generated.

## Catchment structure
The register separates the six already modelled major river systems into seven macro drainage units, including the independent humid-coast catchments of Auris. It follows the approved continental layout and the current river-profile design.

## Floodplain priorities
Priority areas are described by geomorphic setting, not by coordinates:
- Eden: lake outlet, middle river valley, and southern low-gradient reach approaching the Inner Sea.
- Veres: lower western and southern river reaches and their delta plains.
- Targon: eastern plateau foothills and lower valley; narrow western coastal fans and floodplains.
- Auris: seasonal channels, temporary wetlands and low coastal plains; humid-coast river mouths.

## Boundary-generation rule
Do not draw precise catchment polygons from the current coarse hand-authored height field. First establish a consistent land/water mask, then generate flow direction and accumulation from a sufficiently resolved DEM. Enforce the river longitudinal profiles as constraints, inspect sinks and lake outlets, and only then polygonize drainage basins. Floodplain geometry should follow low-gradient reaches and be checked against seasonal discharge assumptions.

## Dataset
`NEW_EDEN_DRAINAGE_BASINS_PROPOSAL_0_1.csv` records the seven macro units, their rivers, outlet intent, boundary status and floodplain priorities.

## Not included
No exact catchment divides, tributaries, wetland boundaries, floodplain extents, city placements, roads, ports, or Unity implementation are defined here.
