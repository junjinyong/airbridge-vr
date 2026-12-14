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
        public bool PromptBrake => CheckingHover && InRing && AtApproachHeight && HoverProgress == 0f;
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
