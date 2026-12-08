using AirBridge.Mission;
using AirBridge.VR;
using UnityEngine;
using UnityEngine.UI;
using static AirBridge.UI.PilotUi;

namespace AirBridge.UI
{
    internal sealed class PilotFlightInstruments : MonoBehaviour
    {
        private const float CompassWidth = 316f;
        private const int LabelInterval = 15;
        private const int MinorTickInterval = 5;
        private const float UnitsPerDegree = 4.1f;
        private static readonly Vector2 TopCenter = new(.5f, 1f);
        private static readonly Vector2 Center = new(.5f, .5f);
        private static readonly Color32 Green = new(179, 246, 151, 255);
        private static readonly Color32 TrackCyan = new(147, 228, 255, 255);

        private MountainCourse course;
        private RectTransform compass, attitude, trackMarker;
        private Text bearingValue, pitchValue, rollValue, trackReadout;
        private PilotAttitudeLadder ladder;
        private Vector2 groundVelocity;
        private readonly RectTransform[] ticks = new RectTransform[22];
        private readonly Text[] labels = new Text[8];
        private int lastHeading = -1, lastLabel = -1;
        private int lastPitch = int.MaxValue, lastRoll = int.MaxValue;
        private int lastTrackBearing = -1, lastTrackSide;

        public void Initialize(Transform canvas, MountainCourse world)
        {
            course = world;
            CreateCompass(canvas);
            CreateAttitude(canvas);
            compass.gameObject.SetActive(false);
            attitude.gameObject.SetActive(false);
        }

        private void CreateCompass(Transform canvas)
        {
            compass = Rect(canvas, "Aircraft heading", TopCenter, -CompassWidth / 2, -49, CompassWidth, 42);
            bearingValue = Label(compass, "Current bearing", 104, 0, 108, 19, 15);

            // Generate only the graduations around the current heading. All positions use the same index.
            for (int i = 0; i < ticks.Length; i++)
            {
                bool labeled = i % 3 == 0;
                var tick = Line(compass, "Compass tick", 0, labeled ? -32 : -35,
                    labeled ? 2 : 1, labeled ? 8 : 5, labeled ? Green : Muted);
                OutlineSymbol(tick);
                ticks[i] = tick.rectTransform;
            }
            for (int i = 0; i < labels.Length; i++)
                labels[i] = Label(compass, "Compass graduation", 0, -16, 30, 16, 13);

            OutlineSymbol(Line(compass, "Fixed compass index", CompassWidth / 2 - 1, -32, 2, 8, White));

            const float diamondSize = 12f;
            trackMarker = Rect(compass, "Ground track marker", TopLeft, 0, 15, diamondSize, diamondSize);
            Vector2[] corners = { new(6, 0), new(12, -6), new(6, -12), new(0, -6) };
            for (int i = 0; i < corners.Length; i++)
            {
                Vector2 from = corners[i];
                Vector2 edge = corners[(i + 1) % corners.Length] - from;
                var stroke = Line(trackMarker, "Diamond edge", from.x, from.y, edge.magnitude, 1.7f, TrackCyan);
                stroke.rectTransform.pivot = new Vector2(0, .5f);
                stroke.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(edge.y, edge.x) * Mathf.Rad2Deg);
                OutlineSymbol(stroke);
            }
            trackReadout = Label(compass, "Off-tape ground track", 0, 18, 104, 18, 14);
            trackReadout.color = TrackCyan;
            trackMarker.gameObject.SetActive(false);
            trackReadout.gameObject.SetActive(false);
        }

        private void CreateAttitude(Transform canvas)
        {
            attitude = Rect(canvas, "Aircraft attitude", Center, -130, 54, 260, 162);
            var dial = Rect(attitude, "Artificial horizon", Center, -80, 81, 160, 162);
            ladder = dial.gameObject.AddComponent<PilotAttitudeLadder>();
            ladder.color = Green;
            ladder.raycastTarget = false;
            pitchValue = Label(attitude, "Pitch degrees", 12, -72, 56, 18, 14);
            rollValue = Label(attitude, "Roll degrees", 192, -72, 56, 18, 14);
        }

        private static Text Label(Transform parent, string name, float x, float y, float width, float height, int size)
        {
            var label = PilotUi.Text(parent, name, x, y, width, height, size, Green, true);
            label.alignment = TextAnchor.MiddleCenter;
            OutlineSymbol(label);
            return label;
        }

        private static void OutlineSymbol(Graphic symbol)
        {
            var outline = symbol.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(5, 15, 15, 225);
            outline.effectDistance = new Vector2(1f, -1f);
        }

        private void LateUpdate()
        {
            if (!course) return;
            var flight = course.flight;
            bool active = course.scenario.Phase == RescuePhase.Flying && flight.State == FlightState.Flying &&
                !flight.AwaitingDeparture && flight.controller.Running;
            if (compass.gameObject.activeSelf != active)
            {
                compass.gameObject.SetActive(active);
                attitude.gameObject.SetActive(active);
                if (!active)
                {
                    groundVelocity = Vector2.zero;
                    trackMarker.gameObject.SetActive(false);
                    trackReadout.gameObject.SetActive(false);
                }
            }
            if (!active) return;

            Quaternion pose = flight.transform.rotation;
            Vector3 forward = pose * Vector3.forward;
            float heading = Mathf.Repeat(FlightCamera.HorizontalYaw(pose), 360f);
            float pitch = Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            Vector3 levelRight = Quaternion.AngleAxis(heading, Vector3.up) * Vector3.right;
            float roll = Vector3.SignedAngle(pose * Vector3.right, levelRight, forward);

            UpdateCompass(heading);
            UpdateGroundTrack(heading, flight.Body.linearVelocity);
            ladder.SetAttitude(pitch, roll);
            int roundedPitch = Mathf.RoundToInt(pitch);
            int roundedRoll = Mathf.RoundToInt(roll);
            if (lastPitch != roundedPitch)
            {
                lastPitch = roundedPitch;
                pitchValue.text = $"P {roundedPitch:+0;-0;0}°";
            }
            if (lastRoll != roundedRoll)
            {
                lastRoll = roundedRoll;
                rollValue.text = $"R {roundedRoll:+0;-0;0}°";
            }
        }

        private void UpdateCompass(float heading)
        {
            int rounded = Mathf.RoundToInt(heading) % 360;
            if (lastHeading != rounded)
            {
                lastHeading = rounded;
                bearingValue.text = $"HDG {rounded:000}°";
            }

            int baseBearing = Mathf.FloorToInt(heading / LabelInterval) * LabelInterval;
            float scroll = (heading - baseBearing) * UnitsPerDegree;
            for (int i = 0; i < ticks.Length; i++)
            {
                float x = (i * MinorTickInterval - 45) * UnitsPerDegree - scroll;
                PlaceGraduation(ticks[i], x, 10);
            }
            for (int i = 0; i < labels.Length; i++)
            {
                int offset = i * LabelInterval - 45;
                if (lastLabel != baseBearing)
                {
                    int bearing = (baseBearing + offset + 360) % 360;
                    labels[i].text = bearing switch
                    {
                        0 => "N",
                        90 => "E",
                        180 => "S",
                        270 => "W",
                        _ => bearing.ToString()
                    };
                }
                PlaceGraduation(labels[i].rectTransform, offset * UnitsPerDegree - scroll, 21);
            }
            lastLabel = baseBearing;
        }

        private void UpdateGroundTrack(float heading, Vector3 velocity)
        {
            Vector2 horizontal = new(velocity.x, velocity.z);
            const float stopSpeedSquared = .8f * .8f;
            const float entrySpeedSquared = 1.2f * 1.2f;
            groundVelocity = horizontal.sqrMagnitude < stopSpeedSquared ? Vector2.zero :
                Vector2.Lerp(groundVelocity, horizontal, 1 - Mathf.Exp(-10f * Time.deltaTime));

            float bearing = Mathf.Repeat(Mathf.Atan2(groundVelocity.x, groundVelocity.y) * Mathf.Rad2Deg, 360f);
            float difference = Mathf.DeltaAngle(heading, bearing);
            bool wasOutside = trackReadout.gameObject.activeSelf;
            bool wasVisible = wasOutside || trackMarker.gameObject.activeSelf;
            bool show = groundVelocity.sqrMagnitude >= (wasVisible ? stopSpeedSquared : entrySpeedSquared) &&
                Mathf.Abs(difference) >= (wasVisible ? 7f : 11f);
            float offset = difference * UnitsPerDegree;
            bool outside = show && Mathf.Abs(offset) > CompassWidth / 2 - (wasOutside ? 16f : 10f);
            trackMarker.gameObject.SetActive(show && !outside);
            trackReadout.gameObject.SetActive(outside);
            if (!show) return;
            if (!outside)
            {
                PlaceGraduation(trackMarker, offset, 8f);
                return;
            }

            // A nearly backward track can fall on either side of the 180-degree seam.
            int side = Mathf.Abs(difference) >= 175f ? 0 : difference < 0f ? -1 : 1;
            int rounded = Mathf.RoundToInt(bearing) % 360;
            if (rounded == lastTrackBearing && side == lastTrackSide) return;
            lastTrackBearing = rounded;
            lastTrackSide = side;
            var rect = trackReadout.rectTransform;
            rect.anchoredPosition = new Vector2((CompassWidth - rect.rect.width) * (side + 1) / 2, rect.anchoredPosition.y);
            trackReadout.text = side switch
            {
                -1 => $"← TRK {rounded:000}°",
                1 => $"TRK {rounded:000}° →",
                _ => $"TRK {rounded:000}° ↓"
            };
        }

        private static void PlaceGraduation(RectTransform graduation, float offset, float margin)
        {
            graduation.gameObject.SetActive(Mathf.Abs(offset) < CompassWidth / 2 - margin);
            Vector2 position = graduation.anchoredPosition;
            position.x = CompassWidth / 2 + offset - graduation.rect.width / 2;
            graduation.anchoredPosition = position;
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class PilotAttitudeLadder : MaskableGraphic
    {
        private static readonly Color32 StrokeShadow = new(5, 15, 15, 225);
        private float pitch, roll;

        public void SetAttitude(float noseElevation, float rightBank)
        {
            if (Mathf.Abs(noseElevation - pitch) < .05f && Mathf.Abs(Mathf.DeltaAngle(roll, rightBank)) < .05f) return;
            pitch = noseElevation;
            roll = rightBank;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Vector2 center = rectTransform.rect.center;
            float angle = roll * Mathf.Deg2Rad;
            Vector2 across = new(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 up = new(-across.y, across.x);
            const float radius = 72f;
            const float centerGap = 24f;

            // Keep the wider ladder within the useful field of view as it banks.
            for (int rung = -90; rung <= 90; rung += 10)
            {
                float y = (rung - pitch) * 2.45f;
                if (Mathf.Abs(y) > radius - 2f) continue;
                float size = Mathf.Min(rung == 0 ? 66f : 49f, Mathf.Sqrt(radius * radius - y * y));
                if (size <= centerGap) continue;
                Vector2 row = center + up * y;
                int inkAlpha = rung == 0 ? 255 : 177;
                Color32 ink = color;
                ink.a = (byte)inkAlpha;
                Stroke(mesh, row - across * size, row - across * centerGap, ink, rung == 0 ? 2.5f : 1.6f);
                Stroke(mesh, row + across * centerGap, row + across * size, ink, rung == 0 ? 2.5f : 1.6f);
            }

            Stroke(mesh, center + new Vector2(-15, 0), center + new Vector2(-5, 0), White, 2);
            Stroke(mesh, center + new Vector2(-5, 0), center + new Vector2(0, -4), White, 2);
            Stroke(mesh, center + new Vector2(0, -4), center + new Vector2(5, 0), White, 2);
            Stroke(mesh, center + new Vector2(5, 0), center + new Vector2(15, 0), White, 2);
        }

        private static void Stroke(VertexHelper mesh, Vector2 start, Vector2 end, Color32 ink, float width)
        {
            Vector2 direction = (end - start).normalized;
            Vector2 perpendicular = new(-direction.y, direction.x);
            Quad(mesh, start, end, perpendicular * (width / 2 + .8f), StrokeShadow);
            Quad(mesh, start, end, perpendicular * (width / 2), ink);
        }

        private static void Quad(VertexHelper mesh, Vector2 start, Vector2 end, Vector2 side, Color32 tint)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(start - side, tint, Vector2.zero);
            mesh.AddVert(start + side, tint, Vector2.zero);
            mesh.AddVert(end + side, tint, Vector2.zero);
            mesh.AddVert(end - side, tint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
