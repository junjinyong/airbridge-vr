using System;
using System.Collections.Generic;
using AirBridge.Mission;
using AirBridge.VR;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace AirBridge.Editor
{
    public static partial class MountainDispatchSetup
    {
        private static Material Signal()
        {
            var material=Asset<Material>("Field signal.mat");
            if(material)return material;
            material=new Material(Shader.Find("AirBridge/Field Signal"));
            AssetDatabase.CreateAsset(material,Art+"Field signal.mat");return material;
        }
        private static LineRenderer Line(Transform root,string name,float width,Color tint)
        {
            var r=Group(root,name).gameObject.AddComponent<LineRenderer>();r.sharedMaterial=Signal();
            r.startWidth=r.endWidth=width;r.startColor=r.endColor=tint;r.numCapVertices=3;
            r.numCornerVertices=3;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            r.useWorldSpace=true;return r;
        }

        private static void BuildControls(Transform root,GroundRescuePlayer player,FlightQuestPresentation presentation)
        {
            var rig=Group(root,"Touch Plus controllers").gameObject.AddComponent<TrackedRescueControllers>();
            Transform Model(string side)
            {
                var grip=Group(rig.transform,side+" grip");
                var model=Object.Instantiate(Asset<GameObject>(side+"Touch.obj"),grip,false);
                var material=Surface(side+" controller",Color.white,side+"Touch.jpg",.32f);
                foreach(var renderer in model.GetComponentsInChildren<Renderer>())
                {renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;}
                grip.gameObject.SetActive(false);return grip;
            }
            rig.leftModel=Model("Left");rig.rightModel=Model("Right");rig.presentation=presentation;
            rig.beam=Line(rig.transform,"Right aim",.009f,Color.white);rig.beam.positionCount=2;rig.beam.enabled=false;
            player.hands=rig;
        }

        private static void BuildHazards(Transform world,MountainCourse course)
        {
            var guide=Line(world,"Village guidance",.27f,new Color(.94f,.18f,.12f,.80f));guide.startWidth=.045f;guide.enabled=false;
            course.guidance=guide;
            ConfigureValley(course);
            var weather=Group(world,"Pass rainfall");var rain=weather.gameObject.AddComponent<ParticleSystem>();
            rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);rain.useAutoRandomSeed=false;rain.randomSeed=119;
            var main=rain.main;main.playOnAwake=false;main.maxParticles=360;main.startLifetime=.9f;main.startSpeed=0;
            main.simulationSpace=ParticleSystemSimulationSpace.World;main.startSize=.033f;main.startColor=new Color(.80f,.89f,.97f,.63f);
            var shape=rain.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(18,3,18);
            var velocity=rain.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
            velocity.x=2;velocity.y=-18;velocity.z=0;
            var rr=rain.GetComponent<ParticleSystemRenderer>();rr.renderMode=ParticleSystemRenderMode.Stretch;
            rr.velocityScale=.032f;rr.lengthScale=2;rr.sharedMaterial=Signal();course.rain=rain;

            BuildTransmission(world);
            BuildFlock(world, course);
            BuildPassScreening(world);
        }

        private static void ConfigureValley(MountainCourse course)
        {
            Vector3 AboveRoad(float z, float height) => G(RoadX(z),z,height);
            const float valleyZ = -3f;
            course.valleyCheckpoint = AboveRoad(valleyZ,10);
            Vector3 beforeWires = G(12,58,21);
            Vector3 rightOfWires = G(34,80,25);
            Vector3 afterWires = G(44,121,29);
            course.corridor = new[]{AboveRoad(PadZ,13), AboveRoad(-260,17), AboveRoad(-182,25), AboveRoad(-140,22), AboveRoad(-112,20),
                AboveRoad(-72,18), AboveRoad(-52,17), AboveRoad(-30,14), course.valleyCheckpoint,
                AboveRoad(13,11), G(-15,35,18), beforeWires,
                rightOfWires, afterWires, G(47,153,24)};

            course.valleyMarker = PlaceGate(course.transform, course.valleyMarker, "Valley checkpoint",
                course.valleyCheckpoint, MountainCourse.ValleyHalfWidth, MountainCourse.ValleyHalfHeight);
            course.wireBypassMarker = PlaceGate(course.transform, course.wireBypassMarker, "Transmission bypass",
                rightOfWires, 15f, 7f);
            // Use the same tangent as the red spline at this waypoint, with the frame upright.
            Vector3 bypassHeading = Vector3.ProjectOnPlane(afterWires-beforeWires,Vector3.up);
            course.wireBypassMarker.transform.localRotation = Quaternion.LookRotation(bypassHeading);
        }

        private static GameObject PlaceGate(Transform root, GameObject existing, string name, Vector3 position, float width, float height)
        {
            var marker = existing ? existing.transform : Group(root,name,position);
            marker.localPosition = position;
            var amber = new Color(1f,.68f,.18f,.86f);
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                float x = side*width;
                var bracket = existing ? marker.GetChild(i).GetComponent<LineRenderer>() : Line(marker, "Amber approach bracket", .20f, amber);
                bracket.useWorldSpace = false;
                bracket.positionCount = 4;
                bracket.SetPositions(new[]{new Vector3(x-side*4,-height,0),new Vector3(x,-height,0),
                    new Vector3(x,height,0),new Vector3(x-side*4,height,0)});
            }
            marker.gameObject.SetActive(false);
            return marker.gameObject;
        }

        private static readonly Vector2 WestPylon = new(-92,77);
        private static readonly Vector2 EastPylon = new(4,73);

        private static void BuildTransmission(Transform world)
        {
            var power=Group(world,"Transmission crossing");power.gameObject.AddComponent<PowerLineHazard>();
            Vector3 west=G(WestPylon.x,WestPylon.y),east=G(EastPylon.x,EastPylon.y);
            foreach(var foot in new[]{west,east})
            {
                var tower=Group(power,"Lattice tower",foot);
                for(int corner=0;corner<4;corner++)
                {
                    var sign=new Vector3(corner%2==0?-1:1,0,corner/2==0?-1:1);
                    var end=sign*.72f+Vector3.up*28;
                    Beam(tower,sign*3,end,.29f,steel,true);
                    for(int tier=0;tier<6;tier++)
                    {
                        float a=tier/6f,b=(tier+1)/6f;
                        var next=corner%2==0?new Vector3(-sign.x,0,sign.z):new Vector3(sign.x,0,-sign.z);
                        Beam(tower,Vector3.Lerp(sign*3,end,a),Vector3.Lerp(next*3,next*.72f+Vector3.up*28,b),.12f,steel);
                    }
                }
                foreach(float y in new[]{20f,26f})Beam(tower,new Vector3(0,y,-6),new Vector3(0,y,6),.36f,steel,true);
                Box(tower,"Maintenance platform",new Vector3(0,22,0),new Vector3(2.7f,.28f,2.7f),slate);
                MergeSurfaces(tower,foot==west?"West pylon":"East pylon");
                var hazard=tower.gameObject.AddComponent<BoxCollider>();hazard.center=Vector3.up*13;hazard.size=new Vector3(3.8f,26,3.8f);hazard.isTrigger=true;
            }
            var cable=Surface("Conductor",new Color(.22f,.24f,.24f));
            foreach(float offset in new[]{-5.4f,0,5.4f})
            {
                Vector3 last=west+new Vector3(0,26,offset);
                for(int i=1;i<=12;i++)
                {
                    float t=i/12f;var next=Vector3.Lerp(west,east,t)+new Vector3(0,26-4*Mathf.Sin(Mathf.PI*t),offset);
                    var wire=Beam(power,last,next,.15f,cable,true);
                    wire.GetComponent<BoxCollider>().size=new Vector3(2.2f,2.2f,1);
                    last=next;
                }
            }
        }

        private static void BuildFlock(Transform world, MountainCourse course)
        {
            const int birdsPerBand = 7;
            const int altitudeBands = 5;
            var birds=Group(world,"Crossing flock");course.birds=new Transform[birdsPerBand*altitudeBands];
            var random = new System.Random(11937);
            float Spread(float range) => ((float)random.NextDouble()-.5f)*range;
            var feather=Surface("Swallow plumage",new Color(.078f,.111f,.134f));
            var breast=Surface("Swallow breast",new Color(.69f,.68f,.57f));
            var bill=Surface("Mountain bird bill",new Color(.17f,.13f,.115f));
            Mesh Wing(float side)
            {
                var shape=new[]{new Vector3(0,0,.15f),new Vector3(.27f*side,.06f,.23f),new Vector3(.53f*side,.09f,.10f),
                    new Vector3(.89f*side,.03f,-.24f),new Vector3(.71f*side,.015f,-.25f),new Vector3(.53f*side,.035f,-.24f),
                    new Vector3(.27f*side,.04f,-.22f),new Vector3(0,-.015f,-.16f),new Vector3(.35f*side,.1f,.015f)};
                var faces=new List<int>();
                for (int i=0; i<8; i++) faces.AddRange(new[]{8,i,(i+1)%8});
                return DoubleSidedBirdMesh(side<0?"Port wing":"Starboard wing", shape, faces.ToArray());
            }
            var port=Wing(-1);var starboard=Wing(1);
            var tail = DoubleSidedBirdMesh("Mountain bird tail", new[]{new Vector3(-.07f,0,-.18f), new Vector3(.07f,0,-.18f),
                new Vector3(.15f,.02f,-.49f), new Vector3(0,.005f,-.38f), new Vector3(-.15f,.02f,-.49f)},
                new[]{0,1,3,1,2,3,0,3,4});
            for(int i=0;i<course.birds.Length;i++)
            {
                int column=i%birdsPerBand, band=i/birdsPerBand;
                float z = 5f+band*3f+Spread(13f);
                float x = RoadX(z)+(column-3)*7f+Spread(8f);
                float height = Ground(RoadX(z),z)+26f+band*10.5f+Spread(6f);
                var bird=Group(birds,"Mountain bird",new Vector3(x,height,z));
                bird.localScale=Vector3.one*(.9f+(i*37%19)*.022f);
                Shape("Back",new Vector3(0,.018f,0),new Vector3(.20f,.19f,.55f),feather);
                Shape("Breast",new Vector3(0,-.027f,.05f),new Vector3(.173f,.133f,.39f),breast);
                Shape("Head",new Vector3(0,.045f,.23f),new Vector3(.143f,.145f,.17f),feather);
                Shape("Bill",new Vector3(0,.037f,.321f),new Vector3(.055f,.041f,.095f),bill);
                MeshObject(bird,"Left wing",port,feather);MeshObject(bird,"Right wing",starboard,feather);
                MeshObject(bird,"Forked tail",tail,feather);
                course.birds[i]=bird;

                void Shape(string part, Vector3 position, Vector3 scale, Material tint)
                {
                    var shape=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    shape.name=part;
                    shape.transform.SetParent(bird,false);
                    shape.transform.localPosition=position;
                    shape.transform.localScale=scale;
                    shape.GetComponent<Renderer>().sharedMaterial=tint;
                    Object.DestroyImmediate(shape.GetComponent<Collider>());
                }
            }
        }

        private static Mesh DoubleSidedBirdMesh(string name, Vector3[] shape, int[] faces)
        {
            var vertices = new Vector3[shape.Length*2];
            Array.Copy(shape, vertices, shape.Length);
            Array.Copy(shape, 0, vertices, shape.Length, shape.Length);
            var triangles = new int[faces.Length*2];
            Array.Copy(faces, triangles, faces.Length);
            for (int i=0; i<faces.Length; i++) triangles[faces.Length+i] = faces[faces.Length-1-i]+shape.Length;
            var mesh = new Mesh{vertices=vertices,triangles=triangles};
            mesh.RecalculateNormals();
            return SaveMesh(name,mesh);
        }
    }
}
