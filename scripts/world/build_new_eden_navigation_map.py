"""Rasterize the 0.3 project geometry for the in-game navigation map."""
from argparse import ArgumentParser
import json
from math import ceil, hypot
from pathlib import Path
import struct
import zlib


ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "docs/03_WORLD/NEW_EDEN/NEW_EDEN_PHYSICAL_MAP_0_3.geojson"
WORLD = ROOT / "Assets/Resources/World"
WIDTH, HEIGHT = 1440, 720
OCEAN = bytes((20, 41, 58))
LAND = bytes((74, 105, 92))
COAST = bytes((113, 149, 132))
WATER = bytes((33, 75, 96))
RIVER = bytes((96, 178, 205))
LAND_TYPES = {"continent", "island_group"}
WATER_TYPES = {"inland_sea", "lake", "southern_sea"}
LINE_TYPES = {"river_centerline", "strait_schematic"}


def project(coordinate):
    longitude, latitude = coordinate[:2]
    return (longitude + 180) * WIDTH / 360, (90 - latitude) * HEIGHT / 180


def set_pixel(pixels, x, y, color):
    if 0 <= x < WIDTH and 0 <= y < HEIGHT:
        offset = (y * WIDTH + x) * 3
        pixels[offset:offset + 3] = color


def draw_line(pixels, points, color):
    for (a, b), (x, y) in zip(points, points[1:]):
        steps = max(1, ceil(hypot(x - a, y - b)))
        for i in range(steps + 1):
            t = i / steps
            set_pixel(pixels, round(a + (x - a) * t), round(b + (y - b) * t), color)


def fill_polygon(pixels, rings, color):
    edges = [edge for ring in rings for edge in zip(ring, ring[1:])]
    top = max(0, int(min(y for ring in rings for _, y in ring)))
    bottom = min(HEIGHT, ceil(max(y for ring in rings for _, y in ring)))
    for row in range(top, bottom):
        y = row + 0.5
        spans = sorted(a + (x - a) * (y - b) / (z - b)
                       for (a, b), (x, z) in edges if min(b, z) <= y < max(b, z))
        for start, end in zip(spans[::2], spans[1::2]):
            left = max(0, ceil(start - 0.5))
            right = min(WIDTH, ceil(end - 0.5))
            offset = row * WIDTH
            pixels[(offset + left) * 3:(offset + right) * 3] = color * (right - left)


def chunk(tag, data):
    return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data))


def png(pixels):
    stride = WIDTH * 3
    rows = b"".join(b"\0" + pixels[i:i + stride] for i in range(0, len(pixels), stride))
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", WIDTH, HEIGHT, 8, 2, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(rows, 9)) + chunk(b"IEND", b""))


def render(features):
    pixels = bytearray(OCEAN * (WIDTH * HEIGHT))
    labels = []
    for feature in features:
        props = feature["properties"]
        kind = props["feature_type"]
        if kind not in LAND_TYPES:
            continue
        rings = [[project(point) for point in ring] for ring in feature["geometry"]["coordinates"]]
        fill_polygon(pixels, rings, LAND)
        for ring in rings:
            draw_line(pixels, ring, COAST)
        if kind == "continent":
            outer = feature["geometry"]["coordinates"][0][:-1]
            labels.append({"name": props["name"], "longitude": round(sum(p[0] for p in outer) / len(outer), 3),
                           "latitude": round(sum(p[1] for p in outer) / len(outer), 3)})

    for feature in features:
        if feature["properties"]["feature_type"] in WATER_TYPES:
            rings = [[project(point) for point in ring] for ring in feature["geometry"]["coordinates"]]
            fill_polygon(pixels, rings, WATER)
    for feature in features:
        if feature["properties"]["feature_type"] in LINE_TYPES:
            draw_line(pixels, [project(point) for point in feature["geometry"]["coordinates"]], RIVER)

    # Thin chart grid. It doesn't encode geography or alter the source features.
    for y in range(HEIGHT):
        for x in range(WIDTH):
            if x % 120 == 0 or y % 120 == 0:
                i = (y * WIDTH + x) * 3
                for c in range(3):
                    pixels[i + c] = (pixels[i + c] * 5 + (157, 187, 199)[c]) // 6

    return {WORLD / "NewEdenNavigationMap_0_3.png": png(pixels),
            WORLD / "NewEdenNavigationLabels_0_3.json":
                (json.dumps({"labels": labels}, ensure_ascii=False, indent=2) + "\n").encode()}


def main():
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="compare generated data against checked-in resources")
    args = parser.parse_args()
    source = json.loads(SOURCE.read_text(encoding="utf-8-sig"))
    changed = False
    for target, data in render(source["features"]).items():
        if args.check:
            existing = target.read_bytes() if target.exists() else None
            if target.suffix == ".json" and existing is not None:
                matches = json.loads(existing) == json.loads(data)
            else:
                matches = existing == data
            print(f"{target.name}: {'MATCH' if matches else 'MISMATCH'}")
            changed |= not matches
        else:
            target.write_bytes(data)
            print(target.relative_to(ROOT))
    return int(changed)


if __name__ == "__main__":
    raise SystemExit(main())
