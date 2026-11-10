using UnityEngine;

namespace AirBridge.Environment.Geography
{
    /// <summary>Small local, metric heightfield. Source elevations are DSM values, not surveyed ground.</summary>
    public sealed class MapHeightfield : ScriptableObject
    {
        public float size;
        public int resolution;
        public float elevationOffset;
        public double originLatitude;
        public double originLongitude;
        public float[] heights;

        public float Sample(float x, float z)
        {
            float col = Mathf.Clamp01(x / size + 0.5f) * (resolution - 1);
            float row = Mathf.Clamp01(z / size + 0.5f) * (resolution - 1);
            int c = Mathf.Min(Mathf.FloorToInt(col), resolution - 2);
            int r = Mathf.Min(Mathf.FloorToInt(row), resolution - 2);
            return Mathf.Lerp(Mathf.Lerp(heights[r * resolution + c], heights[r * resolution + c + 1], col - c),
                Mathf.Lerp(heights[(r + 1) * resolution + c], heights[(r + 1) * resolution + c + 1], col - c), row - r);
        }
    }
}
