#!/usr/bin/env python3
"""Audit connected land/water regions in the candidate 0.5-degree New Eden mask.

This is a diagnostic only: it never edits or approves the source geometry.
Longitude wraps at the date line; latitude does not wrap across the poles.
"""

import json
from collections import deque
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
MASK_PATH = ROOT / "Assets/Resources/World/NEW_EDEN_TOPOLOGY_MASK_0_5DEG_0_1.json"
WATER_CODES = frozenset("OWS")
LAND_CODES = frozenset("L")
OCEAN_CODE = frozenset("O")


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
        directions = ((1, 0), (-1, 0), (0, 1), (0, -1))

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


def describe_components(components, width, longitude_start, latitude_start, resolution):
    result = []
    for component in components:
        entry = {"cell_count": len(component)}
        if len(component) <= 5:
            entry["cells"] = [
                {
                    "longitude": round(longitude_start + (index % width) * resolution, 5),
                    "latitude": round(latitude_start + (index // width) * resolution, 5),
                }
                for index in component
            ]
        result.append(entry)
    return result


def audit_mask(mask):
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

    water = connected_components(rows, WATER_CODES)
    ocean = connected_components(rows, OCEAN_CODE)
    land = connected_components(rows, LAND_CODES, diagonals=True)

    warnings = []
    if len(water) > 1:
        warnings.append(
            "Open-water classes O/S/W contain detached components; inspect candidate geometry."
        )
    if len(ocean) > 1:
        warnings.append(
            "Ocean class O contains detached components; check whether these are intended or raster artefacts."
        )

    return {
        "status": mask.get("status", "unknown"),
        "source": mask.get("source", "unknown"),
        "grid": {"width": width, "height": height, "resolution_degrees": resolution},
        "cell_counts": counts,
        "connectivity": {
            "open_water_4_neighbour_components": describe_components(
                water, width, mask["longitude_center_start"],
                mask["latitude_center_start"], resolution
            ),
            "ocean_only_4_neighbour_components": describe_components(
                ocean, width, mask["longitude_center_start"],
                mask["latitude_center_start"], resolution
            ),
            "land_8_neighbour_components": [
                {"cell_count": len(component)} for component in land
            ],
        },
        "warnings": warnings,
        "approval": "NOT_APPROVED_BY_THIS_AUDIT",
        "note": (
            "Connectivity is measured on cell centres with 4-neighbour water and "
            "8-neighbour land adjacency. This is a raster diagnostic, not geodesic "
            "coastline validation or approval of candidate geography."
        ),
    }


def main():
    with MASK_PATH.open("r", encoding="utf-8") as handle:
        mask = json.load(handle)
    print(json.dumps(audit_mask(mask), ensure_ascii=False, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
