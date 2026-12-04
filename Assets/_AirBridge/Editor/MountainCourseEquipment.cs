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
            course.corridor=new[]{G(0,-259,17),G(-22,-185,26),G(-54,-100,27),G(-58,-43,25),G(-35,1,24),
                G(29,48,27),G(36,84,27),G(28,118,24),G(47,153,24)};
            var weather=Group(world,"Pass rainfall");var rain=weather.gameObject.AddComponent<ParticleSystem>();
            rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);rain.useAutoRandomSeed=false;rain.randomSeed=119;
            var main=rain.main;main.playOnAwake=false;main.maxParticles=360;main.startLifetime=.9f;main.startSpeed=0;
            main.simulationSpace=ParticleSystemSimulationSpace.World;main.startSize=.033f;main.startColor=new Color(.80f,.89f,.97f,.63f);
            var shape=rain.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(18,3,18);
            var velocity=rain.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
            velocity.x=2;velocity.y=-18;velocity.z=0;
            var rr=rain.GetComponent<ParticleSystemRenderer>();rr.renderMode=ParticleSystemRenderMode.Stretch;
            rr.velocityScale=.032f;rr.lengthScale=2;rr.sharedMaterial=Signal();course.rain=rain;

            var power=Group(world,"Transmission crossing");power.gameObject.AddComponent<PowerLineHazard>();
            Vector3 west=G(-89,70),east=G(4,70);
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
            var birds=Group(world,"Crossing flock");course.birds=new Transform[9];
            var feather=Surface("Swallow plumage",new Color(.105f,.14f,.16f));
            var breast=Surface("Swallow breast",new Color(.70f,.73f,.66f));
            Mesh Wing(float side)
            {
                var v=new[]{new Vector3(0,0,-.09f),new Vector3(.25f*side,.07f,-.15f),new Vector3(.64f*side,.04f,-.36f),
                    new Vector3(.37f*side,.105f,.06f),new Vector3(0,0,.105f)};
                int[] faces={0,1,3,1,2,3,0,3,4,3,1,0,3,2,1,4,3,0};
                var m=new Mesh{vertices=v,triangles=faces};m.RecalculateNormals();return SaveMesh(side<0?"Port wing":"Starboard wing",m);
            }
            var port=Wing(-1);var starboard=Wing(1);
            for(int i=0;i<course.birds.Length;i++)
            {
                var bird=Group(birds,"Mountain swallow",G(-38+(i-4)*2.2f,9+Mathf.Abs(i-4)*2.1f,24+(i%3)*.45f));
                var body=GameObject.CreatePrimitive(PrimitiveType.Sphere);body.transform.SetParent(bird,false);
                body.transform.localScale=new Vector3(.15f,.16f,.49f);body.GetComponent<Renderer>().sharedMaterial=breast;
                Object.DestroyImmediate(body.GetComponent<Collider>());
                MeshObject(bird,"Left wing",port,feather);MeshObject(bird,"Right wing",starboard,feather);
                Beam(bird,new Vector3(0,.01f,-.14f),new Vector3(-.09f,0,-.42f),.055f,feather);
                Beam(bird,new Vector3(0,.01f,-.14f),new Vector3(.09f,0,-.42f),.055f,feather);
                course.birds[i]=bird;
            }
        }
    }
}
