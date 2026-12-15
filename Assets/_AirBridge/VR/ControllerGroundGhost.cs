using System;
using AirBridge.Environment.Geography;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace AirBridge.VR
{
    // Reuse the tracked meshes and per-eye projection. A depth match with the relief
    // (not the red decal or the invisible yard collider) protects ordinary occluders.
    internal sealed class ControllerGroundGhost : IDisposable
    {
        private static readonly int Cue = Shader.PropertyToID("_Cue");
        private readonly Mesh patch = new() { name = "Local relief depth mask" };
        private readonly Material mark, clear, depth, shade, restore;
        private readonly Hand left, right;


        private sealed class Hand
        {
            internal readonly Transform grip;
            internal readonly MeshFilter[] parts;
            internal readonly MaterialPropertyBlock skin = new();

            internal Hand(Transform model)
            {
                grip = model;
                var atlas = model.GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
                parts = Array.FindAll(model.GetComponentsInChildren<MeshFilter>(true),
                    part => part.GetComponent<MeshRenderer>().sharedMaterial == atlas);
                // All authored parts share the same Touch atlas. Skip the runtime contact beads.
                skin.SetTexture("_Map", atlas.mainTexture);
            }

            internal void Draw(Camera camera, Material depth, Material shade, Vector3? control)
            {
                if (!grip.gameObject.activeInHierarchy) return;
                Vector3 point = control.HasValue ? grip.TransformPoint(control.Value) : default;
                skin.SetVector(Cue, new Vector4(point.x, point.y, point.z, control.HasValue ? 1 : 0));
                foreach (var part in parts)
                {
                    if (!part.gameObject.activeInHierarchy) continue;
                    var matrix = part.transform.localToWorldMatrix;
                    Submit(camera, part.sharedMesh, matrix, depth);
                    Submit(camera, part.sharedMesh, matrix, shade, skin);
                }
            }
        }

        internal ControllerGroundGhost(TrackedRescueControllers rig)
        {
            // Both courtyard floors are level. Anchor this small patch under the headset,
            // including when the witness camera is several metres from the aircraft.
            patch.vertices = new[] { new Vector3(-2,0,-2), new Vector3(-2,0,2),
                new Vector3(2,0,-2), new Vector3(2,0,2) };
            patch.triangles = new[] { 0,1,2, 1,3,2 };
            left = new Hand(rig.leftModel);
            right = new Hand(rig.rightModel);
            var shader = Resources.Load<Shader>("ControllerGroundGhost");
            Material Stage(int order, CompareFunction test, bool writeDepth, StencilOp op = StencilOp.Keep)
            {
                var material = new Material(shader) { renderQueue = 3020 + order };
                material.SetInt("_DepthTest", (int)test);
                material.SetInt("_DepthWrite", writeDepth ? 1 : 0);
                material.SetInt("_Pass", (int)op);
                return material;
            }

            // Reserve two low user stencil bits only for the duration of these draws.
            // Bit 0 = visible soil, bit 1 = already blended a nearest surface sample.
            mark = Stage(0, CompareFunction.LessEqual, false, StencilOp.Replace);
            mark.SetInt("_Compare", (int)CompareFunction.Always);
            mark.SetInt("_Write", 3);
            clear = Stage(1, CompareFunction.Always, true);
            clear.SetFloat("_ClearDepth", 1);
            depth = Stage(2, CompareFunction.LessEqual, true);
            shade = Stage(3, CompareFunction.Equal, false, StencilOp.Invert);
            shade.SetInt("_Read", 3);
            shade.SetInt("_Write", 2);
            shade.SetInt("_Channels", (int)ColorWriteMask.All);
            restore = Stage(4, CompareFunction.Always, true, StencilOp.Zero);
            restore.SetInt("_Write", 3);
        }

        internal void Draw(Camera camera, MapHeightfield field, Vector3 touchdown, Vector3? leftCue, Vector3? rightCue)
        {
            var floor = camera.transform.position;
            floor.y = field.Sample(touchdown.x, touchdown.z);
            var pose = Matrix4x4.Translate(floor);
            // A millimetre of mask tolerance avoids grazing-angle depth quantisation.
            // The final depth is always the original soil height, never the collision box.
            Submit(camera, patch, Matrix4x4.Translate(floor + Vector3.up*.001f), mark);
            Submit(camera, patch, pose, clear);
            left.Draw(camera, depth, shade, leftCue);
            right.Draw(camera, depth, shade, rightCue);
            Submit(camera, patch, pose, restore);
        }

        private static void Submit(Camera camera, Mesh mesh, Matrix4x4 pose, Material material, MaterialPropertyBlock props = null)
        {
            var parameters = new RenderParams(material) { camera = camera, matProps = props };
            for (int i = 0; i < mesh.subMeshCount; i++)
                Graphics.RenderMesh(parameters, mesh, i, pose);
        }

        public void Dispose()
        {
            Object.Destroy(patch);
            Object.Destroy(mark);
            Object.Destroy(clear);
            Object.Destroy(depth);
            Object.Destroy(shade);
            Object.Destroy(restore);
        }
    }
}
