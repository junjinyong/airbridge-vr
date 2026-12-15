using System;
using AirBridge.Mission;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace AirBridge.VR
{
    internal sealed class RescuePickupOutline : IDisposable
    {
        private static readonly int Center = Shader.PropertyToID("_OutlineCenter");
        private readonly Dictionary<Transform, List<MeshRenderer>> outlines = new();
        private static readonly int Tint = Shader.PropertyToID("_OutlineTint");
        private static readonly int Width = Shader.PropertyToID("_OutlineWidth");
        private readonly Dictionary<Transform, bool> eligible = new();
        private MaterialPropertyBlock properties;
        private Transform target;
        private RescuePhase? phase;
        private Material material;

        internal void Show(RescueScenario scenario, Transform aimed)
        {
            if (phase != scenario.Phase)
            {
                Clear();
                phase = scenario.Phase;
                scenario.MarkInteractions(this);
            }
            if (target == aimed) return;
            if (target)
            {
                if (eligible.TryGetValue(target, out bool secondary)) Paint(target, false, secondary);
                else Hide(target);
            }
            target = aimed;
            if (target) Paint(target, true, false);
        }

        internal void Add(Transform item, bool secondary = false)
        {
            if (!item || !item.gameObject.activeInHierarchy) return;
            eligible.Add(item, secondary);
            Paint(item, false, secondary);
        }

        internal void Clear()
        {
            if (target) Hide(target);
            foreach (var item in eligible.Keys) Hide(item);
            eligible.Clear();
            target = null;
            phase = null;
        }

        private void Hide(Transform item)
        {
            foreach (var shell in outlines[item])
                if (shell) shell.enabled = false;
        }

        private void Paint(Transform item, bool aimed, bool secondary)
        {
            if (!outlines.TryGetValue(item, out var shells))
                outlines.Add(item, shells = CreateShells(item));
            properties ??= new MaterialPropertyBlock();
            properties.SetColor(Tint, aimed ? new Color(.49f,1f,.71f,.98f) :
                new Color(1f,.52f,.045f,secondary ? .65f : .98f));
            properties.SetFloat(Width, aimed ? 3.5f : secondary ? 1.25f : 2f);
            foreach (var shell in shells)
            {
                properties.SetVector(Center, shell.GetComponent<MeshFilter>().sharedMesh.bounds.center);
                shell.SetPropertyBlock(properties);
                shell.enabled = true;
            }
        }

        private List<MeshRenderer> CreateShells(Transform item)
        {
            if (!material) material = new Material(Resources.Load<Shader>("RescuePickupOutline"));
            var shells = new List<MeshRenderer>();
            foreach (var source in item.GetComponentsInChildren<MeshRenderer>())
            {
                if (!source.enabled || !source.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh) continue;
                var mesh = filter.sharedMesh;
                var shell = new GameObject("Pickup outline", typeof(MeshFilter), typeof(MeshRenderer));
                shell.layer = source.gameObject.layer;
                shell.transform.SetParent(source.transform, false);
                shell.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = shell.GetComponent<MeshRenderer>();
                var materials = new Material[mesh.subMeshCount];
                Array.Fill(materials, material);
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                shells.Add(renderer);
            }
            return shells;
        }

        public void Dispose()
        {
            foreach (var shells in outlines.Values)
                foreach (var shell in shells)
                    if (shell) Object.Destroy(shell.gameObject);
            if (material) Object.Destroy(material);
        }
    }
}
