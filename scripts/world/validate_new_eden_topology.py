#!/usr/bin/env python3
"""Validate the New Eden candidate land/water partition against the 1-degree grid.

Uses only the Python standard library. Run from any directory:
    python scripts/world/validate_new_eden_topology.py
"""

import csv
import json
import sys
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
GRID_PATH = ROOT / "docs/03_WORLD/NEW_EDEN/NEW_EDEN_TERRAIN_HYDROLOGY_GRID_1DEG_0_1.csv"
PARTITION_PATH = ROOT / "docs/03_WORLD/NEW_EDEN/NEW_EDEN_LAND_WATER_PARTITION_CANDIDATE_0_7.geojson"

EXPECTED_CELLS = 64800
EXPECTED_SURFACES = {"land": 11801, "water": 1162, "lake": 20, "ocean": 51817}


def point_in_ring(point, ring):
    """Ray-casting point-in-ring test in the project's lon/lat coordinate space."""
    x, y = point
    inside = False
    for index in range(len(ring)):
        x1, y1 = ring[index]
        x2, y2 = ring[index - 1]
        if (y1 > y) != (y2 > y):
            crossing_x = (x2 - x1) * (y - y1) / (y2 - y1) + x1
            if x < crossing_x:
                inside = not inside
    return inside


def point_in_polygon(point, polygon):
    if not polygon or not point_in_ring(point, polygon[0]):
        return False
    return not any(point_in_ring(point, hole) for hole in polygon[1:])


def point_in_feature(point, feature):
    geometry = feature.get("geometry") or {}
    coordinates = geometry.get("coordinates") or []
    geometry_type = geometry.get("type")
    if geometry_type == "Polygon":
        return point_in_polygon(point, coordinates)
    if geometry_type == "MultiPolygon":
        return any(point_in_polygon(point, polygon) for polygon in coordinates)
    return False


def iter_rings(feature):
    geometry = feature.get("geometry") or {}
    coordinates = geometry.get("coordinates") or []
    if geometry.get("type") == "Polygon":
        for ring in coordinates:
            yield ring
    elif geometry.get("type") == "MultiPolygon":
        for polygon in coordinates:
            for ring in polygon:
                yield ring


def validate_ring(ring, feature_name, errors):
    if len(ring) < 4:
        errors.append(f"{feature_name}: ring has fewer than four coordinates")
        return
    if ring[0] != ring[-1]:
        errors.append(f"{feature_name}: ring is not closed")
    for coordinate in ring:
        if len(coordinate) < 2:
            errors.append(f"{feature_name}: malformed coordinate")
            continue
        lon, lat = coordinate[0], coordinate[1]
        if not (-180 <= lon <= 180 and -90 <= lat <= 90):
            errors.append(f"{feature_name}: coordinate outside lon/lat bounds: {coordinate}")


def main():
    errors = []
    with PARTITION_PATH.open("r", encoding="utf-8") as handle:
        partition = json.load(handle)
    with GRID_PATH.open("r", encoding="utf-8", newline="") as handle:
        rows = list(csv.DictReader(handle))

    if partition.get("type") != "FeatureCollection":
        errors.append("Partition is not a GeoJSON FeatureCollection")

    land_features = [
        feature for feature in partition.get("features", [])
        if (feature.get("properties") or {}).get("feature_type")
        in {"land_polygon", "island_raster_cluster"}
    ]

    for feature in land_features:
        name = (feature.get("properties") or {}).get("name", "unnamed feature")
        for ring in iter_rings(feature):
            validate_ring(ring, name, errors)

    surfaces = Counter(row.get("surface_type", "") for row in rows)
    coordinates = set()
    mismatches = []
    river_channel_cells = 0

    for row_number, row in enumerate(rows, start=2):
        try:
            longitude = float(row["longitude_deg"])
            latitude = float(row["latitude_deg"])
            float(row["surface_elevation_m"])
            float(row["bathymetry_depth_m"])
        except (KeyError, TypeError, ValueError):
            errors.append(f"CSV line {row_number}: invalid coordinate/elevation data")
            continue

        if not (-180 <= longitude < 180 and -90 <= latitude < 90):
            errors.append(f"CSV line {row_number}: coordinate outside grid bounds")
            continue
        if abs((longitude + 179.5) - round(longitude + 179.5)) > 1e-6:
            errors.append(f"CSV line {row_number}: longitude is not a 1-degree cell centre")
        if abs((latitude + 89.5) - round(latitude + 89.5)) > 1e-6:
            errors.append(f"CSV line {row_number}: latitude is not a 1-degree cell centre")

        key = (longitude, latitude)
        if key in coordinates:
            errors.append(f"CSV line {row_number}: duplicate grid coordinate {key}")
        coordinates.add(key)

        if row.get("river_channel_id"):
            river_channel_cells += 1

        point = (longitude, latitude)
        in_candidate_land = any(
            point_in_feature(point, feature) for feature in land_features
        )
        in_grid_land = row.get("surface_type") == "land"
        if in_candidate_land != in_grid_land and len(mismatches) < 20:
            mismatches.append({
                "coordinate": point,
                "grid_surface": row.get("surface_type"),
                "candidate_partition_land": in_candidate_land,
            })

    if len(rows) != EXPECTED_CELLS:
        errors.append(f"Expected {EXPECTED_CELLS} grid rows, found {len(rows)}")
    if len(coordinates) != EXPECTED_CELLS:
        errors.append(f"Expected {EXPECTED_CELLS} unique coordinates, found {len(coordinates)}")

    for surface, expected in EXPECTED_SURFACES.items():
        actual = surfaces.get(surface, 0)
        if actual != expected:
            errors.append(f"Expected {expected} {surface} cells, found {actual}")

    if river_channel_cells != 248:
        errors.append(f"Expected 248 river-channel cells, found {river_channel_cells}")
    if mismatches:
        errors.append("Grid/partition cell-centre mismatch detected")

    report = {
        "grid_rows": len(rows),
        "unique_grid_coordinates": len(coordinates),
        "surface_counts": dict(sorted(surfaces.items())),
        "river_channel_cells": river_channel_cells,
        "candidate_land_features": len(land_features),
        "cell_center_mismatches": mismatches,
        "candidate_partition_status": "NOT_APPROVED_CANON",
        "errors": errors,
    }
    print(json.dumps(report, ensure_ascii=False, indent=2))
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
