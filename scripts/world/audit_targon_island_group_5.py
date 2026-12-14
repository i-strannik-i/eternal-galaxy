#!/usr/bin/env python3
"""Audit intersections between Targon and Island raster cluster 5.

Reports 1-degree ISLAND land-cell footprints that intersect the unchanged Targon
continent polygon. Diagnostic only: it never edits source geometry.
"""

import csv
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PHYSICAL_MAP = ROOT / "docs/03_WORLD/NEW_EDEN/NEW_EDEN_PHYSICAL_MAP_0_3.geojson"
GRID_PATH = ROOT / "docs/03_WORLD/NEW_EDEN/NEW_EDEN_TERRAIN_HYDROLOGY_GRID_1DEG_0_1.csv"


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
    return bool(polygon) and point_in_ring(point, polygon[0]) and not any(
        point_in_ring(point, hole) for hole in polygon[1:]
    )


def orientation(a, b, c):
    value = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
    if abs(value) < 1e-10:
        return 0
    return 1 if value > 0 else -1


def on_segment(a, b, p):
    return (
        min(a[0], b[0]) - 1e-10 <= p[0] <= max(a[0], b[0]) + 1e-10
        and min(a[1], b[1]) - 1e-10 <= p[1] <= max(a[1], b[1]) + 1e-10
    )


def segments_intersect(a, b, c, d):
    o1, o2 = orientation(a, b, c), orientation(a, b, d)
    o3, o4 = orientation(c, d, a), orientation(c, d, b)
    if o1 != o2 and o3 != o4:
        return True
    return (
        (o1 == 0 and on_segment(a, b, c))
        or (o2 == 0 and on_segment(a, b, d))
        or (o3 == 0 and on_segment(c, d, a))
        or (o4 == 0 and on_segment(c, d, b))
    )


def cell_footprint_intersection(longitude, latitude, polygon):
    west, east = longitude - 0.5, longitude + 0.5
    south, north = latitude - 0.5, latitude + 0.5
    corners = ((west, south), (east, south), (east, north), (west, north))
    corners_inside = [
        point for point in corners if point_in_polygon(point, polygon)
    ]
    center_inside = point_in_polygon((longitude, latitude), polygon)

    outer = polygon[0]
    polygon_vertices_inside = [
        point for point in outer
        if west <= point[0] <= east and south <= point[1] <= north
    ]
    rect_edges = (
        (corners[0], corners[1]),
        (corners[1], corners[2]),
        (corners[2], corners[3]),
        (corners[3], corners[0]),
    )
    edge_crossings = []
    for index in range(len(outer) - 1):
        segment = (outer[index], outer[index + 1])
        if any(segments_intersect(segment[0], segment[1], edge[0], edge[1])
               for edge in rect_edges):
            edge_crossings.append(segment)

    intersects = bool(
        center_inside or corners_inside or polygon_vertices_inside or edge_crossings
    )
    if not intersects:
        return None

    if center_inside:
        relation = "cell_center_inside_targon"
    elif corners_inside:
        relation = "cell_corner_intrudes_into_targon"
    elif polygon_vertices_inside or edge_crossings:
        relation = "boundary_crosses_cell_footprint"
    else:
        relation = "intersects"

    return {
        "relation": relation,
        "center_inside_targon": center_inside,
        "cell_corners_inside_targon": len(corners_inside),
        "polygon_vertices_inside_cell": len(polygon_vertices_inside),
        "boundary_edge_crossings": len(edge_crossings),
    }


def audit():
    physical = json.loads(PHYSICAL_MAP.read_text(encoding="utf-8"))
    targon = next(
        feature for feature in physical["features"]
        if (feature.get("properties") or {}).get("name") == "ТАРГОН"
    )
    island_group = next(
        feature for feature in physical["features"]
        if (feature.get("properties") or {}).get("name") == "Островная группа 5"
    )
    if targon["geometry"]["type"] != "Polygon":
        raise ValueError("Targon source geometry must be a Polygon")
    polygon = targon["geometry"]["coordinates"]

    with GRID_PATH.open("r", encoding="utf-8-sig", newline="") as handle:
        rows = list(csv.DictReader(handle))

    overlaps = []
    island_land_cells = [
        row for row in rows
        if row.get("surface_type") == "land" and row.get("region") == "ISLAND"
    ]
    for row in island_land_cells:
        longitude = float(row["longitude_deg"])
        latitude = float(row["latitude_deg"])
        relation = cell_footprint_intersection(longitude, latitude, polygon)
        if relation:
            overlaps.append({
                "cell_center": [longitude, latitude],
                "region": row.get("region"),
                "surface_type": row.get("surface_type"),
                "drainage_basin_id": row.get("drainage_basin_id"),
                **relation,
            })

    return {
        "status": "diagnostic_only_not_approved",
        "targon_source_status": targon.get("properties", {}).get("status"),
        "island_group_5_topology_status": island_group.get("properties", {}).get("topology_status"),
        "island_group_5_geometry_status": island_group.get("properties", {}).get("geometry_status"),
        "island_region_land_cells_checked": len(island_land_cells),
        "intersecting_island_cell_footprints": overlaps,
        "intersection_count": len(overlaps),
        "note": (
            "The 1-degree cell footprint is a macro raster cell, not a surveyed island "
            "coastline. Intersections identify source-layer boundary conflicts only; "
            "they do not authorize moving the Targon coast or changing island cells."
        ),
    }


def main():
    print(json.dumps(audit(), ensure_ascii=False, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
