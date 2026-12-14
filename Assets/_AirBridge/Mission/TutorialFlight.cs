using UnityEngine;

namespace AirBridge.Mission
{
    /// <summary>Guided full-screen flight from both the start menu and the pilot seat.</summary>
    public sealed partial class PilotTraining
    {
        private static readonly PadDrill[] Lesson = {
            PadDrill.Orient, PadDrill.Lift, PadDrill.View,
            PadDrill.Forward, PadDrill.Back, PadDrill.Left, PadDrill.Right,
            PadDrill.YawLeft, PadDrill.YawRight, PadDrill.RunUp, PadDrill.Brake,
            PadDrill.Gate, PadDrill.Replay, PadDrill.Onboard, PadDrill.TurnHome,
            PadDrill.Return, PadDrill.Find, PadDrill.Descend,
            PadDrill.Precision, PadDrill.Settle
        };
        public const float GateHalfWidth = 2.9f, GateHalfHeight = 2.1f;
        private float holdAltitude, listenUntil, observeUntil, previousDepth, secondsMoving;
        private bool waitNeutral, advance, reminded, brakeArmed, faced;
        private Vector3 previousPoint, hoverPoint, exerciseOrigin;
        private bool holdingPosition, replayHeard;
        private bool RequiresHeading => !Landing && Step is not (PadDrill.Return or PadDrill.TurnHome or PadDrill.Gate or PadDrill.Brake);
        private float Now => Time.unscaledTime;
        public bool Listening => Active && (Now < listenUntil || Now < listenUntil + .4f && voice.Playing && !advance);
        public bool Observing => Active && advance;
        public bool ReleaseRequired => Active && waitNeutral && !Listening && !pilot.FlightNeutral;
        public bool ControlsLocked => Active && (advance || waitNeutral || Listening || Step == PadDrill.Complete);
        public float AlignRadius => flight.landingRadius;
        public bool InRing => flight.Distance <= AlignRadius;
        private const float HoverSeconds = 1f, HoverSpeed = .3f;
        private const float MoveSeconds = 5f, MoveMetres = 4f, TurnDegrees = 180f, ObserveSeconds = 1.65f;
        public bool CheckingHover => Step == PadDrill.Return;
        public bool PromptBrake => CheckingHover && InRing && HoverProgress == 0f;
        public bool Translating => Step is >= PadDrill.Forward and <= PadDrill.Right;
        public bool Turning => Step is PadDrill.YawLeft or PadDrill.YawRight;
        public float ManeuverProgress => Translating ? Mathf.Clamp01(Mathf.Min(secondsMoving / MoveSeconds, motion / MoveMetres))
            : Turning ? Mathf.Clamp01(motion / TurnDegrees) : 0f;
        public float HoverProgress => CheckingHover ? Mathf.Clamp01(stable / HoverSeconds) : 0f;
        public Vector3 GateCenter => flight.launch.position + GateRotation * new Vector3(3.8f,LiftHeight,16f);
        internal Quaternion GateRotation => Quaternion.Euler(0, flight.launch.eulerAngles.y, 0);
        private Vector3 GatePoint => Quaternion.Inverse(GateRotation) * (flight.Body.position - GateCenter);
        public Vector3 GateOffset => Quaternion.Euler(0,-flight.transform.eulerAngles.y,0) * (GateCenter-flight.Body.position);
        public float TurnToPad => Mathf.Atan2(PadOffset.x,PadOffset.z)*Mathf.Rad2Deg;
        internal bool ShowRing => Active && !Skipped && Step is PadDrill.TurnHome or PadDrill.Return or PadDrill.Find
            or PadDrill.Descend or PadDrill.Precision or PadDrill.Settle or PadDrill.Complete;
        private string LessonLine => Step switch {
            PadDrill.View => "Chase", PadDrill.Find => "FindH",
            PadDrill.Descend => "Lower", PadDrill.Precision => "Final", _ => Step.ToString()
        };

        private void ResetLesson()
        {
            listenUntil = observeUntil = secondsMoving = 0;
            advance = waitNeutral = brakeArmed = reminded = faced = holdingPosition = replayHeard = false;
        }

        // A zero stick still leaves small horizontal errors in the PID. Lock only the
        // exercise hover target, ever since the last deliberate translation or braking.
        private void StabilizeLesson(Vector3 command, Vector3 velocity)
        {
            if (ControlsLocked)
                flight.Body.AddForce(Vector3.up * ((holdAltitude-Height)*10f-velocity.y*7f), ForceMode.Acceleration);
            // Let the pilot brake a moving aircraft. Hold position while listening
            // before the run-up and once the stop has been confirmed.
            if (command.x != 0 || command.z != 0 || Step == PadDrill.Brake && !advance)
            {
                // During single-axis practice, damp drift across the demonstrated direction.
                // Release this assistance for the gate, the return and the actual sortie.
                if (Translating)
                {
                    var across = GateRotation * (Step is PadDrill.Left or PadDrill.Right ? Vector3.forward : Vector3.right);
                    float offset = Vector3.Dot(exerciseOrigin - flight.Body.position, across);
                    float correction = offset * 7f - Vector3.Dot(velocity, across) * 4f;
                    flight.Body.AddForce(across * Mathf.Clamp(correction, -4f, 4f), ForceMode.Acceleration);
                }
                holdingPosition = false;
                return;
            }
            if (!holdingPosition)
            {
                hoverPoint = flight.Body.position;
                holdingPosition = true;
            }
            Vector3 error = hoverPoint - flight.Body.position;
            error.y = 0;
            flight.Body.AddForce(Vector3.ClampMagnitude(error*7f,4f),ForceMode.Acceleration);
        }

        private void Listen()
        {
            holdAltitude = Height;
            listenUntil = Now + (voice.Duration > 0 ? voice.Duration : 2.5f);
            waitNeutral = true;
            flight.controller.Command = Vector3.zero;
            flight.controller.YawCommand = 0;
        }

        private void Introduce()
        {
            // These are live continuations. The instructor explained both inputs beforehand.
            if (Step is PadDrill.Brake or PadDrill.Settle) return;
            voice.Speak(LessonLine);
            Listen();
        }

        private void Pass(bool continuous = false)
        {
            MarkDone(Step);
            success = PilotInstruction.Title(Step);
            successUntil = Now + (continuous ? 1f : ObserveSeconds);
            voice.Confirm();
            correctedUntil = 0;
            if (continuous) { Change(Lesson[Completed]); return; }
            advance = true;
            observeUntil = successUntil;
            holdAltitude = Step == PadDrill.Descend ? 2f : Height;
            flight.controller.Command = Vector3.zero;
            flight.controller.YawCommand = 0;
        }

        // Constrain only the isolated exercises. The gate and approach accept combined input.
        internal void GuideInput(Vector3 command, float yaw)
        {
            var move = pilot.MoveStick;
            var right = pilot.FlightStick;
            bool moving = move.sqrMagnitude > .02f;
            bool horizontal = Mathf.Abs(right.x) > .1f;
            bool vertical = Mathf.Abs(right.y) > .1f;
            Vector3 allowed = Vector3.zero;
            float turn = 0;
            bool wrong = false;
            switch (Step)
            {
                case PadDrill.Lift:
                    wrong = moving || right.y < -.1f || horizontal && !vertical;
                    allowed.y = Mathf.Max(0, command.y);
                    break;
                case PadDrill.Forward: case PadDrill.Back: case PadDrill.Left: case PadDrill.Right:
                case PadDrill.RunUp: case PadDrill.Brake:
                    var axis = Step switch { PadDrill.Left => Vector3.left, PadDrill.Right => Vector3.right,
                        PadDrill.Back => Vector3.back, _ => Vector3.forward };
                    float distance = Vector3.Dot(command,axis);
                    wrong = moving && distance < .05f || horizontal || vertical;
                    // Five seconds at the run-up speed would carry a novice past the gate.
                    if (!wrong) allowed = axis * Mathf.Max(0,distance) * (Translating ? .10f : .31f);
                    break;
                case PadDrill.YawLeft: case PadDrill.YawRight: case PadDrill.TurnHome:
                    wrong = moving || vertical && !horizontal || (Step == PadDrill.YawLeft && right.x > .1f)
                        || (Step == PadDrill.YawRight && right.x < -.1f);
                    if (!wrong) turn = yaw;
                    break;
                case PadDrill.Gate: case PadDrill.Return:
                    allowed = command * .38f;
                    allowed.y = 0;
                    turn = yaw;
                    if (right.y < -.4f && !horizontal) Correct("Stay level. Center over the pad before descending.");
                    break;
                case PadDrill.Descend:
                    wrong = right.y > .1f || pilot.Precision;
                    if (!wrong) allowed.y = Mathf.Min(0,command.y) * Mathf.Clamp((Height-1.9f)*.55f,.2f,.83f);
                    break;
                case PadDrill.Precision: case PadDrill.Settle:
                    wrong = right.y > .1f || right.y < -.1f && !pilot.Precision;
                    if (pilot.Precision) allowed.y = Mathf.Min(0,command.y);
                    break;
                default:
                    wrong = moving || vertical || horizontal;
                    break;
            }
            if (wrong && !ControlsLocked)
            {
                var attempted = Mathf.Abs(move.y) > Mathf.Abs(move.x) ? (move.y > 0 ? "Forward" : "Reverse")
                    : moving ? (move.x > 0 ? "Slide right" : "Slide left") : horizontal ? "Turn" : "Altitude";
                Correct(Step is PadDrill.Precision or PadDrill.Settle ? voice.Line("Slow") :
                    attempted + " input. Try " + PilotInstruction.Key(Step,voice.Quest) + ".");
            }
            flight.controller.Command = allowed;
            flight.controller.YawCommand = turn;
        }

        private void SampleLesson(Transform eye, bool facing, float deltaYaw)
        {
            if (Height > .5f) wasAirborne = true;
            if (!InRing && (Landing || Step == PadDrill.Return && advance))
            {
                // Only a real displacement warrants repeating the approach and hover.
                advance = reminded = false;
                successUntil = 0;
                Completed = System.Array.IndexOf(Lesson,PadDrill.Return);
                for (int i = Completed; i < Lesson.Length; i++) completed &= ~(1 << (int)Lesson[i]);
                Change(PadDrill.Return);
                return;
            }
            if (advance)
            {
                if (Now < observeUntil) return;
                advance = reminded = faced = false;
                Change(Lesson[Completed]);
                return;
            }
            if (Listening || voice.RadioText != null) return;
            if (waitNeutral)
            {
                if (!pilot.FlightNeutral) return;
                waitNeutral = false;
                entered = Now;
                previousPoint = GatePoint;
                previousDepth = previousPoint.z;
                if (Step == PadDrill.Replay && voice.RadioText == null && replayHeard) { Pass(); return; }
            }
            if (!FacingForLesson(facing)) return;
            if (!reminded && Idle > 11f && HoverProgress == 0 && Step is not (PadDrill.Brake or PadDrill.Settle) &&
                flight.Speed < .35f && pilot.FlightNeutral)
            {
                reminded = true;
                Introduce();
                return;
            }
            Vector3 speed = Quaternion.Euler(0,-flight.transform.eulerAngles.y,0)*flight.Body.linearVelocity;
            var cmd = flight.controller.Command;
            float dt = Time.deltaTime;
            switch (Step)
            {
                case PadDrill.Orient:
                    stable = facing ? stable + dt : 0;
                    if (Idle >= 2f && stable >= .5f) Pass();
                    break;
                case PadDrill.Lift:
                    if (cmd.y > .04f && speed.y > .1f) motion += dt;
                    if (Height >= LiftHeight && motion > .15f) Pass();
                    break;
                case PadDrill.View: case PadDrill.Onboard:
                    if (changedView && pilot.cameraView.IsThirdPerson == (Step == PadDrill.View)) Pass();
                    break;
                case PadDrill.Forward: case PadDrill.Back: case PadDrill.Left: case PadDrill.Right:
                    float progress = Vector3.Dot(cmd.normalized,speed);
                    if (progress > .08f) { motion += progress * dt; secondsMoving += dt; }
                    if (ManeuverProgress >= 1f) Pass();
                    break;
                case PadDrill.YawLeft: case PadDrill.YawRight:
                    // Accumulate signed physical yaw across north and beyond 180 degrees.
                    // Include coasting after release so small stick taps cannot overshoot the lesson.
                    if (motion > 0 || Mathf.Abs(flight.controller.YawCommand) > .02f)
                        motion = Mathf.Max(0, motion + deltaYaw * (Step == PadDrill.YawLeft ? -1 : 1));
                    if (ManeuverProgress >= 1f) Pass();
                    break;
                case PadDrill.RunUp:
                    if (cmd.z > 0 && speed.z > 1f) motion += dt;
                    if (motion > .38f) Pass(true);
                    break;
                case PadDrill.Brake:
                    if (pilot.Braking) brakeArmed = true;
                    stable = pilot.Braking && flight.Speed < .6f ? stable+dt : 0;
                    if (brakeArmed && stable > .35f) Pass();
                    break;
                case PadDrill.Gate:
                    var point = GatePoint;
                    if (previousDepth <= 0 && point.z > 0)
                    {
                        var crossing = Vector3.Lerp(previousPoint,point,-previousDepth/(point.z-previousDepth));
                        if (Mathf.Abs(crossing.x) <= GateHalfWidth && Mathf.Abs(crossing.y) <= GateHalfHeight) Pass();
                    }
                    if (point.z > 0 && !advance) Correct("Missed the gate. Back up, line up and fly through.");
                    previousPoint = point;
                    previousDepth = point.z;
                    break;
                case PadDrill.TurnHome:
                    if (Mathf.Abs(flight.controller.YawCommand) > .02f) motion += Mathf.Abs(deltaYaw);
                    if (Mathf.Abs(TurnToPad) <= 14 && motion > 5) Pass();
                    break;
                case PadDrill.Return:
                    // Crossing the ring, or braking hard while still moving, is not a hover.
                    bool still = InRing && flight.Speed <= HoverSpeed &&
                        cmd.sqrMagnitude < .0001f && Mathf.Abs(flight.controller.YawCommand) < .01f;
                    stable = still ? stable + dt : 0f;
                    if (stable >= HoverSeconds) Pass();
                    break;
                case PadDrill.Find:
                    var pad = flight.launch.position - eye.position;
                    stable = eye.forward.y < -.23f && Vector3.Angle(eye.forward,pad) < 24f +
                        Mathf.Atan2(AlignRadius*.75f,pad.magnitude)*Mathf.Rad2Deg ? stable+dt : 0;
                    if (stable > .4f) Pass();
                    break;
                case PadDrill.Descend:
                    if (cmd.y < 0 && speed.y < -.1f) motion += dt;
                    if (Height <= 2.12f && (motion > .15f || cmd.y < 0)) Pass();
                    break;
                case PadDrill.Precision:
                    if (pilot.Precision && cmd.y < 0 && speed.y < -.1f) Pass(true);
                    break;
            }
        }

        private bool FacingForLesson(bool facing)
        {
            if (!RequiresHeading) return true;
            if (facing) { faced = false; return true; }
            if (NeedsHeading && !faced)
            {
                faced = true;
                voice.Speak("Face");
                Listen();
            }
            return false;
        }
    }
}
