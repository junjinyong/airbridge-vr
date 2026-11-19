"""Convert an uncompressed, triangle-only GLB to OBJ/MTL for the asset review.

Standard library only. Bakes node transforms and keeps objects/material groups;
rejects textures, sparse accessors and extensions rather than silently dropping them.
This is an offline preview conversion, not a general glTF importer.
"""
import argparse
import json
import struct
from pathlib import Path


def convert(source, destination):
    raw = Path(source).read_bytes()
    magic, version, size = struct.unpack_from('<III', raw)
    if magic != 0x46546C67 or version != 2 or size != len(raw):
        raise ValueError('Expected a complete glTF 2 binary')
    length, kind = struct.unpack_from('<II', raw, 12)
    model = json.loads(raw[20:20 + length])
    if kind != 0x4E4F534A or model.get('extensionsUsed') or model.get('images'):
        raise ValueError('This preview converter does not handle extensions or textures')
    offset = 20 + length
    binary_length, binary_kind = struct.unpack_from('<II', raw, offset)
    if binary_kind != 0x004E4942:
        raise ValueError('Missing binary buffer')
    binary = raw[offset + 8:offset + 8 + binary_length]

    def accessor(index):
        a = model['accessors'][index]
        if a.get('sparse') or a.get('normalized'):
            raise ValueError('Unsupported accessor encoding')
        view = model['bufferViews'][a['bufferView']]
        component = {5121: 'B', 5123: 'H', 5125: 'I', 5126: 'f'}[a['componentType']]
        count = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]
        fmt = '<' + component * count
        start = view.get('byteOffset', 0) + a.get('byteOffset', 0)
        stride = view.get('byteStride', struct.calcsize(fmt))
        return [struct.unpack_from(fmt, binary, start + i * stride) for i in range(a['count'])]

    def matrix(node):
        if 'matrix' in node:
            return [[node['matrix'][c * 4 + r] for c in range(4)] for r in range(4)]
        x, y, z, w = node.get('rotation', [0, 0, 0, 1])
        s = node.get('scale', [1, 1, 1]); t = node.get('translation', [0, 0, 0])
        r = [[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)],
             [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)],
             [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]]
        return [[r[i][j]*s[j] for j in range(3)]+[t[i]] for i in range(3)]+[[0,0,0,1]]

    destination = Path(destination)
    destination.parent.mkdir(parents=True, exist_ok=True)
    material_names = [f'mat_{i}' for i in range(len(model.get('materials', [])))]
    materials = []
    for name, material in zip(material_names, model.get('materials', [])):
        pbr = material.get('pbrMetallicRoughness', {})
        color = pbr.get('baseColorFactor', [1, 1, 1, 1])
        materials += [f'newmtl {name}', 'Kd ' + ' '.join(map(str, color[:3])),
                      'd ' + str(color[3]), 'Ns ' + str(1000*(1-pbr.get('roughnessFactor', 1))**4)]
    destination.with_suffix('.mtl').write_text('\n'.join(materials)+'\n')
    lines = [f'mtllib {destination.with_suffix(".mtl").name}']
    vertex_offset = 1

    def visit(index, parent):
        nonlocal vertex_offset
        node = model['nodes'][index]; local = matrix(node)
        world = [[sum(parent[r][k]*local[k][c] for k in range(4)) for c in range(4)] for r in range(4)]
        if 'mesh' in node:
            for part, primitive in enumerate(model['meshes'][node['mesh']]['primitives']):
                if primitive.get('mode', 4) != 4:
                    raise ValueError('Only triangle meshes are supported')
                positions = accessor(primitive['attributes']['POSITION'])
                lines.append('o ' + node.get('name', str(index)).replace(' ', '_') + f'_{part}')
                if 'material' in primitive:
                    lines.append('usemtl ' + material_names[primitive['material']])
                for position in positions:
                    v = list(position)+[1]
                    lines.append('v ' + ' '.join(str(sum(world[r][k]*v[k] for k in range(4))) for r in range(3)))
                indices = [v[0] for v in accessor(primitive['indices'])] if 'indices' in primitive else list(range(len(positions)))
                for i in range(0, len(indices), 3):
                    lines.append('f ' + ' '.join(str(vertex_offset+j) for j in indices[i:i+3]))
                vertex_offset += len(positions)
        for child in node.get('children', []):
            visit(child, world)

    identity = [[float(r == c) for c in range(4)] for r in range(4)]
    for node in model['scenes'][model.get('scene', 0)]['nodes']:
        visit(node, identity)
    destination.write_text('\n'.join(lines)+'\n')
    print(f'Converted {vertex_offset-1} vertices to {destination}')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source'); parser.add_argument('destination')
    args = parser.parse_args()
    convert(args.source, args.destination)
