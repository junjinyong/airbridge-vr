using System.Collections.Generic;
using AirBridge.Environment.Geography;
using UnityEngine;

namespace AirBridge.Environment.Mountain
{
    // Solgae only. Scatter in world space before dividing into render patches:
    // stand edges and nearest-neighbour spacing must cross patch seams.
    internal sealed class WoodlandSites
    {
        internal struct Plant
        {
            public Vector3 foot, axis, across;
            public int column;
            public bool shrub;
        }

        internal struct Stone
        {
            public Vector3 center, along, across;
            public float height;
        }

        internal sealed class Patch
        {
            public readonly List<Plant> trees = new(128), shrubs = new();
            public readonly List<Stone> rocks = new();
        }

        private const int Seed = 119606;
        private const float Bucket = 6f;
        private readonly System.Random random = new(Seed);
        private readonly MapHeightfield ground;
        private readonly Vector3[] route;
        private readonly Vector3 launch;
        private readonly float half, scale, valleyZ, bypassZ;
        private readonly Rect flightBounds;
        private readonly int stride;
        private readonly int[] heads;
        private readonly List<(Vector2 point,int previous)> neighbours = new(15000);
        private readonly Patch[] patches;
        private readonly int tiles;
        private float Unit() => (float)random.NextDouble();

        internal WoodlandSites(MapHeightfield terrain, Vector3[] path, Vector3 start, int tiles, float valleyZ, float bypassZ)
        {
            ground=terrain;
            route=path;
            launch=start;
            this.valleyZ=valleyZ;
            this.bypassZ=bypassZ;
            var bounds=new Bounds(start,Vector3.zero);
            foreach (var point in path) bounds.Encapsulate(point);
            // Broad phase only. Allow more than the widest lane plus a leaning crown.
            flightBounds=Rect.MinMaxRect(bounds.min.x-40,bounds.min.z-40,bounds.max.x+40,bounds.max.z+40);
            half=terrain.size*.5f;
            scale=(terrain.resolution-1)/terrain.size;
            this.tiles=tiles;
            stride=Mathf.CeilToInt(terrain.size/Bucket)+3;
            heads=new int[stride*stride];
            patches=new Patch[tiles*tiles];
            for (int i=0;i<patches.Length;i++) patches[i]=new Patch();
        }

        private int Cell(float x,float z) => 1+(int)((x+half)/Bucket)+stride*(1+(int)((z+half)/Bucket));

        private bool Reserve(float x,float z,float separation)
        {
            var p=new Vector2(x,z);
            int id=Cell(x,z);
            if (separation>0)
                for (int row=id-stride;row<=id+stride;row+=stride)
                for (int i=row-1;i<=row+1;i++)
                for (int n=heads[i];n!=0;n=neighbours[n-1].previous)
                    if ((neighbours[n-1].point-p).sqrMagnitude<separation*separation) return false;
            neighbours.Add((p,heads[id]));
            heads[id]=neighbours.Count;
            return true;
        }

        internal void Protect(Transform grove)
        {
            if (!grove) return;
            foreach (var group in grove.GetComponentsInChildren<LODGroup>(true))
            {
                var p=group.transform.position;
                if (Mathf.Abs(p.x)<half && Mathf.Abs(p.z)<half) Reserve(p.x,p.z,0);
            }
        }

        // Match BuildRelief's diagonal exactly, including the crease at a ridge.
        // The general map sampler interpolates bilinearly across the entire cell.
        private float Surface(float x,float z,out Vector2 gradient)
        {
            int n=ground.resolution;
            float u=Mathf.Clamp((x+half)*scale,0,n-1), v=Mathf.Clamp((z+half)*scale,0,n-1);
            int a=Mathf.Min((int)u,n-2), b=Mathf.Min((int)v,n-2), i=b*n+a;
            u-=a; v-=b;
            var h=ground.heights;
            bool upper=u+v>1;
            float dx=upper ? h[i+n+1]-h[i+n] : h[i+1]-h[i];
            float dz=upper ? h[i+n+1]-h[i+1] : h[i+n]-h[i];
            gradient=new Vector2(dx*scale,dz*scale);
            return upper ? h[i+n+1]+(u-1)*dx+(v-1)*dz : h[i]+u*dx+v*dz;
        }

        private bool Protected(float x,float z,float y)
        {
            if (Mathf.Abs(x-launch.x)<43 && Mathf.Abs(z-launch.z)<46) return true;
            // Cultivated terraces, homes, pasture and approach slopes. Beyond the
            // plots follow the toe of the hillside rather than a rectangular cut.
            if (z>138 && z<276 && x> -46 && x<134 && y<46) return true;
            if (z>126 && z<290 && x> -62 && x<177 && y<26) return true;
            if (z> -396 && z<298 && Mathf.Abs(x-SolgaeWoodland.RoadX(z))<12) return true;
            // Keep the screen of collidable trees beneath the actual power span intact.
            return z>60 && z<90 && x> -102 && x<13;
        }

        // Leave room for the guide's bends, the two tilted gates and their approach
        // sight lines. Low vegetation can occupy the shoulders below flight height.
        private bool InFlightSpace(Vector3 p,float height,float extent)
        {
            if (!flightBounds.Contains(new Vector2(p.x,p.z))) return false;
            bool gateApproach=Mathf.Abs(p.z-valleyZ)<36 || Mathf.Abs(p.z-bypassZ)<39;
            for (int i=1;i<route.Length;i++)
            {
                Vector3 a=route[i-1], d=route[i]-a;
                float lengthSq=d.x*d.x+d.z*d.z;
                float t=lengthSq>0 ? Mathf.Clamp01(((p.x-a.x)*d.x+(p.z-a.z)*d.z)/lengthSq) : 0;
                Vector3 offset=p-(a+t*d);
                float halfWidth=offset.y+height < -9 ? 11 : 18;
                if (gateApproach) halfWidth=22;
                float limit=halfWidth+extent;
                if (offset.x*offset.x+offset.z*offset.z<limit*limit) return true;
            }
            return false;
        }

        private static float Band(float lo,float hi,float x) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(lo,hi,x));

        private static float Stand(float x,float z,out float mix)
        {
            float u=x+72*(Mathf.PerlinNoise(31+x/139,25+z/125)-.5f);
            float v=z+65*(Mathf.PerlinNoise(13+x/117,44+z/142)-.5f);
            float belt=Mathf.PerlinNoise(21+u/184,12+v/160);
            float grove=Mathf.PerlinNoise(19+u/54,37+v/60);
            float edge=Mathf.PerlinNoise(47+u/21,12+v/22);
            mix=Mathf.PerlinNoise(14+u/68,33+v/79);
            return Band(.313f,.66f,.41f*belt+.4f*grove+.19f*edge);
        }

        internal Patch[] Generate()
        {
            // A fixed candidate budget bounds work at scene entry. No scene objects
            // or physics queries per candidate, and no dependence on Unity's RNG.
            for (int i=0;i<78000;i++)
            {
                float x=(Unit()*2-1)*(half-5), z=(Unit()*2-1)*(half-5);
                float y=Surface(x,z,out var gradient);
                if (Protected(x,z,y)) continue;
                float grade=gradient.magnitude;
                float cover=Stand(x,z,out float mix);
                float escarpment=Band(1.17f,2.05f,grade);
                // Surface area per horizontal square metre is sec(slope). Cap it before the cliff falloff.
                float surface=Mathf.Min(1.59f,Mathf.Sqrt(1+grade*grade));
                float inner=1-Band(150,395,Mathf.Max(Mathf.Abs(x),Mathf.Abs(z)*.8f));
                float chance=(.013f+.93f*cover*cover)*surface*(1-.94f*escarpment)*(.66f+1.04f*inner);
                int col=(int)((x+half)*tiles/ground.size), row=(int)((z+half)*tiles/ground.size);
                var patch=patches[row*tiles+col];
                var p=new Vector3(x,y,z);
                if (Unit()<chance && grade<2.09f)
                    PlantTree(patch,p,gradient,grade,cover,mix,escarpment);
                else if (grade>.82f && Unit()<(.015f+.088f*escarpment)*(.20f+inner))
                    Understory(patch,p,gradient,grade,cover);
            }
            return patches;
        }

        private void PlantTree(Patch patch,Vector3 p,Vector2 gradient,float grade,float cover,float mix,float steep)
        {
            float height=(9.8f+Unit()*8f)*(.83f+.34f*cover)*(1-.30f*steep);
            float width=height*(.95f+.24f*Unit())*(1-.3f*Band(.5f,1.55f,grade));
            var tilt=RandomDirection()*(.012f+.054f*Unit())-gradient.normalized*(.048f*Mathf.Clamp01(grade));
            float extent=width*.35f+height*tilt.magnitude;
            if (InFlightSpace(p,height,extent)) return;
            // Sample around the low crown, including the actual uphill direction.
            // Prefer tall-trunked elms on ledges, then narrow or reject the crown.
            float rock=Rise(p,gradient,tilt,height,width);
            bool pine=Unit()<.07f+.9f*Band(.24f,.565f,mix)+.12f*Band(30,145,p.y);
            if (pine && rock>.30f*height && rock<.41f*height)
            {
                width*=.79f;
                rock=Rise(p,gradient,tilt,height,width);
            }
            if (rock>.30f*height) pine=false;
            if (rock>.44f*height)
            {
                width*=.79f;
                if (Rise(p,gradient,tilt,height,width)>.44f*height) return;
            }
            if (!Reserve(p.x,p.z,Mathf.Clamp(2.35f+width*.137f,3.55f,5.3f))) return;
            int species=(pine ? 0 : 2)+random.Next(2);
            patch.trees.Add(MakePlant(p,height,width,tilt,species,false));
        }

        private float Rise(Vector3 p,Vector2 gradient,Vector2 tilt,float height,float width)
        {
            var offset=tilt*(height*.37f);
            var dir=gradient.sqrMagnitude>.0001f ? gradient.normalized : Vector2.right;
            dir*=.34f*width;
            float rise=0;
            for (int k=0;k<8;k++)
            {
                rise=Mathf.Max(rise,Surface(p.x+offset.x+dir.x,p.z+offset.y+dir.y,out _)-p.y);
                dir=new Vector2(dir.x-dir.y,dir.x+dir.y)*.70710678f;
            }
            return rise+.28f;
        }

        private Vector2 RandomDirection()
        {
            float a=Unit()*Mathf.PI*2;
            return new Vector2(Mathf.Cos(a),Mathf.Sin(a));
        }

        private Plant MakePlant(Vector3 p,float height,float width,Vector2 tilt,int column,bool shrub)
        {
            var dir=RandomDirection();
            return new Plant {
                foot=p-Vector3.up*(shrub ? .12f : .28f),
                axis=new Vector3(tilt.x,1,tilt.y)*height,
                across=new Vector3(dir.x,0,dir.y)*(width*.5f),
                column=column, shrub=shrub
            };
        }

        private void Understory(Patch patch,Vector3 p,Vector2 slope,float grade,float cover)
        {
            if (InFlightSpace(p,5,3) || !Reserve(p.x,p.z,3.6f)) return;
            if (grade<1.6f && Unit()<.28f+.65f*cover)
            {
                float h=2.3f+Unit()*2.4f;
                patch.shrubs.Add(MakePlant(p,h,h*1.26f,-slope.normalized*.14f,2+random.Next(2),true));
                return;
            }
            // Outcrops run across the fall line. Partly embed their backs in the slope.
            float radius=1.2f+2.45f*Unit();
            var uphill=new Vector3(slope.x,0,slope.y).normalized;
            patch.rocks.Add(new Stone { center=p,along=Vector3.Cross(uphill,Vector3.up)*radius,
                across=uphill*(radius*(.41f+.34f*Unit())),height=radius*(.32f+.46f*Unit()) });
        }
    }
}
