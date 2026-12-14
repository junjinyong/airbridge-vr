using AirBridge.VR;
using AirBridge.Mission;
using UnityEngine;
using UnityEngine.UI;

namespace AirBridge.UI
{
    // Dynamic hardware over the photographed-style transmitter face, in the same stereo HUD.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PilotTransmitter : MaskableGraphic
    {
        private FlightInput controls;
        private PilotRadioFace face;
        public Vector2 Translation { get; private set; }
        public Vector2 TurnLift { get; private set; }
        private bool view;
        private PilotLesson lesson;

        public void Bind(FlightInput input, PilotRadioFace radioFace)
        {
            controls = input;
            face = radioFace;
            raycastTarget = false;
        }

        private PadDrill drill;
        internal void SetDrill(PadDrill step)
        {
            if (drill == step) return;
            drill = step;
            SetVerticesDirty();
        }

        internal void SetLesson(PilotLesson cue)
        {
            if (cue == lesson) return;
            lesson = cue;
            SetVerticesDirty();
        }

        private void LateUpdate()
        {
            if (!controls) return;
            face.UpdateGrips(controls.Precision, controls.Braking);
            var left = controls.MoveStick;
            var right = controls.PilotStick;
            if (left == Translation && right == TurnLift && view == controls.ViewHeld) return;
            Translation = left;
            TurnLift = right;
            view = controls.ViewHeld;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            float scale = r.width / 268f;
            // Centres of the two empty sockets in PilotRadio.png, measured from its lower left.
            Vector2 moveSocket = r.min + Vector2.Scale(r.size, new Vector2(.272f, .445f));
            Gimbal(mesh, moveSocket, Translation, scale);
            Vector2 liftSocket = r.min + Vector2.Scale(r.size, new Vector2(.727f, .445f));
            Gimbal(mesh, liftSocket, TurnLift, scale);
            Vector2 cameraKey = r.min + Vector2.Scale(r.size, new Vector2(.5f, .32f));
            Disc(mesh, cameraKey, new Vector2(4, 3) * scale, new Color32(45, 47, 47, 255));
            Disc(mesh, cameraKey + Vector2.up * scale, new Vector2(2.5f, 1.7f) * scale,
                view ? new Color32(126, 252, 221, 255) : new Color32(154, 160, 155, 255));
            var direction = drill switch
            {
                PadDrill.Forward or PadDrill.Lift => Vector2.up,
                PadDrill.Back or PadDrill.Descend or PadDrill.Precision or PadDrill.Settle => Vector2.down,
                PadDrill.Left or PadDrill.YawLeft => Vector2.left,
                PadDrill.Right or PadDrill.YawRight => Vector2.right,
                _ => lesson == PilotLesson.Lift ? Vector2.up : lesson == PilotLesson.Precision ? Vector2.down : Vector2.zero
            };
            if (direction != Vector2.zero)
            {
                var socket = drill is >= PadDrill.Forward and <= PadDrill.Right ? moveSocket : liftSocket;
                Vector2 tip = socket + direction * (28f * scale);
                Vector2 shoulder = tip - direction * (7f * scale);
                Vector2 edge = Vector2.Perpendicular(direction) * (7f * scale);
                Bar(mesh, shoulder + edge, tip, 2.5f * scale, PilotUi.Amber);
                Bar(mesh, shoulder - edge, tip, 2.5f * scale, PilotUi.Amber);
            }
            bool brake = lesson == PilotLesson.Brake || drill is PadDrill.Brake or PadDrill.Align;
            if (brake || lesson == PilotLesson.Precision || drill is PadDrill.Precision or PadDrill.Settle)
            {
                float grip = brake ? .915f : .085f;
                Vector2 center = r.min + Vector2.Scale(r.size, new Vector2(grip, .91f));
                Vector2 left = center + Vector2.left * (16f * scale);
                Vector2 right = center + Vector2.right * (16f * scale);
                Vector2 up = Vector2.up * (7f * scale);
                Bar(mesh, left, left + up, 2.5f * scale, PilotUi.Amber);
                Bar(mesh, right, right + up, 2.5f * scale, PilotUi.Amber);
                Bar(mesh, left + up, right + up, 2.5f * scale, PilotUi.Amber);
            }
        }

        private static void Gimbal(VertexHelper mesh, Vector2 socket, Vector2 axis, float scale)
        {
            Vector2 travel = Vector2.ClampMagnitude(axis, 1f) * (15 * scale);
            Vector2 tip = socket + travel + Vector2.up * (2 * scale);
            Disc(mesh, socket + (Vector2.down * 2 + Vector2.right * 1.5f) * scale + travel * .7f,
                new Vector2(8, 6) * scale, new Color32(5, 9, 11, 175));
            Disc(mesh, socket, new Vector2(7, 6) * scale, new Color32(77, 81, 84, 255));
            Bar(mesh, socket, tip, 8 * scale, new Color32(39, 45, 48, 255));
            Bar(mesh, socket - Vector2.right * scale, tip - Vector2.right * scale, 3 * scale,
                new Color32(159, 164, 163, 255));
            Disc(mesh, tip, new Vector2(7.2f, 6.5f) * scale, new Color32(28, 31, 32, 255));
            Disc(mesh, tip + Vector2.up * (1.3f * scale), new Vector2(7, 5.4f) * scale,
                new Color32(179, 181, 176, 255));
            Disc(mesh, tip + Vector2.up * (1.6f * scale), new Vector2(5.4f, 4.25f) * scale,
                new Color32(54, 58, 58, 255));
            // The knurled metal catches light on the upper-left edge of each tooth.
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI / 6;
                Vector2 rim = new Vector2(Mathf.Cos(angle) * 6, Mathf.Sin(angle) * 4.6f) * scale;
                Vector2 center = tip + Vector2.up * (1.6f * scale);
                Bar(mesh, center + rim * .66f, center + rim, scale,
                    new Color32(185, 189, 184, 255));
            }
        }

        private static void Disc(VertexHelper mesh, Vector2 center, Vector2 radii, Color32 tint)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(center, tint, Vector2.zero);
            const int sides = 24;
            for (int i = 0; i < sides; i++)
            {
                float angle = i * 2f * Mathf.PI / sides;
                var edge = new Vector2(Mathf.Cos(angle) * radii.x, Mathf.Sin(angle) * radii.y);
                mesh.AddVert(center + edge, tint, Vector2.zero);
            }
            for (int i = 0; i < sides; i++)
                mesh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % sides);
        }

        private static void Bar(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color32 tint)
        {
            Vector2 normal = Vector2.Perpendicular((to - from).normalized) * (width * .5f);
            int first = mesh.currentVertCount;
            mesh.AddVert(from - normal, tint, Vector2.zero);
            mesh.AddVert(from + normal, tint, Vector2.zero);
            mesh.AddVert(to + normal, tint, Vector2.zero);
            mesh.AddVert(to - normal, tint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
