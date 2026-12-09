#!/usr/bin/env python3
"""Build a separate, unapproved 0.5-degree candidate with Island Group 5 relocated.

The approved conceptual layout 0.2 is preserved. The baseline mask and 1-degree
DEM are not edited. Only the old raster cluster 5 is removed where it is not
covered by another land feature, and the already documented relocation polygon
from COASTAL_TOPOLOGY_PROPOSAL_0_2 is added as a candidate island group.
"""

import argparse
import json
import math
from collections import deque
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BASE_MASK_PATH = ROOT / "Assets/Resources/World/NEW_EDEN_TOPOLOGY_MASK_0_5DEG_0_1.json"
PARTITION_PATH = ROOT / "docs/03_WORLD/NEW_EDEN/NEW_EDEN_LAND_WATER_PARTITION_CANDIDATE_0_7.geojson"
PROPOSAL_PATH = ROOT / "docs/03_WORLD/NEW_EDEN/NEW_EDEN_COASTAL_TOPOLOGY_PROPOSAL_0_2.geojson"
OUTPUT_PATH = ROOT / "Assets/Resources/World/NEW_EDEN_TOPOLOGY_MASK_GROUP5_RELOCATION_CANDIDATE_0_1.json"

WATER_CODES = frozenset("OWS")
LAND_CODES = frozenset("L")
TARGON_SEED = (89.25, -29.75)
RELOCATED_GROUP_SEED = (101.25, -30.25)
OLD_GROUP_SEED = (90.5, -32.5)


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


def point_in_feature(point, feature):
    return any(point_in_polygon(point, polygon) for polygon in iter_polygons(feature))


def build_spatial_index(features, width, height, longitude_start, latitude_start, resolution):
    buckets = [[] for _ in range(width * height)]
    for feature in features:
        for polygon in iter_polygons(feature):
            if not polygon or not polygon[0]:
                continue
            outer = polygon[0]
            min_lon = min(point[0] for point in outer)
            max_lon = max(point[0] for point in outer)
            min_lat = min(point[1] for point in outer)
            max_lat = max(point[1] for point in outer)

            min_x = max(0, int(math.ceil((min_lon - longitude_start) / resolution - 1e-9)))
            max_x = min(width - 1, int(math.floor((max_lon - longitude_start) / resolution + 1e-9)))
            min_y = max(0, int(math.ceil((min_lat - latitude_start) / resolution - 1e-9)))
            max_y = min(height - 1, int(math.floor((max_lat - latitude_start) / resolution + 1e-9)))

            bounds = (min_lon, min_lat, max_lon, max_lat)
            for row in range(min_y, max_y + 1):
                offset = row * width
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


def remove_old_group_sample(code, in_old_group, covered_by_other_land):
    if in_old_group and not covered_by_other_land:
        if code != "L":
            raise ValueError("Old Island Group 5 footprint is not land in the base mask")
        return "O", True
    return code, False


def add_relocated_group_sample(code, inside_relocation):
    if not inside_relocation:
        return code, False
    if code != "O":
        raise ValueError(
            "Relocated Island Group 5 overlaps a non-ocean mask cell: " + code
        )
    return "L", True


def grid_index(mask, point):
    longitude, latitude = point
    x = int(round((longitude - mask["longitude_center_start"]) / mask["resolution_degrees"]))
    y = int(round((latitude - mask["latitude_center_start"]) / mask["resolution_degrees"]))
    if not (0 <= x < mask["width"] and 0 <= y < mask["height"]):
        raise ValueError("Topology seed is outside the mask")
    return y * mask["width"] + x


def component_from_seed(rows, width, height, seed_index, accepted_codes, diagonals):
    start_y, start_x = divmod(seed_index, width)
    if rows[start_y][start_x] not in accepted_codes:
        raise ValueError("Topology seed does not have an accepted surface code")
    directions = (
        [(dx, dy) for dy in (-1, 0, 1) for dx in (-1, 0, 1) if dx or dy]
        if diagonals else [(1, 0), (-1, 0), (0, 1), (0, -1)]
    )
    seen = {seed_index}
    queue = deque([seed_index])
    while queue:
        index = queue.popleft()
        y, x = divmod(index, width)
        for dx, dy in directions:
            ny = y + dy
            if ny < 0 or ny >= height:
                continue
            nx = (x + dx) % width
            neighbour = ny * width + nx
            if neighbour in seen or rows[ny][nx] not in accepted_codes:
                continue
            seen.add(neighbour)
            queue.append(neighbour)
    return seen


def connected_component_sizes(rows, width, height, accepted_codes, diagonals):
    seen = set()
    sizes = []
    directions = (
        [(dx, dy) for dy in (-1, 0, 1) for dx in (-1, 0, 1) if dx or dy]
        if diagonals else [(1, 0), (-1, 0), (0, 1), (0, -1)]
    )
    for y in range(height):
        for x in range(width):
            start = y * width + x
            if start in seen or rows[y][x] not in accepted_codes:
                continue
            seen.add(start)
            queue = deque([start])
            size = 0
            while queue:
                index = queue.popleft()
                cy, cx = divmod(index, width)
                size += 1
                for dx, dy in directions:
                    ny = cy + dy
                    if ny < 0 or ny >= height:
                        continue
                    nx = (cx + dx) % width
                    neighbour = ny * width + nx
                    if neighbour in seen or rows[ny][nx] not in accepted_codes:
                        continue
                    seen.add(neighbour)
                    queue.append(neighbour)
            sizes.append(size)
    return sorted(sizes, reverse=True)


def build_candidate(base_mask, partition, proposal):
    width, height = base_mask["width"], base_mask["height"]
    resolution = base_mask["resolution_degrees"]
    longitude_start = base_mask["longitude_center_start"]
    latitude_start = base_mask["latitude_center_start"]
    rows = [list(row) for row in base_mask["rows"]]

    old_cluster = next(
        feature for feature in partition["features"]
        if (feature.get("properties") or {}).get("name") == "Island raster cluster 5"
    )
    other_land = [
        feature for feature in partition["features"]
        if (feature.get("properties") or {}).get("feature_type")
        in {"land_polygon", "island_raster_cluster"}
        and feature is not old_cluster
    ]
    relocation = next(
        feature for feature in proposal["features"]
        if (feature.get("properties") or {}).get("name")
        == "Островная группа 5 — предложенное положение"
    )

    old_index = build_spatial_index(
        [old_cluster], width, height, longitude_start, latitude_start, resolution
    )
    other_land_index = build_spatial_index(
        other_land, width, height, longitude_start, latitude_start, resolution
    )
    relocation_index = build_spatial_index(
        [relocation], width, height, longitude_start, latitude_start, resolution
    )

    removed = 0
    preserved_under_other_land = 0
    added = 0

    for y in range(height):
        latitude = latitude_start + y * resolution
        for x in range(width):
            longitude = longitude_start + x * resolution
            point = (longitude, latitude)
            cell_index = y * width + x
            if indexed_hit(point, old_index[cell_index]):
                if indexed_hit(point, other_land_index[cell_index]):
                    preserved_under_other_land += 1
                    continue
                rows[y][x], changed = remove_old_group_sample(
                    rows[y][x], True, False
                )
                removed += int(changed)

    for y in range(height):
        latitude = latitude_start + y * resolution
        for x in range(width):
            longitude = longitude_start + x * resolution
            point = (longitude, latitude)
            cell_index = y * width + x
            if indexed_hit(point, relocation_index[cell_index]):
                rows[y][x], changed = add_relocated_group_sample(
                    rows[y][x], True
                )
                added += int(changed)

    row_strings = ["".join(row) for row in rows]
    counts = {
        code: sum(row.count(code) for row in row_strings)
        for code in "OLWSK"
    }

    targon_component = component_from_seed(
        row_strings, width, height, grid_index(base_mask, TARGON_SEED),
        LAND_CODES, diagonals=True
    )
    relocated_component = component_from_seed(
        row_strings, width, height, grid_index(base_mask, RELOCATED_GROUP_SEED),
        LAND_CODES, diagonals=True
    )
    if targon_component.intersection(relocated_component):
        raise ValueError("Relocated Island Group 5 remains connected to Targon")
    if row_strings[grid_index(base_mask, OLD_GROUP_SEED) // width][
        grid_index(base_mask, OLD_GROUP_SEED) % width
    ] != "O":
        raise ValueError("Old Island Group 5 location was not cleared to ocean")

    water_components = connected_component_sizes(
        row_strings, width, height, WATER_CODES, diagonals=False
    )
    if len(water_components) != 1:
        raise ValueError(
            "Candidate open water is not globally connected: "
            + repr(water_components[:10])
        )

    payload = {
        "version": "0.1",
        "status": "candidate_relocation_not_approved",
        "source": "NEW_EDEN_TOPOLOGY_MASK_0_5DEG_0_1.json",
        "base_partition": "NEW_EDEN_LAND_WATER_PARTITION_CANDIDATE_0_7.geojson",
        "relocation_proposal": "NEW_EDEN_COASTAL_TOPOLOGY_PROPOSAL_0_2.geojson",
        "resolution_degrees": resolution,
        "width": width,
        "height": height,
        "longitude_center_start": longitude_start,
        "latitude_center_start": latitude_start,
        "legend": base_mask["legend"],
        "relocation": {
            "feature": "Островная группа 5 — предложенное положение",
            "old_cluster_feature": "Island raster cluster 5",
            "operation": (
                "Remove the old raster cluster where it is not covered by another "
                "land feature; add the separately documented relocation polygon."
            ),
            "old_cluster_removed_samples": removed,
            "old_cluster_samples_preserved_under_other_land": preserved_under_other_land,
            "relocated_group_added_samples": added,
            "approval": "NOT_APPROVED_CANON",
        },
        "counts": counts,
        "rows": row_strings,
    }

    report = {
        "status": payload["status"],
        "counts": counts,
        "old_cluster_removed_samples": removed,
        "old_cluster_samples_preserved_under_other_land": preserved_under_other_land,
        "relocated_group_added_samples": added,
        "land_components_8_neighbour": connected_component_sizes(
            row_strings, width, height, LAND_CODES, diagonals=True
        ),
        "open_water_components_4_neighbour": water_components,
        "targon_and_relocated_group_separate": True,
    }
    return payload, report


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()

    base_mask = json.loads(BASE_MASK_PATH.read_text(encoding="utf-8"))
    partition = json.loads(PARTITION_PATH.read_text(encoding="utf-8"))
    proposal = json.loads(PROPOSAL_PATH.read_text(encoding="utf-8"))
    payload, report = build_candidate(base_mask, partition, proposal)
    generated = json.dumps(payload, ensure_ascii=False, indent=2) + "\n"

    if args.check:
        if not OUTPUT_PATH.exists():
            raise SystemExit(f"Missing candidate mask: {OUTPUT_PATH}")
        existing = OUTPUT_PATH.read_text(encoding="utf-8")
        if existing != generated:
            existing_lines = existing.splitlines()
            generated_lines = generated.splitlines()
            first_difference = next(
                (
                    index + 1
                    for index, pair in enumerate(zip(existing_lines, generated_lines))
                    if pair[0] != pair[1]
                ),
                min(len(existing_lines), len(generated_lines)) + 1,
            )
            report["first_differing_line"] = first_difference
            report["existing_line_count"] = len(existing_lines)
            report["generated_line_count"] = len(generated_lines)
            print(json.dumps(report, ensure_ascii=False, indent=2))
            raise SystemExit("Relocation candidate mask is stale; regenerate it.")
        report["output"] = str(OUTPUT_PATH.relative_to(ROOT))
        report["result"] = "MATCH"
    else:
        OUTPUT_PATH.write_text(generated, encoding="utf-8")
        report["output"] = str(OUTPUT_PATH.relative_to(ROOT))
        report["result"] = "WRITTEN"

    print(json.dumps(report, ensure_ascii=False, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
