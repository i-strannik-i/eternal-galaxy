# NEW EDEN — terrain and drainage grid validation 0.2

The 2° raster was regenerated after moving four river endpoints to coastal water: the western and southern Veres outlets, and the eastern and western Targon outlets. The six profile paths now terminate at water or at the boundary of the Southern Sea overlay. The grid combines land classification, explicit sea/lake masks, procedural relief, river-profile valley constraints, approximate bathymetry, Priority-Flood conditioning, D8 flow directions and upstream-cell accumulation.

This remains a macro-scale design dataset, not a measured DEM or a final terrain model. The 900 m Upper Basin Lake level is provisional. The conditioned surface is a drainage aid and must remain distinct from the original terrain heights. At 2° resolution, river channels and outlet cells are generalized.

Exact watershed polygons and floodplain extents are not generated from this coarse grid. The next stage is to inspect river/lake control points and refine the elevation/water-mask resolution before polygonizing basins.
