#!/usr/bin/env python3
"""Audit connected land/water regions in the candidate 0.5-degree New Eden mask.

This is diagnostic only: it never edits or approves source geometry. It cross-checks
small isolated water components against the authoritative 1-degree macro grid.
Longitude wraps at the date line; latitude does not wrap across the poles.
"""

import csv
import json
import sys
from collections import deque
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
MASK_PATH = ROOT / "Assets/Resources/World/NEW_EDEN_TOPOLOGY_MASK_0_5DEG_0_1.json"
GRID_PATH = ROOT / "docs/03_WORLD/NEW_EDEN/NEW_EDEN_TERRAIN_HYDROLOGY_GRID_1DEG_0_1.csv"
WATER_CODES = frozenset("OWS")
LAND_CODES = frozenset("L")
OCEAN_CODE = frozenset("O")
CARDINAL_DIRECTIONS = ((1, 0), (-1, 0), (0, 1), (0, -1))


def connected_components(rows, accepted_codes, diagonals=False):
    height = len(rows)
    width = len(rows[0]) if height else 0
    if not width or any(len(row) != width for row in rows):
        raise ValueError("Mask rows must be non-empty and have equal width")

    if diagonals:
        directions = [
            (dx, dy)
            for dy in (-1, 0, 1)
            for dx in (-1, 0, 1)
            if dx or dy
        ]
    else:
        directions = CARDINAL_DIRECTIONS

    seen = bytearray(width * height)
    components = []

    for start in range(width * height):
        y, x = divmod(start, width)
        if seen[start] or rows[y][x] not in accepted_codes:
            continue

        seen[start] = 1
        queue = deque([start])
        component = []

        while queue:
            index = queue.popleft()
            component.append(index)
            cy, cx = divmod(index, width)

            for dx, dy in directions:
                ny = cy + dy
                if ny < 0 or ny >= height:
                    continue
                nx = (cx + dx) % width
                neighbour = ny * width + nx
                if not seen[neighbour] and rows[ny][nx] in accepted_codes:
                    seen[neighbour] = 1
                    queue.append(neighbour)

        components.append(component)

    components.sort(key=len, reverse=True)
    return components


def source_grid_cell_for_point(longitude, latitude):
    """Return the containing 1-degree cell centre for a lon/lat point."""
    lon_index = int((longitude + 180.0) // 1.0)
    lat_index = int((latitude + 90.0) // 1.0)
    lon_index = min(359, max(0, lon_index))
    lat_index = min(179, max(0, lat_index))
    return (-179.5 + lon_index, -89.5 + lat_index)


def load_source_grid():
    with GRID_PATH.open("r", encoding="utf-8-sig", newline="") as handle:
        return {
            (float(row["longitude_deg"]), float(row["latitude_deg"])): {
                "surface_type": row.get("surface_type", ""),
                "region": row.get("region", ""),
                "river_channel_id": row.get("river_channel_id", ""),
                "drainage_basin_id": row.get("drainage_basin_id", ""),
            }
            for row in csv.DictReader(handle)
        }


def water_neighbour_context(neighbours):
    adjacent_water = sorted(set(neighbours.values()) & WATER_CODES)
    return {
        "adjacent_open_water_codes": adjacent_water,
        "touches_other_open_water": bool(adjacent_water),
        "cardinally_enclosed_by_land": bool(neighbours) and all(
            code in LAND_CODES for code in neighbours.values()
        ),
    }


def describe_small_water_components(
    components, rows, width, longitude_start, latitude_start, resolution, source_grid
):
    height = len(rows)
    result = []
    for component in components:
        if len(component) > 5:
            continue
        cells = []
        for index in component:
            y, x = divmod(index, width)
            longitude = round(longitude_start + x * resolution, 5)
            latitude = round(latitude_start + y * resolution, 5)
            neighbours = {}
            for dx, dy in CARDINAL_DIRECTIONS:
                ny = y + dy
                if ny < 0 or ny >= height:
                    continue
                nx = (x + dx) % width
                neighbours[f"{dx:+d},{dy:+d}"] = rows[ny][nx]

            grid_center = source_grid_cell_for_point(longitude, latitude)
            source = source_grid.get(grid_center)
            cells.append({
                "mask_code": rows[y][x],
                "longitude": longitude,
                "latitude": latitude,
                "cardinal_neighbours": neighbours,
                **water_neighbour_context(neighbours),
                "source_1deg_cell_center": {
                    "longitude": grid_center[0],
                    "latitude": grid_center[1],
                },
                "source_1deg_cell": source,
            })
        result.append({"cell_count": len(component), "cells": cells})
    return result


def audit_mask(mask, source_grid=None):
    rows = mask["rows"]
    width = mask["width"]
    height = mask["height"]
    resolution = mask["resolution_degrees"]
    if len(rows) != height or any(len(row) != width for row in rows):
        raise ValueError("Mask dimensions do not match its row data")

    counts = {code: sum(row.count(code) for row in rows) for code in "OLWSK"}
    unknown = sorted(set("".join(rows)) - set("OLWSK"))
    if unknown:
        raise ValueError("Unknown topology mask codes: " + ", ".join(unknown))

    source_grid = source_grid or {}
    water = connected_components(rows, WATER_CODES)
    ocean = connected_components(rows, OCEAN_CODE)
    land = connected_components(rows, LAND_CODES, diagonals=True)

    small_water = describe_small_water_components(
        water, rows, width, mask["longitude_center_start"],
        mask["latitude_center_start"], resolution, source_grid
    )
    small_ocean = describe_small_water_components(
        ocean, rows, width, mask["longitude_center_start"],
        mask["latitude_center_start"], resolution, source_grid
    )

    warnings = []
    if len(water) > 1:
        warnings.append(
            "O/S/W water classes have multiple 4-neighbour components; inspect small components against source data."
        )
    if len(ocean) > 1:
        warnings.append(
            "Ocean class O has multiple 4-neighbour components; a small component may be a sub-grid coastline sampling artefact."
        )

    return {
        "status": mask.get("status", "unknown"),
        "source": mask.get("source", "unknown"),
        "grid": {"width": width, "height": height, "resolution_degrees": resolution},
        "cell_counts": counts,
        "connectivity": {
            "open_water_4_neighbour_components": [
                {"cell_count": len(component)} for component in water
            ],
            "ocean_only_4_neighbour_components": [
                {"cell_count": len(component)} for component in ocean
            ],
            "land_8_neighbour_components": [
                {"cell_count": len(component)} for component in land
            ],
        },
        "small_open_water_components_with_source_grid": small_water,
        "small_ocean_components_with_source_grid": small_ocean,
        "warnings": warnings,
        "approval": "NOT_APPROVED_BY_THIS_AUDIT",
        "note": (
            "Connectivity is measured on 0.5-degree cell centres with 4-neighbour "
            "water and 8-neighbour land adjacency. Small components are cross-checked "
            "against the containing 1-degree source-grid cell. This is a raster "
            "diagnostic, not geodesic coastline validation or approval of geography."
        ),
    }


def main():
    mask_path = Path(sys.argv[1]) if len(sys.argv) > 1 else MASK_PATH
    if not mask_path.is_absolute():
        mask_path = ROOT / mask_path
    with mask_path.open("r", encoding="utf-8") as handle:
        mask = json.load(handle)
    source_grid = load_source_grid()
    print(json.dumps(audit_mask(mask, source_grid), ensure_ascii=False, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
