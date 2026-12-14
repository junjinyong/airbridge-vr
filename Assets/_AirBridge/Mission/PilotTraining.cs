using AirBridge.VR;
using UnityEngine;

namespace AirBridge.Mission
{
    // The middle skills are a contiguous checklist. Only Tutorial enforces their order.
    public enum PadDrill
    {
        Off, Orient, Lift, Forward, Back, Left, Right, YawLeft, YawRight, Brake, Replay, View,
        Find, Align, Descend, Precision, Settle, Complete, RunUp, Gate, Onboard, TurnHome, Return
    }

    public sealed partial class PilotTraining
    {
        private readonly FlightMission flight;
        private readonly FlightInput pilot;
        private readonly GroundRescuePlayer player;
        private readonly PilotInstructor voice;
        private float entered, lastReminder, lastError, correctedUntil, successUntil, stable, skipStart;
        private float offAxis, motion, lastYaw, announcedUntil;
        private int completed, mistakes;
        private bool changedView, replayed, wasAirborne, crashed;
        private PadDrill movement;
        private string correction, success;
        private const float LiftHeight = 5f;
        public PadDrill Step { get; private set; }
        public bool Monitor { get; private set; }
        internal bool Transferring => player.Connecting;
        public bool Active => Step != PadDrill.Off;
        public bool Skipped { get; private set; }
        public bool Finished => Step == PadDrill.Complete && Time.unscaledTime >= announcedUntil;
        public float HoldProgress => skipStart < 0 ? 0 : Mathf.Clamp01((Time.unscaledTime - skipStart) / 1.5f);
        public bool CanSkip => Monitor && Grounded && Step != PadDrill.Complete && flight.State == FlightState.Flying;
        public bool NeedsHeading => offAxis > 1.1f;
        public bool Detailed => !ControlsLocked && (Idle >= 7f || mistakes >= 2);
        public float Idle => ControlsLocked && Step != PadDrill.Complete ? 0 : Time.unscaledTime - entered;
        public string Correction => NeedsHeading ? voice.Line("Face") : Time.unscaledTime < correctedUntil ? correction : null;
        public string Success => Time.unscaledTime < successUntil ? success : null;
        public bool Landing => Step >= PadDrill.Find && Step <= PadDrill.Settle;
        public string Instruction => voice.Line(Explanation);
        public string Caption => voice.RadioText ?? Instruction;
        public string RadioText => voice.RadioText;
        public string Assistance => !Detailed || NeedsHeading || NeedsLift || Landing ? null : Step switch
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
        public int Count => Monitor ? (int)PadDrill.Settle : Lesson.Length;
        public bool Done(PadDrill step) => (completed & (1 << (int)step)) != 0;
        public bool NeedsLift => Step == PadDrill.Lift || (Monitor && Step is >= PadDrill.Forward and <= PadDrill.Descend && Height < 2.8f);
        private float Height => flight.Body.position.y - flight.launch.position.y;
        private bool Grounded => flight.DestinationContact && Height < .24f && flight.Speed < .6f;
        private bool Midway => Step is >= PadDrill.Forward and <= PadDrill.View;
        private string Explanation => flight.State == FlightState.Failed ? "Crash" : Step == PadDrill.Complete
            ? Skipped ? "Skip" : Monitor ? "Passed" : "Complete" :
            NeedsLift && Step != PadDrill.Lift ? "LiftAgain" :
            Monitor && voice.Quest && Step == PadDrill.Find ? "MonitorFind" : Guided ? LessonLine : Step.ToString();

        public Vector3 PadOffset => Quaternion.Euler(0,-flight.transform.eulerAngles.y,0) *
            (flight.launch.position - flight.Body.position);

        internal PilotTraining(FlightMission mission, GroundRescuePlayer ground, MountainOrder order)
        {
            flight = mission;
            pilot = flight.GetComponent<FlightInput>();
            player = ground;
            voice = new PilotInstructor(mission.gameObject, order);
        }

        internal void Dispose() => voice.Dispose();

        internal void Begin(bool monitor)
        {
            Clear();
            Monitor = monitor;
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
            Skipped = Monitor = wasAirborne = changedView = replayed = crashed = false;
        }

        private void Change(PadDrill step)
        {
            Step = step;
            entered = lastReminder = Time.unscaledTime;
            correctedUntil = stable = motion = offAxis = 0;
            lastError = -10;
            movement = PadDrill.Off;
            mistakes = 0;
            flight.LandingCleared = step == PadDrill.Settle;
            if (Guided && step != PadDrill.Complete) Introduce();
        }

        private void MarkDone(PadDrill action)
        {
            if (Done(action)) return;
            completed |= 1 << (int)action;
            Completed++;
        }

        private void Confirm(PadDrill action)
        {
            MarkDone(action);
            success = PilotInstruction.Title(action);
            successUntil = Time.unscaledTime + 1.15f;
            voice.Confirm();
            PadDrill next = action + 1;
            if (Monitor && Midway)
            {
                for (next = PadDrill.Forward; next <= PadDrill.View && Done(next); next++) { }
            }
            Change(next);
        }

        private void Correct(string message, string clip = null)
        {
            if (Time.unscaledTime < lastError + .95f) return;
            lastError = Time.unscaledTime;
            correction = message;
            correctedUntil = lastError + 1.7f;
            mistakes++;
            if (clip != null && (!Monitor || mistakes >= 2)) voice.Speak(clip, false);
        }

        internal void SwitchView() => changedView = true;
        internal void Replay()
        {
            if (!Active || flight.State != FlightState.Flying || Step == PadDrill.Complete) return;
            if (Guided && (Step != PadDrill.Replay || ControlsLocked)) return;
            if (voice.Replay(Monitor)) { replayed = true; if (Guided) { replayHeard = true; Listen(); } }
        }

        internal void Hint()
        {
            if (Guided) { if (!ControlsLocked) Introduce(); return; }
            if (voice.Quest && Step == PadDrill.Replay)
                Correct("Tap the trigger briefly to replay.", "Short");
            else voice.Speak(Explanation);
        }

        // Limit travel while learning on the apron. Actual movement and settling use the flight PID.
        internal Vector3 TrainingCommand(Vector3 command)
        {
            if (Step is PadDrill.Orient or PadDrill.Complete) return Vector3.zero;
            if (Guided) return command;
            float horizontal = Landing ? .16f : .25f;
            command.x *= horizontal;
            command.z *= horizontal;
            if (Height >= 7f && command.y > 0) command.y = 0;
            // Give the operator room to engage precision after the initial Q input.
            if (Step == PadDrill.Descend && command.y < 0) command.y = pilot.Precision ? 0 : command.y * .42f;
            if (Step == PadDrill.Precision && !pilot.Precision && command.y < 0) command.y = 0;
            return command;
        }

        // Counter residual drift during instruction pauses. The course itself has no training assist.
        internal void Stabilize()
        {
            if (flight.State != FlightState.Flying || !flight.controller.Running) return;
            var cmd = flight.controller.Command;
            var v = flight.Body.linearVelocity;
            if (Guided && wasAirborne) StabilizeLesson(cmd,v);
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

            var eye = Monitor ? player.MonitorEye : player.PilotEye;
            float yaw = FlightCamera.HorizontalYaw(flight.transform.rotation);
            float deltaYaw = Mathf.DeltaAngle(lastYaw, yaw);
            lastYaw = yaw;
            bool facing = Mathf.Abs(Mathf.DeltaAngle(FlightCamera.HorizontalYaw(eye.rotation),yaw)) < 35f
                && Mathf.Abs(eye.forward.y) < .83f;
            bool remind = Guided && RequiresHeading && !facing;
            offAxis = remind ? offAxis + Time.unscaledDeltaTime : 0f;
            if (Guided) { SampleLesson(eye, facing, deltaYaw); changedView = replayed = false; return; }
            if (Time.unscaledTime - lastReminder > 11f)
            {
                voice.Speak(NeedsHeading ? "Face" : Explanation, false);
                lastReminder = Time.unscaledTime;
            }
            if (!flight.DestinationContact && Height > .5f) wasAirborne = true;
            if (wasAirborne && Grounded && Step != PadDrill.Settle)
            {
                wasAirborne = false;
                Change(PadDrill.Lift);
                Correct("Early landing. Lift off and finish the checks.");
            }
            if (Step == PadDrill.Orient)
            {
                stable += Time.unscaledDeltaTime;
                if (stable >= .55f) Confirm(Step);
            }
            else if (Step == PadDrill.Lift)
            {
                if (flight.controller.Command.y > .05f && flight.Body.linearVelocity.y > .15f)
                    motion += Time.deltaTime;
                if (Height >= LiftHeight && motion > .08f)
                {
                    Confirm(Step);
                    while (Midway && Done(Step)) Change(Step+1);
                }
                else if (pilot.PilotStick.y < -.15f) Correct("Climb first. Use " + PilotInstruction.Key(PadDrill.Lift,voice.Quest,Monitor), "Wrong");
            }
            else if (NeedsLift)
            {
                Correct("Climb back to 5 m above the pad.", "LiftAgain");
            }
            else if (Midway && !remind) CheckSkills(deltaYaw);
            else if (Landing) CheckApproach(eye);
            changedView = replayed = false;
        }

        private void CheckSkills(float deltaYaw)
        {
            bool Can(PadDrill item) => !Done(item);
            if (replayed && Can(PadDrill.Replay)) { Confirm(PadDrill.Replay); return; }
            if (changedView && Can(PadDrill.View)) { Confirm(PadDrill.View); return; }
            if (pilot.Braking && Can(PadDrill.Brake))
            {
                stable = flight.Speed < .7f ? stable + Time.deltaTime : 0;
                if (stable > .24f) Confirm(PadDrill.Brake);
                return;
            }
            stable = 0;
            Vector3 input = flight.controller.Command;
            Vector3 speed = Quaternion.Euler(0,-flight.transform.eulerAngles.y,0) * flight.Body.linearVelocity;
            float turn = flight.controller.YawCommand;
            PadDrill attempt;
            float travel;
            if (Mathf.Abs(turn) > .07f && Mathf.Abs(turn) >= Mathf.Max(Mathf.Abs(input.z), Mathf.Abs(input.x)))
            {
                attempt = turn < 0 ? PadDrill.YawLeft : PadDrill.YawRight;
                travel = Mathf.Sign(turn)*deltaYaw;
            }
            else if (Mathf.Abs(input.z) > .03f && Mathf.Abs(input.z) >= Mathf.Abs(input.x))
            {
                attempt = input.z > 0 ? PadDrill.Forward : PadDrill.Back;
                travel = Mathf.Sign(input.z)*speed.z*Time.deltaTime;
            }
            else if (Mathf.Abs(input.x) > .03f)
            {
                attempt = input.x > 0 ? PadDrill.Right : PadDrill.Left;
                travel = Mathf.Sign(input.x)*speed.x*Time.deltaTime;
            }
            else { movement = PadDrill.Off; motion = 0; return; }
            if (movement != attempt) { movement = attempt; motion = 0; }
            if (!Can(attempt))
            {
                if (Idle > .55f) Correct(PilotInstruction.Title(attempt) + " already checked. Try " +
                    PilotInstruction.Key(Step, voice.Quest,true));
                return;
            }
            motion = Mathf.Max(0,motion + travel);
            if (motion >= (attempt is PadDrill.YawLeft or PadDrill.YawRight ? 5f : .16f)) Confirm(attempt);
        }

        private void CheckApproach(Transform eye)
        {
            if (Step == PadDrill.Find)
            {
                var pad = flight.launch.position - eye.position;
                // Acquiring a visible part of the circle is distinct from centering the aircraft.
                float apparentRadius = Mathf.Atan2(flight.landingRadius * .75f, pad.magnitude) * Mathf.Rad2Deg;
                if (eye.forward.y < -.23f && Vector3.Angle(eye.forward,pad) < 24f + apparentRadius)
                    stable += Time.unscaledDeltaTime;
                else stable = 0;
                if (stable > .35f) Confirm(Step);
                return;
            }
            if (Step == PadDrill.Settle)
            {
                if (flight.Distance > 3.3f || Height > 2.8f && flight.controller.Command.y > .1f)
                    Change(PadDrill.Align);
                return;
            }
            if (Step == PadDrill.Align)
            {
                stable = flight.Distance <= 2.6f && pilot.Braking && flight.Speed < .6f ? stable + Time.deltaTime : 0;
                if (stable > .32f) Confirm(Step);
                else if (pilot.PilotStick.y < -.25f && !pilot.Braking) Correct("Center over the pad, then brake.", "BrakeFirst");
                return;
            }
            if (flight.Distance > 3.25f) { Change(PadDrill.Align); return; }
            bool dropping = flight.controller.Command.y < -.02f && flight.Body.linearVelocity.y < -.1f;
            if (Step == PadDrill.Descend)
            {
                if (dropping && !pilot.Precision && Height > 2f) Confirm(Step);
                else if (pilot.Precision) Correct("Start down gently without precision first.");
                else if (pilot.PilotStick.y > .25f) Correct("Use the descent control.", "Wrong");
            }
            else if (Step == PadDrill.Precision)
            {
                if (pilot.Precision && dropping && Height > .75f) Confirm(Step);
                else if (pilot.PilotStick.y < -.15f && Idle > .45f) Correct("Hold precision as you descend.", "Slow");
                else if (Height <= .75f) Change(PadDrill.Lift);
            }
        }

        private void Finish(bool skip)
        {
            if (!skip) MarkDone(PadDrill.Settle);
            Skipped = skip;
            skipStart = -1f;
            flight.controller.Running = false;
            flight.controller.Command = Vector3.zero;
            flight.controller.YawCommand = 0;
            Change(PadDrill.Complete);
            voice.Stop();
            voice.Speak(Explanation);
            announcedUntil = Time.unscaledTime + Mathf.Max(1.45f, voice.Duration);
        }
    }
}
