using System;
using System.Linq;
using AirBridge.Drone;
using AirBridge.Mission;
using AirBridge.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AirBridge.Editor
{
    /// <summary>Explicit art pass on the existing two route tiles and the flight briefing.</summary>
    public static class RuralFlightSetup
    {
        const string Rural = "Assets/_AirBridge/Environment/Rural/";
        const string Wildfire = Rural + "Wildfire/";
        const string FlightHouse = "Assets/_AirBridge/Environment/Flight/Prefabs/TrainingHouse.prefab";

        [MenuItem("AirBridge/Part 2/Apply Rural Flight Art")]
        public static void Apply()
        {
            Scene flight = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || flight.path != FlightBuild.ScenePath ||
                flight.isDirty || SceneManager.sceneCount != 1)
                throw new InvalidOperationException("Open the saved Part2Flight scene alone and stop Play first.");

            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[]{Wildfire.TrimEnd('/')}))
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (!importer.importCameras && !importer.importLights) continue;
                importer.importCameras = false;
                importer.importLights = false;
                importer.SaveAndReimport();
            }
            var mission = Object.FindFirstObjectByType<FlightMission>();
            StyleLandingZone(mission);
            var atlas = Surface("Farm", Rural + "FarmSurfaces.png");
            var deciduous = Surface("Elm", Wildfire + "tree_elm_01.png", true);
            var pine = Surface("Pine", Wildfire + "PineCanopy.png", true);
            var hide = Surface("Cattle", Wildfire + "animal_cattle_beige.png");
            string detailPath = Wildfire + "MeadowDetail.png";
            var textureSettings = (TextureImporter)AssetImporter.GetAtPath(detailPath);
            if (textureSettings.sRGBTexture)
            {
                textureSettings.sRGBTexture = false;
                textureSettings.SaveAndReimport();
            }
            var ground = AssetDatabase.LoadAssetAtPath<Material>("Assets/_AirBridge/Environment/Geography/InjeDemo/Terrain.mat");
            ground.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Rural + "ValleyGround.png"));
            ground.SetTexture("_DetailAlbedoMap", AssetDatabase.LoadAssetAtPath<Texture2D>(detailPath));
            ground.SetTextureScale("_DetailAlbedoMap", new Vector2(250, 250));
            ground.SetFloat("_DetailAlbedoMapScale", .65f);
            ground.EnableKeyword("_DETAIL_SCALED");
            EditorUtility.SetDirty(ground);

            for (int z = 0; z < 2; z++)
            {
                var tile = EditorSceneManager.OpenScene($"{GangwonMapSetup.TileDirectory}/Inje_1_{z}.unity", OpenSceneMode.Additive);
                try
                {
                    SceneManager.SetActiveScene(tile);
                    var root = tile.GetRootGameObjects().Single(g => g.name.StartsWith("Training landscape"));
                    ReplaceTrees(root, deciduous, pine);
                    var homes = root.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Training home ")).OrderBy(t=>t.name).ToArray();
                    for (int i = 0; i < homes.Length; i++) DressHome(homes[i], (i + z + 2) % 4, atlas);
                    var art = FreshGroup(root.transform, "Valley agriculture");
                    Model(Rural + $"ValleyPlots{z}.obj", art, atlas);
                    if (z == 1) Pasture(art, mission, hide);
                    foreach (var terrain in tile.GetRootGameObjects().Where(g => g.name == "DEM terrain"))
                        terrain.GetComponent<Renderer>().receiveShadows = true;
                    EditorSceneManager.MarkSceneDirty(tile);
                    if (!EditorSceneManager.SaveScene(tile)) throw new InvalidOperationException("Tile save failed.");
                }
                finally { EditorSceneManager.CloseScene(tile, true); }
            }
            SceneManager.SetActiveScene(flight);
            var siteHomes = flight.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>())
                .Where(t=>PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject)==t.gameObject &&
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)==FlightHouse)
                .OrderBy(t=>t.position.x).ToArray();
            for (int i=0;i<siteHomes.Length;i++) DressHome(siteHomes[i],i%4,atlas);
            var sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l=>l.type==LightType.Directional);
            sun.transform.rotation = Quaternion.Euler(39,-52,0);
            sun.color = new Color(1,.94f,.84f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Hard;
            sun.shadowStrength = .83f;
            sun.shadowBias = .035f;
            sun.shadowNormalBias = .17f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.60f,.69f,.78f);
            RenderSettings.ambientEquatorColor = new Color(.43f,.47f,.44f);
            RenderSettings.ambientGroundColor = new Color(.36f,.32f,.24f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 280;
            RenderSettings.fogEndDistance = 1780;
            RenderSettings.fogColor = new Color(.62f,.72f,.78f);
            var motor = mission.GetComponent<AudioSource>();
            if (!motor) motor = mission.gameObject.AddComponent<AudioSource>();
            motor.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_AirBridge/Drone/RotorLoop.wav");
            motor.loop = true; motor.playOnAwake = false; motor.volume = 0;
            motor.spatialBlend = .55f; motor.minDistance = 4; motor.maxDistance = 60;
            motor.dopplerLevel = 0;
            if (!mission.GetComponent<RotorAudio>()) mission.gameObject.AddComponent<RotorAudio>();
            var hud = Object.FindFirstObjectByType<FlightHud>();
            var guide = hud.controllerGuide;
            if (!guide)
            {
                guide = new GameObject("Touch Plus briefing",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
                guide.transform.SetParent(hud.transform,false);
            }
            var image = guide.GetComponent<RawImage>();
            image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_AirBridge/UI/TouchGuide/TouchPlus.png");
            image.raycastTarget = false;
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(.5f,.5f);
            image.rectTransform.anchoredPosition = new Vector2(-126,-100);
            image.rectTransform.sizeDelta = new Vector2(730,306.6f);
            hud.controllerGuide = guide;
            hud.transform.Find("Credits").GetComponent<Text>().text = "OSM contributors / ODbL  |  Copernicus DEM  |  Innerscene, Kenney, Quaternius / CC0  |  Art: Wildfire Games • wildfiregames.com • creativecommons.org/licenses/by-sa/3.0";
            EditorSceneManager.MarkSceneDirty(flight);
            if (!EditorSceneManager.SaveScene(flight)) throw new InvalidOperationException("Flight scene save failed.");
            AssetDatabase.SaveAssets();
        }

        static Material Surface(string name, string texture, bool foliage = false)
        {
            string path = Rural + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat,path);
            }
            mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
            mat.SetFloat("_Smoothness",.13f);
            mat.SetFloat("_Cull",0);
            mat.enableInstancing = true;
            if (foliage)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(texture);
                if (!importer.mipMapsPreserveCoverage || !importer.alphaIsTransparency)
                {
                    importer.mipMapsPreserveCoverage = true;
                    importer.alphaTestReferenceValue = .38f;
                    importer.alphaIsTransparency = true;
                    importer.SaveAndReimport();
                }
                mat.SetFloat("_AlphaClip",1); mat.SetFloat("_Cutoff",.38f);
                mat.EnableKeyword("_ALPHATEST_ON"); mat.SetOverrideTag("RenderType","TransparentCutout");
                mat.renderQueue=(int)RenderQueue.AlphaTest;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Transform FreshGroup(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing) Object.DestroyImmediate(existing.gameObject);
            var group = new GameObject(name).transform;
            group.SetParent(parent,false);
            return group;
        }

        static GameObject Model(string path, Transform parent, Material mat)
        {
            var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent, false);
            foreach(var r in model.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = Enumerable.Repeat(mat,r.sharedMaterials.Length).ToArray();
            return model;
        }

        static Bounds BoundsOf(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>().Where(r => !r.GetComponent<TextMesh>() && r.enabled).ToArray();
            var bounds = renderers.First().bounds;
            foreach(var r in renderers) bounds.Encapsulate(r.bounds);
            return bounds;
        }

        static void DressHome(Transform home, int index, Material atlas)
        {
            var oldVisual = home.Find("Farm dwelling");
            if (oldVisual) Object.DestroyImmediate(oldVisual.gameObject);
            // Preserve the existing local foundation/collision footprint as the authoring reference.
            var originals = home.GetComponentsInChildren<MeshRenderer>(true).Where(r=>!r.GetComponent<TextMesh>()).ToArray();
            foreach(var r in originals) r.enabled=true;
            var bounds=BoundsOf(home.gameObject);
            foreach(var r in originals) r.enabled=false;
            var visual=FreshGroup(home,"Farm dwelling");
            var house=Model(Rural+$"Farmhouse{index+1}.obj",visual,atlas);
            var raw=BoundsOf(house);
            house.transform.localScale *= Mathf.Min(bounds.size.x/raw.size.x,bounds.size.z/raw.size.z);
            var fitted=BoundsOf(house);
            house.transform.position+=new Vector3(bounds.center.x-fitted.center.x,bounds.min.y-fitted.min.y,bounds.center.z-fitted.center.z);
        }

        static void ReplaceTrees(GameObject root, Material elm, Material pine)
        {
            foreach(var lod in root.GetComponentsInChildren<LODGroup>())
            {
                var forest=FreshGroup(lod.transform,"Mixed canopy");
                var trunks=lod.GetComponentsInChildren<BoxCollider>().Where(c=>c.name=="Trunk collision").ToArray();
                var rand=new System.Random(2000+Mathf.RoundToInt(lod.transform.position.x));
                foreach(var trunk in trunks)
                {
                    int type=rand.Next(3);
                    string mesh=type==0?"pine1":type==1?"tree_elm_01":"tree_elm_02";
                    var tree=Model(Wildfire+mesh+".dae",forest,type==0?pine:elm);
                    // A Collada root may carry the Z-up to Y-up conversion. Turn about world up after importing.
                    tree.transform.rotation=Quaternion.AngleAxis(rand.Next(360),Vector3.up)*tree.transform.rotation;
                    tree.transform.localScale *= (trunk.bounds.size.y/.44f)/BoundsOf(tree).size.y;
                    var b=BoundsOf(tree);
                    tree.transform.position+=new Vector3(trunk.bounds.center.x-tree.transform.position.x,
                        trunk.bounds.min.y-b.min.y-.13f,trunk.bounds.center.z-tree.transform.position.z);
                }
                var previous=lod.GetComponent<MeshRenderer>();
                if(previous) previous.enabled=false;
                lod.SetLODs(new[]{new LOD(.034f,forest.GetComponentsInChildren<Renderer>())});
                lod.RecalculateBounds();
            }
        }

        static void StyleLandingZone(FlightMission mission)
        {
            var surface = mission.destinationSurface.GetComponent<MeshRenderer>();
            var material = surface.sharedMaterial;
            var shader = Shader.Find("AirBridge/Landing Zone");
            if (!shader) throw new InvalidOperationException("Landing Zone shader is unavailable.");
            material.shader = shader;
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetFloat("_Radius", mission.landingRadius);
            surface.shadowCastingMode = ShadowCastingMode.Off;
            foreach (Transform child in surface.transform)
                if (child.name.StartsWith("Pad H ", StringComparison.Ordinal))
                    child.GetComponent<MeshRenderer>().enabled = false;
            EditorUtility.SetDirty(material);
        }

        static void Pasture(Transform root, FlightMission mission, Material hide) =>
            PopulatePasture(root, mission, hide, new Vector2(-281, -422));

        internal static void PopulatePasture(Transform root, FlightMission mission, Material hide, Vector2 area)
        {
            var pasture=FreshGroup(root,"Hanwoo pasture");
            for(int i=0;i<4;i++)
            {
                var cow=Model(Wildfire+"cattle_female_a.dae",pasture,hide);
                cow.name="Grazing cattle "+(i+1);
                cow.transform.rotation=Quaternion.Euler(0,52+i*79,0);
                var skin=cow.GetComponentInChildren<SkinnedMeshRenderer>();
                if(skin){var baked=new Mesh();skin.BakeMesh(baked);skin.localBounds=baked.bounds;Object.DestroyImmediate(baked);}
                cow.transform.localScale *= (1.45f+i*.04f)/BoundsOf(cow).size.y;
                float x=area.x+(i%2)*5, z=area.y+(i/2)*6;
                var b=BoundsOf(cow);
                cow.transform.position+=new Vector3(x-b.center.x,mission.heightfield.Sample(x,z)-b.min.y-.04f,z-b.center.z);
            }
            Fence(pasture,mission,area-new Vector2(6,6),16,1.5f);
        }

        internal static void Fence(Transform pasture, FlightMission mission, Vector2 corner, float span, float height)
        {
            var wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/_AirBridge/Environment/Flight/Materials/Forecourt.mat");
            for(int axis=0;axis<2;axis++) for(int side=0;side<2;side++)
            {
                Vector3 last=Vector3.zero;
                for(int step=0;step<=4;step++)
                {
                    float x=corner.x+(axis==0?step*.25f:side)*span, z=corner.y+(axis==0?side:step*.25f)*span;
                    Vector3 foot=new Vector3(x,mission.heightfield.Sample(x,z)-.1f,z);
                    Pole(pasture,foot,foot+Vector3.up*height,.16f,wood);
                    if(step>0) foreach(float y in new[]{height*(.62f/1.5f),height*(1.18f/1.5f)})
                        Pole(pasture,last+Vector3.up*y,foot+Vector3.up*y,.09f,wood);
                    last=foot;
                }
            }
        }

        static void Pole(Transform parent,Vector3 a,Vector3 b,float width,Material mat)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name="Fence timber";go.transform.SetParent(parent,false);
            go.transform.position=(a+b)/2;go.transform.rotation=Quaternion.FromToRotation(Vector3.up,(b-a).normalized);
            go.transform.localScale=new Vector3(width,(b-a).magnitude,width);
            go.GetComponent<Renderer>().sharedMaterial=mat;
        }
    }
}
