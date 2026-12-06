using AirBridge.Environment.Geography;
using AirBridge.Mission;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace AirBridge.Editor
{
    public static partial class MountainDispatchSetup
    {
        [MenuItem("AirBridge/Rescue Mission/Refresh pilot visuals")]
        public static void RefreshPilotVisuals()
        {
            var scene=SceneManager.GetActiveScene();
            var course=Object.FindFirstObjectByType<MountainCourse>();
            if (Application.isPlaying || scene.path!=FlightBuild.RescueScenePath || !course || scene.isDirty)
                throw new System.InvalidOperationException("Open the saved Solgae scene in Edit mode first.");
            DressReceivingYard(course.flight.destinationSurface.transform,course.flight.heightfield);
            SetWeatherArt(course);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static void SetWeatherArt(MountainCourse course)
        {
            var sky=Asset<Material>("Pass weather sky.mat");
            if (!sky)
            {
                sky=new Material(Shader.Find("AirBridge/Pass Sky"));
                AssetDatabase.CreateAsset(sky,Art+"Pass weather sky.mat");
            }
            var original=Asset<Material>("Mountain sky.mat");
            sky.SetTexture("_MainTex",original.GetTexture("_MainTex"));
            sky.SetColor("_Tint",original.GetColor("_Tint"));
            sky.SetFloat("_Exposure",original.GetFloat("_Exposure"));
            sky.SetFloat("_Rotation",original.GetFloat("_Rotation"));
            course.weatherSky=sky;
            var main=course.rain.main;
            main.startSize=.018f;
            main.startColor=new Color(.8f,.87f,.91f,.40f);
            var streaks=course.rain.GetComponent<ParticleSystemRenderer>();
            streaks.velocityScale=.017f;
            streaks.lengthScale=1.4f;
            EditorUtility.SetDirty(sky);
            EditorUtility.SetDirty(course);
        }

        private static void DressReceivingYard(Transform pad,MapHeightfield heights,string meshName="Receiving yard surface")
        {
            var material=Surface("Receiving yard",Color.white,"ReceivingYard.png",.16f);
            material.SetFloat("_Surface",1);
            material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite",0);
            material.SetOverrideTag("RenderType","Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue=(int)RenderQueue.Transparent-2;
            EditorUtility.SetDirty(material);
            const int segments=12;
            int stride=segments+1;
            var vertices=new Vector3[stride*stride];
            var uv=new Vector2[vertices.Length];
            var tris=new int[segments*segments*6];
            var bounds=pad.GetComponent<BoxCollider>().bounds;
            int t=0;
            for (int z=0;z<=segments;z++)
                for (int x=0;x<=segments;x++)
                {
                    int i=z*stride+x;
                    uv[i]=new Vector2(x,z)/segments;
                    var local=uv[i]*2-Vector2.one;
                    var point=pad.TransformPoint(new Vector3(local.x*.87f,0,local.y*.87f));
                    float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.54f,.97f,
                        Mathf.Max(Mathf.Abs(local.x),Mathf.Abs(local.y))));
                    point.y=Mathf.Lerp(bounds.max.y+.003f,heights.Sample(point.x,point.z)+.026f,edge);
                    vertices[i]=pad.InverseTransformPoint(point);
                    if (x==segments || z==segments) continue;
                    tris[t++]=i; tris[t++]=i+stride; tris[t++]=i+1;
                    tris[t++]=i+1; tris[t++]=i+stride; tris[t++]=i+stride+1;
                }
            var mesh=new Mesh { vertices=vertices, uv=uv, triangles=tris };
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            pad.GetComponent<MeshFilter>().sharedMesh=SaveMesh(meshName,mesh);
            var renderer=pad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
    }
}
