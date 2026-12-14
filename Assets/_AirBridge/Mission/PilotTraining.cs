using AirBridge.VR;
using UnityEngine;

namespace AirBridge.Mission
{
    public enum PadDrill
    {
        Off, Orient, Lift, Forward, Back, Left, Right, YawLeft, YawRight, Brake, Replay, View,
        Find, Align, // Retired step, retained for existing PadDrill values.
        Descend, Precision, Settle, Complete, RunUp, Gate, Onboard, TurnHome, Return
    }

    public sealed partial class PilotTraining
    {
        private readonly FlightMission flight;
        private readonly FlightInput pilot;
        private readonly GroundRescuePlayer player;
        private readonly PilotInstructor voice;
        private float entered, lastError, correctedUntil, successUntil, stable, skipStart;
        private float offAxis, motion, lastYaw, announcedUntil;
        private int completed, mistakes;
        private bool changedView, wasAirborne, crashed;
        private string correction, success;
        private const float LiftHeight = 5f;
        public PadDrill Step { get; private set; }
        // Both entry points fly the same lesson. Only the mission has cargo and a live sortie to enter.
        public bool InMission { get; private set; }
        internal bool Transferring => player.Connecting;
        public bool Active => Step != PadDrill.Off;
        public bool Skipped { get; private set; }
        public bool Finished => Step == PadDrill.Complete && Time.unscaledTime >= announcedUntil;
        public float HoldProgress => skipStart < 0 ? 0 : Mathf.Clamp01((Time.unscaledTime - skipStart) / 1.5f);
        // Space / right grip is also the brake. Never arm a skip during flight or on return.
        public bool CanSkip => InMission && !Transferring && !wasAirborne && !player.ResetHeld &&
            Step is (PadDrill.Orient or PadDrill.Lift) && flight.State == FlightState.Flying && Height < .24f;
        public bool NeedsHeading => offAxis > 1.1f && !(Step == PadDrill.Orient && (Listening || Idle < 2f));
        public bool Detailed => !ControlsLocked && (Idle >= 7f || mistakes >= 2);
        public float Idle => ControlsLocked && Step != PadDrill.Complete ? 0 : Time.unscaledTime - entered;
        public string Correction => NeedsHeading ? voice.Line("Face") : Time.unscaledTime < correctedUntil ? correction : null;
        public string Success => Time.unscaledTime < successUntil ? success : null;
        public bool Landing => Step >= PadDrill.Find && Step <= PadDrill.Settle;
        public string Instruction => voice.Line(Explanation);
        public string Caption => voice.RadioText ?? Instruction;
        public string RadioText => voice.RadioText;
        public string Assistance => !Detailed || NeedsHeading || Landing ? null : Step switch
        {
            PadDrill.Forward or PadDrill.Back or PadDrill.Left or PadDrill.Right =>
                "Move relative to the aircraft nose. Hold until the aircraft responds.",
            PadDrill.YawLeft or PadDrill.YawRight => "Turn the nose without sliding sideways.",
            PadDrill.Brake => "Release the sticks or movement keys, then hold the brake until you hover.",
            PadDrill.Replay => voice.Quest ? "Tap and release. Holding the trigger requests help." : "Tap T once and listen for the return order.",
            PadDrill.View => "Switch to the chase camera to watch the aircraft move.",
            _ => null
        };
        public int Completed { get; private set; }
        public int Count => Lesson.Length;
        public bool Done(PadDrill step) => (completed & (1 << (int)step)) != 0;
        private float Height => flight.Body.position.y - flight.launch.position.y;
        private string Explanation => flight.State == FlightState.Failed ? "Crash" : Step == PadDrill.Complete
            ? Skipped ? "Skip" : InMission ? "Passed" : "Complete" : LessonLine;

        public Vector3 PadOffset => Quaternion.Euler(0,-flight.transform.eulerAngles.y,0) *
            (flight.launch.position - flight.Body.position);

        internal PilotTraining(FlightMission mission, GroundRescuePlayer ground)
        {
            flight = mission;
            pilot = flight.GetComponent<FlightInput>();
            player = ground;
            voice = new PilotInstructor(mission.gameObject);
        }

        internal void Dispose() => voice.Dispose();

        internal void Begin(bool inMission)
        {
            Clear();
            InMission = inMission;
            voice.Quest = pilot.cameraView.UsesHeadTracking;
            lastYaw = flight.transform.eulerAngles.y;
            Change(PadDrill.Orient);
        }

        internal void Clear()
        {
            voice.Stop();
            ResetLesson();
            Step = PadDrill.Off;
            completed = Completed = 0;
            skipStart = -1f;
            successUntil = correctedUntil = 0;
            offAxis = 0;
            Skipped = InMission = wasAirborne = changedView = crashed = false;
        }

        private void Change(PadDrill step)
        {
            Step = step;
            if (Translating) exerciseOrigin = flight.Body.position;
            entered = Time.unscaledTime;
            correctedUntil = stable = motion = offAxis = secondsMoving = 0;
            lastError = -10;
            mistakes = 0;
            flight.LandingCleared = step == PadDrill.Settle;
            if (step != PadDrill.Complete) Introduce();
        }

        private void MarkDone(PadDrill action)
        {
            if (Done(action)) return;
            completed |= 1 << (int)action;
            Completed++;
        }

        private void Correct(string message)
        {
            if (Time.unscaledTime < lastError + .95f) return;
            lastError = Time.unscaledTime;
            correction = message;
            correctedUntil = lastError + 1.7f;
            mistakes++;
        }

        internal void SwitchView() => changedView = true;
        internal void Replay()
        {
            if (Step != PadDrill.Replay || ControlsLocked || flight.State != FlightState.Flying) return;
            if (voice.Replay()) { replayHeard = true; Listen(); }
        }

        internal void Hint()
        {
            if (!ControlsLocked && flight.State == FlightState.Flying) Introduce();
        }

        // Counter residual drift during instruction pauses. The course itself has no training assist.
        internal void Stabilize()
        {
            if (flight.State != FlightState.Flying || !flight.controller.Running) return;
            var cmd = flight.controller.Command;
            var v = flight.Body.linearVelocity;
            if (wasAirborne) StabilizeLesson(cmd,v);
            if (cmd.x == 0 && cmd.z == 0)
                flight.Body.AddForce(new Vector3(-v.x,0,-v.z) * (pilot.Braking ? 6f : 3.5f),ForceMode.Acceleration);
            if (!wasAirborne && cmd.y == 0 && Height < .3f)
                flight.Body.AddForce(Vector3.down * 1.5f, ForceMode.Acceleration);
        }

        internal void Sample()
        {
            voice.Tick();
            if (Step == PadDrill.Complete || !Active) return;
            if (flight.State == FlightState.Failed)
            {
                skipStart = -1;
                if (!crashed) { crashed = true; voice.Stop(); voice.Speak("Crash"); }
                return;
            }
            if (flight.State == FlightState.Succeeded) { Finish(false); return; }
            if (!CanSkip || !pilot.Braking) skipStart = -1;
            else if (pilot.BrakePressed) skipStart = Time.unscaledTime;
            if (HoldProgress >= 1) { Finish(true); return; }

            var eye = player.PilotEye;
            float yaw = FlightCamera.HorizontalYaw(flight.transform.rotation);
            float deltaYaw = Mathf.DeltaAngle(lastYaw, yaw);
            lastYaw = yaw;
            bool facing = Mathf.Abs(Mathf.DeltaAngle(FlightCamera.HorizontalYaw(eye.rotation),yaw)) < 35f
                && Mathf.Abs(eye.forward.y) < .83f;
            offAxis = RequiresHeading && !facing ? offAxis + Time.unscaledDeltaTime : 0f;
            SampleLesson(eye, facing, deltaYaw);
            changedView = false;
        }

        private void Finish(bool skip)
        {
            if (!skip) MarkDone(PadDrill.Settle);
            Skipped = skip;
            skipStart = -1f;
            flight.controller.Running = false;
            flight.controller.Command = Vector3.zero;
            flight.controller.YawCommand = 0;
            ResetLesson();
            Change(PadDrill.Complete);
            voice.Stop();
            voice.Speak(Explanation);
            announcedUntil = Time.unscaledTime + Mathf.Max(1.45f, voice.Duration);
        }
    }
}
