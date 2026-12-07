"""Bake the fictional valley's relief, ground colour and north-up training chart.
Run from the repository root with NumPy, SciPy and Pillow, then run the Editor authoring command.
"""
import argparse
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter, map_coordinates

OUT = Path('Assets/_AirBridge/Environment/Mountain')
CACHE = Path('Artifacts/Diagnostics/mountain-dispatch')
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--terrain-only', action='store_true', help='Bake relief, ground color and chart only.')
args = parser.parse_args()
CACHE.mkdir(parents=True, exist_ok=True)
OUT.mkdir(parents=True, exist_ok=True)
SIZE = 1200
rng = np.random.default_rng(119)
dem = json.loads(Path('data/processed/inje-demo/heightmap.json').read_text())
relief = np.array(dem['heights']).reshape((dem['resolution'], -1))
axis = np.linspace(-600, 600, 193)
x, z = np.meshgrid(axis, axis)
pass_x = np.interp(z, [-600,-260,-140,-52,35,118,205,600], [20,0,-40,-65,-38,10,52,100])
side = x-pass_x
h = 10 + 6*np.sin((z+200)/115) + 9*np.exp(-((z+30)/80)**2)
rough = map_coordinates(relief, [(z/1200+.5)*128, (x/1200+.5)*128], order=1)
for crest, spread, rise in [(-215,115,165),(228,108,148),(-450,160,238),(487,130,208)]:
    bend = 25*np.sin(z/73+crest)+19*np.cos(z/120-crest)
    h += rise*np.exp(-((side-crest-bend)/spread)**2)*(.72+.28*np.sin(z/160+crest)**2)
h += np.clip((abs(side)-57)/150,0,1)*(rough*.34 + 10*np.sin(x/22)*np.cos(z/37))
h += 90*np.exp(-((z-450)/85)**2) + 80*np.exp(-((z+460)/85)**2)
# Two broad spurs cross the pass. Taper them before the departure and village
# flats, and leave the original DEM-derived relief on the outer slopes.
for crest_z, half_length, rise, bend in [(-164, 67, 15, .20), (73, 61, 23, -.23)]:
    ridge = np.clip(1-((z-crest_z-bend*side)/half_length)**2, 0, 1)**2
    shoulders = np.clip(1-(side/150)**2, 0, 1)**2
    corridor = np.clip((z+228)/32,0,1)*np.clip((131-z)/27,0,1)
    h += rise*ridge*shoulders*corridor**2*(3-2*corridor)
for cx,cz,rx,rz,level in [(0,-264,32,30,11),(56,210,89,63,20)]:
    extent = np.sqrt(((x-cx)/rx)**2+((z-cz)/rz)**2)
    blend = np.clip((extent-1)/.65,0,1)
    h = level+(h-level)*blend**2*(3-2*blend)
h.astype('<f4').tofile(CACHE/'valley-height.f32')

def sample(grid, n, bounds):
    west,south,east,north=bounds
    xx,zz=np.meshgrid(np.linspace(west,east,n),np.linspace(north,south,n))
    return xx,zz,map_coordinates(grid,[(zz/SIZE+.5)*192,(xx/SIZE+.5)*192],order=1)

def mottling(n, scale):
    noise = gaussian_filter(rng.normal(size=(n,n)), scale)
    return noise / max(.001,noise.std())

n=1024
xx,zz,y=sample(h,n,(-600,-600,600,600))
dz,dx=np.gradient(y,SIZE/n)
slope=np.hypot(dx,dz)
forest=np.clip((y-21)/58+.15*mottling(n,10),0,1)
stone=np.clip((slope-.75)*1.25+.17*mottling(n,6),0,.85)
col=np.array([126,125,83.])+forest[:,:,None]*[-65,-45,-32]
rock = np.asarray(Image.open(OUT/'rocky_terrain_02.jpg').convert('RGB'), dtype=float)
texels = rock[np.mod((zz*2).astype(int),rock.shape[0]),np.mod((xx*2).astype(int),rock.shape[1])]
rock_tint = .63*texels + .37*np.array([136,132,116])
col = col*(1-stone[:,:,None])+stone[:,:,None]*rock_tint
grain=5*mottling(n,10)+3*mottling(n,2)+rng.normal(0,2.8,(n,n))
col += grain[:,:,None]
def road_x(z): return np.interp(z,[-600,-260,-140,-52,35,118,168,195,230,340,600],[48,20,-24,-45,-19,25,5,40,120,140,164])
dist=abs(xx-road_x(zz))
# Roadside soil varies gradually into grass. The road mesh supplies the drivable surface.
verge=np.clip((8-dist)/5,0,1)*.8
col=col*(1-verge[:,:,None])+verge[:,:,None]*([134,121,95]+grain[:,:,None]*.8)
plots=(xx>-42)&(xx<130)&(zz>142)&(zz<270)&(dist>9)
field_x=(xx+.16*zz)/19
field_z=(zz-.11*xx)/27
field_index=(np.floor(field_x)*11+np.floor(field_z)*7).astype(int)
field_palette=np.array([[109,111,63],[137,115,79],[117,125,73],[146,133,91],[106,115,79]])
rows=np.cos(xx*1.6+zz*.26)*6+grain*.72
field=field_palette[field_index%len(field_palette)]+rows[:,:,None]
border=np.minimum(abs((field_x+.5)%1-.5)*19,abs((field_z+.5)%1-.5)*27)
mix=np.clip(border/1.3,0,1)*plots*.77
col=col*(1-mix[:,:,None])+field*mix[:,:,None]
Image.fromarray(np.uint8(np.clip(col,0,255))).save(OUT/'ValleyAlbedo.jpg',quality=91)

# The HUD maps this exact rectangle to its chart. Elevation lines come from the collision grid.
xx,zz,y=sample(h,720,(-282,-335,282,285))
shade=np.clip(1.1+.38*np.gradient(y,axis=0)-.30*np.gradient(y,axis=1),.65,1.4)
chart=np.array([30,56,57.])*shade[:,:,None]+np.minimum(y,160)[:,:,None]*[.078,.070,.042]
grad=np.maximum(.08,np.hypot(*np.gradient(y)))
for interval,tint in [(10,[78,105,96]),(50,[120,142,117])]:
    delta=abs((y+interval/2)%interval-interval/2)
    alpha=np.clip(1.1-delta/(grad*1.1),0,1)
    chart=chart*(1-alpha[:,:,None])+np.array(tint)*alpha[:,:,None]
road=np.clip((3.5-abs(xx-road_x(zz)))/2,0,1)*.65
chart=chart*(1-road[:,:,None])+[148,141,111]*road[:,:,None]
im=Image.fromarray(np.uint8(np.clip(chart,0,255)))
draw=ImageDraw.Draw(im)
for i in range(60,720,90):
    draw.line((i,0,i,719),fill=(61,83,80))
    draw.line((0,i,719,i),fill=(61,83,80))
im.save(OUT/'ValleyChart.png')

if args.terrain_only:
    raise SystemExit(0)

# Sealed aggregate panels for the interior floor, with fine grain, expansion joints and cleaned wear.
y,x=np.mgrid[:512,:512]
grain=1.5*mottling(512,5)+rng.normal(0,2,(512,512))
joint=((x%256<2)|(y%256<2))*15
floor=np.array([145,149,145])+grain[:,:,None]-joint[:,:,None]
Image.fromarray(np.uint8(np.clip(floor,0,255))).save(OUT/'WorkshopFloor.jpg',quality=86)

# A worn single-lane surface reads from the air, with pale compacted tracks and broken grass shoulders.
gravel=np.asarray(Image.open(OUT/'gravel_floor.jpg').convert('L'),dtype=float)
aggregate=(gravel-gravel.mean())*.33
edge=np.minimum(x,511-x)/512
treads=np.exp(-((edge-.285)/.068)**2)
center=np.exp(-((x/512-.5)/.11)**2)
asphalt=np.array([116,109,98])+aggregate[:,:,None]+treads[:,:,None]*[17,16,12]+center[:,:,None]*[-6,-4,-2]
shoulder=np.clip((.15-edge+.026*np.sin(y/28)+.016*np.sin(y/12))/.10,0,1)
margin=np.array([126,123,86])+aggregate[:,:,None]*1.1
road=asphalt*(1-shoulder[:,:,None])+margin*shoulder[:,:,None]
Image.fromarray(np.uint8(np.clip(road,0,255))).save(OUT/'PassLane.jpg',quality=92)

# Limewashed walls retain patches and rain marks from the photographed corrugated surface.
metal=np.asarray(Image.open(OUT/'corrugated_iron.jpg').convert('L'),dtype=float)
worn=(metal-gaussian_filter(metal,12))*.12+5*mottling(512,16)
base=np.maximum(0,(y/512-.7)/.3)*(8+5*np.sin(x/30))
stucco=np.array([196,192,169])+worn[:,:,None]-base[:,:,None]*[1.25,1.18,1]
Image.fromarray(np.uint8(np.clip(stucco,0,255))).save(OUT/'LimewashedWall.jpg',quality=90)

# Dim curtains and a sky/treeline reflection keep windows legible even without realtime reflection probes.
height=y/512
trees=.58+.044*np.sin(x/17)+.030*np.sin(x/9)+.034*np.sin(x/37)
glass=np.array([90,123,134])+(1-height[:,:,None])*[34,37,38]
shade=(height>trees)*(.56+height*.18)
glass=glass*(1-shade[:,:,None])+np.array([48,70,66])*shade[:,:,None]
curtain=np.clip((.21-edge)/.075,0,1)*.66
glass=glass*(1-curtain[:,:,None])+([160,154,129]+np.cos(x/4)[:,:,None]*12)*curtain[:,:,None]
Image.fromarray(np.uint8(np.clip(glass,0,255))).save(OUT/'VillageWindow.jpg',quality=89)

# One feathered ground patch for the receiving yard. Alpha reveals the actual meadow at its edges.
east, north = np.meshgrid(np.linspace(-1,1,512), np.linspace(1,-1,512))
stones = np.asarray(Image.open(OUT/'gravel_floor.jpg').convert('RGB'), dtype=float)
stones = np.tile(stones[::2, ::2], (2,2,1))
grain = stones.mean(axis=2) - stones.mean()
dist = np.sqrt(((east + .055*np.sin(5*north))/.78)**2 + ((north-.02)/.78)**2)
track = np.exp(-((east-.10-.10*north)/.18)**2) * np.clip((north+.25)*2,0,1)
edge = .11*mottling(512,12) + .033*mottling(512,2) + .0025*grain
opacity = np.clip((1.08-dist+edge+.24*track)/.38, 0, 1)
opacity *= np.clip((1-np.maximum(abs(east),abs(north)))*12, 0, 1)
soil = np.array([111.,101.,77.]) + grain[:,:,None]*.35
stone = .46*stones + .54*np.array([158.,148.,121.])
cover = np.clip(.32+.71*(1-dist)+.40*track+.1*mottling(512,10),0,1)[:,:,None]
yard = np.dstack((soil*(1-cover)+stone*cover, opacity*255))
Image.fromarray(np.uint8(np.clip(yard,0,255))).save(OUT/'ReceivingYard.png')
