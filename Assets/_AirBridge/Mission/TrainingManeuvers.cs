using AirBridge.VR;
using UnityEngine;

namespace AirBridge.Mission
{
    // Observe what the pilot and aircraft actually did. None of these checks drive the PID.
    public sealed partial class PilotTraining
    {
        public const float TargetSpeed = 5f;
        private const float HoverSeconds = .9f;
        private const float OrientationSeconds = 6f;
        private float highestPitch, lowestPitch, lastLook, lastBrakeOpportunity, brakeStartSpeed;
        private Quaternion lookReference;
        private bool raised, lowered, lookedAround;
        public bool LookExplored => voice.Quest ? lookedAround : raised && lowered;
        public bool LookUpNeeded => !voice.Quest && !raised;
        public bool LookDownNeeded => !voice.Quest && !lowered;
        public float ApproachHeight => Height;
        public float ForwardSpeed => Vector3.Dot(flight.Body.linearVelocity,
            Quaternion.Euler(0, FlightCamera.HorizontalYaw(flight.transform.rotation), 0) * Vector3.forward);
        public bool BrakeHeld => pilot.Braking;
        private const float PrecisionHeight = 4.1f;
        private Vector3? predictedPoint;
        private bool brakeLatched;
        private float settledAt;
        private bool CanPredict => CheckingHover && !ControlsLocked && !Observing && !flight.DestinationContact;
        internal Vector3? StopPoint => CanPredict ? predictedPoint : null;
        public Vector3 StopOffset => StopPoint is Vector3 point
            ? Vector3.ProjectOnPlane(point - flight.Body.position,Vector3.up) : Vector3.zero;
        public bool PromptBrake => Recommended == PadDrill.Brake && CheckingHover;
        private bool Descending => flight.controller.Command.y < 0 || flight.Body.linearVelocity.y < -.35f;
        private bool SlowHorizontal => Vector3.ProjectOnPlane(flight.Body.linearVelocity, Vector3.up).sqrMagnitude <= .25f;
        public bool ReleaseBrake => BrakeHeld && (Landing || CheckingHover && InRing && SlowHorizontal &&
            (Height > 10 || pilot.FlightStick.y < -.05f));

        // One recommendation drives the coach, recorder overlay and transmitter. It never
        // filters the pilot's input or awards progress on its own.
        public PadDrill Recommended
        {
            get
            {
                if (!Active || ControlsLocked || Observing || flight.State != FlightState.Flying) return PadDrill.Off;
                if (!CheckingHover && !Landing) return Step;
                if (flight.DestinationContact || ReleaseBrake) return PadDrill.Off;
                if (Landing) return Step;
                if (InRing && SlowHorizontal)
                {
                    if (Height > 10f) return PadDrill.Descend;
                    if (Descending) return Height <= PrecisionHeight ? PadDrill.Precision : PadDrill.Descend;
                    return flight.Body.linearVelocity.y > .35f ? PadDrill.Brake : PadDrill.Off;
                }
                // Anticipate an overshoot too, even if the marker has just passed the far rim.
                var toPad = Vector3.ProjectOnPlane(flight.launch.position - flight.Body.position, Vector3.up);
                var travel = StopOffset;
                if (travel.sqrMagnitude < .001f) return PadDrill.Return;
                float t = Mathf.Clamp01(Vector3.Dot(toPad,travel) / travel.sqrMagnitude);
                return (toPad - t * travel).sqrMagnitude <= AlignRadius * AlignRadius ? PadDrill.Brake : PadDrill.Return;
            }
        }

        private void ClearPrediction()
        {
            predictedPoint = null;
            brakeLatched = false;
            settledAt = -1f;
        }

        private void UpdateStopPrediction()
        {
            if (!CanPredict) { ClearPrediction(); return; }
            if (BrakeHeld && brakeLatched)
            {
                // Keep the original world mark beside the live ground dot briefly at rest.
                if (!SlowHorizontal) settledAt = -1f;
                else if (settledAt < 0f) settledAt = Now;
                else if (Now - settledAt >= .65f) predictedPoint = null;
                return;
            }
            ClearPrediction();
            brakeLatched = BrakeHeld;
            var body = flight.Body;
            var velocity = Vector3.ProjectOnPlane(body.linearVelocity,Vector3.up);
            float speed = velocity.magnitude;
            if (speed <= .5f) return;
            var direction = velocity / speed;
            var right = Vector3.Cross(Vector3.up,direction);
            var up = body.rotation * Vector3.up;
            var tiltRate = Vector3.Cross(body.angularVelocity,up);
            // Fit to 450 simulated stops including changes of direction. Residual bank
            // carries the aircraft across its current track while the PID levels it.
            float load = flight.controller.PayloadMass;
            float lean = Mathf.Clamp(Vector3.Dot(up,direction),-.6f,.6f);
            float side = Mathf.Clamp(Vector3.Dot(up,right),-.6f,.6f);
            float rate = Mathf.Clamp(Vector3.Dot(tiltRate,direction),-3f,3f);
            float rollRate = Mathf.Clamp(Vector3.Dot(tiltRate,right),-3f,3f);
            float forward = Mathf.Max(0f,lean);
            float distance = speed * (.337f + .091f*speed + .324f*lean - .042f*load)
                + 2.27f*forward*forward + .22f*rate - .23f*side*side;
            float drift = (1.46f + .10f*load)*side + (.05f + .136f*load)*rollRate;
            predictedPoint = body.position + direction*Mathf.Max(0f,distance) + right*drift;
        }

        private void ClearFrom(PadDrill next)
        {
            Completed = System.Array.IndexOf(Lesson,next);
            for (int i=Completed; i<Lesson.Length; i++) completed &= ~(1 << (int)Lesson[i]);
        }

        private bool RecheckApproach()
        {
            if ((!Landing && !advance) || (InRing && flight.DestinationContact)) return false;
            PadDrill next;
            if (!InRing || Height > 10.3f) next = PadDrill.Return;
            else if (Step is PadDrill.Precision or PadDrill.Settle && Height > PrecisionHeight + .5f)
                next = PadDrill.Descend;
            else return false;
            // Drift invalidates only the affected checkpoints. Do not repeat a long
            // briefing or lock the controls while the pilot is correcting the approach.
            if (waitNeutral) voice.Stop();
            advance = waitNeutral = false;
            successUntil = listenUntil = 0;
            ClearFrom(next);
            EnterStep(next,false);
            return true;
        }

        private void BeginDescent()
        {
            // Never demand a climb to re-cross a threshold, or interrupt a pilot who
            // started lowering the aircraft during the confirmation pause.
            if (Height > PrecisionHeight)
            {
                EnterStep(PadDrill.Descend,!Descending && !flight.DestinationContact);
                return;
            }
            MarkDone(PadDrill.Descend);
            Change(PadDrill.Precision);
            if (!Descending && !flight.DestinationContact)
            {
                voice.Speak(LessonLine);
                Listen();
            }
        }
        public int PadTurn => InRing || Mathf.Abs(TurnToPad) <= 12f ? 0 : TurnToPad < 0 ? -1 : 1;

        private void BeginManeuver()
        {
            if (Step == PadDrill.Orient)
            {
                raised = lowered = lookedAround = false;
                highestPitch = lowestPitch = FlightCamera.ChaseElevation;
                lastLook = Now;
                lookReference = player.PilotEye.rotation;
            }
            if (Step == PadDrill.RunUp)
            {
                lastBrakeOpportunity = float.NegativeInfinity;
                brakeStartSpeed = 0f;
            }
        }

        private void ObserveLook()
        {
            var eye = player.PilotEye;
            float angle = Vector3.Angle(eye.forward, Quaternion.Euler(0,flight.launch.eulerAngles.y,0)*Vector3.forward);
            if (voice.Quest) lookedAround |= angle >= 19f;
            else
            {
                float pitch = pilot.cameraView.Pitch;
                highestPitch = Mathf.Max(highestPitch, pitch);
                lowestPitch = Mathf.Min(lowestPitch, pitch);
                // Centering with V alone is not the opposite orbit gesture.
                if (pilot.OrbitInput < 0) raised |= pitch - lowestPitch >= 6f;
                if (pilot.OrbitInput > 0) lowered |= highestPitch - pitch >= 6f;
            }
            if (Quaternion.Angle(lookReference, eye.rotation) > 2f)
            {
                lookReference = eye.rotation;
                lastLook = Now;
            }
        }

        private void CheckLook(bool facing)
        {
            bool centered = voice.Quest
                ? Vector3.Angle(player.PilotEye.forward, flight.transform.forward) < 18f
                : facing && Mathf.Abs(pilot.cameraView.Pitch - FlightCamera.ChaseElevation) < 10f &&
                  Vector3.Angle(player.PilotEye.forward, flight.transform.forward) < 30f;
            if (Idle >= OrientationSeconds && LookExplored && centered && Now - lastLook > .8f &&
                (voice.Quest || Mathf.Abs(pilot.OrbitInput) < .01f)) Pass();
        }

        private void CheckAcceleration(float dt)
        {
            float speed = ForwardSpeed;
            if (CorrectStick && speed >= TargetSpeed - .6f) lastBrakeOpportunity = Now;
            motion = CorrectStick && speed >= TargetSpeed ? motion + dt : 0;
            bool early = pilot.Braking && Now - lastBrakeOpportunity < .25f && speed >= 4f;
            if (!early && motion < .5f) return;
            Pass(true);
            if (early) brakeStartSpeed = speed;
        }

        private void CheckBrake(float dt)
        {
            // A pilot who has coasted all the way to rest must accelerate again.
            if (brakeStartSpeed == 0f)
            {
                if (pilot.Braking && ForwardSpeed >= 2f) brakeStartSpeed = ForwardSpeed;
                else if (ForwardSpeed < 2f)
                {
                    completed &= ~(1 << (int)PadDrill.RunUp);
                    Completed--;
                    successUntil = 0;
                    Change(PadDrill.RunUp);
                    return;
                }
            }
            bool stopped = brakeStartSpeed >= 2f && pilot.Braking && flight.Speed <= .55f;
            stable = stopped ? stable + dt : 0;
            if (stable >= .4f) Pass();
        }

        private void CheckAlignment(float dt)
        {
            bool aligned = PadTurn == 0 && Mathf.Abs(flight.Body.angularVelocity.y) < .14f;
            stable = aligned ? stable + dt : 0f;
            if (stable >= .45f) Pass();
        }

        private void CheckApproach(float dt)
        {
            Vector3 v = flight.Body.linearVelocity;
            float horizontal = new Vector2(v.x,v.z).magnitude;
            float vertical = Mathf.Abs(v.y);
            if (!InRing || Height > 10.3f || horizontal > .75f || vertical > .55f)
                stable = 0f;
            else if (AtApproachHeight && horizontal <= .5f && vertical <= .35f)
                stable += dt;
            else stable = Mathf.Max(0, stable - dt * .5f);
            if (stable >= HoverSeconds) Pass();
        }
    }
}
