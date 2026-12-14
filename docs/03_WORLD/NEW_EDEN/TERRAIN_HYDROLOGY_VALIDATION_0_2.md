# NEW EDEN — terrain and drainage grid validation 0.2

The 2° raster contains six connected, rasterized major river paths. Their sampled station cells match the authored longitudinal-profile bed elevations; four Veres/Targon outlets terminate in ocean cells, the Eden river enters the Inner Sea, and the Auris seasonal stream enters the Southern Sea overlay.

D8 directions were corrected for the latitude-row orientation and the major river channels are constrained to flow downstream along their rasterized paths. A first-pass drainage-basin assignment was propagated upstream through the D8 network. The grid resolves 14 macro catchment classes, with 0 unassigned land cells and 0 cells not included in the acyclic flow traversal.

This is still a 2° macro-scale design dataset, not a measured DEM or final terrain model. The 900 m Upper Basin Lake level is provisional. The conditioned surface remains distinct from original terrain heights. Catchment IDs are raster classifications, not final vector watershed polygons.
