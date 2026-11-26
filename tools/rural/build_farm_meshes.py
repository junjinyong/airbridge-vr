"""Build AirBridge's original farm buildings, flooded paddies, planted rows and pasture.
Run from the project root with Python, NumPy and Pillow. Coordinates use the saved Inje DEM.
"""
from pathlib import Path
import json
import math
import random

import numpy as np
from PIL import Image, ImageDraw

OUT = Path('Assets/_AirBridge/Environment/Rural')
OUT.mkdir(exist_ok=True)
rng = random.Random(922)
# Shared atlas: weathered plaster, timber, dark glass, slate/oxide roofs, galvanized metal,
# foliage, wet soil and dull paddy water. Every patch has its own padding in the atlas.
colors = ['c9b89e','e4ddd0','967658','473e33','507077','434d52','774c43','586e66',
          '83959a','b0b4ac','513f31','ac9367','778951','627343','93a557','617a71']
atlas = np.zeros((512,512,3),np.uint8)
noise=np.random.default_rng(31)
for i,color in enumerate(colors):
    rgb=np.array(tuple(bytes.fromhex(color)))
    y,x=np.mgrid[0:128,0:128]
    grain=noise.normal(0,3,(128,128))
    if i in (5,6,7,8): grain+=6*np.cos(2*np.pi*x/9)
    if i in (0,1,2): grain-=4*(y%21<1)
    if i==4: grain+=8*np.sin((x+y)/55)
    if i==15: grain+=4*np.sin(y*.65+x*.06)
    atlas[(i//4)*128:(i//4+1)*128,(i%4)*128:(i%4+1)*128]=np.clip(rgb+grain[:,:,None],0,255)
Image.fromarray(atlas).save(OUT/'FarmSurfaces.png')

class Mesh:
    def __init__(self): self.vertices=[];self.faces=[];self.uv=[]
    def face(self,pts,color):
        first=len(self.vertices)+1
        # OBJ importer mirrors x. Negate it here so authored east stays east.
        self.vertices.extend([(-x,y,z) for x,y,z in pts])
        corners=[(.02,.02),(.98,.02),(.98,.98),(.02,.98)]
        self.uv.extend([((color%4+u)/4,1-(color//4+1-v)/4) for u,v in corners[:len(pts)]])
        self.faces.append(list(reversed(range(first,first+len(pts)))))
    def box(self,x,y,z,w,h,d,c):
        p=[(x+sx*w/2,y+sy*h,z+sz*d/2) for sy in (0,1) for sz in (-1,1) for sx in (-1,1)]
        for ids in [(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]:
            self.face([p[k] for k in ids],c)
    def save(self,name):
        with (OUT/(name+'.obj')).open('w') as f:
            for p in self.vertices:f.write('v %.4f %.4f %.4f\n'%p)
            for p in self.uv:f.write('vt %.5f %.5f\n'%p)
            for face in self.faces:f.write('f '+' '.join(f'{k}/{k}' for k in face)+'\n')

def home(i):
    m=Mesh();w=[8.8,7.1,9.6,8.0][i];d=[5.6,6.5,5.7,5.4][i];h=[2.8,4.8,3.2,3.0][i]
    m.box(0,0,0,w+.32,.28,d+.32,9);m.box(0,.28,0,w,h,d,[1,0,2,1][i])
    if i==1: # Flat-roofed two-storey masonry home with roof access and parapet.
        m.box(0,h+.28,0,w+.36,.28,d+.36,9)
        for z in [-d/2,d/2]:m.box(0,h+.55,z,w,.33,.15,1)
        for x in [-w/2,w/2]:m.box(x,h+.55,0,.15,.33,d,1)
        m.box(1.8,h+.55,1.1,2,1.5,2.2,0);m.box(1.8,h+2.05,1.1,2.3,.14,2.5,8)
    else:
        y=h+.28; peak=y+[1.6,0,1.1,1.9][i];off=.42;edge=w/2+off;end=d/2+off;hip=1.35 if i==3 else .1
        for side in [-1,1]:
            m.face([(-edge,y,end*side),(edge,y,end*side),(edge-hip,peak,0),(-edge+hip,peak,0)], [5,8,6,7][i])
            m.face([(edge*side,y,-end),(edge*side,y,end),((edge-hip)*side,peak,0)], [5,8,6,7][i])
            m.box(0,y-.1,end*side,2*edge,.16,.11,3)
        m.box(0,peak-.06,0,w-2*hip+.85,.14,.18,8)
        m.box(w*.28,peak-.62,.65,.46,1.1,.48,2);m.box(w*.28,peak+.48,.65,.6,.1,.6,3)
    front=-d/2
    for level in range(2 if i==1 else 1):
        for side in [-1,1]:
            for x in [-w*.31,w*.25]:
                z=side*(d/2+.037)
                m.box(x,1.0+level*2.25,z,1.8,1.15,.085,3)
                m.box(x,1.08+level*2.25,z+side*.05,1.64,.98,.055,4)
                m.box(x,1.07+level*2.25,z+side*.09,.065,1,.04,9)
        for side in [-1,1]:
            m.box(side*(w/2+.03),1.1+level*2.25,0,.10,1.12,1.55,4)
    m.box(-.35,.28,front-.04,1.02,2.12,.09,3);m.box(-.35,1.12,front-.105,.77,.95,.04,4)
    porch=3 if i%2 else 4.2
    m.box(-.35,.1,front-.78,porch,.24,1.65,9)
    m.box(-.35,2.54,front-.7,porch+.24,.16,1.85,[5,8,6,7][i])
    for x in [-porch/2+.15,porch/2-.15]:m.box(x-.35,.34,front-1.46,.14,2.2,.14,3)
    m.save('Farmhouse'+str(i+1))
for i in range(4):home(i)

data=json.loads(Path('data/processed/inje-demo/heightmap.json').read_text())
height=np.array(data['heights']).reshape((129,129))
def ground(x,z):
    u,v=(np.array([x,z])+1000)/15.625
    i,j=int(u),int(v);u-=i;v-=j
    a,b,c,d=height[j,i],height[j,i+1],height[j+1,i],height[j+1,i+1]
    return a+(b-a)*u+(c-a)*v if u+v<=1 else d+(c-d)*(1-u)+(b-d)*(1-v)
roads=json.loads(Path('data/processed/inje-demo/features.json').read_text())['roads']
A=np.array([[r['points'][0]['x'],r['points'][0]['z']] for r in roads])
V=np.array([[r['points'][1]['x'],r['points'][1]['z']] for r in roads])-A
width=np.array([r['width']/2 for r in roads])
def clearance(p):
    t=np.clip(np.sum((p-A)*V,axis=1)/np.maximum(np.sum(V*V,axis=1),.0001),0,1)
    return np.min(np.linalg.norm(p-A-t[:,None]*V,axis=1)-width)

# A distant hillside needs continuous woodland cover after the individual grove
# models are culled. Paint an aerial canopy pattern on the existing DEM palette.
palette = Path('Assets/_AirBridge/Environment/Geography/InjeDemo/Landscape/GroundPalette.png')
base = Image.open(palette).convert('RGB')
n = base.width
elevation = Image.fromarray(height[::-1].astype('float32')).resize(base.size, Image.Resampling.BILINEAR)
hills = np.clip((np.asarray(elevation)-42)/44, 0, 1)
forest = Image.new('RGB', base.size, (67, 81, 57))
brush = ImageDraw.Draw(forest)
for _ in range(146000):
    x, y = rng.randrange(n), rng.randrange(n)
    if hills[y,x] == 0:
        continue
    radius = rng.uniform(1.6, 4.4)
    tint = rng.randrange(-11, 14)
    brush.ellipse((x-radius,y-radius*.64,x+radius,y+radius), fill=(51+tint,68+tint,51+tint))
    brush.ellipse((x-radius*.8,y-radius,x+radius*.5,y+radius*.35), fill=(75+tint,89+tint,61+tint))
base = Image.composite(forest,base,Image.fromarray((hills*228).astype('uint8')))
brush = ImageDraw.Draw(base)
def pixel(x,z):
    return (round((x/2000+.5)*n),round((.5-z/2000)*n))
# Unpaved margins tie the OSM asphalt ribbons to the grass.
for road in roads:
    if not road['water']:
        brush.line([pixel(p['x'],p['z']) for p in road['points']], fill=(133,127,100),
                   width=max(1,round((road['width']+2.4)*n/2000)))
def surface(m,x,z,w,d,c,elev):
    # Short cells follow the DSM; terraced banks and crop ridges meet it.
    def v(a,b):return(a,ground(a,b)+elev,b)
    m.face([v(x,z),v(x,z+d),v(x+w,z+d),v(x+w,z)],c)
def greenhouse(m,x,z):
    for j in range(7):
        a,b=j*math.pi/7,(j+1)*math.pi/7
        def v(a,z1):return (x+2.5*math.cos(a),ground(x,z1)+.45+2.2*math.sin(a),z1)
        for n in range(5):
            za=z+n*2;zb=za+2
            m.face([v(a,za),v(b,za),v(b,zb),v(a,zb)],9)
            m.face([v(a,za+.04),v(b,za+.04),v(b,za+.12),v(a,za+.12)],8)
    for end in [z,z+10]:
        for j in range(7):
            a,b=j*math.pi/7,(j+1)*math.pi/7
            m.face([(x,ground(x,end),end),v(a,end),v(b,end)],9)
        m.box(x,ground(x,end),end,1.2,1.65,.12,8)
# Choose linked blocks near the route and keep roads, stream, farms and landing space visible.
for tile in [0,1]:
    m=Mesh()
    for j in range(15):
        for i in range(12):
            x=-406+i*19;z=-661+j*20
            if not ((z>=-500)==bool(tile)):continue
            if z < -640 and abs(x+300)<31:continue
            if -378<x<-272 and -643<z<-574:continue
            if math.hypot(x+240,z+450)<32 or math.hypot(x+202,z+477)<18:continue
            if abs(x+279)<16 and abs(z+420)<16:continue
            if x < -367 and z < -510 or x > -196 and z < -581:continue
            if min(clearance(np.array([x+dx,z+dz])) for dx in [-8,0,8] for dz in [-8,0,8])<2:continue
            if j>9 and i>7:continue
            flooded=(i//3+j//4)%3==0
            brush.rectangle([pixel(x-9.2,z+9),pixel(x+9.2,z-9)],
                            fill=(131,137,104) if flooded else (137,121,91))
            for a in range(4):
                for b in range(4):
                    surface(m,x-8+a*4,z-8+b*4,4,4,15 if flooded else 10,.10)
            for a in range(13):
                rx=x-7.5+a*1.23
                for b in range(4):
                    zz=z-7.7+b*3.85
                    def vertex(dx,dz,dy):return(rx+dx,ground(rx+dx,zz+dz)+dy,zz+dz)
                    ridge=.22 if flooded else .48
                    for dx in [-1,1]:
                        face=[vertex(dx*.33,0,.12),vertex(dx*.33,3.85,.12),vertex(0,3.85,ridge),vertex(0,0,ridge)]
                        m.face(face if dx<0 else face[::-1],(14 if flooded else 12)+(0 if dx<0 or flooded else 1))
            for n in range(4):
                surface(m,x-8.6,z-8.6+n*4.3,.65,4.3,11,.24)
                surface(m,x-8.6+n*4.3,z-8.6,4.3,.65,11,.24)
    if tile==1:greenhouse(m,-277,-474);greenhouse(m,-284,-472)
    m.save('ValleyPlots'+str(tile))
base.save(OUT/'ValleyGround.png')
