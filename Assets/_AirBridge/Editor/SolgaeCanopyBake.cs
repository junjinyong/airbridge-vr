using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirBridge.Editor
{
    // Bake the existing, correctly oriented tree prefabs, including their alpha-cutout branches.
    // No mission scene or terrain needs to be opened or saved.
    public static class SolgaeCanopyBake
    {
        private const string Art = "Assets/_AirBridge/Environment/Mountain/";
        private const string Atlas = Art + "SolgaeCanopy.png";
        private const string MaterialPath = Art + "Resources/SolgaeCanopy.mat";
        private const int Cell = 256;

        [MenuItem("AirBridge/Rescue Mission/Bake woodland atlas")]
        public static void Bake()
        {
            if (Application.isPlaying || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new System.InvalidOperationException("Bake in a graphics-enabled Editor outside Play.");
            var root = new GameObject("Canopy bake") { hideFlags = HideFlags.HideAndDontSave };
            var camera = root.AddComponent<Camera>();
            camera.enabled=false;
            camera.orthographic=true;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=Color.blue;
            camera.cullingMask=1<<31;
            camera.farClipPlane=70;
            camera.allowHDR=false;
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(Cell,Cell,24,RenderTextureFormat.ARGB32);
            var sheet = new Texture2D(Cell*4,Cell*2,TextureFormat.RGBA32,false);
            var unlit = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            unlit.SetFloat("_AlphaClip",1);
            unlit.SetFloat("_Cutoff",.38f);
            unlit.SetFloat("_Cull",0);
            unlit.EnableKeyword("_ALPHATEST_ON");
            bool fog=RenderSettings.fog;
            try
            {
                RenderSettings.fog=false;
                var types = new[]{"pine1","pine1","tree_elm_01","tree_elm_02"};
                for (int i=0;i<types.Length;i++)
                {
                    var tree = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Art+types[i]+".prefab"));
                    try
                    {
                        tree.transform.position = Vector3.up*3000;
                        tree.transform.rotation = Quaternion.Euler(0,i*53,0);
                        tree.GetComponent<LODGroup>().ForceLOD(0);
                        var parts = tree.GetComponentsInChildren<MeshRenderer>();
                        var bounds = parts[0].bounds;
                        foreach (var part in parts)
                        {
                            part.gameObject.layer=31;
                            unlit.SetTexture("_BaseMap",part.sharedMaterial.GetTexture("_BaseMap"));
                            part.sharedMaterial=unlit;
                            bounds.Encapsulate(part.bounds);
                        }
                        camera.orthographicSize = Mathf.Max(bounds.extents.x,bounds.extents.y,bounds.extents.z)*1.04f;
                        for (int k=0;k<2;k++)
                        {
                            var rotation = Quaternion.Euler(k == 0 ? 0 : 90,0,0);
                            camera.transform.SetPositionAndRotation(bounds.center - rotation*Vector3.forward*35,rotation);
                            camera.aspect=1;
                            RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest{destination=target});
                            RenderTexture.active=target;
                            sheet.ReadPixels(new Rect(0,0,Cell,Cell),i*Cell,k*Cell);
                        }
                    }
                    finally { Object.DestroyImmediate(tree); }
                }
                // URP may force the final output alpha to 1. Key the empty background explicitly.
                var pixels=sheet.GetPixels32();
                int coverage=0;
                for(int i=0;i<pixels.Length;i++)
                {
                    if(pixels[i].b>200 && pixels[i].r<60) pixels[i]=default;
                    else coverage++;
                }
                if(coverage < pixels.Length/10 || coverage > pixels.Length*.85f)
                    throw new System.InvalidOperationException("Canopy bake coverage is invalid: "+coverage);
                sheet.SetPixels32(pixels);
                sheet.Apply();
                File.WriteAllBytes(Atlas,sheet.EncodeToPNG());
            }
            finally
            {
                RenderSettings.fog=fog;
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(unlit);
                Object.DestroyImmediate(sheet);
                Object.DestroyImmediate(root);
            }
            AssetDatabase.ImportAsset(Atlas);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Atlas);
            importer.alphaIsTransparency=true;
            importer.mipMapsPreserveCoverage=true;
            importer.alphaTestReferenceValue=.38f;
            importer.wrapMode=TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            if (!AssetDatabase.IsValidFolder(Art+"Resources")) AssetDatabase.CreateFolder(Art.TrimEnd('/'),"Resources");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            var pine = AssetDatabase.LoadAssetAtPath<Material>("Assets/_AirBridge/Environment/Rural/Pine.mat");
            if (!mat)
            {
                mat=new Material(pine);
                AssetDatabase.CreateAsset(mat,MaterialPath);
            }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Atlas);
            mat.SetTexture("_BaseMap",texture);
            mat.SetTexture("_MainTex",texture);
            mat.SetColor("_BaseColor",new Color(.73f,.78f,.82f,1f));
            mat.SetFloat("_Smoothness",0);
            mat.SetFloat("_SpecularHighlights",0);
            mat.SetFloat("_EnvironmentReflections",0);
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
        }
    }
}
