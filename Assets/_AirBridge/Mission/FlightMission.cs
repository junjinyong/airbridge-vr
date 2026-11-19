using AirBridge.Drone;
using AirBridge.Environment.Geography;
using UnityEngine;

namespace AirBridge.Mission
{
    public enum FlightState { Ready, Flying, Succeeded, Failed }

    /// <summary>Standalone Part 2 boundary. Fixed scenario replaces loading; no medical or energy simulation.</summary>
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
        public float maximumLandingImpact = 2f;
        public float crashImpact = 5f;
        public float maximumHeight = 150f;
        public FlightState State { get; private set; }
        public string Outcome { get; private set; } = "Ready at hospital";
        public float Elapsed { get; private set; }
        public float LandingProgress { get; private set; }
        public bool DestinationContact { get; private set; }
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

        private void Awake() { ResetFlight(); }

        public void ResetFlight()
        {
            controller.Running=false;
            var body=GetComponent<Rigidbody>();
            if(!body.isKinematic) { body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero; }
            body.isKinematic=true;
            transform.SetPositionAndRotation(launch.position,launch.rotation);
            body.position=transform.position;body.rotation=transform.rotation;
            Physics.SyncTransforms();
            controller.ResetController();
            State=FlightState.Ready;Elapsed=0;LandingProgress=0;DestinationContact=false;
            Outcome="Ready at hospital";
        }

        public void BeginFlight()
        {
            if(State!=FlightState.Ready)return;
            controller.ResetController();Body.isKinematic=false;Body.WakeUp();controller.Running=true;
            State=FlightState.Flying;Elapsed=0;RunNumber++;Outcome="Fly to the destination";
        }

        private void Update()
        {
            if(State!=FlightState.Flying)return;
            Elapsed+=Time.deltaTime;
            if(Mathf.Abs(transform.position.x)>950 || Mathf.Abs(transform.position.z)>950)
                Fail("Outside the 2 km training area");
            else if(transform.position.y<heightfield.Sample(transform.position.x,transform.position.z)-5)
                Fail("Below the terrain collision surface");
            else if(HeightAboveGround>maximumHeight)
                Fail("Above the 150 m training ceiling");
            if(State!=FlightState.Flying)return;
            bool stable=DestinationContact && Distance<=landingRadius && Speed<=landingSpeed
                && Vector3.Angle(transform.up,Vector3.up)<=15f;
            LandingProgress=stable ? LandingProgress+Time.deltaTime : 0;
            if(LandingProgress>=landingHoldSeconds)
            {
                State=FlightState.Succeeded;Outcome="Safe arrival confirmed. Part 3 handover follows later.";
                controller.Running=false;controller.Command=Vector3.zero;controller.YawCommand=0;
            }
        }

        public void Fail(string reason)
        {
            if(State!=FlightState.Flying)return;
            State=FlightState.Failed;Outcome=reason;LandingProgress=0;
            controller.Running=false;controller.Command=Vector3.zero;controller.YawCommand=0;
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
            if(landingSupport && impact>maximumLandingImpact)Fail("Hard landing: use precision descent");
            else if(impact>crashImpact)Fail("Collision / crash");
            else
            {
                foreach(var contact in collision.contacts)
                    if(Vector3.Dot(contact.normal,Vector3.up)<0.45f && impact>1f) { Fail("Obstacle collision");break; }
            }
            if(pad)DestinationContact=true;
        }
        private void OnCollisionStay(Collision collision) { if(collision.collider==destinationSurface)DestinationContact=true; }
        private void OnCollisionExit(Collision collision) { if(collision.collider==destinationSurface)DestinationContact=false; }
    }
}
