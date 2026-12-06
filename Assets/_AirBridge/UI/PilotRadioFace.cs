using UnityEngine;
using UnityEngine.UI;

namespace AirBridge.UI
{
    public sealed class PilotRadioFace : RawImage
    {
        // Normalized positions in PilotRadio.png. The shoulder tips move while their sockets,
        // the antenna bases and the gimbals stay anchored.
        private static readonly float[] Columns = { 0f, .025f, .041f, .130f, .174f, .826f, .870f, .959f, .975f, 1f };
        private static readonly float[] Rows = { 0f, .745f, .910f, 1f };
        private const float LeverTravel = .084f;
        private const float TravelSeconds = .09f;
        private float leftPull;
        private float rightPull;

        public void UpdateGrips(bool precision, bool braking)
        {
            float step = Time.unscaledDeltaTime / TravelSeconds;
            float left = Mathf.MoveTowards(leftPull, precision ? 1f : 0f, step);
            float right = Mathf.MoveTowards(rightPull, braking ? 1f : 0f, step);
            if (left == leftPull && right == rightPull) return;
            leftPull = left;
            rightPull = right;
            SetVerticesDirty();
        }

        protected override void OnDisable()
        {
            leftPull = rightPull = 0f;
            base.OnDisable();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            Color32 tint = color;
            for (int row = 0; row < Rows.Length; row++)
            {
                float v = Rows[row];
                for (int column = 0; column < Columns.Length; column++)
                {
                    float u = Columns[column];
                    float pull = column switch { 2 or 3 => leftPull, 6 or 7 => rightPull, _ => 0f };
                    float y = row == 2 ? v - pull * LeverTravel : v;
                    Vector2 position = rect.min + Vector2.Scale(rect.size, new Vector2(u, y));
                    Vector2 uv = uvRect.min + Vector2.Scale(uvRect.size, new Vector2(u, v));
                    mesh.AddVert(position, tint, uv);
                }
            }

            int stride = Columns.Length;
            for (int row = 0; row < Rows.Length - 1; row++)
            {
                for (int column = 0; column < stride - 1; column++)
                {
                    int lowerLeft = row * stride + column;
                    mesh.AddTriangle(lowerLeft, lowerLeft + stride, lowerLeft + stride + 1);
                    mesh.AddTriangle(lowerLeft + stride + 1, lowerLeft + 1, lowerLeft);
                }
            }
        }
    }
}
