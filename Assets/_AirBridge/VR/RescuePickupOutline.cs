using System;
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
        private List<MeshRenderer> visible;
        private Transform target;
        private Material material;

        internal void Show(Transform next)
        {
            if (target == next) return;
            SetVisible(visible, false);
            visible = null;
            target = next;
            if (!target) return;

            if (!outlines.TryGetValue(target, out visible))
            {
                visible = CreateShells(target);
                outlines.Add(target, visible);
            }
            SetVisible(visible, true);
        }

        private List<MeshRenderer> CreateShells(Transform item)
        {
            if (!material) material = new Material(Resources.Load<Shader>("RescuePickupOutline"));
            var shells = new List<MeshRenderer>();
            var properties = new MaterialPropertyBlock();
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
                properties.SetVector(Center, mesh.bounds.center);
                renderer.SetPropertyBlock(properties);
                shells.Add(renderer);
            }
            return shells;
        }

        private static void SetVisible(List<MeshRenderer> shells, bool show)
        {
            if (shells == null) return;
            foreach (var shell in shells)
                if (shell) shell.enabled = show;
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
