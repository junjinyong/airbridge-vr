using AirBridge.Mission;
using AirBridge.VR;
using UnityEngine;
using UnityEngine.UI;
using static AirBridge.UI.PilotUi;

namespace AirBridge.UI
{
    internal sealed class PilotFlightInstruments : MonoBehaviour
    {
        private const float CompassWidth = 360f;
        private const int LabelInterval = 15;
        private const int MinorTickInterval = 5;
        private const float UnitsPerDegree = 4.1f;
        private static readonly Vector2 TopCenter = new(.5f, 1f);
        private static readonly Vector2 Center = new(.5f, .5f);
        private static readonly Color32 Green = new(179, 246, 151, 255);
        private static readonly Color32 TrackCyan = new(147, 228, 255, 255);

        private MountainCourse course;
        private FlightQuestPresentation presentation;
        private FlightCamera flightView;
        private RectTransform hud;
        private RectTransform compass, attitude, trackMarker;
        private Text bearingValue, pitchValue, rollValue, trackReadout;
        private PilotAttitudeLadder ladder;
        private Vector2 groundVelocity;
        private readonly RectTransform[] ticks = new RectTransform[22];
        private readonly Text[] labels = new Text[8];
        private int lastHeading = -1, lastLabel = -1;
        private int lastPitch = int.MaxValue, lastRoll = int.MaxValue;
        private int lastTrackBearing = -1, lastTrackSide;
        private bool? questLayout;

        public void Initialize(RectTransform canvas, MountainCourse world,
            FlightQuestPresentation views, FlightCamera flightCamera)
        {
            course = world;
            presentation = views;
            flightView = flightCamera;
            hud = canvas;
            CreateCompass(canvas);
            CreateAttitude(canvas);
            compass.gameObject.SetActive(false);
            attitude.gameObject.SetActive(false);
        }

        private void CreateCompass(Transform canvas)
        {
            compass = Rect(canvas, "Aircraft heading", TopCenter, -CompassWidth / 2, -49, CompassWidth, 42);
            bearingValue = Label(compass, "Current bearing", (CompassWidth - 108) / 2, 0, 108, 19, 15);
            pitchValue = Label(compass, "Pitch degrees", 65, 0, 62, 19, 14);
            rollValue = Label(compass, "Roll degrees", CompassWidth - 127, 0, 62, 19, 14);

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
            attitude = Rect(canvas, "Aircraft attitude", Center, -246, 230, 492, 460);
            attitude.SetAsFirstSibling();
            var dial = Rect(attitude, "Artificial horizon", TopLeft, 0, 0, 492, 460);
            ladder = dial.gameObject.AddComponent<PilotAttitudeLadder>();
            ladder.color = Green;
            ladder.raycastTarget = false;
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

        private void PlaceCompass(bool quest)
        {
            if (questLayout == quest) return;
            questLayout = quest;
            // The 2 m headset canvas has 800 units per unit of tangent. Keep HDG
            // near +10 degrees in both the lesson and the timed flight.
            float top = quest ? -206f : -49f;
            compass.anchoredPosition = new Vector2(-CompassWidth/2,top);
            bearingValue.fontSize = quest ? 19 : 15;
            bearingValue.rectTransform.sizeDelta = new Vector2(108,quest ? 24 : 19);
            bearingValue.rectTransform.anchoredPosition = new Vector2((CompassWidth-108)/2,quest ? 4 : 0);
            trackReadout.rectTransform.anchoredPosition = new Vector2(trackReadout.rectTransform.anchoredPosition.x,quest ? 22 : 18);
        }

        private void LateUpdate()
        {
            if (!course) return;
            var flight = course.flight;
            bool active = course.scenario.Phase == RescuePhase.Flying && flight.State == FlightState.Flying &&
                (flight.AwaitingDeparture || flight.controller.Running || flight.AwaitingLift || flight.DestinationContact);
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

            PlaceCompass(presentation.IsQuest);
            Quaternion pose = flight.transform.rotation;
            float heading = Mathf.Repeat(FlightCamera.HorizontalYaw(pose), 360f);
            UpdateCompass(heading);
            UpdateGroundTrack(heading, flight.Body.linearVelocity);

            bool chase = flightView.IsThirdPerson;
            bool noseVisible = ladder.TrackView(presentation.IsQuest ? presentation.questCamera : presentation.desktopCamera,
                hud, pose, heading, presentation.IsQuest, chase);
            bool showAttitude = chase || noseVisible;
            if (pitchValue.gameObject.activeSelf != showAttitude)
            {
                pitchValue.gameObject.SetActive(showAttitude);
                rollValue.gameObject.SetActive(showAttitude);
            }
            if (!showAttitude) return;

            Vector3 forward = pose * Vector3.forward;
            float pitch = Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            Vector3 levelRight = Quaternion.AngleAxis(heading, Vector3.up) * Vector3.right;
            float roll = Vector3.SignedAngle(pose * Vector3.right, levelRight, forward);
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
        private const int RungSegments = 5;
        private static readonly Color32 StrokeShadow = new(5, 15, 15, 225);
        private readonly Vector2[] starts = new Vector2[RungSegments];
        private readonly Vector2[] ends = new Vector2[RungSegments];
        private Quaternion levelToView, aircraftToView;
        private Vector2 focalLength, opticalCenter, nosePoint;
        private bool projected, noseVisible;
        private float horizonHalfHeight;
        private Vector2 NoseLimits => rectTransform.rect.size * .5f - new Vector2(30f, 30f);

        public bool TrackView(Camera camera, RectTransform hud, Quaternion aircraft, float heading, bool quest, bool chase)
        {
            var eye = camera.transform;
            Quaternion inverseView = Quaternion.Inverse(eye.rotation);
            // Use a world-level arc around the aircraft heading. Head rotation only projects that arc.
            Quaternion nextLevel = inverseView * Quaternion.AngleAxis(heading, Vector3.up);
            Quaternion nextAircraft = inverseView * aircraft;
            Vector2 nextFocal, nextCenter;
            if (quest)
            {
                // The Quest canvas is a plane in front of the tracked camera. Intersect view rays with that plane.
                float depth = Vector3.Dot(hud.position - eye.position, eye.forward);
                Vector3 scale = hud.lossyScale;
                nextFocal = new Vector2(depth / scale.x, depth / scale.y);
                nextCenter = (Vector2)hud.InverseTransformPoint(eye.position + depth * eye.forward) - hud.rect.center;
            }
            else
            {
                Matrix4x4 projection = camera.projectionMatrix;
                Vector2 halfSize = hud.rect.size * .5f;
                nextFocal = Vector2.Scale(halfSize, new Vector2(projection.m00, projection.m11));
                nextCenter = Vector2.Scale(halfSize, new Vector2(-projection.m02, -projection.m12));
            }
            // The chase camera looks down at the drone. Keep the zero row visible above the
            // normal ladder area until it leaves the display, without filling the HUD with extra ticks.
            float nextHalfHeight = chase ? hud.rect.height * .5f - (quest ? 40f : 12f) : 0f;
            if (projected && horizonHalfHeight == nextHalfHeight && focalLength == nextFocal && opticalCenter == nextCenter &&
                Quaternion.Angle(levelToView, nextLevel) < .05f && Quaternion.Angle(aircraftToView, nextAircraft) < .05f)
                return noseVisible;

            projected = true;
            horizonHalfHeight = nextHalfHeight;
            levelToView = nextLevel;
            aircraftToView = nextAircraft;
            focalLength = nextFocal;
            opticalCenter = nextCenter;
            Vector2 limit = NoseLimits;
            // Orbit can put a level aircraft nose above the short ticks, still in clear view.
            limit.y = Mathf.Max(limit.y, horizonHalfHeight - 12f);
            noseVisible = TryProject(aircraftToView * Vector3.forward, out nosePoint) &&
                Mathf.Abs(nosePoint.x) < limit.x && Mathf.Abs(nosePoint.y) < limit.y;
            SetVerticesDirty();
            return noseVisible;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!projected) return;
            Rect area = rectTransform.rect;
            Vector2 half = area.size * .5f - new Vector2(8f, 8f);
            var window = UnityEngine.Rect.MinMaxRect(-half.x, -half.y, half.x, half.y);
            DrawViewLadder(mesh, area.center, window);
            DrawNoseDirection(mesh, area.center);
        }

        private void DrawViewLadder(VertexHelper mesh, Vector2 center, Rect window)
        {
            // Each row samples a constant elevation. The zero row consists of horizontal world rays.
            float viewElevation = Mathf.Asin(Mathf.Clamp((levelToView * Vector3.up).z, -1f, 1f)) * Mathf.Rad2Deg;
            float extent = Mathf.Max(window.yMax, horizonHalfHeight);
            var zeroWindow = UnityEngine.Rect.MinMaxRect(window.xMin, -extent, window.xMax, extent);
            Vector2 cornerRay = (zeroWindow.size * .5f + new Vector2(Mathf.Abs(opticalCenter.x), Mathf.Abs(opticalCenter.y))) / focalLength;
            float windowAngle = Mathf.Atan(cornerRay.magnitude) * Mathf.Rad2Deg;
            for (int rung = -85; rung <= 85; rung += 5)
            {
                if (Mathf.Abs(rung - viewElevation) > windowAngle) continue;
                float elevation = rung * Mathf.Deg2Rad;
                float horizontal = Mathf.Cos(elevation), vertical = Mathf.Sin(elevation);
                float end = rung == 0 ? 22f : rung % 10 == 0 ? 17f : 12f;
                Color32 ink = RungColor(rung);
                float width = rung == 0 ? 2.8f : rung % 10 == 0 ? 2f : 1.25f;
                for (int side = -1; side <= 1; side += 2)
                {
                    int count = 0;
                    bool previousVisible = TryProject(Direction(side * 5.5f), out Vector2 previous);
                    for (int step = 1; step <= RungSegments; step++)
                    {
                        bool visible = TryProject(Direction(side * Mathf.Lerp(5.5f, end, (float)step / RungSegments)), out Vector2 next);
                        Vector2 from = previous, to = next;
                        if (previousVisible && visible && ClipSegment(rung == 0 ? zeroWindow : window, ref from, ref to))
                        {
                            Vector2 overlap = (to - from).normalized * .4f;
                            starts[count] = center + from - overlap;
                            ends[count++] = center + to + overlap;
                        }
                        previousVisible = visible;
                        previous = next;
                    }
                    // Put shadows behind the entire arm so neighbouring segments cannot cover its bright stroke.
                    for (int i = 0; i < count; i++) Segment(mesh, starts[i], ends[i], StrokeShadow, width / 2 + .8f);
                    for (int i = 0; i < count; i++) Segment(mesh, starts[i], ends[i], ink, width / 2);
                }

                Vector3 Direction(float azimuth)
                {
                    float radians = azimuth * Mathf.Deg2Rad;
                    return levelToView * new Vector3(Mathf.Sin(radians) * horizontal, vertical, Mathf.Cos(radians) * horizontal);
                }
            }
        }

        private void DrawNoseDirection(VertexHelper mesh, Vector2 center)
        {
            Vector3 forward = aircraftToView * Vector3.forward;
            if (noseVisible)
            {
                TryProject(forward + (aircraftToView * Vector3.right) * .025f, out Vector2 rightWing);
                DrawAircraft(mesh, center + nosePoint, (rightWing - nosePoint).normalized);
                return;
            }

            // Use the forward vector before perspective division so the cue still points correctly behind the eye.
            Vector2 limit = NoseLimits;
            // A steep chase angle can hold the return arrow here for the entire flight.
            // Keep it below the weather advisory and above the transmitter.
            if (horizonHalfHeight > 0f) limit.y = 148f;
            Vector2 direction = Vector2.Scale(focalLength, new Vector2(forward.x, forward.y));
            if (direction.sqrMagnitude < 100f) direction = Vector2.right;
            Vector2 point = center + direction / Mathf.Max(Mathf.Abs(direction.x) / limit.x, Mathf.Abs(direction.y) / limit.y);
            Vector2 arrow = direction.normalized;
            Vector2 side = new(-arrow.y, arrow.x);
            Vector2 tail = point - arrow * 11f;
            Stroke(mesh, point, tail - side * 6f, White, 2.4f);
            Stroke(mesh, point, tail + side * 6f, White, 2.4f);
            Stroke(mesh, point, point - arrow * 17f, White, 2.4f);
        }

        private static void DrawAircraft(VertexHelper mesh, Vector2 center, Vector2 across)
        {
            Vector2 up = new(-across.y, across.x);
            Stroke(mesh, center - across * 17f, center - across * 6f, White, 2.2f);
            Stroke(mesh, center - across * 6f, center - up * 5f, White, 2.2f);
            Stroke(mesh, center - up * 5f, center + across * 6f, White, 2.2f);
            Stroke(mesh, center + across * 6f, center + across * 17f, White, 2.2f);
        }

        private Color32 RungColor(int rung)
        {
            Color32 ink = color;
            ink.a = rung == 0 ? (byte)255 : rung % 10 == 0 ? (byte)168 : (byte)126;
            return ink;
        }

        private bool TryProject(Vector3 direction, out Vector2 point)
        {
            point = Vector2.zero;
            if (direction.z < .05f) return false;
            point = opticalCenter + Vector2.Scale(focalLength, (Vector2)direction) / direction.z;
            return true;
        }

        private static bool ClipSegment(Rect window, ref Vector2 from, ref Vector2 to)
        {
            Vector2 delta = to - from;
            float first = 0f, last = 1f;
            if (!ClipAxis(from.x, delta.x, window.xMin, window.xMax, ref first, ref last) ||
                !ClipAxis(from.y, delta.y, window.yMin, window.yMax, ref first, ref last)) return false;
            to = from + delta * last;
            from += delta * first;
            return true;
        }

        private static bool ClipAxis(float origin, float delta, float low, float high, ref float first, ref float last)
        {
            if (Mathf.Abs(delta) < .0001f) return origin >= low && origin <= high;
            float a = (low - origin) / delta, b = (high - origin) / delta;
            first = Mathf.Max(first, Mathf.Min(a, b));
            last = Mathf.Min(last, Mathf.Max(a, b));
            return first < last;
        }

        private static void Stroke(VertexHelper mesh, Vector2 start, Vector2 end, Color32 ink, float width)
        {
            Segment(mesh, start, end, StrokeShadow, width / 2 + .8f);
            Segment(mesh, start, end, ink, width / 2);
        }

        private static void Segment(VertexHelper mesh, Vector2 start, Vector2 end, Color32 ink, float halfWidth)
        {
            Vector2 direction = (end - start).normalized;
            Vector2 side = new Vector2(-direction.y, direction.x) * halfWidth;
            Quad(mesh, start, end, side, ink);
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
