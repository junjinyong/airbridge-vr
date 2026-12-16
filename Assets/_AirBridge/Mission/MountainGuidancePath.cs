using System;
using UnityEngine;

namespace AirBridge.Mission
{
    /// <summary>A smooth visual path through the authored pass, anchored to the terrain.</summary>
    internal sealed class MountainGuidancePath
    {
        private const int SamplesPerLeg = 12;
        private readonly Vector3[] route;
        private readonly float[] distances;
        private readonly Vector3[] visible = new Vector3[81];
        private readonly LineRenderer line;

        public MountainGuidancePath(Vector3[] gates, LineRenderer line) : this(gates)
        {
            this.line = line;
            BuildLine(line);
        }

        private static void BuildLine(LineRenderer line)
        {
            // Keep the next bend legible and let the distant line recede into the valley.
            var red = line.startColor;
            var fade = new Gradient();
            fade.SetKeys(new[] {new GradientColorKey(red, 0f), new GradientColorKey(red, 1f)},
                new[] {new GradientAlphaKey(.16f, 0f), new GradientAlphaKey(.78f, .055f),
                    new GradientAlphaKey(.70f, .31f), new GradientAlphaKey(.28f, .62f), new GradientAlphaKey(.07f, 1f)});
            line.colorGradient = fade;
            line.widthMultiplier = 1f;
            line.widthCurve = new AnimationCurve(new Keyframe(0f, .05f), new Keyframe(.12f, .18f),
                new Keyframe(.44f, .20f), new Keyframe(1f, .12f));
        }

        internal MountainGuidancePath(Vector3[] gates)
        {
            route = new Vector3[(gates.Length - 1) * SamplesPerLeg + 1];
            distances = new float[route.Length];
            route[0] = gates[0];
            for (int leg = 0; leg < gates.Length - 1; leg++)
            {
                Vector3 from = gates[leg], to = gates[leg + 1];
                float handle = Vector3.Distance(from, to) / 3f;
                Vector3 departure = (to - gates[Mathf.Max(0, leg - 1)]).normalized;
                Vector3 arrival = (gates[Mathf.Min(gates.Length - 1, leg + 2)] - from).normalized;
                for (int j = 1; j <= SamplesPerLeg; j++)
                {
                    int i = leg * SamplesPerLeg + j;
                    route[i] = Bezier(from, from + departure * handle, to - arrival * handle, to, j / (float)SamplesPerLeg);
                    distances[i] = distances[i - 1] + Vector3.Distance(route[i - 1], route[i]);
                }
            }
        }

        private static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float u = 1f - t;
            return u*u*u*a + 3f*u*t*(u*b + t*c) + t*t*t*d;
        }

        private float NearestStation(Vector3 aircraft)
        {
            float best = float.PositiveInfinity, station = 0f;
            Vector2 at = MountainCourse.Plan(aircraft);
            for (int i = 1; i < route.Length; i++)
            {
                Vector2 delta = at - MountainCourse.Plan(route[i - 1]);
                Vector2 leg = MountainCourse.Plan(route[i] - route[i - 1]);
                float t = Mathf.Clamp01(Vector2.Dot(delta, leg) / Mathf.Max(.0001f, leg.sqrMagnitude));
                float error = (delta - leg * t).sqrMagnitude;
                if (error >= best) continue;
                best = error;
                station = Mathf.Lerp(distances[i - 1], distances[i], t);
            }
            return station;
        }

        internal float Length => distances[^1];

        internal Vector3 PointAt(float distance)
        {
            distance = Mathf.Clamp(distance, 0f, distances[^1]);
            int i = Array.BinarySearch(distances, distance);
            if (i >= 0) return route[i];
            i = ~i;
            return Vector3.Lerp(route[i - 1], route[i], Mathf.InverseLerp(distances[i - 1], distances[i], distance));
        }

        public void Draw(Vector3 aircraft)
        {
            float end = distances[^1];
            float near = NearestStation(aircraft) + 7f;
            if (end - near < 12f) { line.positionCount = 0; return; }
            for (int i = 0; i < visible.Length; i++)
                visible[i] = PointAt(Mathf.Lerp(near, end, i / (float)(visible.Length - 1)));
            visible[^1] = route[^1];
            line.positionCount = visible.Length;
            line.SetPositions(visible);
        }

        public void DrawReturn(Vector3 aircraft, Vector3 checkpoint)
        {
            Vector3 approach = checkpoint - Vector3.forward*22f;
            Vector3 start = aircraft + Vector3.ClampMagnitude(approach-aircraft, 8f);
            // Lead back to the south face before drawing the outbound segment through the gate.
            const int bend = 64;
            for (int i = 0; i < bend; i++) visible[i] = Vector3.Lerp(start, approach, i/(float)bend);
            for (int i = bend; i < visible.Length; i++)
                visible[i] = Vector3.Lerp(approach, checkpoint+Vector3.forward*8f, (i-bend)/(float)(visible.Length-1-bend));
            line.positionCount = visible.Length;
            line.SetPositions(visible);
        }
    }
}
