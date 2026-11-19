using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirBridge.Environment.Geography
{
    /// <summary>Opt-in building collisions in Part 2 only. Shared observation tiles remain unchanged on disk.</summary>
    public sealed class FlightMapColliders : MonoBehaviour
    {
        private void OnEnable()
        {
            SceneManager.sceneLoaded+=Loaded;
            for(int i=0;i<SceneManager.sceneCount;i++)AddColliders(SceneManager.GetSceneAt(i));
        }
        private void OnDisable() { SceneManager.sceneLoaded-=Loaded; }
        private void Loaded(Scene scene,LoadSceneMode mode) { AddColliders(scene); }
        private static void AddColliders(Scene scene)
        {
            if(!scene.path.Contains("/GangwonTiles/"))return;
            foreach(var root in scene.GetRootGameObjects())
                foreach(var filter in root.GetComponentsInChildren<MeshFilter>())
                    if(filter.name.StartsWith("OSM building") && filter.sharedMesh!=null && filter.GetComponent<Collider>()==null)
                        filter.gameObject.AddComponent<MeshCollider>().sharedMesh=filter.sharedMesh;
        }
    }
}
