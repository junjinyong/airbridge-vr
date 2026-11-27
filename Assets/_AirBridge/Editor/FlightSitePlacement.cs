using System;
using System.Collections.Generic;
using System.Linq;
using AirBridge.Environment.Geography;
using AirBridge.Mission;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AirBridge.Editor
{
    /// <summary>Explicit authoring: terrain contact first, small bounded footings only where needed.</summary>
    public static class FlightSitePlacement
    {
        public const float PreferredEmbed=.08f, MaximumBuildingEmbed=.25f;
        public const float MaximumFoundationExposure=1f, FoundationGroundEmbed=.05f;
        public const float MaximumPadSlope=8f, PadClearance=.025f;
        private const string HousePath="Assets/_AirBridge/Environment/Flight/Prefabs/TrainingHouse.prefab";
        private const string PatientPath="Assets/_AirBridge/Environment/Flight/Prefabs/ClothedPatient.prefab";

        [Serializable] public sealed class Report
        {
            public Vector3 launchBefore,launchAfter,destinationBefore,destinationAfter;
            public List<BuildingResult> buildings=new();
            public List<PadResult> pads=new();
        }
        [Serializable] public sealed class BuildingResult
        {
            public string name;
            public float terrainRange,burial,foundationExposure;
        }
        [Serializable] public sealed class PadResult
        {
            public string name;
            public float slope,topHeight,foundationExposure;
        }
        private struct Surface
        {
            public float min,max,mean,gx,gz;
            public Vector3 Normal=>new Vector3(-gx,1,-gz).normalized;
        }

        [MenuItem("AirBridge/Part 2/Fit Sites To Terrain")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before fitting sites.");
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.isDirty || scene.path!=FlightBuild.ScenePath)throw new InvalidOperationException("Open the saved Part2Flight scene first.");
            var report=Fit(UnityEngine.Object.FindFirstObjectByType<FlightMission>());
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("Cannot save fitted sites.");
            AssetDatabase.SaveAssets();
            Debug.Log(JsonUtility.ToJson(report));
        }

        public static Report Fit(FlightMission mission)
        {
            if(mission==null || EditorApplication.isPlaying)throw new InvalidOperationException("A stopped flight scene is required.");
            var map=mission.heightfield;
            var sites=GameObject.Find("Training sites (fictional, not surveyed hospital/patient locations)").transform;
            var report=new Report {launchBefore=mission.launch.position,destinationBefore=mission.destination.position};
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/_AirBridge/Environment/Flight/Materials/Forecourt.mat");
            Undo.RegisterFullObjectHierarchyUndo(sites.gameObject,"Fit flight sites to terrain");
            var hospital=SiteGroup(sites,"Hospital site",mission.launch);
            var destination=SiteGroup(sites,"Destination site",mission.destination);
            var body=ChildGroup(hospital,"Hospital building");
            foreach(var t in sites.GetComponentsInChildren<Transform>(true).ToArray())
                if(t.name=="Hospital exterior" || t.name=="Emergency entrance" || t.name=="Hospital windows"
                    || t.name.StartsWith("Hospital cross ",StringComparison.Ordinal) || t.name=="TRAINING HOSPITAL")
                    Attach(t,body);
            var houses=sites.GetComponentsInChildren<Transform>(true)
                .Where(t=>PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject)==t.gameObject
                    && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)==HousePath).ToArray();
            if(houses.Length==0)throw new InvalidOperationException("No training house instances found.");
            var destinationHouse=houses.OrderBy(t=>HorizontalDistance(t.position,mission.destination.position)).First();
            Attach(destinationHouse,destination);
            var destinationLabel = GameObject.Find("DESTINATION");
            if (destinationLabel != null) Attach(destinationLabel.transform, destinationHouse);
            int index=0;
            foreach(var house in houses.Where(t=>t!=destinationHouse).OrderBy(t=>t.position.x).ThenBy(t=>t.position.z))
            {
                Attach(house,hospital);
                report.buildings.Add(FitBuilding(house.gameObject,map,material,"HospitalHouse"+index++));
            }
            report.buildings.Add(FitBuilding(body.gameObject,map,material,"Hospital"));
            report.buildings.Add(FitBuilding(destinationHouse.gameObject,map,material,"DestinationHouse"));

            var launchPad=GameObject.Find("Hospital launch pad").transform;
            var arrivalPad=mission.destinationSurface.transform;
            Attach(launchPad,hospital);Attach(arrivalPad,destination);
            foreach(var pad in new[]{launchPad,arrivalPad})
            {
                foreach(var t in sites.GetComponentsInChildren<Transform>(true).ToArray())
                    if(t.name.StartsWith("Pad H ",StringComparison.Ordinal) && HorizontalDistance(t.position,pad.position)<5)
                        Attach(t,pad);
                report.pads.Add(FitPad(pad,map,material,pad==launchPad?"LaunchPad":"ArrivalPad"));
            }

            var patient=sites.GetComponentsInChildren<Transform>(true).First(t=>
                PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject)==t.gameObject
                && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)==PatientPath);
            Attach(patient,destination);
            var patientBefore=patient.position;
            var original=PrefabUtility.GetCorrespondingObjectFromOriginalSource(patient.gameObject);
            patient.rotation=original.transform.rotation;
            var patientSurface=Sample(map,BoundsOf(patient.gameObject));
            patient.rotation=Quaternion.FromToRotation(Vector3.up,patientSurface.Normal)*original.transform.rotation;
            var patientBounds=BoundsOf(patient.gameObject);
            patient.position+=Vector3.up*(Sample(map,patientBounds).min+.005f-patientBounds.min.y);
            var patientLabel=GameObject.Find("PATIENT").transform;Attach(patientLabel,destination);
            patientLabel.position+=patient.position-patientBefore;
            PrefabUtility.RecordPrefabInstancePropertyModifications(patient);
            var beacon = GameObject.Find("Destination beacon");
            if (beacon != null)
            {
                Attach(beacon.transform, destination);
                GroundActor(beacon, map);
            }
            var caller = destination.Find("Waiting caller");
            if (caller != null) GroundActor(caller.gameObject, map);
            foreach (var spawn in new[] { hospital.Find("Ground prep start"), destination.Find("Ground handover start") })
            {
                if (spawn == null) continue;
                var position = spawn.position;
                position.y = GroundHeight(map, position.x, position.z) + .035f;
                spawn.position = position;
            }

            // Broad elevated boxes are never the default support for a whole site.
            foreach(string old in new[]{"Hospital forecourt","Patient-side clearing"})
            {var go=GameObject.Find(old);if(go!=null)Undo.DestroyObjectImmediate(go);}
            Attach(mission.launch,hospital);Attach(mission.destination,destination);
            var launchPosition=mission.launch.position;
            launchPosition.y=PadTopAt(launchPad,launchPosition)+.25f/launchPad.up.y;
            mission.launch.position=launchPosition;
            var targetPosition=mission.destination.position;targetPosition.y=PadTopAt(arrivalPad,targetPosition);
            mission.destination.position=targetPosition;
            mission.launch.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(targetPosition-launchPosition,launchPad.up),launchPad.up);
            mission.transform.SetPositionAndRotation(mission.launch.position,mission.launch.rotation);
            var rigidbody=mission.GetComponent<Rigidbody>();rigidbody.position=mission.launch.position;rigidbody.rotation=mission.launch.rotation;
            var view=UnityEngine.Object.FindFirstObjectByType<AirBridge.VR.FlightCamera>();
            var heading=Quaternion.Euler(0,mission.launch.eulerAngles.y,0);
            var cameraPosition=mission.launch.position+heading*new Vector3(0,.15f,.75f);
            view.transform.SetPositionAndRotation(cameraPosition,heading);
            if(view.questOrigin!=null)view.questOrigin.SetPositionAndRotation(cameraPosition,heading);
            Physics.SyncTransforms();
            report.launchAfter=mission.launch.position;report.destinationAfter=mission.destination.position;
            EditorSceneManager.MarkSceneDirty(mission.gameObject.scene);
            return report;
        }

        public static BuildingResult FitBuilding(GameObject asset,MapHeightfield map,Material material,string id)
        {
            var bounds=BoundsOf(asset);var surface=Sample(map,bounds);
            float floor=Mathf.Max(surface.mean-PreferredEmbed,surface.max-MaximumBuildingEmbed);
            CheckExposure(floor+.02f-surface.min,id);
            asset.transform.position+=Vector3.up*(floor-bounds.min.y);
            PrefabUtility.RecordPrefabInstancePropertyModifications(asset.transform);
            float exposure=Foundation(asset.transform.parent,id,bounds,map,(x,z)=>floor+.02f,material);
            return new BuildingResult {name=id,terrainRange=surface.max-surface.min,burial=Mathf.Max(0,surface.max-floor),foundationExposure=exposure};
        }

        public static void GroundActor(GameObject asset, MapHeightfield map)
        {
            var bounds = BoundsOf(asset);
            asset.transform.position += Vector3.up * (GroundHeight(map, bounds.center.x, bounds.center.z) - bounds.min.y);
            PrefabUtility.RecordPrefabInstancePropertyModifications(asset.transform);
        }

        public static PadResult FitPad(Transform pad,MapHeightfield map,Material material,string id)
        {
            var surface=Sample(map,pad.GetComponent<Renderer>().bounds);
            var normal=surface.Normal;
            if(Vector3.Angle(normal,Vector3.up)>MaximumPadSlope)normal=Vector3.up;
            pad.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(pad.forward,normal),normal);
            var bounds=pad.GetComponent<Renderer>().bounds;
            float required=float.NegativeInfinity;
            foreach(var p in Grid(map,bounds))
                required=Mathf.Max(required,p.y+(normal.x*(p.x-pad.position.x)+normal.z*(p.z-pad.position.z))/normal.y);
            float thickness=pad.lossyScale.y;
            float bottom=required+PadClearance-thickness/normal.y;
            float gap=Grid(map,bounds).Max(p=>bottom-(normal.x*(p.x-pad.position.x)+normal.z*(p.z-pad.position.z))/normal.y-p.y);
            if(gap>.06f && normal.y<.99999f)
            {
                // A curved footprint cannot be covered by a thin tilted mat: use a bounded level footing.
                normal=Vector3.up;pad.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(pad.forward,normal),normal);
                bounds=pad.GetComponent<Renderer>().bounds;required=Grid(map,bounds).Max(p=>p.y);
                gap=required+PadClearance-thickness-Grid(map,bounds).Min(p=>p.y);
            }
            CheckExposure(gap,id);
            var position=pad.position;position.y=required+PadClearance-thickness/(2*normal.y);pad.position=position;
            float exposure=Foundation(pad.parent,id,bounds,map,(x,z)=>
                pad.position.y-thickness/(2*normal.y)-(normal.x*(x-pad.position.x)+normal.z*(z-pad.position.z))/normal.y+.02f,material);
            return new PadResult {name=id,slope=Vector3.Angle(normal,Vector3.up),topHeight=PadTopAt(pad,pad.position),foundationExposure=exposure};
        }

        private static float Foundation(Transform parent,string id,Bounds footprint,MapHeightfield map,Func<float,float,float> top,Material material)
        {
            string name="Terrain footing - "+id;var existing=parent.Find(name);
            var samples=Grid(map,footprint).ToArray();float groundMin=samples.Min(p=>p.y);
            float topMin=samples.Min(p=>top(p.x,p.z));
            float exposure=samples.Max(p=>top(p.x,p.z)-p.y);
            CheckExposure(exposure,id);
            if(exposure<=.06f)
            {if(existing!=null)Undo.DestroyObjectImmediate(existing.gameObject);return 0;}
            // Supports stay below their owner. A sloped pad gets a flat support only if needed.
            float height=topMin-groundMin+FoundationGroundEmbed;
            if(height<=0)return 0;
            var go=existing!=null?existing.gameObject:GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name=name;Attach(go.transform,parent);
            go.transform.SetPositionAndRotation(new Vector3(footprint.center.x,(topMin+groundMin-FoundationGroundEmbed)*.5f,footprint.center.z),Quaternion.identity);
            go.transform.localScale=new Vector3(footprint.size.x+.02f,height,footprint.size.z+.02f);
            go.GetComponent<Renderer>().sharedMaterial=material;
            return exposure;
        }

        private static void CheckExposure(float exposure,string name)
        {
            if(exposure>MaximumFoundationExposure+.001f)
                throw new InvalidOperationException(name+" needs more than a 1m exposed footing. Choose a flatter footprint or reviewed local grading; do not grow a tall site-wide plinth.");
        }
        private static IEnumerable<Vector3> Grid(MapHeightfield map,Bounds b)
        {
            if(b.min.x<-.5f*map.size || b.max.x>.5f*map.size || b.min.z<-.5f*map.size || b.max.z>.5f*map.size)
                throw new InvalidOperationException("Site footprint is outside the heightfield.");
            int nx=Mathf.Max(1,Mathf.CeilToInt(b.size.x*2)),nz=Mathf.Max(1,Mathf.CeilToInt(b.size.z*2));
            for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++)
            {float px=Mathf.Lerp(b.min.x,b.max.x,x/(float)nx),pz=Mathf.Lerp(b.min.z,b.max.z,z/(float)nz);yield return new Vector3(px,GroundHeight(map,px,pz),pz);}
        }
        public static float GroundHeight(MapHeightfield map,float x,float z)
        {
            // Match the resident collision mesh's two triangles per grid cell, not bilinear interpolation.
            float col=Mathf.Clamp01(x/map.size+.5f)*(map.resolution-1),row=Mathf.Clamp01(z/map.size+.5f)*(map.resolution-1);
            int c=Mathf.Min(Mathf.FloorToInt(col),map.resolution-2),r=Mathf.Min(Mathf.FloorToInt(row),map.resolution-2),i=r*map.resolution+c;
            float u=col-c,v=row-r;var h=map.heights;
            return u+v<=1?h[i]+(h[i+1]-h[i])*u+(h[i+map.resolution]-h[i])*v:
                h[i+map.resolution+1]+(h[i+map.resolution]-h[i+map.resolution+1])*(1-u)+(h[i+1]-h[i+map.resolution+1])*(1-v);
        }
        private static Surface Sample(MapHeightfield map,Bounds b)
        {
            var points=Grid(map,b).ToArray();float mean=points.Average(p=>p.y);
            double xx=0,zz=0,xz=0,xy=0,zy=0;
            foreach(var p in points)
            {double x=p.x-b.center.x,z=p.z-b.center.z,y=p.y-mean;xx+=x*x;zz+=z*z;xz+=x*z;xy+=x*y;zy+=z*y;}
            double d=xx*zz-xz*xz;
            return new Surface {min=points.Min(p=>p.y),max=points.Max(p=>p.y),mean=mean,
                gx=d>1e-10?(float)((xy*zz-zy*xz)/d):0,gz=d>1e-10?(float)((zy*xx-xy*xz)/d):0};
        }
        private static Bounds BoundsOf(GameObject go)
        {
            var renderers=go.GetComponentsInChildren<Renderer>(true).Where(r=>r.GetComponent<TextMesh>()==null).ToArray();
            if(renderers.Length==0)throw new InvalidOperationException("No asset geometry: "+go.name);
            var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);return b;
        }
        private static float PadTopAt(Transform pad,Vector3 point)
        {var n=pad.up;return pad.position.y+pad.lossyScale.y/(2*n.y)-(n.x*(point.x-pad.position.x)+n.z*(point.z-pad.position.z))/n.y;}
        private static float HorizontalDistance(Vector3 a,Vector3 b)=>Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));
        private static void Attach(Transform child,Transform parent)
        {if(child.parent!=parent)Undo.SetTransformParent(child,parent,"Group terrain-fitted site");}
        private static Transform ChildGroup(Transform parent,string name)
        {var found=parent.Find(name);if(found!=null)return found;var go=new GameObject(name);Undo.RegisterCreatedObjectUndo(go,"Create site group");go.transform.SetParent(parent,false);return go.transform;}
        private static Transform SiteGroup(Transform parent,string name,Transform anchor)
        {
            var target=anchor.position;var group=ChildGroup(parent,name);
            group.position=new Vector3(target.x,0,target.z);anchor.position=target;return group;
        }
    }
}
