using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirBridge.Environment.Geography
{
    /// <summary>One serialized 3x3 window of additive scenes; coarse backgrounds stay resident.</summary>
    public sealed class MapTileStreamer : MonoBehaviour
    {
        [Serializable]
        public sealed class Tile
        {
            public int x, z;
            public string scenePath;
            public GameObject background;
        }

        public Transform focus;
        public float mapSize = 2000f;
        public int tilesPerAxis = 4;
        public Tile[] tiles;
        private readonly HashSet<string> loaded = new HashSet<string>();
        public int LoadedTileCount => loaded.Count;
        public bool IsBusy { get; private set; }
        public int CompletedTransitions { get; private set; }
        public int PeakLoadedTileCount { get; private set; }
        public int AssetReleasePasses { get; private set; }

        public static Vector2Int WindowCenter(Vector3 position, float size, int count)
        {
            float cell = size / count;
            // Shift the 3x3 window inward at the map edges, without loading more than nine tiles.
            return new Vector2Int(Mathf.Clamp(Mathf.FloorToInt((position.x + size / 2) / cell), 1, count - 2),
                Mathf.Clamp(Mathf.FloorToInt((position.z + size / 2) / cell), 1, count - 2));
        }

        private IEnumerator Start()
        {
            if (focus == null || tiles == null || tilesPerAxis < 3)
            {
                Debug.LogError("Map streaming requires a focus, tile catalog, and at least a 3x3 grid.");
                yield break;
            }
            Vector2Int previous = new Vector2Int(int.MinValue, int.MinValue);
            while (true)
            {
                Vector2Int center = WindowCenter(focus.position, mapSize, tilesPerAxis);
                if (center != previous)
                {
                    IsBusy = true;
                    var wanted = new HashSet<string>();
                    foreach (Tile tile in tiles)
                        if (Mathf.Abs(tile.x - center.x) <= 1 && Mathf.Abs(tile.z - center.y) <= 1)
                            wanted.Add(tile.scenePath);

                    // Evict first so a transition never grows into two simultaneously resident windows.
                    var leaving = new List<string>();
                    foreach (string path in loaded)
                        if (!wanted.Contains(path))
                            leaving.Add(path);
                    foreach (string path in leaving)
                    {
                        foreach (Tile tile in tiles)
                            if (tile.scenePath == path && tile.background != null)
                                tile.background.SetActive(true);
                        yield return SceneManager.UnloadSceneAsync(path);
                        loaded.Remove(path);
                    }
                    if (leaving.Count > 0)
                    {
                        // Scene unloading alone destroys objects but retains unused asset allocations.
                        yield return Resources.UnloadUnusedAssets();
                        AssetReleasePasses++;
                    }

                    foreach (Tile tile in tiles)
                    {
                        if (!wanted.Contains(tile.scenePath) || loaded.Contains(tile.scenePath))
                            continue;
                        if (!Application.CanStreamedLevelBeLoaded(tile.scenePath))
                        {
                            Debug.LogError("Map tile missing from build scenes: " + tile.scenePath);
                            IsBusy = false;
                            yield break;
                        }
                        yield return SceneManager.LoadSceneAsync(tile.scenePath, LoadSceneMode.Additive);
                        loaded.Add(tile.scenePath);
                        PeakLoadedTileCount = Mathf.Max(PeakLoadedTileCount, loaded.Count);
                        if (tile.background != null)
                            tile.background.SetActive(false);
                    }
                    previous = center;
                    CompletedTransitions++;
                    IsBusy = false;
                }
                yield return new WaitForSecondsRealtime(0.25f);
            }
        }
    }
}
