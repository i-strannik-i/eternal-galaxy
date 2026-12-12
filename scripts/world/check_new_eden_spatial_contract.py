#!/usr/bin/env python3
"""Read-only comparison of New Eden spatial data for the V1 orbit diagnostic."""

import csv
import hashlib
import json
import math
from pathlib import Path

from validate_new_eden_topology import (
    build_land_spatial_index,
    point_in_feature,
    point_in_indexed_polygons,
)

ROOT = Path(__file__).resolve().parents[2]
WORLD = Path("docs/03_WORLD/NEW_EDEN")
RESOURCES = Path("Assets/Resources/World")
SOURCES = {
    "geometry": WORLD / "NEW_EDEN_PHYSICAL_MAP_0_3.geojson",
    "partition": WORLD / "NEW_EDEN_LAND_WATER_PARTITION_CANDIDATE_0_7.geojson",
    "dem": WORLD / "NEW_EDEN_TERRAIN_HYDROLOGY_GRID_1DEG_0_1.csv",
    "base_mask": RESOURCES / "NEW_EDEN_TOPOLOGY_MASK_0_5DEG_0_1.json",
    "relocation_mask": RESOURCES / "NEW_EDEN_TOPOLOGY_MASK_GROUP5_RELOCATION_CANDIDATE_0_1.json",
}
MASK_SURFACE = dict.fromkeys("WS", "water") | {"O": "ocean", "L": "land", "K": "lake"}
DRAFT_TYPES = {
    "continent": "land", "island_group": "land",
    "inland_sea": "water", "southern_sea": "water", "lake": "lake",
}
ROI = (88, -36, 106, -26)
TARGET = (96, -31)


def normalize(longitude, latitude):
    if not math.isfinite(longitude) or not math.isfinite(latitude) or not -90 <= latitude <= 90:
        raise ValueError("Expected finite longitude and latitude within [-90, 90]")
    longitude = math.fmod(longitude, 360)
    if longitude < -180:
        longitude += 360
    if longitude >= 180:
        longitude -= 360
    return longitude, latitude


def grid_index(longitude, latitude, step):
    if step not in (0.5, 1):
        raise ValueError("Only the existing 0.5- and 1-degree grids are supported")
    longitude, latitude = normalize(longitude, latitude)
    if abs(latitude) == 90:
        raise ValueError("The exact pole has no raster sample")
    return math.floor(longitude / step) + int(180 / step), math.floor(latitude / step) + int(90 / step)


def to_xyz(longitude, latitude, radius=1.0):
    longitude, latitude = normalize(longitude, latitude)
    if not math.isfinite(radius) or radius <= 0:
        raise ValueError("Diagnostic radius must be positive and finite")
    if abs(latitude) == 90:
        return 0.0, math.copysign(radius, latitude), 0.0
    lon, lat = math.radians(longitude), math.radians(latitude)
    return (radius * math.cos(lat) * math.cos(lon), radius * math.sin(lat),
            radius * math.cos(lat) * math.sin(lon))


def from_xyz(x, y, z):
    horizontal = math.hypot(x, z)
    radius = math.hypot(horizontal, y)
    if not math.isfinite(radius) or radius == 0:
        raise ValueError("Expected a nonzero finite vector")
    latitude = math.degrees(math.atan2(y, horizontal))
    longitude = None if horizontal == 0 else normalize(math.degrees(math.atan2(z, x)), latitude)[0]
    return longitude, latitude, radius


def centre(x, y, step):
    return -180 + (x + 0.5) * step, -90 + (y + 0.5) * step


def read_json(source):
    return json.loads((ROOT / SOURCES[source]).read_text(encoding="utf-8-sig"))


def load_dem():
    cells = {}
    with (ROOT / SOURCES["dem"]).open(encoding="utf-8-sig", newline="") as stream:
        for row in csv.DictReader(stream):
            point = (float(row["longitude_deg"]), float(row["latitude_deg"]))
            key = grid_index(*point, 1)
            if point != centre(*key, 1) or key in cells:
                raise ValueError(f"Invalid or duplicate DEM centre {point}")
            cells[key] = row
    if len(cells) != 64_800:
        raise ValueError("Incomplete DEM")
    return cells


def load_mask(source):
    mask = read_json(source)
    metadata = ("width", "height", "resolution_degrees", "longitude_center_start", "latitude_center_start")
    if tuple(mask[k] for k in metadata) != (720, 360, 0.5, -179.75, -89.75):
        raise ValueError(f"Unexpected grid in {source}")
    rows = mask["rows"]
    if len(rows) != 360 or any(len(row) != 720 or set(row) - MASK_SURFACE.keys() for row in rows):
        raise ValueError(f"Invalid rows in {source}")
    return mask


def draft_indexes(features):
    return {
        label: build_land_spatial_index([
            feature for feature in features if DRAFT_TYPES.get(feature["properties"]["feature_type"]) == label
        ])
        for label in ("lake", "water", "land")
    }


def draft_surface(matches):
    present = set(matches)
    return next((label for label in ("lake", "water", "land") if label in present), "ocean")


def add_comparison(matrices, name, first, second, point):
    matrix = matrices.setdefault(name, {"matches": 0, "differences": {}})
    if first == second:
        matrix["matches"] += 1
        return
    key = f"{first}->{second}"
    matrix["differences"].setdefault(key, []).append(point)


def orbit_sample(point, dem, masks, geometry, partition):
    x, y = grid_index(*point, 0.5)
    column, row = grid_index(*point, 1)
    cell = dem[column, row]
    return {
        "point": list(point), "xyz": to_xyz(*point),
        "dem_center": centre(column, row, 1), "dem": cell["surface_type"], "region": cell["region"],
        "relief": {k: cell[k] for k in ("surface_elevation_m", "bathymetry_depth_m")},
        "masks": {name: mask["rows"][y][x] for name, mask in masks.items()},
        "vectors": {
            name: [f["properties"]["name"] for f in features if point_in_feature(point, f)]
            for name, features in (("geometry", geometry), ("partition", partition))
        },
    }


def near_points():
    west, south, east, north = ROI
    return [centre(x, y, 0.5) for y in range((south + 90) * 2, (north + 90) * 2)
            for x in range((west + 180) * 2, (east + 180) * 2)]


def project(point, distance):
    """Project to a focal-length-one camera looking at the centre, north up."""
    lon, lat = map(math.radians, TARGET)
    view = to_xyz(*TARGET)
    east = (-math.sin(lon), 0, math.cos(lon))
    north = (-math.sin(lat) * math.cos(lon), math.cos(lat), -math.sin(lat) * math.sin(lon))
    depth = distance - sum(a * b for a, b in zip(point, view))
    return [sum(a * b for a, b in zip(point, axis)) / depth for axis in (east, north)]


def run():
    dem = load_dem()
    masks = {name: load_mask(name) for name in ("base_mask", "relocation_mask")}
    geometry = read_json("geometry")["features"]
    partition = read_json("partition")["features"]
    partition_land = [f for f in partition if f["properties"]["feature_type"] in
                      {"land_polygon", "island_raster_cluster"}]
    draft = draft_indexes(geometry)
    land_index = build_land_spatial_index(partition_land)
    matrices = {}
    for (x, y), row in sorted(dem.items()):
        index = y * 360 + x
        point = centre(x, y, 1)
        dem_class = row["surface_type"]
        raw = draft_surface(label for label, buckets in draft.items()
                            if point_in_indexed_polygons(point, buckets[index]))
        candidate_land = point_in_indexed_polygons(point, land_index[index])
        add_comparison(matrices, "dem_to_geometry_1deg", dem_class, raw, point)
        add_comparison(matrices, "dem_to_partition_land_1deg", dem_class == "land", candidate_land, point)

    west, south, east, north = ROI
    l0 = {}
    for y, (base, moved) in enumerate(zip(masks["base_mask"]["rows"], masks["relocation_mask"]["rows"])):
        for x, (original, relocated) in enumerate(zip(base, moved)):
            point = centre(x, y, 0.5)
            if west <= point[0] < east and south <= point[1] < north:
                l0[point] = orbit_sample(point, dem, masks, geometry, partition)
            parent = dem[x // 2, y // 2]["surface_type"]
            add_comparison(matrices, "base_to_relocation_05deg", original, relocated, point)
            add_comparison(matrices, "dem_parent_to_base_05deg", parent, MASK_SURFACE[original], point)
            add_comparison(matrices, "dem_parent_to_relocation_05deg", parent, MASK_SURFACE[relocated], point)

    l1 = {point: orbit_sample(point, dem, masks, geometry, partition) for point in near_points()}
    mismatched_orbit = [point for point in sorted(l0.keys() | l1.keys()) if l0.get(point) != l1.get(point)]
    anchor = to_xyz(*TARGET)
    max_round_trip = 0.0
    for point in l1:
        lon, lat, _ = from_xyz(*to_xyz(*point))
        max_round_trip = max(max_round_trip, abs(lon - point[0]), abs(lat - point[1]))
    seam_checks = sum(
        to_xyz(-180, lat) == to_xyz(180, lat) and grid_index(-180, lat, 0.5) == grid_index(180, lat, 0.5)
        for lat in (-89.75 + index * 0.5 for index in range(360))
    )
    pole_checks = sum(
        to_xyz(lon, lat) == (0, math.copysign(1, lat), 0)
        for lon in (-179.75 + index * 0.5 for index in range(720)) for lat in (-90, 90)
    )

    return {
        "schema_version": 1,
        "sources": {name: {"path": path.as_posix(), "checkout_sha256": hashlib.sha256((ROOT / path).read_bytes()).hexdigest()}
                    for name, path in SOURCES.items()},
        "source_counts": {"geometry_features": len(geometry), "partition_features": len(partition),
                          "partition_land_features": len(partition_land), "dem_cells": len(dem), "mask_cells_each": 259_200},
        "comparisons": matrices,
        "orbit": {
            "roi_wsen": ROI, "target_lon_lat": TARGET, "radius_model": 1, "camera_distances": [5, 2],
            "l0_global_mask_centres": 259_200, "l0_roi_samples": len(l0), "l1_roi_samples": len(l1),
            "mismatched_samples": mismatched_orbit, "target_projection_l0": project(anchor, 5),
            "target_projection_l1": project(anchor, 2), "max_round_trip_error_degrees": max_round_trip,
            "seam_checks": seam_checks, "pole_checks": pole_checks,
            "controls": [
                {"sample": l1[point], "l0_projection": project(l0[point]["xyz"], 5),
                 "l1_projection": project(l1[point]["xyz"], 2)}
                for point in ((89.75, -29.75), (90.25, -29.75), (101.25, -30.25))
            ],
        },
    }


def main():
    report = run()
    print(json.dumps(report, ensure_ascii=True, sort_keys=True, separators=(",", ":"), allow_nan=False))
    orbit = report["orbit"]
    passed = (orbit["l0_roi_samples"] == orbit["l1_roi_samples"] == 720 and not orbit["mismatched_samples"]
              and orbit["seam_checks"] == 360 and orbit["pole_checks"] == 1440
              and orbit["max_round_trip_error_degrees"] < 1e-10
              and all(abs(axis) < 1e-12 for key in ("target_projection_l0", "target_projection_l1") for axis in orbit[key]))
    return 0 if passed else 1


if __name__ == "__main__":
    raise SystemExit(main())
