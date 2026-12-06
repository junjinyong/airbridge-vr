"""Bake the pinned CC0 Brown Jersey Cow GLB for Solgae. Run from any directory.
Usage: python3 tools/mountain/bake_pasture.py path/to/brown-jersey.glb
Source and licence: Assets/StreamingAssets/AirBridgeLicenses/MountainDispatch.txt
"""
import argparse
import hashlib
import io
import json
import struct
from pathlib import Path

import numpy as np
from PIL import Image


DEST = Path(__file__).resolve().parents[2] / "Assets/_AirBridge/Environment/Mountain"
SHA = "6da1faadb777780a63bc41258ff33c5c65d75b984bcf24063cd0bb052aed7a24"


def simplify(points, normals, uv, faces):
    # Collapse edges on the welded surface. Atlas seams keep separate texture
    # coordinates but must always move to the same geometric position.
    positions, welded = np.unique(points.astype(np.float64), axis=0, return_inverse=True)
    welded = welded.ravel()
    attributes = np.column_stack((welded, uv.round(5), normals.round(5)))
    _, originals, duplicates = np.unique(attributes, axis=0, return_index=True, return_inverse=True)
    faces = originals[duplicates.ravel()[faces]]
    target = 3200
    while len(faces) > target:
        triangles = welded[faces]
        a, b, c = positions[triangles].transpose(1, 0, 2)
        face_normals = np.cross(b - a, c - a)
        unit = face_normals / np.maximum(np.linalg.norm(face_normals, axis=1, keepdims=True), 1e-12)
        planes = np.column_stack((unit, -np.sum(unit * a, axis=1)))
        quadrics = np.zeros((len(positions), 4, 4))
        plane_cost = planes[:, :, None] * planes[:, None, :]
        for corner in triangles.T:
            np.add.at(quadrics, corner, plane_cost)

        edges = np.unique(np.sort(triangles[:, [0, 1, 1, 2, 2, 0]].reshape(-1, 2), axis=1), axis=0)
        start, end = edges.T
        combined = quadrics[start] + quadrics[end]
        homogeneous = np.column_stack((positions, np.ones(len(positions))))
        costs = [np.einsum('ij,ijk,ik->i', homogeneous[v], combined, homogeneous[v]) for v in (start, end)]
        keep_start = costs[0] <= costs[1]
        keep = np.where(keep_start, start, end)
        drop = np.where(keep_start, end, start)
        cost = np.minimum(*costs) + .002 * np.sum((positions[start] - positions[end]) ** 2, axis=1)
        neighbors = [set() for _ in positions]
        incident = [[] for _ in positions]
        for u, v in edges:
            neighbors[u].add(v)
            neighbors[v].add(u)
        for i, tri in enumerate(triangles):
            for vertex in tri:
                incident[vertex].append(i)

        # Disjoint one-rings allow a batch of collapses without stale topology.
        mapping = np.arange(len(points))
        occupied = set()
        budget = (len(faces) - target) // 2
        collapsed = 0
        for i in np.argsort(cost, kind="stable"):
            u, v = keep[i], drop[i]
            if u in occupied or v in occupied or len(neighbors[u] & neighbors[v]) != 2:
                continue
            around_v = incident[v]
            edge_faces = [f for f in around_v if u in triangles[f]]
            affected = [f for f in around_v if u not in triangles[f]]
            # Transfer UVs and normals to the retained endpoint within each
            # chart. Never bridge across a seam or leave disconnected wedges.
            source = faces[edge_faces][triangles[edge_faces] == v]
            dest = faces[edge_faces][triangles[edge_faces] == u]
            pairs = dict(zip(source, dest))
            if (any(pairs[s] != t for s, t in zip(source, dest)) or
                    len(set(pairs.values())) != len(pairs) or
                    set(faces[around_v][triangles[around_v] == v]) != set(pairs)):
                continue
            new = positions[np.where(triangles[affected] == v, u, triangles[affected])]
            n = np.cross(new[:, 1] - new[:, 0], new[:, 2] - new[:, 0])
            if np.any(np.sum(n * unit[affected], axis=1) <= 1e-10):
                continue
            for original, retained in pairs.items():
                mapping[original] = retained
            occupied.update(neighbors[u] | neighbors[v] | {u, v})
            collapsed += 1
            if collapsed >= budget:
                break
        if not collapsed:
            raise ValueError("Cannot reduce the cow while preserving its closed surface")
        faces = mapping[faces]
        a, b, c = welded[faces].T
        faces = faces[(a != b) & (b != c) & (c != a)]
    # A one-sided edge here would become a visible crack in the textured distance LOD.
    edges = np.sort(welded[faces][:, [0, 1, 1, 2, 2, 0]].reshape(-1, 2), axis=1)
    if np.any(np.unique(edges, axis=0, return_counts=True)[1] != 2):
        raise ValueError("Distance LOD must be a closed two-manifold")
    used, indices = np.unique(faces, return_inverse=True)
    return points[used], normals[used], uv[used], indices.reshape(-1, 3)


def write_obj(path, points, normals, uv, faces):
    turn = np.array([-1, 1, -1])
    with path.open("w", encoding="ascii", newline="\n") as out:
        out.write("g Jersey\n")
        np.savetxt(out, points * turn, fmt="v %.5f %.5f %.5f")
        np.savetxt(out, np.column_stack((uv[:, 0], 1 - uv[:, 1])), fmt="vt %.5f %.5f")
        np.savetxt(out, normals * turn, fmt="vn %.5f %.5f %.5f")
        for a, b, c in faces + 1:
            out.write(f"f {a}/{a}/{a} {b}/{b}/{b} {c}/{c}/{c}\n")
    print(f"{path.name}: {len(faces)} triangles")


def bake(source):
    data = source.read_bytes()
    if hashlib.sha256(data).hexdigest() != SHA:
        raise ValueError("Expected the Brown Jersey Cow GLB listed in MountainDispatch.txt")
    size = struct.unpack_from("<I", data, 12)[0]
    doc = json.loads(data[20:20 + size])
    binary = memoryview(data)[28 + size:]
    def view(index):
        spec = doc["bufferViews"][index]
        offset = spec.get("byteOffset", 0)
        return binary[offset:offset + spec["byteLength"]]
    def accessor(index):
        spec = doc["accessors"][index]
        kind = {5126: "<f4", 5125: "<u4", 5123: "<u2"}[spec["componentType"]]
        width = {"VEC2": 2, "VEC3": 3, "SCALAR": 1}[spec["type"]]
        return np.frombuffer(view(spec["bufferView"]), kind, spec["count"] * width,
                             spec.get("byteOffset", 0)).reshape(-1, width)
    mesh = doc["meshes"][0]["primitives"][0]
    streams = [accessor(mesh["attributes"][key]) for key in ("POSITION", "NORMAL", "TEXCOORD_0")]
    faces = accessor(mesh["indices"]).astype("int32").reshape(-1, 3)
    write_obj(DEST / "JerseyCow.obj", *streams, faces)
    write_obj(DEST / "JerseyCowFar.obj", *simplify(*streams, faces))
    image = next(image for image in doc["images"] if image["name"] == "diffuse")
    with Image.open(io.BytesIO(view(image["bufferView"]))) as skin:
        skin.convert("RGB").resize((1024, 1024), Image.Resampling.LANCZOS).save(
            DEST / "JerseyCoat.jpg", quality=91, optimize=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    bake(parser.parse_args().source)
