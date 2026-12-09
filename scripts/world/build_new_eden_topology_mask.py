#!/usr/bin/env python3
"""Build/check the 0.5-degree topology mask from the candidate GeoJSON partition."""

import json
import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PARTITION_PATH = ROOT / "docs/03_WORLD/NEW_EDEN/NEW_EDEN_LAND_WATER_PARTITION_CANDIDATE_0_7.geojson"
OUTPUT_PATH = ROOT / "Assets/Resources/World/NEW_EDEN_TOPOLOGY_MASK_0_5DEG_0_1.json"

WIDTH = 720
HEIGHT = 360
RESOLUTION = 0.5
LON_START = -179.75
LAT_START = -89.75


def iter_polygons(feature):
    geometry = feature.get("geometry") or {}
    coordinates = geometry.get("coordinates") or []
    if geometry.get("type") == "Polygon":
        yield coordinates
    elif geometry.get("type") == "MultiPolygon":
        yield from coordinates


def point_in_ring(point, ring):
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


def build_spatial_index(features):
    buckets = [[] for _ in range(WIDTH * HEIGHT)]
    for feature in features:
        for polygon in iter_polygons(feature):
            if not polygon or not polygon[0]:
                continue
            outer = polygon[0]
            min_lon = min(point[0] for point in outer)
            max_lon = max(point[0] for point in outer)
            min_lat = min(point[1] for point in outer)
            max_lat = max(point[1] for point in outer)

            min_x = max(0, int(math.ceil((min_lon - LON_START) / RESOLUTION - 1e-9)))
            max_x = min(WIDTH - 1, int(math.floor((max_lon - LON_START) / RESOLUTION + 1e-9)))
            min_y = max(0, int(math.ceil((min_lat - LAT_START) / RESOLUTION - 1e-9)))
            max_y = min(HEIGHT - 1, int(math.floor((max_lat - LAT_START) / RESOLUTION + 1e-9)))

            bounds = (min_lon, min_lat, max_lon, max_lat)
            for row in range(min_y, max_y + 1):
                offset = row * WIDTH
                for column in range(min_x, max_x + 1):
                    buckets[offset + column].append((bounds, polygon))
    return buckets


def indexed_hit(point, candidates):
    x, y = point
    for bounds, polygon in candidates:
        min_lon, min_lat, max_lon, max_lat = bounds
        if min_lon <= x <= max_lon and min_lat <= y <= max_lat:
            if point_in_polygon(point, polygon):
                return True
    return False


def classify_candidates(point, candidates):
    if indexed_hit(point, candidates.get("K", [])):
        return "K"
    if indexed_hit(point, candidates.get("W", [])):
        return "W"
    if indexed_hit(point, candidates.get("S", [])):
        return "S"
    if indexed_hit(point, candidates.get("L", [])):
        return "L"
    return "O"


def classify_point(point, indexes):
    longitude, latitude = point
    column_index = int(round((longitude - LON_START) / RESOLUTION))
    row_index = int(round((latitude - LAT_START) / RESOLUTION))
    if not (0 <= column_index < WIDTH and 0 <= row_index < HEIGHT):
        raise ValueError("Point is outside the topology mask grid")
    cell_index = row_index * WIDTH + column_index
    candidates = {
        code: indexes[code][cell_index]
        for code in ("K", "W", "S", "L")
    }
    return classify_candidates(point, candidates)


def generate_payload(partition):
    features_by_type = {}
    for feature in partition.get("features", []):
        feature_type = (feature.get("properties") or {}).get("feature_type", "")
        features_by_type.setdefault(feature_type, []).append(feature)

    indexes = {
        "L": build_spatial_index(
            features_by_type.get("land_polygon", [])
            + features_by_type.get("island_raster_cluster", [])
        ),
        "W": build_spatial_index(features_by_type.get("connected_water_polygon", [])),
        "K": build_spatial_index(features_by_type.get("lake_polygon", [])),
        "S": build_spatial_index(features_by_type.get("coastal_water_polygon", [])),
    }

    counts = {"O": 0, "L": 0, "W": 0, "K": 0, "S": 0}
    rows = []
    for row_index in range(HEIGHT):
        latitude = LAT_START + row_index * RESOLUTION
        row = []
        for column_index in range(WIDTH):
            longitude = LON_START + column_index * RESOLUTION
            code = classify_point((longitude, latitude), indexes)
            row.append(code)
            counts[code] += 1
        rows.append("".join(row))

    payload = {
        "version": "0.1",
        "status": "candidate_not_approved",
        "source": "NEW_EDEN_LAND_WATER_PARTITION_CANDIDATE_0_7.geojson",
        "resolution_degrees": RESOLUTION,
        "width": WIDTH,
        "height": HEIGHT,
        "longitude_center_start": LON_START,
        "latitude_center_start": LAT_START,
        "legend": {
            "O": "ocean",
            "L": "land",
            "W": "connected_inland_water",
            "K": "lake",
            "S": "southern_coastal_sea",
        },
        "rows": rows,
    }
    return payload, counts


def main():
    with PARTITION_PATH.open("r", encoding="utf-8") as handle:
        partition = json.load(handle)

    payload, counts = generate_payload(partition)
    generated = json.dumps(payload, ensure_ascii=False, indent=2) + "\n"

    if "--check" in sys.argv:
        if not OUTPUT_PATH.exists():
            print(f"Missing generated topology mask: {OUTPUT_PATH}", file=sys.stderr)
            return 1
        existing = OUTPUT_PATH.read_text(encoding="utf-8")
        if existing != generated:
            print("Topology mask is stale. Run build_new_eden_topology_mask.py to regenerate it.", file=sys.stderr)
            return 1
        print(json.dumps({"mask": str(OUTPUT_PATH.relative_to(ROOT)), "counts": counts, "status": "MATCH"}, ensure_ascii=False))
        return 0

    OUTPUT_PATH.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT_PATH.write_text(generated, encoding="utf-8")
    print(json.dumps({"mask": str(OUTPUT_PATH.relative_to(ROOT)), "counts": counts, "status": "WRITTEN"}, ensure_ascii=False))
    return 0


if __name__ == "__main__":
    sys.exit(main())
