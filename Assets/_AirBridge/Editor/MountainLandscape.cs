using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AirBridge.Environment.Geography;
using AirBridge.Mission;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace AirBridge.Editor
{
    public static partial class MountainDispatchSetup
    {
        [MenuItem("AirBridge/Rescue Mission/Refresh valley pass")]
        public static void RefreshValleyPass() => RefreshRelief(true);

        [MenuItem("AirBridge/Rescue Mission/Refresh training field")]
        public static void RefreshTrainingField() => RefreshRelief(false);

        private static bool InPracticeField(float x,float z) =>
            Mathf.Abs(x) < 57 && Mathf.Abs(z-PadZ) < 61;

        private static void RefitLaunch(MountainCourse course)
        {
            var room = course.transform.Find("119 drone operations center");
            var apron = room.Find("Launch apron/Apron");
            float shift = ApronZ - apron.localPosition.z;
            if (Mathf.Abs(shift) > .001f)
            {
                // The pad slab and H are baked into two of the room's material batches.
                // Translate only apron vertices beyond the front eave, alongside their collider.
                foreach (var name in new[]{"Gravel","Marking"})
                {
                    var mesh = Asset<Mesh>("Operations center "+name+".asset");
                    var vertices = mesh.vertices;
                    int count = 0;
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        if (vertices[i].z < apron.localPosition.z - 4.01f) continue;
                        vertices[i].z += shift;
                        count++;
                    }
                    if (count != (name=="Gravel" ? 24 : 72))
                        throw new InvalidOperationException("Unexpected apron geometry: "+name+" "+count);
                    mesh.vertices = vertices;
                    mesh.RecalculateBounds();
                    EditorUtility.SetDirty(mesh);
                }
                apron.localPosition += Vector3.forward * shift;
            }
            room.position = G(0,CenterZ);
            var flight = course.flight;
            flight.launch.position = G(0,PadZ,.29f);
            flight.transform.SetPositionAndRotation(flight.launch.position,flight.launch.rotation);
        }

        private static void RefreshRelief(bool rebuildObstacles)
        {
            var course = SavedValleyCourse(out var scene);
            if (!File.Exists("Artifacts/Diagnostics/mountain-dispatch/valley-height.f32"))
                throw new InvalidOperationException("Bake the revised Solgae terrain first.");

            var root = course.transform;
            var trees = root.Find("Mixed montane woodland").GetComponentsInChildren<LODGroup>(true)
                .Select(lod => lod.transform).ToArray();
            var offsets = trees.Select(tree => tree.position.y - course.flight.heightfield.Sample(tree.position.x, tree.position.z)).ToArray();
            terrain = LoadSolgaeHeightfield();
            var relief = root.Find("Pass relief");
            var mesh = BuildRelief(terrain);
            relief.GetComponent<MeshFilter>().sharedMesh = mesh;
            var groundCollider = relief.GetComponent<MeshCollider>();
            groundCollider.sharedMesh = null;
            groundCollider.sharedMesh = mesh;
            root.Find("Village road").GetComponent<MeshFilter>().sharedMesh = BuildVillageRoad();
            for (int i = 0; i < trees.Length; i++)
            {
                Vector3 old = trees[i].position;
                if (InPracticeField(old.x,old.z))
                    Object.DestroyImmediate(trees[i].gameObject);
                else if (Mathf.Abs(Ground(old.x,old.z) + offsets[i] - old.y) > .001f)
                    trees[i].position = G(old.x, old.z, offsets[i]);
            }

            RefitLaunch(course);
            if (rebuildObstacles) RefreshPassObjects(scene,course);
            else
            {
                ConfigureValley(course);
                SavePassScene(scene,course);
            }
        }

        [MenuItem("AirBridge/Rescue Mission/Refresh valley obstacles")]
        public static void RefreshValleyObstacles()
        {
            var course = SavedValleyCourse(out var scene);
            terrain = course.flight.heightfield;
            RefreshPassObjects(scene,course);
        }

        [MenuItem("AirBridge/Rescue Mission/Refresh valley guidance")]
        public static void RefreshValleyGuidance()
        {
            var course = SavedValleyCourse(out var scene);
            terrain = course.flight.heightfield;
            ConfigureValley(course);
            SavePassScene(scene,course);
        }

        private static MountainCourse SavedValleyCourse(out Scene scene)
        {
            scene = SceneManager.GetActiveScene();
            if (Application.isBatchMode && scene.path != FlightBuild.RescueScenePath)
                scene = EditorSceneManager.OpenScene(FlightBuild.RescueScenePath);
            var course = Object.FindFirstObjectByType<MountainCourse>();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != FlightBuild.RescueScenePath || !course)
                throw new InvalidOperationException("Open the saved Solgae scene in Edit mode.");
            return course;
        }

        private static void RefreshPassObjects(Scene scene, MountainCourse course)
        {
            var root = course.transform;
            foreach (string name in new[]{"Transmission crossing", "Crossing flock", "Valley checkpoint", "Transmission bypass", "Obstacle woodland"})
                if (root.Find(name) is Transform existing) Object.DestroyImmediate(existing.gameObject);
            steel = Asset<Material>("Galvanized frame.mat");
            slate = Asset<Material>("Roof steel.mat");
            BuildTransmission(root);
            BuildFlock(root, course);
            ConfigureValley(course);
            BuildPassScreening(root);
            SavePassScene(scene,course);
        }

        private static void SavePassScene(Scene scene, MountainCourse course)
        {
            EditorUtility.SetDirty(course);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the Solgae mountain pass.");
            AssetDatabase.SaveAssets();
        }

        private static void BuildPassScreening(Transform world)
        {
            var woodland = Group(world, "Obstacle woodland");
            var shoulders = Group(woodland, "Wooded valley shoulders");
            var crossing = Group(woodland, "Trees below the transmission crossing");
            var pine = Asset<GameObject>("pine1.prefab");
            var elm = Asset<GameObject>("tree_elm_01.prefab");
            var occupied = world.Find("Mixed montane woodland").GetComponentsInChildren<LODGroup>()
                .Select(tree => MountainCourse.Plan(tree.transform.position)).ToList();
            var random = new System.Random(11971);
            float Between(float min, float max) => Mathf.Lerp(min,max,(float)random.NextDouble());

            foreach (int side in new[]{-1,1})
            {
                for (int grove = 0; grove < 4; grove++)
                {
                    float centerZ = -52+grove*21+Between(-7,7);
                    float offset = Between(23,33);
                    for (int candidate = 0; candidate < 10; candidate++)
                    {
                        float z = centerZ+Between(-11,11);
                        float x = RoadX(z)+side*(offset+Between(-5,10));
                        Place(shoulders,x,z,Between(17,23), candidate%5 != 0);
                    }
                }
            }

            float westY=Ground(WestPylon.x,WestPylon.y), eastY=Ground(EastPylon.x,EastPylon.y);
            for (int candidate = 0; candidate < 56; candidate++)
            {
                float t = Between(.11f,.88f);
                Vector2 at = Vector2.Lerp(WestPylon,EastPylon,t);
                at.y += Between(-9,10);
                if (Mathf.Abs(at.x-RoadX(at.y)) < 7f) continue;
                float wireHeight = Mathf.Lerp(westY,eastY,t)+26f-4f*Mathf.Sin(Mathf.PI*t);
                float height = Mathf.Min(Between(15,23),wireHeight-Ground(at.x,at.y)-2.5f);
                if (height >= 13f) Place(crossing,at.x,at.y,height,candidate%4 != 0);
            }

            void Place(Transform parent, float x, float z, float height, bool conifer)
            {
                var position = new Vector2(x,z);
                if (occupied.Any(other => (position-other).sqrMagnitude < 22f)) return;
                occupied.Add(position);
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(conifer ? pine : elm,parent);
                tree.transform.SetPositionAndRotation(G(x,z,-.16f),Quaternion.Euler(0,Between(0,360),0));
                float nativeHeight = conifer ? 15.1f : 12.5f;
                tree.transform.localScale = Vector3.one*(height/nativeHeight);
                // Collide with the trunk and the dense inner crown. Open gaps remain between groves.
                var crown = Group(tree.transform,"Inner crown").gameObject.AddComponent<CapsuleCollider>();
                crown.center = Vector3.up*(nativeHeight*.58f);
                crown.height = nativeHeight*.56f;
                crown.radius = conifer ? 1.05f : 1.25f;
            }
        }

        private static MapHeightfield MakeTerrain(Transform world)
        {
            var map = LoadSolgaeHeightfield();
            var ground=Surface("Mountain floor",Color.white,"ValleyAlbedo.jpg");
            // A neutral detail map preserves the large-scale forest/rock colours beneath it.
            ground.SetTexture("_DetailAlbedoMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Rural+"Wildfire/MeadowDetail.png"));
            ground.SetTextureScale("_DetailAlbedoMap",new Vector2(160,160));ground.SetFloat("_DetailAlbedoMapScale",.7f);
            ground.EnableKeyword("_DETAIL_SCALED");
            MeshObject(world,"Pass relief",BuildRelief(map),ground,true);
            return map;
        }

        private static MapHeightfield LoadSolgaeHeightfield()
        {
            var map=Asset<MapHeightfield>("Solgae elevation.asset");
            if(!map){map=ScriptableObject.CreateInstance<MapHeightfield>();AssetDatabase.CreateAsset(map,Art+"Solgae elevation.asset");}
            const int n=193;
            const string source="Artifacts/Diagnostics/mountain-dispatch/valley-height.f32";
            if(File.Exists(source))
            {
                byte[] bytes=File.ReadAllBytes(source);
                if(bytes.Length!=n*n*4)throw new InvalidDataException(source);
                map.heights=new float[n*n];Buffer.BlockCopy(bytes,0,map.heights,0,bytes.Length);
            }
            if(map.heights==null || map.heights.Length!=n*n)throw new InvalidOperationException("Run tools/mountain/bake_landscape.py first.");
            map.resolution=n;map.size=1200;EditorUtility.SetDirty(map);
            return map;
        }

        private static Mesh BuildRelief(MapHeightfield map)
        {
            int n = map.resolution;
            var verts=new Vector3[n*n];var uv=new Vector2[n*n];var tris=new int[(n-1)*(n-1)*6];int k=0;
            for(int z=0;z<n;z++)for(int x=0;x<n;x++)
            {
                int i=z*n+x;uv[i]=new Vector2(x,z)/(n-1);
                verts[i]=new Vector3((uv[i].x-.5f)*map.size,map.heights[i],(uv[i].y-.5f)*map.size);
                if(x==n-1 || z==n-1)continue;
                tris[k++]=i;tris[k++]=i+n;tris[k++]=i+1;tris[k++]=i+1;tris[k++]=i+n;tris[k++]=i+n+1;
            }
            var mesh=new Mesh{vertices=verts,uv=uv,triangles=tris};mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.RecalculateTangents();
            return SaveMesh("Mountain relief",mesh);
        }
        private static float RoadX(float z) => AirBridge.Environment.Mountain.SolgaeWoodland.RoadX(z);
        private static Mesh BuildVillageRoad()
        {
            var verts=new List<Vector3>();var tex=new List<Vector2>();var tris=new List<int>();
            float length=0;
            for(int z=-385;z<=281;z+=3)
            {
                var n=new Vector2(2,-(RoadX(z+1)-RoadX(z-1))).normalized*2.75f;
                float taper=Mathf.Lerp(1,.24f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(245,281,z)));
                n*=taper;
                float x=RoadX(z);var a=G(x-n.x,z-n.y,.15f);var b=G(x+n.x,z+n.y,.15f);
                if(verts.Count>0)length+=Vector3.Distance(a,verts[^2]);
                int i=verts.Count;verts.Add(a);verts.Add(b);tex.Add(new Vector2(0,length/5));tex.Add(new Vector2(1,length/5));
                if(i>0)tris.AddRange(new[]{i-2,i,i-1,i-1,i,i+1});
            }
            var mesh=new Mesh();mesh.SetVertices(verts);mesh.SetUVs(0,tex);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
            return SaveMesh("Village road",mesh);
        }

        private static void BuildLandscape(Transform world)
        {
            MeshObject(world,"Village road",BuildVillageRoad(),asphalt);
            var trees=new[]{"pine1","tree_elm_01","tree_elm_02"}.Select((name,i)=>TreePrefab(name,i)).ToArray();
            var forest=Group(world,"Mixed montane woodland");var rand=new System.Random(11903);
            for(int i=0;i<710;i++)
            {
                float z=rand.Next(-380,374),x=rand.Next(-297,299);
                if(Mathf.Abs(x-RoadX(z))<16 || (Mathf.Abs(x-55)<103 && Mathf.Abs(z-209)<70) ||
                    InPracticeField(x,z))continue;
                var tree=(GameObject)PrefabUtility.InstantiatePrefab(trees[rand.Next(5)<3?0:rand.Next(1,3)],forest);
                tree.transform.SetPositionAndRotation(G(x,z,-.18f),Quaternion.Euler(0,rand.Next(360),0));
                tree.transform.localScale=Vector3.one*(rand.Next(72,138)*.01f);
            }
            // Orchard trees and wooded shoulders give the village a recognisable edge.
            foreach(var location in new[]{new Vector2(3,167),new Vector2(10,206),new Vector2(53,202),new Vector2(62,245),
                new Vector2(132,194),new Vector2(135,221),new Vector2(22,250),new Vector2(34,245),new Vector2(-14,230)})
            {
                var tree=(GameObject)PrefabUtility.InstantiatePrefab(trees[1+rand.Next(2)],forest);
                tree.transform.SetPositionAndRotation(G(location.x,location.y,-.22f),Quaternion.Euler(0,rand.Next(360),0));
                tree.transform.localScale=Vector3.one*.78f;
            }
            // Lodge roofs and field edges break up the forest when seen from a moving aircraft.
            var fields=Group(world,"Terraced kitchen gardens");
            for(int j=0;j<4;j++)for(int i=0;i<9;i++)
            {
                float x=-4+i*.9f+j*18,z=181+j%2*57;
                Box(fields,"Planted furrow",G(x,z,.02f),new Vector3(.49f,.22f,8+j*.8f),timber);
            }
            MergeSurfaces(fields,"Gardens");
        }

        private static GameObject TreePrefab(string name,int type)
        {
            var root=new GameObject(name+" tree");
            if(type==0)
            {
                MeshObject(root.transform,"Needles and bark",MakePine(),AssetDatabase.LoadAssetAtPath<Material>(Rural+"Pine.mat"));
            }
            else
            {
                var source=AssetDatabase.LoadAssetAtPath<GameObject>(Rural+"Wildfire/"+name+".dae");
                var model=Object.Instantiate(source,root.transform,false);
                var bounds=Bounds(model.GetComponentsInChildren<MeshRenderer>());
                model.transform.localScale*=12.5f/bounds.size.y;
                bounds=Bounds(model.GetComponentsInChildren<MeshRenderer>());
                model.transform.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            }
            var renderers=root.GetComponentsInChildren<MeshRenderer>();
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Rural+(type==0?"Pine.mat":"Elm.mat"));
            foreach(var r in renderers){r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;}
            var lod=root.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.019f,renderers)});lod.RecalculateBounds();
            var trunk=root.AddComponent<CapsuleCollider>();trunk.height=type==0?9:7;trunk.radius=.32f;trunk.center=Vector3.up*(trunk.height/2);
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,Art+name+".prefab");Object.DestroyImmediate(root);return prefab;
        }

        // Bent, overlapping boughs retain volume from above and at eye level using the same cutout atlas.
        private static Mesh MakePine()
        {
            var points=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            var random=new System.Random(4103);
            float Jitter()=> (float)random.NextDouble()-.5f;
            void Quad(int a,int b,int c,int d)=>triangles.AddRange(new[]{a,c,b,b,c,d});
            const int sides=7;
            for(int level=0;level<3;level++)for(int i=0;i<=sides;i++)
            {
                float a=i*Mathf.PI*2/sides;
                float radius=level==0?.34f:level==1?.20f:.035f;
                points.Add(new Vector3(Mathf.Cos(a)*radius,level*7.55f,Mathf.Sin(a)*radius));
                uv.Add(new Vector2(.77f+.206f*i/sides,.023f+level*.121f));
                int p=points.Count-1;if(level>0 && i>0)Quad(p-sides-2,p-sides-1,p-1,p);
            }
            for(int ring=0;ring<15;ring++)
            {
                float fraction=ring/15f;
                int count=ring<10?8:6;
                for(int b=0;b<count;b++)
                {
                    float angle=ring*2.4f+(b+Jitter()*.57f)*Mathf.PI*2/count;
                    var outward=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    var tangent=new Vector3(-outward.z,0,outward.x);
                    float height=3.6f+ring*.77f+Jitter()*.86f;
                    float reach=.36f+4.1f*Mathf.Pow(1-fraction,.78f)*(1+Jitter()*.35f);
                    float twist=Jitter()*.5f;
                    int start=points.Count;
                    for(int length=0;length<3;length++)for(int across=-1;across<=1;across++)
                    {
                        float t=length*.5f;
                        float spread=length==0?.10f:length==1?.53f:.40f;
                        var p=outward*(.08f+reach*t)+tangent*((across*spread+twist*t)*reach);
                        p.y=height+reach*(.18f*Mathf.Sin(t*Mathf.PI)-.33f*t*t-Mathf.Abs(across)*spread*.83f);
                        points.Add(p);
                        uv.Add(new Vector2(.248f+across*(length==0?.025f:.21f),.73f+t*.259f));
                        if(length>0 && across>-1){int n=points.Count-1;Quad(n-4,n-3,n-1,n);}
                    }
                    // A hanging spray gives each branch a broken tip on the horizon.
                    int tip=points.Count;
                    points.Add(points[start+4]+Vector3.up*(reach*.07f));
                    points.Add(points[start+6]);points.Add(points[start+8]);
                    points.Add(points[start+7]+Vector3.down*(reach*.31f));
                    uv.AddRange(new[]{new Vector2(.25f,.74f),new Vector2(.04f,.89f),new Vector2(.456f,.89f),new Vector2(.25f,.985f)});
                    Quad(tip,tip+1,tip+2,tip+3);
                }
            }
            var mesh=new Mesh();mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();return SaveMesh("Mountain pine boughs",mesh);
        }
        private static Bounds Bounds(IEnumerable<Renderer> renderers)
        {
            var list=renderers.ToArray();var b=list[0].bounds;
            foreach(var r in list.Skip(1))b.Encapsulate(r.bounds);return b;
        }

        private static Transform BuildCenter(Transform world)
        {
            var room=Group(world,"119 drone operations center",G(0,CenterZ));
            // Work bay opens north onto the launch apron. Side window openings are real sight lines.
            var floorMat=Surface("Sealed floor",new Color(.83f,.86f,.84f),"WorkshopFloor.jpg",.32f);
            floorMat.SetTextureScale("_BaseMap",new Vector2(4,3));
            Box(room,"Bay floor",new Vector3(0,.015f,0),new Vector3(15,.1f,11),floorMat,true);
            // Paint sets the pedestrian aisle apart from the rolling shutter and the apron.
            for(int side=-1;side<=1;side+=2)Box(room,"Aisle stripe",new Vector3(side*1.34f,.069f,1.4f),new Vector3(.07f,.008f,7.8f),paint);
            Box(room,"Back wall",new Vector3(0,1.9f,-5.5f),new Vector3(15,3.8f,.22f),plaster,true);
            foreach(int x in new[]{-1,1})
            {
                Box(room,"Dado",new Vector3(x*7.45f,.53f,0),new Vector3(.20f,1.06f,11),timber,true);
                Box(room,"Window header",new Vector3(x*7.45f,3.45f,0),new Vector3(.23f,.73f,11),plaster,true);
                for(int z=-5;z<=5;z+=2)
                    Box(room,"Window mullion",new Vector3(x*7.45f,2f,z),new Vector3(.18f,2.06f,.115f),steel,true);
                Box(room,"Open bay jamb",new Vector3(x*5.67f,1.85f,5.45f),new Vector3(3.65f,3.7f,.23f),timber,true);
            }
            Box(room,"Insulated ceiling",new Vector3(0,3.9f,0),new Vector3(15.4f,.22f,11.8f),slate,true);
            for(int z=-4;z<5;z+=4)
            {
                Box(room,"Roof truss",new Vector3(0,3.60f,z),new Vector3(15,.26f,.12f),steel);
                Box(room,"Work light",new Vector3(0,3.44f,z),new Vector3(4,.07f,.20f),lamp);
            }
            for(int i=0;i<4;i++)Box(room,"Steel shelving upright",new Vector3(-5.65f+(i%2)*3.65f,.83f,2.56f+(i/2)*.95f),new Vector3(.08f,1.68f,.08f),steel,true);
            foreach(float y in new[]{.42f,.99f})Box(room,"Medical shelf",new Vector3(-3.82f,y,3.05f),new Vector3(3.8f,.1f,1.02f),timber,true);
            // Recessed radio rack with screen, channel lamps and a ventilation grille.
            Box(room,"Radio cabinet",new Vector3(-5.65f,1.0f,-4.65f),new Vector3(1.45f,2.0f,.82f),steel,true);
            for(int n=0;n<6;n++){
                Box(room,"Rack front",new Vector3(-5.65f,.28f+n*.265f,-4.22f),new Vector3(1.25f,.22f,.055f),slate);
                Box(room,"Power lamp",new Vector3(-5.20f,.28f+n*.265f,-4.183f),new Vector3(.052f,.042f,.024f),lamp);
            }
            Box(room,"Operations board",new Vector3(-1.5f,2.05f,-5.34f),new Vector3(6.2f,1.8f,.08f),steel);
            Box(room,"Shelf nameplate",new Vector3(-3.82f,1.54f,3.63f),new Vector3(3.57f,.38f,.05f),steel);
            Sign(room,"119    MEDICAL SUPPLIES",new Vector3(-3.82f,1.54f,3.59f),.043f,Color.white);
            var runway=Group(room,"Launch apron");
            Box(runway,"Apron",new Vector3(0,.04f,ApronZ),new Vector3(8,.1f,8),gravel,true);
            for(int i=-1;i<=1;i+=2)
                Box(runway,"Paint",new Vector3(i,.102f,ApronZ),new Vector3(.2f,.012f,2.7f),paint);
            Box(runway,"Paint",new Vector3(0,.102f,ApronZ),new Vector3(2,.012f,.2f),paint);
            MergeSurfaces(room,"Operations center");
            return room;
        }

        private static GameObject Parcel(Transform parent,bool selectable)
        {
            var parcel=Group(parent,"Sealed medicine kit");
            Box(parcel,"Soft case",Vector3.zero,new Vector3(.35f,.17f,.24f),redRoof);
            Box(parcel,"Zip seam",new Vector3(0,.034f,0),new Vector3(.355f,.016f,.245f),steel);
            Box(parcel,"119 seal",new Vector3(0,.089f,0),new Vector3(.19f,.009f,.095f),plaster);
            Box(parcel,"Seal stripe",new Vector3(-.053f,.096f,0),new Vector3(.038f,.006f,.075f),redRoof);
            if(selectable)parcel.gameObject.AddComponent<BoxCollider>().size=new Vector3(.38f,.21f,.27f);
            return parcel.gameObject;
        }
        private static Transform BuildVillage(Transform world,MountainCourse course)
        {
            var village=Group(world,"Solgae village");
            course.village=Group(village,"Village search center",G(56,210));
            var target=Group(village,"Roadside red-roof home",G(101,210,-.045f));
            var shell=Group(target,"Building shell");
            Box(shell,"Footing",new Vector3(0,.12f,0),new Vector3(9.9f,.32f,7.5f),gravel,true);
            Box(shell,"Rear siding",new Vector3(0,1.75f,3.45f),new Vector3(9.7f,3.2f,.18f),timber,true);
            foreach(int side in new[]{-1,1})
            {
                Box(shell,"Gable wall",new Vector3(side*4.75f,1.7f,0),new Vector3(.19f,3.25f,7),timber,true);
                Box(shell,"Front wall",new Vector3(side*2.78f,1.7f,-3.45f),new Vector3(4.04f,3.2f,.22f),plaster,true);
                Box(shell,"Oak frame",new Vector3(side*2.7f,1.72f,-3.59f),new Vector3(2.40f,1.48f,.09f),timber);
                Box(shell,"Sash",new Vector3(side*2.7f,1.72f,-3.65f),new Vector3(2.21f,1.28f,.07f),glass);
                Box(shell,"Muntin",new Vector3(side*2.7f,1.72f,-3.70f),new Vector3(.06f,1.28f,.04f),plaster);
                Box(shell,"Window sill",new Vector3(side*2.7f,1.02f,-3.72f),new Vector3(2.52f,.12f,.3f),timber);
                var roof=Box(shell,"Oxide red standing-seam roof",new Vector3(0,4.13f,side*2.02f),
                    new Vector3(10.65f,.20f,4.72f),redRoof,true);
                roof.localRotation=Quaternion.Euler(side*23,0,0);
                Box(shell,"Eaves",new Vector3(0,3.20f,side*4.16f),new Vector3(10.7f,.21f,.20f),timber);
            }
            for(int i=-10;i<=10;i++)
            {
                float x=i*.49f;
                for(int side=-1;side<=1;side+=2)
                    Beam(shell,new Vector3(x,5.16f,0),new Vector3(x,3.33f,side*4.15f),.042f,redRoof);
            }
            Box(shell,"Entry canopy",new Vector3(0,2.66f,-4.05f),new Vector3(3.18f,.14f,1.67f),slate);
            for(int side=-1;side<=1;side+=2)
            {
                Box(shell,"Porch post",new Vector3(side*1.36f,1.38f,-4.72f),new Vector3(.12f,2.58f,.12f),timber);
                Beam(shell,new Vector3(side*5.22f,3.28f,-4.13f),new Vector3(side*5.22f,.18f,-4.13f),.11f,steel);
            }
            Box(shell,"Ridge flashing",new Vector3(0,5.05f,0),new Vector3(10.77f,.18f,.26f),redRoof);
            Box(shell,"Chimney",new Vector3(2.8f,4.9f,.85f),new Vector3(.56f,1.8f,.59f),gravel);
            Box(shell,"Porch",new Vector3(0,.10f,-4),new Vector3(3.2f,.22f,1.55f),timber);
            Box(shell,"Door lintel",new Vector3(0,2.85f,-3.45f),new Vector3(1.53f,.91f,.20f),timber);
            Box(shell,"Open front door",new Vector3(-.74f,1.29f,-2.85f),new Vector3(.13f,2.2f,1.18f),timber);
            course.doorway=Group(target,"Inside the open door",new Vector3(0,.18f,-2.4f));
            MergeSurfaces(shell,"Roadside home");
            var pad=Box(village,"Gravel receiving yard",G(100,202,.02f),new Vector3(9,.11f,8.8f),gravel,true);
            course.flight.destinationSurface=pad.GetComponent<BoxCollider>();
            DressReceivingYard(pad,course.flight.heightfield);
            course.flight.destination=Group(village,"Yard touchdown",G(100,202,.075f));
            var homes=new[]{new Vector2(-7,174),new Vector2(-9,191),new Vector2(20,218),new Vector2(49,231),
                new Vector2(67,245),new Vector2(122,252),new Vector2(53,179),new Vector2(-8,234)};
            int[] models={1,4,2,4,1,2,1,4};
            var plots=Group(village,"Village lots");
            for(int i=0;i<homes.Length;i++)
            {
                var model=AssetDatabase.LoadAssetAtPath<GameObject>(Rural+"Farmhouse"+models[i]+".obj");
                var go=(GameObject)PrefabUtility.InstantiatePrefab(model,village);
                float x=homes[i].x,z=homes[i].y;
                float yaw=x<RoadX(z)?-105:68;
                go.transform.SetPositionAndRotation(G(x,z,-.09f),Quaternion.Euler(0,yaw+i%3*7,0));
                foreach(var r in go.GetComponentsInChildren<Renderer>())r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Rural+"Farm.mat");
                var bounds=Bounds(go.GetComponentsInChildren<Renderer>());var hull=go.AddComponent<BoxCollider>();
                hull.center=go.transform.InverseTransformPoint(bounds.center);
                hull.size=new Vector3(7.4f,bounds.size.y,5.4f);
                var lot=Group(plots,"Kitchen garden",G(x,z));lot.localRotation=go.transform.rotation;
                Box(lot,"Doorstep",new Vector3(0,.035f,-5.2f),new Vector3(4.4f,.10f,4.2f),gravel);
                for(int k=0;k<7;k++)
                {
                    Box(lot,"Fence post",new Vector3(-5.5f,.45f,-5.5f+k*1.75f),new Vector3(.14f,.93f,.14f),timber);
                    Box(lot,"Planting bed",new Vector3(6.7f+k*.68f,.05f,.3f),new Vector3(.42f,.20f,7.6f),timber);
                }
                foreach(float height in new[]{.33f,.7f})Box(lot,"Fence rail",new Vector3(-5.5f,height,-.25f),new Vector3(.085f,.105f,10.6f),timber);
            }
            MergeSurfaces(plots,"Village gardens");
            course.resident=CreateResident(village);
            course.collectedParcel=Parcel(course.resident.hand,false);
            // The source rig uses a scale on the armature. Preserve the physical size of the pouch.
            course.collectedParcel.transform.localScale=Vector3.one/course.resident.hand.lossyScale.x;
            course.collectedParcel.SetActive(false);
            return village;
        }
        private static MountainResident CreateResident(Transform village)
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Flight+"Prefabs/ClothedPatient.prefab");
            var actor=Object.Instantiate(source,village,false);actor.name="Waving resident";
            actor.transform.SetPositionAndRotation(G(103,204),Quaternion.Euler(0,204,0));
            var nodes=actor.GetComponentsInChildren<Transform>();Transform Bone(string name)=>nodes.First(n=>n.name==name);
            var skin=actor.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.name=="SuperHero_Male");
            var oldClothes=actor.GetComponentsInChildren<MeshFilter>().First(f=>f.name.StartsWith("Shirt and trousers",StringComparison.Ordinal));
            var cloth=oldClothes.sharedMesh;
            var original=skin.sharedMesh;
            var copy=Object.Instantiate(original);var fabric=new HashSet<(int,int,int)>();
            var coat=cloth.GetTriangles(0);var legs=cloth.GetTriangles(1);
            void Collect(int[] tris){for(int n=0;n<tris.Length;n+=3)fabric.Add((tris[n],tris[n+1],tris[n+2]));}
            Collect(coat);Collect(legs);var exposed=new List<int>();var all=original.triangles;
            for(int i=0;i<all.Length;i+=3)if(!fabric.Contains((all[i],all[i+1],all[i+2])))exposed.AddRange(new[]{all[i],all[i+1],all[i+2]});
            copy.subMeshCount=3;copy.SetTriangles(exposed,0);copy.SetTriangles(coat,1);copy.SetTriangles(legs,2);
            skin.sharedMesh=SaveMesh("Resident clothing skin",copy);
            skin.sharedMaterials=new[]{skin.sharedMaterial,AssetDatabase.LoadAssetAtPath<Material>(Flight+"Materials/CallerOchre.mat"),
                AssetDatabase.LoadAssetAtPath<Material>(Flight+"Materials/PatientTrousers.mat")};
            skin.localBounds=new Bounds(original.bounds.center,original.bounds.size*2);
            Object.DestroyImmediate(oldClothes.gameObject);
            var resident=actor.AddComponent<MountainResident>();resident.upper=Bone("upperarm_r");resident.elbow=Bone("lowerarm_r");
            resident.hand=Bone("hand_r");resident.leftThigh=Bone("thigh_l");resident.rightThigh=Bone("thigh_r");
            resident.waitingPosition=actor.transform.position;resident.waitingRotation=actor.transform.rotation;
            return resident;
        }
    }
}
