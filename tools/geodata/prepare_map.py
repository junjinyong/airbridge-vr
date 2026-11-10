#!/usr/bin/env python3
"""Download a bounded OSM extract and one DEM tile; export small offline Unity inputs."""
import argparse
from datetime import datetime, timezone
import hashlib
import json
import math
from pathlib import Path
import re
import urllib.parse
import urllib.request
import xml.etree.ElementTree as ET

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
RAW = ROOT / "data/raw/inje-demo"
OUT = ROOT / "data/processed/inje-demo"
LAT, LON, SIZE, RESOLUTION = 38.069, 128.170, 2000.0, 129
DEM_KEY = "Copernicus_DSM_COG_10_N38_00_E128_00_DEM"
DEM_URL = f"https://copernicus-dem-30m.s3.amazonaws.com/{DEM_KEY}/{DEM_KEY}.tif"
OSM_URL = "https://overpass.private.coffee/api/interpreter"
A, E2 = 6378137.0, 6.6943799901413165e-3
phi = math.radians(LAT)
N = A / math.sqrt(1 - E2 * math.sin(phi) ** 2)
M = A * (1 - E2) / (1 - E2 * math.sin(phi) ** 2) ** 1.5


def geographic(x, z):
    return LAT + math.degrees(z / M), LON + math.degrees(x / (N * math.cos(phi)))


def local(lat, lon):
    return (math.radians(lon - LON) * N * math.cos(phi), math.radians(lat - LAT) * M)


def download(url, path, data=None, refresh=False):
    receipt = path.with_suffix(path.suffix + ".receipt.json")
    if path.exists() and receipt.exists() and not refresh:
        record = json.loads(receipt.read_text())
        if hashlib.sha256(path.read_bytes()).hexdigest() != record["sha256"]:
            raise ValueError(f"Cached source checksum mismatch: {path}")
        return record
    request_url = url if data is None else url + "?" + data.decode("ascii")
    request = urllib.request.Request(request_url, headers={
        "User-Agent": "AirBridgeStudentPrototype/0.1 (https://github.com/junjinyong/airbridge-vr)",
        "Content-Type": "application/x-www-form-urlencoded",
    })
    temp = path.with_suffix(path.suffix + ".partial")
    print(f"Downloading {path.name}", flush=True)
    digest, size = hashlib.sha256(), 0
    with urllib.request.urlopen(request, timeout=120) as response, temp.open("wb") as stream:
        for block in iter(lambda: response.read(1024 * 1024), b""):
            size += len(block)
            if size > 100 * 1024 * 1024:
                raise ValueError("Prototype source exceeded the 100 MiB safety bound")
            digest.update(block)
            stream.write(block)
    temp.replace(path)
    record = {"url": url, "retrievedUtc": datetime.now(timezone.utc).isoformat(),
              "bytes": size, "sha256": digest.hexdigest()}
    receipt.write_text(json.dumps(record, indent=2) + "\n")
    print(f"Saved {size:,} bytes", flush=True)
    return record


def sample_dem(path):
    with Image.open(path) as image:
        tags = image.tag_v2
        scale, tie = tags[33550], tags[33922]
        directory = tags[34735]
        keys = {directory[i]: directory[i + 3] for i in range(4, len(directory), 4)
                if directory[i + 1] == 0 and directory[i + 2] == 1}
        if keys.get(2048) != 4326 or keys.get(1024) != 2:
            raise ValueError("Expected a geographic WGS84 DEM, not an unhandled projected raster")
        raster = np.asarray(image, dtype=np.float32)
        pixel_offset = 0.5 if keys.get(1025, 1) == 1 else 0.0
        coords = np.linspace(-SIZE / 2, SIZE / 2, RESOLUTION)
        xx, zz = np.meshgrid(coords, coords)  # rows run south to north; x varies fastest
        lat = LAT + np.degrees(zz / M)
        lon = LON + np.degrees(xx / (N * math.cos(phi)))
        col = (lon - tie[3]) / scale[0] + tie[0] - pixel_offset
        row = (tie[4] - lat) / scale[1] + tie[1] - pixel_offset
        c, r = np.floor(col).astype(int), np.floor(row).astype(int)
        if c.min() < 0 or r.min() < 0 or c.max() + 1 >= raster.shape[1] or r.max() + 1 >= raster.shape[0]:
            raise ValueError("Requested region crosses this pipeline's single DEM tile boundary")
        dx, dy = col - c, row - r
        samples = [raster[r, c], raster[r, c + 1], raster[r + 1, c], raster[r + 1, c + 1]]
        if any(not np.all(np.isfinite(s) & (s > -500) & (s < 9000)) for s in samples):
            raise ValueError("Invalid/no-data DEM samples; do not silently invent elevations")
        heights = ((1 - dx) * (1 - dy) * samples[0] + dx * (1 - dy) * samples[1]
                   + (1 - dx) * dy * samples[2] + dx * dy * samples[3])
        baseline = math.floor(float(heights.min()) / 10) * 10
        return {"originLatitude": LAT, "originLongitude": LON, "size": SIZE,
                "resolution": RESOLUTION, "tileCount": 4, "elevationOffset": baseline,
                "heights": np.round(heights - baseline, 3).ravel().tolist(),
                "minimumElevation": round(float(heights.min()), 3),
                "maximumElevation": round(float(heights.max()), 3),
                "rasterType": keys.get(1025, 1), "sourcePixelDegrees": list(scale[:2])}


def clip_segment(a, b):
    low, high, half = 0.0, 1.0, SIZE / 2
    d = (b[0] - a[0], b[1] - a[1])
    for p, q in [(-d[0], a[0] + half), (d[0], half - a[0]),
                 (-d[1], a[1] + half), (d[1], half - a[1])]:
        if abs(p) < 1e-12:
            if q < 0:
                return None
        elif p < 0:
            low = max(low, q / p)
        else:
            high = min(high, q / p)
    if low >= high:
        return None
    return [(a[0] + low * d[0], a[1] + low * d[1]), (a[0] + high * d[0], a[1] + high * d[1])]


def clip_polygon(points):
    for axis, sign in [(0, 1), (0, -1), (1, 1), (1, -1)]:
        result = []
        if not points:
            break
        for a, b in zip(points[-1:] + points[:-1], points):
            inside_a, inside_b = sign * a[axis] <= SIZE / 2, sign * b[axis] <= SIZE / 2
            if inside_a != inside_b:
                t = (sign * SIZE / 2 - a[axis]) / (b[axis] - a[axis])
                result.append((a[0] + t * (b[0] - a[0]), a[1] + t * (b[1] - a[1])))
            if inside_b:
                result.append(b)
        points = result
    return points


def signed_area(points):
    return sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(points, points[1:] + points[:1])) / 2


def point(p):
    return {"x": round(p[0], 3), "z": round(p[1], 3)}


def building_height(tags):
    raw = tags.get("height", "")
    match = re.fullmatch(r"\s*(\d+(?:\.\d+)?)\s*(m|ft)?\s*", raw)
    if match:
        return min(100.0, max(2.0, float(match[1]) * (0.3048 if match[2] == "ft" else 1))), False
    try:
        return min(100.0, max(3.0, float(tags["building:levels"]) * 3)), True
    except (KeyError, ValueError):
        return 6.0, True


def features(data):
    roads, buildings = [], []
    for element in data["elements"]:
        if element["type"] != "way":
            continue
        tags, geometry = element.get("tags", {}), element.get("geometry", [])
        points = [local(p["lat"], p["lon"]) for p in geometry if "lat" in p and "lon" in p]
        if "building" in tags and tags["building"] != "no" and len(points) >= 4 and points[0] == points[-1]:
            polygon = clip_polygon(points[:-1])
            clean = []
            for p in polygon:
                if not clean or math.dist(clean[-1], p) > 0.01:
                    clean.append(p)
            if len(clean) > 2 and math.dist(clean[0], clean[-1]) < 0.01:
                clean.pop()
            if len(clean) >= 3 and abs(signed_area(clean)) >= 8:
                if signed_area(clean) < 0:
                    clean.reverse()
                height, inferred = building_height(tags)
                buildings.append({"osmId": element["id"], "points": [point(p) for p in clean],
                                  "height": height, "inferredHeight": inferred})
        elif "highway" in tags or tags.get("waterway") in ("river", "stream", "canal"):
            water = "highway" not in tags
            kind = tags.get("highway", tags.get("waterway"))
            if kind in ("construction", "proposed", "steps"):
                continue
            width = (12 if kind == "river" else 3) if water else {
                "motorway": 10, "trunk": 9, "primary": 8, "secondary": 7,
                "tertiary": 6, "residential": 5, "service": 3, "track": 2,
                "path": 1, "footway": 1, "cycleway": 2}.get(kind, 4)
            for a, b in zip(points, points[1:]):
                segment = clip_segment(a, b)
                if segment and math.dist(*segment) > 0.1:
                    roads.append({"osmId": element["id"], "points": [point(p) for p in segment],
                                  "width": width, "water": water})
    return {"roads": roads, "buildings": buildings}


def parse_osm_xml(path):
    root = ET.parse(path).getroot()
    nodes = {n.attrib["id"]: {"lat": float(n.attrib["lat"]), "lon": float(n.attrib["lon"])} for n in root.findall("node")}
    ways = []
    for way in root.findall("way"):
        refs = [n.attrib["ref"] for n in way.findall("nd")]
        if any(ref not in nodes for ref in refs):
            raise ValueError("Incomplete OSM way nodes; cannot silently shift geometry")
        ways.append({"type": "way", "id": int(way.attrib["id"]), "geometry": [nodes[ref] for ref in refs],
                     "tags": {t.attrib["k"]: t.attrib["v"] for t in way.findall("tag")}})
    return {"elements": ways}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--refresh", action="store_true", help="Explicitly replace cached source snapshots")
    parser.add_argument("--offline", action="store_true", help="Require cached sources; make no network requests")
    parser.add_argument("--osm-endpoint", default=OSM_URL, help="Public Overpass interpreter URL")
    parser.add_argument("--osm-source", choices=["osm-api", "overpass"], default="osm-api",
                        help="One small official API bbox, or an Overpass query; both are cached")
    args = parser.parse_args()
    RAW.mkdir(parents=True, exist_ok=True)
    OUT.mkdir(parents=True, exist_ok=True)
    south, west = geographic(-SIZE / 2, -SIZE / 2)
    north, east = geographic(SIZE / 2, SIZE / 2)
    bbox = f"{south:.8f},{west:.8f},{north:.8f},{east:.8f}"
    query = f'[out:json][timeout:90];(way["highway"]({bbox});way["building"]({bbox});way["waterway"]({bbox}););out body geom;'
    if args.osm_source == "osm-api":
        url = "https://api.openstreetmap.org/api/0.6/map?" + urllib.parse.urlencode({"bbox": f"{west},{south},{east},{north}"})
        osm_path, payload = RAW / "osm.osm", None
    else:
        url, osm_path, payload = args.osm_endpoint, RAW / "osm.json", urllib.parse.urlencode({"data": query}).encode()
    sources = [(DEM_URL, RAW / "dem.tif", None), (url, osm_path, payload)]
    if args.offline and any(not p.exists() or not p.with_suffix(p.suffix + ".receipt.json").exists() for _, p, _ in sources):
        raise FileNotFoundError("Offline regeneration requires both cached sources and their receipts")
    records = [download(url, path, payload, args.refresh and not args.offline) for url, path, payload in sources]
    osm = parse_osm_xml(osm_path) if args.osm_source == "osm-api" else json.loads(osm_path.read_text())
    if "remark" in osm:
        raise ValueError("Overpass returned incomplete/error output: " + osm["remark"])
    elevation, vector = sample_dem(RAW / "dem.tif"), features(osm)
    if not vector["roads"] or not vector["buildings"]:
        raise ValueError("Demo requires actual mapped roads and buildings; inspect coverage before proceeding")
    for name, content in [("heightmap.json", elevation), ("features.json", vector)]:
        (OUT / name).write_text(json.dumps(content, separators=(",", ":")) + "\n")
    provenance = {"schemaVersion": 1, "region": "Inje-eup, Inje-gun, Gangwon, South Korea",
                  "boundsWgs84": [west, south, east, north], "centerWgs84": [LON, LAT],
                  "areaMeters": [SIZE, SIZE], "osmSource": args.osm_source,
                  "osmQuery": query if args.osm_source == "overpass" else None,
                  "osmBaseTimestamp": osm.get("osm3s", {}).get("timestamp_osm_base"),
                  "sources": records, "osmLicense": "ODbL-1.0",
                  "demLicense": "Copernicus DEM GLO-30 Full, Free & Open",
                  "counts": {"roadAndWaterSegments": len(vector["roads"]), "buildings": len(vector["buildings"]),
                             "inferredBuildingHeights": sum(b["inferredHeight"] for b in vector["buildings"])},
                  "outputs": {name: hashlib.sha256((OUT / name).read_bytes()).hexdigest()
                              for name in ["heightmap.json", "features.json"]}}
    (OUT / "provenance.json").write_text(json.dumps(provenance, indent=2) + "\n")
    print(json.dumps({"elevationRangeMeters": [elevation["minimumElevation"], elevation["maximumElevation"]],
                      "counts": provenance["counts"], "outputBytes": sum(p.stat().st_size for p in OUT.glob('*.json'))}, indent=2))


if __name__ == "__main__":
    main()
