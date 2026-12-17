using UnityEngine;

namespace AirBridge.Drone
{
    // Pivots use the same order as QuadcopterPid.pr1..4 (+x +z, +x -z, -x +z, -x -z).
    // Only the visual angle is integrated here. No feedback into the flight model.
    [DisallowMultipleComponent]
    public sealed class RotorVisuals : MonoBehaviour
    {
        public Transform[] pivots = new Transform[4];
        public MeshRenderer[] trails = new MeshRenderer[4];
        private readonly float[] rates = new float[4];
        private readonly float[] angles = new float[4];
        private static readonly int Tint = Shader.PropertyToID("_Color");
        private MaterialPropertyBlock fade;
        private QuadcopterPid motors;
        internal float Rate(int i) => rates[i];

        // Unity's OBJ import mirrors X. The original CCW pair lands on +X/+Z and -X/-Z.
        public static int Direction(int i) => i == 0 || i == 3 ? -1 : 1;

        private void Awake()
        {
            motors = GetComponentInParent<QuadcopterPid>();
            if (!motors) { enabled = false; return; }
            fade = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < pivots.Length; i++)
            {
                if (!motors.Running && rates[i] == 0) continue;
                // Thrust scales approximately with angular speed squared. Compress the
                // displayed range so a two-bladed prop never aliases to reverse rotation.
                float load = Mathf.Clamp01(motors.RotorForces[i] / motors.maximumRotorForce);
                float target = motors.Running ? 360 + 1500 * Mathf.Sqrt(load) : 0;
                rates[i] = Mathf.MoveTowards(rates[i], target, dt * (motors.Running ? 3600 : 1750));
                angles[i] = (angles[i] + Direction(i) * Mathf.Min(rates[i] * dt, 32)) % 360;
                pivots[i].localRotation = Quaternion.AngleAxis(angles[i], Vector3.up);

                float strength = Mathf.InverseLerp(420, 1000, rates[i]);
                var trail = trails[i];
                trail.enabled = strength > 0;
                if (!trail.enabled) continue;
                fade.SetColor(Tint, new Color(1, 1, 1, strength));
                trail.SetPropertyBlock(fade);
            }
        }
    }
}
