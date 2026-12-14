using UnityEngine;
using AirBridge.VR;

namespace AirBridge.Mission
{
    /// <summary>Guided full-screen flight from both the start menu and the pilot seat.</summary>
    public sealed partial class PilotTraining
    {
        private static readonly PadDrill[] Lesson = {
            PadDrill.Orient, PadDrill.Lift,
            PadDrill.Forward, PadDrill.Back, PadDrill.Left, PadDrill.Right,
            PadDrill.YawLeft, PadDrill.YawRight, PadDrill.RunUp, PadDrill.Brake,
            PadDrill.Onboard, PadDrill.Gate, PadDrill.GateClimb, PadDrill.GateDescent,
            PadDrill.Replay, PadDrill.View, PadDrill.TurnHome,
            PadDrill.Return, PadDrill.Descend,
            PadDrill.Precision, PadDrill.Settle
        };
        public const float GateHalfWidth = 5f, GateHalfHeight = 3f;
        private float listenUntil, observeUntil, secondsMoving;
        private bool waitNeutral, advance, replayHeard;
        private Vector3 previousPoint;
        private bool RequiresHeading => Step is PadDrill.Orient or PadDrill.Lift || Translating || Turning;
        private bool Continuous => Step is PadDrill.Brake or PadDrill.Precision or PadDrill.Settle;
        internal bool FreeView => AtGate || Step is PadDrill.Onboard or PadDrill.Replay or PadDrill.View
            or PadDrill.TurnHome or PadDrill.Return || Landing;
        private float Now => Time.unscaledTime;
        public bool Listening => Active && (Now < listenUntil || !Application.isBatchMode && waitNeutral && voice.Playing);
        public bool Observing => Active && advance;
        public bool ReleaseRequired => Active && waitNeutral && !Listening && !pilot.FlightNeutral;
        public bool ControlsLocked => Active && (waitNeutral || Listening || Step == PadDrill.Complete || flight.State == FlightState.Failed || recovering);
        public float AlignRadius => flight.landingRadius;
        public bool InRing => flight.Distance <= AlignRadius;
        private const float MoveSeconds = 5f, TurnDegrees = 180f, ObserveSeconds = 1.65f;
        public bool CheckingHover => Step == PadDrill.Return;
        public bool Translating => Step is >= PadDrill.Forward and <= PadDrill.Right;
        public bool Turning => Step is PadDrill.YawLeft or PadDrill.YawRight;
        public float ManeuverProgress => Translating ? Mathf.Clamp01(secondsMoving / MoveSeconds)
            : Turning ? Mathf.Clamp(motion / TurnDegrees,0,Done(Step) ? 1f : .999f) : 0f;
        public float HoverProgress => CheckingHover ? Mathf.Clamp01(stable / HoverSeconds) : 0f;
        // Launch-relative positions, inside the cleared practice field.
        // Both the rendered frame and the swept crossing use the inbound course.
        private static readonly Vector3[] Gates = {
            new(20f, 13f, 30f), new(-15f, 23f, 42f), new(-35f, 15f, 3f)
        };
        public bool AtGate => Step is PadDrill.Gate or PadDrill.GateClimb or PadDrill.GateDescent;
        private int GateIndex => Step switch { PadDrill.GateClimb => 1, PadDrill.GateDescent => 2, _ => 0 };
        private Quaternion LaunchHeading => Quaternion.Euler(0, flight.launch.eulerAngles.y, 0);
        public Vector3 GateCenter => flight.launch.position + LaunchHeading * Gates[GateIndex];
        internal Quaternion GateRotation
        {
            get
            {
                Vector3 leg = Gates[GateIndex] - (GateIndex == 0 ? new Vector3(0,0,15) : Gates[GateIndex - 1]);
                leg.y = 0;
                return LaunchHeading * Quaternion.LookRotation(leg);
            }
        }
        public float TurnToGate
        {
            get
            {
                Vector3 delta = GateOffset;
                return Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
            }
        }
        private Vector3 GatePoint => Quaternion.Inverse(GateRotation) * (flight.Body.position - GateCenter);
        public Vector3 GateOffset => Quaternion.Euler(0,-FlightCamera.HorizontalYaw(flight.transform.rotation),0) * (GateCenter-flight.Body.position);
        public float TurnToPad => Mathf.Atan2(PadOffset.x,PadOffset.z)*Mathf.Rad2Deg;
        internal bool ShowRing => Active && !Skipped && Step is PadDrill.TurnHome or PadDrill.Return or PadDrill.View
            or PadDrill.Descend or PadDrill.Precision or PadDrill.Settle or PadDrill.Complete;
        private string LessonLine => Step switch {
            PadDrill.Descend => "Lower", PadDrill.Precision => "Final", _ => Step.ToString()
        };

        // Gate-local segment versus plane. A miss can be corrected from either side.
        public static bool CrossesOpening(Vector3 from, Vector3 to)
        {
            if (from.z == to.z || (from.z > 0f) == (to.z > 0f)) return false;
            Vector3 hit = Vector3.Lerp(from, to, -from.z / (to.z - from.z));
            return Mathf.Abs(hit.x) <= GateHalfWidth && Mathf.Abs(hit.y) <= GateHalfHeight;
        }

        private void ResetLesson()
        {
            listenUntil = observeUntil = secondsMoving = 0;
            advance = waitNeutral = replayHeard = recovering = false;
        }

        private void Listen()
        {
            listenUntil = Now + (voice.Duration > 0 ? voice.Duration : 2.5f);
            waitNeutral = true;
            flight.controller.Command = Vector3.zero;
            flight.controller.YawCommand = 0;
        }

        private void Introduce()
        {
            // These are live continuations. The instructor explained both inputs beforehand.
            if (Continuous) return;
            voice.Speak(LessonLine);
            Listen();
        }

        private void Pass(bool continuous = false)
        {
            MarkDone(Step);
            success = PilotInstruction.Title(Step);
            successUntil = Now + (continuous ? 1f : AtGate ? .65f : ObserveSeconds);
            voice.Confirm();
            correctedUntil = 0;
            if (continuous) { Change(Lesson[Completed]); return; }
            advance = true;
            observeUntil = successUntil;
        }

        private void SampleLesson(bool facing, float deltaYaw)
        {
            if (Height > .5f) wasAirborne = true;
            if (!InRing && (Landing || Step == PadDrill.Return && advance))
            {
                // Only a real displacement warrants repeating the approach and hover.
                advance = false;
                successUntil = 0;
                Completed = System.Array.IndexOf(Lesson,PadDrill.Return);
                for (int i = Completed; i < Lesson.Length; i++) completed &= ~(1 << (int)Lesson[i]);
                Change(PadDrill.Return);
                return;
            }
            if (advance)
            {
                if (Now < observeUntil) return;
                advance = false;
                Change(Lesson[Completed]);
                return;
            }
            if (Step == PadDrill.Orient) ObserveLook();
            if (Listening || voice.RadioText != null) return;
            if (waitNeutral)
            {
                if (!pilot.FlightNeutral) return;
                waitNeutral = false;
                entered = Now;
                previousPoint = GatePoint;
                if (Step == PadDrill.Replay && voice.RadioText == null && replayHeard) { Pass(); return; }
            }
            // Steering is always physical. The instructor only samples and scores it.
            UpdateAssistance();
            Vector3 speed = Quaternion.Euler(0,-FlightCamera.HorizontalYaw(flight.transform.rotation),0)*flight.Body.linearVelocity;
            var cmd = flight.controller.Command;
            float dt = Time.deltaTime;
            switch (Step)
            {
                case PadDrill.Orient:
                    CheckLook(facing);
                    break;
                case PadDrill.Lift:
                    if (cmd.y > .04f && speed.y > .1f) motion += dt;
                    if (Height >= LiftHeight && motion > .15f) Pass();
                    break;
                case PadDrill.Onboard:
                    if (changedView && !pilot.cameraView.IsThirdPerson) Pass();
                    break;
                case PadDrill.View:
                    if (pilot.cameraView.IsThirdPerson && (changedView || Idle > .25f)) Pass();
                    break;
                case PadDrill.Forward: case PadDrill.Back: case PadDrill.Left: case PadDrill.Right:
                    if (CorrectStick && Vector3.Dot(speed,MoveAxis) > .05f) secondsMoving += dt;
                    if (secondsMoving >= MoveSeconds) Pass();
                    break;
                case PadDrill.YawLeft: case PadDrill.YawRight:
                    float sign = Step == PadDrill.YawLeft ? -1 : 1;
                    motion += deltaYaw * sign;
                    if (motion >= TurnDegrees && flight.controller.YawCommand * sign > .02f) Pass();
                    break;
                case PadDrill.RunUp:
                    CheckAcceleration(dt);
                    break;
                case PadDrill.Brake:
                    CheckBrake(dt);
                    break;
                case PadDrill.Gate: case PadDrill.GateClimb: case PadDrill.GateDescent:
                    var point = GatePoint;
                    if (CrossesOpening(previousPoint, point)) Pass();
                    previousPoint = point;
                    break;
                case PadDrill.TurnHome:
                    CheckAlignment(dt);
                    break;
                case PadDrill.Return:
                    CheckApproach(dt);
                    break;
                case PadDrill.Descend:
                    if (cmd.y < 0 && speed.y < -.1f) motion += dt;
                    if (Height <= 4.1f && motion > .05f && cmd.y < 0) Pass(true);
                    break;
                case PadDrill.Precision:
                    if (pilot.Precision && cmd.y < 0 && speed.y < -.1f) Pass(true);
                    break;
            }
        }

    }
}
