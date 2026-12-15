# NEW EDEN — terrain, water mask, D8 drainage & catchment grid 0.2

**Status:** DESIGN DATASET 0.2 — procedural macro grid, not a final terrain model and not imported into Unity.

## Grid and conventions
- Global grid: 2° × 2°, 180 × 90 = 16,200 cell centres.
- Centres: longitude −179°…+179°, latitude −89°…+89°.
- Land elevation is metres above mean sea level.
- Ocean/sea surface is 0 m; bathymetry is stored separately as positive depth.
- Upper Basin Lake is provisionally assigned a 900 m water surface. This is a working assumption, not approved canon; lake-bed depth is unassigned.
- Water masks override continent polygons at cell centres. This is a raster classification rule, not a vector coastline partition.

## Terrain and drainage
Six river profiles are rasterized into connected 8-neighbour channel paths. Channel cells carry river IDs, exact profile bed elevations at sampled station cells, and forced downstream D8 directions. Four Veres/Targon outlets terminate in ocean cells; the Eden main river enters the Inner Sea and the Auris seasonal stream enters the Southern Sea overlay. Remaining land cells use Priority-Flood-conditioned D8 routing. Flow accumulation counts upstream land cells, including the cell itself.

## CSV fields
`longitude_deg, latitude_deg, surface_type, region, surface_elevation_m, bathymetry_depth_m, conditioned_elevation_m, flow_direction_d8, flow_accumulation_cells, river_channel_id, drainage_basin_id`
- `surface_type`: land, ocean, water (sea), lake.
- `surface_elevation_m`: land height, 0 m sea surface, or provisional lake surface.
- `bathymetry_depth_m`: approximate depth below sea surface; blank for lake pending a separate lake-bed model; 0 for land.
- `conditioned_elevation_m`: Priority-Flood conditioned land surface used for flow routing; blank on water.
- `flow_direction_d8`: compass direction to the downstream neighbour; `SINK` if no downstream target was found.
- `flow_accumulation_cells`: upstream land-cell count including the cell itself.
- `river_channel_id`: rasterized major river channel, blank outside a major channel.
- `drainage_basin_id`: first-pass basin assignment propagated upstream through the D8 network. Major rivers have dedicated basin IDs; residual local/coastal catchments are grouped by continent or receiving water body.

## Validation
- Grid cells: 16,200; land cells: 2947.
- Land cells with a D8 target: 2947; sinks or invalid directions: 0.
- Land cells included in the acyclic D8 traversal: 2947; unprocessed/cyclic: 0.
- Land cells without a basin assignment: 0.
- Maximum upstream accumulation: 293 cells.
- Catchment classes: 14; see `NEW_EDEN_DRAINAGE_BASIN_RASTER_0_1.csv`.

## Limitations
This is a coarse, procedural macro-relief field, not a measured DEM or geologically simulated surface. One 2° cell spans about 220 km north-south. Bathymetry is a coarse shelf-to-basin approximation from grid distance to land. Priority-Flood conditioning may raise depressions; the conditioned field must not silently replace unconditioned terrain. The provisional 900 m lake level, relief amplitudes and river-corridor widths need review. The raster catchments are not authoritative vector watershed polygons and do not simulate discharge, erosion, seasonal flooding or navigation. No cities, roads, ports or Unity terrain were added.

## Next
Review the raster catchments and lake outlet, then refine to 1° or finer before polygonizing watershed boundaries and floodplain extents.
