using System.Collections.Generic;
using AirBridge.Drone;
using AirBridge.Environment.Geography;
using UnityEngine;

namespace AirBridge.Mission
{
    public enum FlightState { Ready, Flying, Succeeded, Failed, ParkedForDelivery }
    internal enum FlightFailureCause
    {
        None, Unspecified, BirdStrike, PowerLine, HardLanding, TimeExpired,
        OutOfBounds, BelowTerrain, AltitudeLimit, Collision, ObstacleCollision
    }

    /// <summary>Physical flight and safe-arrival rules shared by both mission entry points.</summary>
    [DefaultExecutionOrder(-20)]
    public sealed class FlightMission : MonoBehaviour
    {
        public QuadcopterPid controller;
        public MapHeightfield heightfield;
        public Transform launch;
        public Transform destination;
        public Collider destinationSurface;
        public string[] loadedItems = { "AED" };
        public float landingRadius = 4f;
        public float landingSpeed = 0.8f;
        public float landingHoldSeconds = 1.5f;
        [Min(1)] public float timeLimitSeconds = 180f;
        internal FlightChallenge Challenge { get; set; }
        internal bool InChallenge => Challenge != null && Challenge.Phase != ChallengePhase.Off;
        public PilotTraining Training { get; internal set; }
        public PadDrill Drill => Training?.Step ?? PadDrill.Off;
        public bool AwaitingLift { get; private set; }
        private bool liftReleased;
        internal bool Practicing => Drill != PadDrill.Off;
        public float TimeLeft => Mathf.Max(0, timeLimitSeconds - Elapsed);
        public bool CanPilot => !AwaitingLift && (State == FlightState.Flying || State == FlightState.Succeeded);
        public float crashImpact = 5f;
        public float maximumLandingImpact = 5f;
        public float maximumHeight = 150f;
        public FlightState State { get; private set; }
        public string Outcome { get; private set; } = "Ready at hospital";
        internal FlightFailureCause FailureCause { get; private set; }
        public float? FirstTouchdownSpeed { get; private set; }
        public float? FinalTouchdownSpeed { get; private set; }
        public float Elapsed { get; private set; }
        public float LandingProgress { get; private set; }
        public bool DestinationContact { get; private set; }
        internal bool LandingCleared { get; set; } = true;
        internal bool AwaitingDeparture { get; private set; }
        public int RunNumber { get; private set; }
        public Rigidbody Body => controller.rb;
        public float Distance => Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(destination.position.x,destination.position.z));
        public float Speed => Body.linearVelocity.magnitude;
        public float HeightAboveGround
        {
            get
            {
                if(Physics.Raycast(transform.position+Vector3.up*0.05f,Vector3.down,out var hit,2000,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    return Mathf.Max(0,hit.distance-0.25f);
                return Mathf.Max(0,transform.position.y-heightfield.Sample(transform.position.x,transform.position.z)-0.2f);
            }
        }

        private RigidbodyInterpolation flightInterpolation;
        private bool intermediateDestination;
        private readonly HashSet<Collider> landingContacts = new();
        private float? contactSpeed;
        private float contactTime;

        public void Target(Transform point, Collider surface, bool intermediate)
        {
            destination = point;
            destinationSurface = surface;
            intermediateDestination = intermediate;
            DestinationContact = false;
            LandingProgress = 0;
            ClearLandingContacts();
        }

        public void ContinueSortie(Transform point, Collider surface)
        {
            if (State != FlightState.ParkedForDelivery) return;
            Target(point, surface, false);
            State = FlightState.Flying;
            AwaitingDeparture = true;
            Outcome = "First delivery logged. Climb to depart.";
        }

        private void Awake()
        {
            flightInterpolation = GetComponent<Rigidbody>().interpolation;
            ResetFlight();
        }

        public void ResetMission()
        {
            Training?.Clear();
            RunNumber=0;
            ResetFlight();
        }

        internal void RecoverChallenge(Vector3 position, Quaternion bearing)
        {
            float elapsed = Elapsed;
            ResetAt(position,bearing);
            BeginFlight();
            Elapsed = elapsed;
        }

        public void ResetFlight() => ResetAt(launch.position, launch.rotation);

        internal void ResetAt(Vector3 position, Quaternion heading)
        {
            liftReleased = AwaitingLift = false;
            controller.Running=false;
            var body=GetComponent<Rigidbody>();
            if(!body.isKinematic) { body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero; }
            body.interpolation = RigidbodyInterpolation.None;
            body.isKinematic=true;
            body.position=position;body.rotation=heading;
            transform.SetPositionAndRotation(position,heading);
            Physics.SyncTransforms();
            controller.ResetController();
            State=FlightState.Ready;Elapsed=0;LandingProgress=0;DestinationContact=false;
            AwaitingDeparture = false;
            FailureCause = FlightFailureCause.None;
            FirstTouchdownSpeed = FinalTouchdownSpeed = null;
            ClearLandingContacts();
            Outcome="Ready at hospital";
        }

        internal void BeginTraining(Collider apron, bool inMission)
        {
            ResetFlight();
            Target(launch, apron, false);
            landingRadius = 3.8f;
            Training.Begin(inMission);
            BeginFlight();
        }

        internal void PrepareLaunch()
        {
            ResetFlight();
            State = FlightState.Flying;
            AwaitingLift = true;
            Outcome = "Lift off when ready";
        }

        internal void ReadLaunch(float climb, bool blocked)
        {
            if (!AwaitingLift) return;
            if (blocked) { liftReleased = false; return; }
            if (Mathf.Abs(climb) < .05f) liftReleased = true;
            if (!liftReleased || climb < .15f) return;
            AwaitingLift = false;
            State = FlightState.Ready;
            BeginFlight();
        }

        public void BeginFlight()
        {
            if(State!=FlightState.Ready)return;
            controller.ResetController();Body.isKinematic=false;
            Body.interpolation=flightInterpolation;Body.WakeUp();controller.Running=true;
            State=FlightState.Flying;Elapsed=0;
            if (!Practicing && !InChallenge) RunNumber++;
            Outcome="Fly to the destination";
        }

        private void Update()
        {
            if(AwaitingLift || State is not (FlightState.Flying or FlightState.ParkedForDelivery))return;
            if (!Practicing) Elapsed+=Time.deltaTime;
            if (!Practicing && !InChallenge && TimeLeft <= 0) Fail(FlightFailureCause.TimeExpired, "Delivery time expired");
            else if(Mathf.Abs(transform.position.x)>heightfield.size*.475f || Mathf.Abs(transform.position.z)>heightfield.size*.475f)
                Fail(FlightFailureCause.OutOfBounds, "Outside the training area");
            else if(transform.position.y<heightfield.Sample(transform.position.x,transform.position.z)-5)
                Fail(FlightFailureCause.BelowTerrain, "Below the terrain collision surface");
            else if(HeightAboveGround>maximumHeight)
                Fail(FlightFailureCause.AltitudeLimit, "Above the 150 m training ceiling");
            if(State!=FlightState.Flying)return;
            bool stable=LandingCleared && DestinationContact && Distance<=landingRadius && Speed<=landingSpeed
                && Vector3.Angle(transform.up,Vector3.up)<=15f;
            LandingProgress=stable ? LandingProgress+Time.deltaTime : 0;
            if(LandingProgress>=landingHoldSeconds)
            {
                if (Practicing || InChallenge)
                {
                    controller.Running = false;
                    controller.Command = Vector3.zero;
                    controller.YawCommand = 0;
                    State = FlightState.Succeeded;
                    Outcome = InChallenge ? "Landing confirmed" : "Practice complete";
                    return;
                }
                if (intermediateDestination) FirstTouchdownSpeed = contactSpeed;
                else FinalTouchdownSpeed = contactSpeed;
                State=intermediateDestination ? FlightState.ParkedForDelivery : FlightState.Succeeded;
                Outcome=intermediateDestination ? "Safe landing. Release the first kit." : "Delivery recorded. Climb to take off again.";
                controller.Running=false;controller.Command=Vector3.zero;controller.YawCommand=0;
            }
        }

        public void Fail(string reason) => Fail(FlightFailureCause.Unspecified, reason);

        internal void Fail(FlightFailureCause cause, string reason)
        {
            if(State is not (FlightState.Flying or FlightState.ParkedForDelivery))return;
            State=FlightState.Failed;FailureCause=cause;Outcome=reason;LandingProgress=0;
            AwaitingDeparture = false;
            controller.Running=false;controller.Command=Vector3.zero;controller.YawCommand=0;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PowerLineHazard>())
                Fail(FlightFailureCause.PowerLine, "Power line contact. Fly around the transmission crossing.");
        }

        private void OnCollisionEnter(Collision collision)
        {
            if(State!=FlightState.Flying)return;
            float impact=collision.relativeVelocity.magnitude;
            bool pad=collision.collider==destinationSurface;
            bool landingSupport=pad;
            // Terrain and a thin landing mat overlap. Classify the first ground impact inside
            // the mat's volume as a landing, without depending on callback/frame ordering.
            if(!pad && destinationSurface is BoxCollider)
                foreach(var contact in collision.contacts)
                    if(Vector3.Dot(contact.normal,Vector3.up)>.45f
                        && (destinationSurface.ClosestPoint(contact.point)-contact.point).sqrMagnitude<=.0025f)
                    {landingSupport=true;break;}
            if (landingSupport) RecordLandingContact(collision.collider, impact);
            bool groundContact = landingSupport;
            for (int i=0; !groundContact && i<collision.contactCount; i++)
                groundContact = collision.GetContact(i).normal.y > .6f;
            if(groundContact && impact>maximumLandingImpact)
                Fail(FlightFailureCause.HardLanding, "Hard landing: use precision descent");
            else if(impact>crashImpact)Fail(FlightFailureCause.Collision, "Collision | crash");
            else
            {
                foreach(var contact in collision.contacts)
                    if(Vector3.Dot(contact.normal,Vector3.up)<0.45f && impact>1f)
                    { Fail(FlightFailureCause.ObstacleCollision, "Obstacle collision");break; }
            }
            if(pad)DestinationContact=true;
        }

        private void RecordLandingContact(Collider surface, float impact)
        {
            float step = Time.fixedTime;
            if (landingContacts.Count == 0)
            {
                contactTime = step;
                contactSpeed = impact;
            }
            // The ground and landing mat can both report the same touchdown in either order.
            else if (step == contactTime) contactSpeed = Mathf.Max(contactSpeed.GetValueOrDefault(), impact);
            landingContacts.Add(surface);
        }

        private void ClearLandingContacts()
        {
            landingContacts.Clear();
            contactSpeed = null;
        }
        private void OnCollisionStay(Collision collision)
        {
            if (collision.collider == destinationSurface) DestinationContact = true;
            if (!CanPilot || controller.Command.y > 0) return;
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y < 0.6f) continue;
                controller.ClearClimbIntegral();
                break;
            }
        }

        public void ResumeAfterDelivery(float climb)
        {
            if ((!AwaitingDeparture && State != FlightState.Succeeded) ||
                controller.Running || climb <= 0) return;
            AwaitingDeparture = false;
            controller.ResetController();
            Body.WakeUp();
            controller.Running = true;
        }
        private void OnCollisionExit(Collision collision)
        {
            if (collision.collider == destinationSurface) DestinationContact = false;
            if (landingContacts.Remove(collision.collider) && landingContacts.Count == 0) contactSpeed = null;
        }
    }
}
