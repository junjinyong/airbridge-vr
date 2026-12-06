"""Convert the two pinned WebXR Touch Plus GLBs to Unity OBJ and reference silhouettes.
Usage: python3 tools/mountain/bake_controllers.py FOLDER_WITH_left.glb_AND_right.glb
The model source revision and MIT licence are in Assets/_AirBridge/UI/TouchGuide/Source.txt.
"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter
sys.path.insert(0, str(Path(__file__).resolve().parents[1]/'rural'))
from render_touch_guide import read_model, project_model

target = Path('Assets/_AirBridge/Environment/Mountain')
for side in ('left','right'):
    source = Path(sys.argv[1])/(side+'.glb')
    parts,atlas = read_model(source)
    # WebXR -Z forward to Unity +Z, including the OBJ importer's reflection of X.
    with (target/(side.title()+'Touch.obj')).open('w') as file:
        offset=1
        for name,points,tex,faces in parts:
            file.write(f'g {name}\n')
            for x,y,z in points: file.write(f'v {-x:.5f} {y:.5f} {-z:.5f}\n')
            for u,v in tex: file.write(f'vt {u:.5f} {1-v:.5f}\n')
            for face in faces: file.write('f '+' '.join(f'{i+offset}/{i+offset}' for i in face)+'\n')
            offset+=len(points)
    Image.fromarray(atlas).resize((256,256)).save(target/(side.title()+'Touch.jpg'), quality=88)
    pixels=np.zeros((360,310,3),np.uint8)
    project_model(source,(155,180),pixels)
    body=Image.fromarray((np.any(pixels!=0,axis=2).astype('uint8')*255))
    silhouette=Image.new('RGBA',body.size,(101,205,186,0))
    silhouette.putalpha(body.filter(ImageFilter.MaxFilter(9)))
    model=Image.fromarray(pixels).convert('RGBA')
    silhouette.paste(model,(0,0),body)
    silhouette.crop(body.getbbox()).resize((44,88),Image.Resampling.LANCZOS).save(target/(side.title()+'Legend.png'))
