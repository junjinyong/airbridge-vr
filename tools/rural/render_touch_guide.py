"""Render the pinned WebXR Touch Plus GLBs into a labelled briefing card.

Usage: python3 tools/rural/render_touch_guide.py path/to/glbs output.png
Requires NumPy, SciPy, Pillow and the DejaVu Sans fonts.
"""
import io
import json
import struct
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.spatial.transform import Rotation


def read_model(path):
    raw = path.read_bytes()
    length = struct.unpack_from('<I', raw, 12)[0]
    model = json.loads(raw[20:20+length])
    binary = raw[28+length:]

    def accessor(index):
        spec = model['accessors'][index]
        view = model['bufferViews'][spec['bufferView']]
        dtype = np.dtype({5126:'<f4',5123:'<u2',5125:'<u4'}[spec['componentType']])
        dims = {'SCALAR':1,'VEC3':3,'VEC2':2}[spec['type']]
        return np.ndarray((spec['count'], dims), dtype, binary,
                          offset=view.get('byteOffset',0)+spec.get('byteOffset',0),
                          strides=(view.get('byteStride',dims*dtype.itemsize),dtype.itemsize))
    image = model['bufferViews'][model['images'][0]['bufferView']]
    atlas = np.array(Image.open(io.BytesIO(binary[image['byteOffset']:image['byteOffset']+image['byteLength']])).convert('RGB'))
    parts = []
    def visit(index, parent):
        node = model['nodes'][index]
        matrix = np.eye(4)
        matrix[:3,:3] = Rotation.from_quat(node.get('rotation',[0,0,0,1])).as_matrix() @ np.diag(node.get('scale',[1]*3))
        matrix[:3,3] = node.get('translation',[0]*3)
        mat = parent @ matrix
        if 'mesh' in node:
            for part in model['meshes'][node['mesh']]['primitives']:
                points = accessor(part['attributes']['POSITION']) @ mat[:3,:3].T + mat[:3,3]
                parts.append((node['name'], points, accessor(part['attributes']['TEXCOORD_0']),accessor(part['indices']).reshape(-1,3)))
        for child in node.get('children',[]): visit(child,mat)
    for node in model['scenes'][0]['nodes']: visit(node,np.eye(4))
    return parts, atlas


def project_model(path, center, pixels):
    parts, atlas = read_model(path)
    # Near top-down view, toward the physical thumb surfaces.
    eye = np.array([.22 if path.stem=='left' else -.22,.94,.34]);eye /= np.linalg.norm(eye)
    right=np.cross([0,0,-1],eye);right/=np.linalg.norm(right)
    up=np.cross(eye,right)
    basis=np.stack([right,-up,eye]).T
    cloud=np.concatenate([p@basis for _,p,_,_ in parts])
    mid=(cloud.max(0)+cloud.min(0))/2
    scale=270/np.ptp(cloud[:,1])
    depth=np.full(pixels.shape[:2],-1e9);anchors={}
    for name,points,uv,faces in parts:
        pts=(points@basis-mid)*scale
        pts[:,:2]+=center
        anchors[name]=tuple(pts[:,:2].mean(0))
        for face in faces:
            a,b,c=pts[face];x0,y0=np.floor(np.minimum.reduce([a,b,c])[:2]).astype(int)
            x1,y1=np.ceil(np.maximum.reduce([a,b,c])[:2]).astype(int)+1
            yy,xx=np.mgrid[y0:y1,x0:x1];dx,dy=xx-a[0],yy-a[1]
            u,v=b-a,c-a;det=u[0]*v[1]-u[1]*v[0]
            if abs(det)<.001:continue
            k=(dx*v[1]-dy*v[0])/det;l=(dy*u[0]-dx*u[1])/det
            z=a[2]+k*u[2]+l*v[2];window=depth[y0:y1,x0:x1]
            mask=(k>=0)&(l>=0)&(k+l<=1)&(z>window)
            if not mask.any():continue
            window[mask]=z[mask];t0,t1,t2=uv[face]
            tex=t0+k[mask,None]*(t1-t0)+l[mask,None]*(t2-t0)
            col=atlas[(tex[:,1]*atlas.shape[0]).astype(int)%atlas.shape[0],(tex[:,0]*atlas.shape[1]).astype(int)%atlas.shape[1]]
            normal=np.cross(u,v);normal/=np.linalg.norm(normal)
            shade=.64+.36*abs(normal @ np.array([-.30,-.48,.82]))
            pixels[y0:y1,x0:x1][mask]=np.clip(col*shade+8,0,255)
    return anchors


def main(folder,out):
    pixels=np.full((420,1000,3),[20,36,45],np.uint8)
    hands=[project_model(folder/(side+'.glb'),center,pixels) for side,center in [('left',(335,233)),('right',(665,233))]]
    img=Image.fromarray(pixels);d=ImageDraw.Draw(img)
    font=lambda s:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',s)
    d.text((500,35),'QUEST 3   |   FLIGHT CONTROLS',font=font(27),anchor='mm',fill='#e8f2e8')
    for i,rows in enumerate([[('thumbstick','Move',102),('x_button','X → Start',185),('squeeze','Precision grip',294)],
                              [('thumbstick','Turn and lift',94),('b_button','B → View',167),('a_button','A → Reset',240),('squeeze','Brake grip',313)]]):
        for node,label,y in rows:
            x1=211 if i==0 else 789
            tx,ty=hands[i][node]
            d.line([(tx,ty),(x1,y),(x1+(-17 if i==0 else 17),y)],fill='#edb65c',width=3)
            d.ellipse((tx-4,ty-4,tx+4,ty+4),fill='#ffe299')
            d.text((x1+(-23 if i==0 else 23),y),label,font=font(23),anchor='rm' if i==0 else 'lm',fill='white')
        d.text((335 if i==0 else 665,390),'LEFT' if i==0 else 'RIGHT',font=font(20),anchor='mm',fill='#9ad7c2')
    img.save(out)

if __name__=='__main__':main(Path(sys.argv[1]),Path(sys.argv[2]))
