using UnityEngine;

namespace AirBridge.Mission
{
    public sealed partial class PilotTraining
    {
        // Only count time when the pilot actually has control.
        private const float WrongSeconds = 2f, HintSeconds = 10f, RetrySeconds = 20f;
        private const float StickThreshold = .12f, DirectionTolerance = 15f;
        private float stalled, wrongTime, best;
        private bool recovering;
        public bool OfferRetry => Active && stalled >= RetrySeconds && !ControlsLocked && !Observing;
        public bool AtApproachHeight => Height > 0f && Height <= 10f && !flight.DestinationContact;
        private bool OutsideField => flight.Distance > 105f || Height > 58f;
        private Vector3 MoveAxis => Step switch
        {
            PadDrill.Back => Vector3.back, PadDrill.Left => Vector3.left,
            PadDrill.Right => Vector3.right, _ => Vector3.forward
        };
        private bool CorrectStick
        {
            get
            {
                var move = pilot.MoveStick;
                return !pilot.Braking && move.sqrMagnitude >= StickThreshold*StickThreshold &&
                    Vector3.Dot(new Vector3(move.x,0,move.y).normalized,MoveAxis) >= Mathf.Cos(DirectionTolerance*Mathf.Deg2Rad);
            }
        }

        private void ResetAssistance()
        {
            stalled = wrongTime = 0;
            best = float.NegativeInfinity;
        }

        // A new best distance/angle is progress. Stick noise and circling do not
        // postpone help. A stall offers a choice, never an automatic relocation.
        private void UpdateAssistance()
        {
            float dt = Time.unscaledDeltaTime;
            float score = Step switch
            {
                _ when Translating => secondsMoving,
                _ when Turning => motion,
                _ when AtGate => -GateOffset.magnitude,
                PadDrill.Lift => Height,
                PadDrill.RunUp => ForwardSpeed,
                PadDrill.Brake => -flight.Speed,
                PadDrill.TurnHome => -Mathf.Abs(TurnToPad),
                PadDrill.Return => -new Vector2(flight.Distance,Height-6).magnitude + stable,
                PadDrill.Descend or PadDrill.Precision or PadDrill.Settle => -Height + flight.LandingProgress,
                _ => 0
            };
            if (score > best + .05f) { best = score; stalled = 0; }
            else stalled += dt;

            var stick = pilot.FlightStick;
            bool wrong = (Translating || Step == PadDrill.RunUp) ? !CorrectStick :
                Step switch
                {
                    PadDrill.Lift => stick.y <= .05f,
                    PadDrill.YawLeft => stick.x >= -.05f,
                    PadDrill.YawRight => stick.x <= .05f,
                    PadDrill.Brake => !pilot.Braking,
                    PadDrill.Precision or PadDrill.Settle => !pilot.Precision && !flight.DestinationContact,
                    _ => false
                };
            wrongTime = wrong && !pilot.FlightNeutral ? wrongTime + dt : 0;
            if (wrongTime >= WrongSeconds)
                Correct("Follow the highlighted control: " + PilotInstruction.Key(Step,voice.Quest));
            else if (stalled >= HintSeconds)
                Correct(Step switch
                {
                    PadDrill.Orient => LookExplored ? "Bring the white marker back into view and pause." :
                        voice.Quest ? "Look to one side, then face the white marker again." : "Use both up and down arrows to explore the view.",
                    _ when AtGate => "Find the orange frame. Line up with the opening from either side.",
                    PadDrill.TurnHome => "Turn the aircraft toward the pad. Follow the turn indicator and let the nose settle.",
                    PadDrill.Return when !InRing => "Place the aircraft's ground marker inside the ring.",
                    PadDrill.Return when Height > 10 => "Ease down toward six metres above the pad.",
                    PadDrill.Return => "Slow down and hold still inside the ring.",
                    _ => voice.Line(LessonLine)
                });
        }

        internal void Retry()
        {
            if (!Active || Transferring || recovering || !(OfferRetry || flight.State == FlightState.Failed)) return;
            recovering = true;
            voice.Stop();
            player.RecoverTraining();
        }

        // Restore a known safe inbound pose, never the position at which the pilot
        // got stuck. Paired drills must restart with a real run-up or descent.
        internal void RestoreCheckpoint()
        {
            PadDrill next = advance && Completed < Lesson.Length ? Lesson[Completed] : Step;
            if (next == PadDrill.Brake) next = PadDrill.RunUp;
            if (next is PadDrill.Precision or PadDrill.Settle) next = PadDrill.Descend;
            Completed = System.Array.IndexOf(Lesson,next);
            for (int i=Completed; i<Lesson.Length; i++) completed &= ~(1 << (int)Lesson[i]);

            float yaw = next == PadDrill.YawRight ? 180 : 0;
            Vector3 point = next switch
            {
                PadDrill.Orient or PadDrill.Lift => Vector3.zero,
                PadDrill.Back => new(0,6,40),
                PadDrill.Right => new(-40,6,0),
                PadDrill.GateClimb => Gates[0],
                PadDrill.GateDescent => Gates[1],
                PadDrill.Replay or PadDrill.View or PadDrill.TurnHome or PadDrill.Return => Gates[2],
                _ => new(0,6,0)
            };
            if (next is PadDrill.Gate or PadDrill.GateClimb or PadDrill.GateDescent)
            {
                int index = next == PadDrill.Gate ? 0 : next == PadDrill.GateClimb ? 1 : 2;
                Vector3 leg = Gates[index] - point;
                yaw = Mathf.Atan2(leg.x,leg.z) * Mathf.Rad2Deg;
            }
            if (next is PadDrill.Replay or PadDrill.View or PadDrill.TurnHome)
                yaw = Quaternion.LookRotation(Gates[2]-Gates[1]).eulerAngles.y;
            if (next == PadDrill.Return) yaw = Mathf.Atan2(-point.x,-point.z) * Mathf.Rad2Deg;
            bool onboard = next is PadDrill.Gate or PadDrill.GateClimb or PadDrill.GateDescent or PadDrill.Replay or PadDrill.View;

            ResetLesson();
            skipStart = -1;
            successUntil = 0;
            crashed = changedView = false;
            flight.ResetAt(flight.launch.position + LaunchHeading * point,LaunchHeading * Quaternion.Euler(0,yaw,0));
            flight.BeginFlight();
            pilot.cameraView.ResetMissionView(!onboard);
            player.Exit(centerFlightView:true);
            Change(next);
        }
    }
}
