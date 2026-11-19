using System;
using System.Collections.Generic;
using System.Linq;
using AirBridge.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Explicit, bounded follow-up to the saved asset experiment; never runs on import.</summary>
public static class AirBridgeAssetReviewFeedback
{
    private const string AssetsRoot = "Assets/_AirBridge/Environment/AssetPreview";

    public static string[] Apply()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first.");
        var review = UnityEngine.Object.FindFirstObjectByType<AssetReviewController>();
        if (review == null || review.gameObject.scene.path != "Assets/_AirBridge/Scenes/AssetReview.unity")
            throw new InvalidOperationException("Open the saved AssetReview scene.");
        if (review.gameObject.scene.isDirty) throw new InvalidOperationException("Save manual scene edits first.");
        var report = new List<string>();
        GameObject road = review.stage.Find("Road connection sample")?.gameObject;
        if (road == null)
        {
            var material = review.candidates[3].model.GetComponentInChildren<Renderer>(true).sharedMaterial;
            road = new GameObject("Road connection sample");
            road.transform.SetParent(review.stage, false);
            AddRoad(road, "road-bend", Vector3.zero, 0, material);
            AddRoad(road, "road-straight", Vector3.right, 0, material);
            AddRoad(road, "road-straight", Vector3.right * 2, 0, material);
            AddRoad(road, "road-crossroad", Vector3.right * 3, 0, material);
            AddRoad(road, "road-straight", Vector3.forward, 90, material);
            AddRoad(road, "road-straight", Vector3.forward * 2, 90, material);
            var renderers = road.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            road.transform.position += review.stage.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            review.candidates[3].model.SetActive(false);
            road.SetActive(false);
            review.candidates[3].model = road;
        }
        review.candidates[3].notes = "CC0 | Four straights, a bend and a junction; same material. G: pack scale 1x/10x. Flat modular seams only; not snapped to OSM or slopes. Quest cost unmeasured.";
        var filters = road.GetComponentsInChildren<MeshFilter>(true);
        report.Add("Road sample: " + filters.Length + " renderers, " + filters.Sum(f => f.sharedMesh.triangles.Length / 3) + " triangles; one shared material.");
        // Native tiles connect at +/-0.5m. Compare world-space seam vertex sets after assembly.
        int[,] pairs = { { 0, 1 }, { 1, 2 }, { 2, 3 }, { 0, 4 }, { 4, 5 } };
        for (int i = 0; i < pairs.GetLength(0); i++)
        {
            var a = filters[pairs[i, 0]]; var b = filters[pairs[i, 1]];
            Vector3 centerA = a.GetComponent<Renderer>().bounds.center, centerB = b.GetComponent<Renderer>().bounds.center;
            Vector3 axis = (centerB - centerA).normalized;
            Vector3 plane = (centerA + centerB) * 0.5f;
            Vector3[] Edge(MeshFilter f) => f.sharedMesh.vertices.Select(v => f.transform.TransformPoint(v))
                .Where(v => Mathf.Abs(Vector3.Dot(v - plane, axis)) < 0.0001f).ToArray();
            var edgeA = Edge(a); var edgeB = Edge(b);
            if (edgeA.Length == 0 || edgeB.Length == 0) throw new InvalidOperationException("Missing road seam edge.");
            float gap = Mathf.Max(edgeA.Max(v => edgeB.Min(w => Vector3.Distance(v, w))), edgeB.Max(v => edgeA.Min(w => Vector3.Distance(v, w))));
            report.Add($"Seam {i}: max nearest-vertex gap {gap:R}m at native pack scale.");
            if (gap > 0.0001f) throw new InvalidOperationException("Road seam mismatch: " + gap);
        }
        var character = review.candidates[4].model;
        foreach (string side in new[] { "l", "r" })
        {
            Transform Find(string name) => character.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
            var arm = Find("upperarm_" + side); var elbow = Find("lowerarm_" + side); var hand = Find("hand_" + side);
            float sign = side == "l" ? 1 : -1;
            arm.rotation = Quaternion.FromToRotation(elbow.position - arm.position, new Vector3(sign * 0.15f, -0.98f, 0)) * arm.rotation;
            elbow.rotation = Quaternion.FromToRotation(hand.position - elbow.position, new Vector3(sign * 0.12f, -0.96f, -0.16f)) * elbow.rotation;
            report.Add(side + " hand is " + (arm.position.y - hand.position.y).ToString("0.000") + "m below upper arm; static scene pose.");
        }
        foreach (var skin in character.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var baked = new Mesh(); skin.BakeMesh(baked); baked.RecalculateBounds(); skin.localBounds = baked.bounds;
            UnityEngine.Object.DestroyImmediate(baked);
        }
        review.candidates[4].notes = "CC0 Standard | Arms lowered using the existing skeleton. Static scene pose, no idle animation. Clothing still required; retargeting untested.";
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetsRoot + "/ThirdParty/Quaternius/T_Superhero_Male_Normal.png");
        var brows = AssetDatabase.LoadAssetAtPath<Material>(AssetsRoot + "/Materials/Quaternius_base_character_15.mat");
        brows.SetTexture("_BumpMap", null); brows.DisableKeyword("_NORMALMAP"); EditorUtility.SetDirty(brows);
        var body = AssetDatabase.LoadAssetAtPath<Material>(AssetsRoot + "/Materials/Quaternius_base_character_17.mat");
        body.SetTexture("_BumpMap", normal); body.EnableKeyword("_NORMALMAP"); EditorUtility.SetDirty(body);
        EditorSceneManager.MarkSceneDirty(review.gameObject.scene);
        EditorSceneManager.SaveScene(review.gameObject.scene);
        AssetDatabase.SaveAssets();
        return report.ToArray();
    }

    private static void AddRoad(GameObject root, string name, Vector3 offset, float yaw, Material material)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(AssetsRoot + "/ThirdParty/KenneyRoads/" + name + ".fbx");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(source);
        model.transform.SetParent(root.transform, false); model.transform.localPosition = offset;
        model.transform.localRotation = Quaternion.AngleAxis(yaw, Vector3.up) * source.transform.localRotation;
        foreach (var renderer in model.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = material;
    }
}
