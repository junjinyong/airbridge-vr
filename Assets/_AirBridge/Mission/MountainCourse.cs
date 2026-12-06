using System;
using UnityEngine;

namespace AirBridge.Mission
{
    [Serializable]
    internal sealed class MountainOrder
    {
        public RescueDispatch dispatch;
        public RescueRoute route;
        public RescueHandover handover;
        public string secondCargo;
        public MountainTransmission briefing, firstOrder, secondOrder, request, passHint, firstHint, approachHint,
            secondHint, firstReceipt, delivered;
    }

    [System.Serializable]
    internal sealed class MountainTransmission
    {
        public string clip, text;
    }

    /// <summary>Fixed exercises are spatial. The operator can circle, retreat, and choose either side of a hazard.</summary>
    public sealed class MountainCourse : MonoBehaviour
    {
        public FlightMission flight;
        public RescueScenario scenario;
        public TextAsset briefing;
        public Transform village, doorway;
        public float searchRadius = 108f;
        public Vector3[] corridor;
        public LineRenderer guidance;
        public ParticleSystem rain;
        public Material weatherSky;
        public MountainResident resident, firstResident;
        public Transform[] birds;
        public GameObject loadedParcel, collectedParcel;
        public GameObject firstParcel;
        public Transform firstDestination, firstDoorway, firstInterior;
        public Collider firstSurface;
        [Min(0.1f)] public float firstLandingRadius = 4.25f;
        public MountainRadio Radio { get; private set; }
        public int DeliveredCount { get; private set; }
        public bool HasFirstDelivery => firstParcel && firstDestination && firstSurface;
        public bool ReleasingKit { get; private set; }
        public MountainTelemetry Telemetry { get; } = new MountainTelemetry();
        public bool FlockWarningActive { get; private set; }
        public bool WireWarningActive { get; private set; }
        public Bounds FlockBounds { get; private set; }
        public Bounds WireBounds { get; private set; }
        public bool Searching { get; private set; }
        public bool Guiding => guidance.enabled;
        public float RainIntensity { get; private set; }
        public float Crosswind { get; private set; }
        public float GustLoad { get; private set; }
        private AirBridge.VR.FlightInput pilot;
        private Renderer[] parcelRenderers;
        private bool parcelHidden;
        private MountainLandingArea landingArea;
        public float VillageDistance => Vector2.Distance(Plan(flight.transform.position), Plan(village.position));
        public string Advisory { get; private set; }
        private Vector3[] birdHomes;
        private Transform[] port, starboard;
        private MountainGuidancePath route;
        private MountainResident activeReceiver;
        private bool atPickup;
        private float flockApproach;
        private Vector3 pickupStance;
        private Material originalSky, activeSky;
        private Light sun;
        private float daylight;
        private static readonly int Storm=Shader.PropertyToID("_Storm");
        private bool leftWithKit;
        private bool firstReturning, firstAtDoorway;
        private Vector3 firstPickupPosition;
        private Transform finalDestination;
        private Collider finalSurface;
        private float finalLandingRadius;
        private Vector3 firstMount, firstMountScale, releaseStart, releaseExit, releaseEnd;
        private Quaternion firstMountRotation;
        private float releaseElapsed;
        private Renderer[] firstParcelRenderers;
        private Collider[] wireVolumes;
        private float wireSampleAt, arcUntil;
        private AudioSource arcSpeaker;
        private LineRenderer arc;
        private bool arcPlayed;

        public static Vector2 Plan(Vector3 position) => new Vector2(position.x,position.z);

        internal void InitializeRadio(MountainOrder order)
        {
            Radio = gameObject.AddComponent<MountainRadio>();
            Radio.Initialize(this, order);
        }

        private void Awake()
        {
            if (weatherSky)
            {
                originalSky=RenderSettings.skybox;
                activeSky=new Material(weatherSky);
                RenderSettings.skybox=activeSky;
                foreach (var lamp in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (lamp.type==LightType.Directional) { sun=lamp; daylight=lamp.intensity; break; }
            }
            pilot = flight.GetComponentInChildren<AirBridge.VR.FlightInput>() ?? FindFirstObjectByType<AirBridge.VR.FlightInput>(FindObjectsInactive.Include);
            parcelRenderers = loadedParcel.GetComponentsInChildren<Renderer>(true);
            finalDestination = flight.destination;
            finalSurface = flight.destinationSurface;
            finalLandingRadius = flight.landingRadius;
            if (HasFirstDelivery)
            {
                firstMount = firstParcel.transform.localPosition;
                firstMountRotation = firstParcel.transform.localRotation;
                firstMountScale = firstParcel.transform.localScale;
                firstParcelRenderers = firstParcel.GetComponentsInChildren<Renderer>(true);
            }
            route = new MountainGuidancePath(corridor, guidance);
            landingArea = new MountainLandingArea(transform, guidance.sharedMaterial);
            var wires = GetComponentInChildren<PowerLineHazard>();
            if (!wires) wires = FindFirstObjectByType<PowerLineHazard>();
            if (wires)
            {
                wireVolumes = wires.GetComponentsInChildren<Collider>();
                if (wireVolumes.Length > 0)
                {
                    Bounds limits = wireVolumes[0].bounds;
                    for (int i = 1; i < wireVolumes.Length; i++) limits.Encapsulate(wireVolumes[i].bounds);
                    limits.Expand(3f);
                    WireBounds = limits;
                }
            }
            birdHomes = new Vector3[birds.Length];
            port = new Transform[birds.Length];
            starboard = new Transform[birds.Length];
            for (int i = 0; i < birds.Length; i++)
            {
                birdHomes[i] = birds[i].position;
                port[i] = birds[i].Find("Left wing");
                starboard[i] = birds[i].Find("Right wing");
            }
        }

        private void LateUpdate()
        {
            if (flight.State is FlightState.Flying or FlightState.ParkedForDelivery)
                landingArea.Show(flight);
            else
                landingArea.Hide();
            bool firstPersonFlight = scenario.Phase == RescuePhase.Flying && !pilot.cameraView.IsThirdPerson;
            SetParcelHidden(firstPersonFlight);
            if (firstParcelRenderers != null)
                foreach (var part in firstParcelRenderers)
                    part.forceRenderingOff = firstPersonFlight && flight.State != FlightState.ParkedForDelivery && DeliveredCount == 0;
        }

        private void SetParcelHidden(bool hidden)
        {
            if (hidden == parcelHidden) return;
            parcelHidden = hidden;
            foreach (var part in parcelRenderers)
                if (part) part.forceRenderingOff = hidden; // The aircraft may unload before the course.
        }

        private void OnDisable()
        {
            SetParcelHidden(false);
            landingArea?.Hide();
        }

        public void ResetCourse()
        {
            loadedParcel.SetActive(false);
            ResetSortie();
            if (firstParcel) firstParcel.SetActive(false);
        }

        public void ResetSortie()
        {
            Radio?.Clear();
            Telemetry.Reset(flight.launch.position);
            FlockWarningActive = WireWarningActive = false;
            wireSampleAt = 0f;
            arcPlayed = false;
            DeliveredCount = 0;
            ReleasingKit = false;
            if (HasFirstDelivery)
            {
                firstParcel.transform.SetParent(flight.transform, false);
                firstParcel.transform.SetLocalPositionAndRotation(firstMount, firstMountRotation);
                firstParcel.transform.localScale = firstMountScale;
            }
            SelectDepartureTarget();
            activeReceiver = null;
            atPickup = leftWithKit = Searching = false;
            firstReturning = firstAtDoorway = false;
            route.Draw(flight.launch.position);
            flockApproach = GustLoad = Crosswind = RainIntensity = 0;
            guidance.enabled = false;
            RestoreWeather();
            collectedParcel.SetActive(false);
            resident.ResetPose();
            if (firstResident) firstResident.gameObject.SetActive(false);
            rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            UpdateFlock(0,false);
            Advisory = null;
        }

        public void SelectDepartureTarget()
        {
            flight.landingRadius = HasFirstDelivery ? firstLandingRadius : finalLandingRadius;
            flight.Target(HasFirstDelivery ? firstDestination : finalDestination,
                HasFirstDelivery ? firstSurface : finalSurface, HasFirstDelivery);
        }

        public void ShowLoadedKits(int count)
        {
            if (HasFirstDelivery) firstParcel.SetActive(count > 0);
            loadedParcel.SetActive(count >= (HasFirstDelivery ? 2 : 1));
        }

        public bool BeginFirstRelease()
        {
            if (!HasFirstDelivery || DeliveredCount != 0 || ReleasingKit || flight.State != FlightState.ParkedForDelivery)
                return false;
            var parcel = firstParcel.transform;
            releaseStart = parcel.position;
            var hull = aircraftHull.bounds;
            Vector3 building = firstDoorway ? firstDoorway.position : firstResident ? firstResident.waitingPosition : firstDestination.position;
            Vector3 towardBuilding = Vector3.ProjectOnPlane(building - hull.center, Vector3.up).normalized;
            if (towardBuilding == Vector3.zero) towardBuilding = Vector3.forward;
            float hullClearance = Mathf.Abs(towardBuilding.x) * hull.extents.x + Mathf.Abs(towardBuilding.z) * hull.extents.z;
            releaseEnd = hull.center + towardBuilding * Mathf.Max(1.65f, hullClearance + .65f);
            releaseEnd.y = firstSurface.Raycast(new Ray(releaseEnd + Vector3.up * 3f, Vector3.down), out var hit, 8f)
                ? hit.point.y + .085f : flight.heightfield.Sample(releaseEnd.x, releaseEnd.z) + .085f;
            releaseExit = releaseEnd;
            releaseExit.y = Mathf.Max(releaseStart.y, hull.max.y, loadedParcel.transform.position.y, releaseEnd.y) + .22f;
            parcel.SetParent(transform, true);
            releaseElapsed = 0f;
            ReleasingKit = true;
            Radio?.Stop();
            if (firstResident)
            {
                float walk = Mathf.Min(4.2f,Mathf.Max(.6f,Vector2.Distance(Plan(building),Plan(releaseEnd))-.3f));
                Vector3 waiting = releaseEnd + towardBuilding * walk;
                waiting.y = flight.heightfield.Sample(waiting.x,waiting.z);
                firstResident.ResetPose(waiting,Quaternion.LookRotation(-towardBuilding));
                Vector3 subject = (releaseStart + releaseEnd) * .5f + Vector3.up * .42f;
                scenario.BeginFirstWitness(FindWitnessEye(subject,new Vector3(4.2f,0,-3.6f),1.64f,firstDestination),subject);
            }
            return true;
        }

        private void AdvanceFirstRelease()
        {
            releaseElapsed += Time.deltaTime;
            Vector3 aboveRail = new Vector3(releaseStart.x, releaseExit.y, releaseStart.z);
            float lift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(releaseElapsed / .20f));
            float slide = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.20f, .65f, releaseElapsed));
            float lower = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.65f, 1.1f, releaseElapsed));
            Vector3 cleared = Vector3.Lerp(releaseStart, aboveRail, lift);
            firstParcel.transform.position = Vector3.Lerp(Vector3.Lerp(cleared, releaseExit, slide), releaseEnd, lower);
            if (releaseElapsed < 1.1f) return;
            ReleasingKit = false;
            if (firstResident) BeginPickup(firstResident, releaseEnd);
            else
            {
                Radio?.ConfirmFirstReceipt();
                FinishFirstRelease();
            }
        }

        private void FinishFirstRelease()
        {
            DeliveredCount = 1;
            flight.landingRadius = finalLandingRadius;
            flight.ContinueSortie(finalDestination, finalSurface);
            scenario.ConfirmFirstRelease();
        }

        private void RestoreWeather()
        {
            SetStormLight(0);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .00155f;
            RenderSettings.fogColor = new Color(.63f,.73f,.76f);
        }

        private void SetStormLight(float intensity)
        {
            if (activeSky) activeSky.SetFloat(Storm,intensity);
            if (sun) sun.intensity=daylight*Mathf.Lerp(1,.58f,intensity);
        }

        private void OnDestroy()
        {
            landingArea?.DestroyMesh();
            if (!activeSky) return;
            if (RenderSettings.skybox==activeSky) RenderSettings.skybox=originalSky;
            if (sun) sun.intensity=daylight;
            Destroy(activeSky);
        }

        private void Update()
        {
            if (arc && arc.enabled && Time.time >= arcUntil) arc.enabled = false;
            if (flight.State == FlightState.Failed && (ReleasingKit || scenario.Phase == RescuePhase.WitnessFirstCollection))
            {
                ReleasingKit = false;
                activeReceiver = null;
                firstReturning = false;
                scenario.EndFirstWitness();
            }
            if (ReleasingKit) AdvanceFirstRelease();
            if (firstReturning) AdvanceFirstReturn();
            if (activeReceiver) { AdvanceCollection(); return; }
            if (flight.State == FlightState.ParkedForDelivery || flight.State == FlightState.Flying)
                Telemetry.Sample(flight, Time.deltaTime);
            if (flight.State == FlightState.Failed && !arcPlayed && flight.Outcome.StartsWith("Power line")) PlayArc();
            if (flight.State == FlightState.Failed && Radio && Radio.Caption != null) Radio.Stop();
            if (flight.State != FlightState.Flying)
            {
                FlockWarningActive = WireWarningActive = false;
                guidance.enabled = false;
                if (rain.isEmitting) rain.Stop();
                return;
            }
            Vector3 pos = flight.transform.position;
            if (!Searching && VillageDistance <= searchRadius) Searching = true;
            guidance.enabled = !Searching;
            if (!Searching) route.Draw(pos);
            else guidance.positionCount = 0;
            float z = pos.z;
            RainIntensity = Band(z, -232, -199, -118, -82);
            SetStormLight(RainIntensity);
            Crosswind = Band(z, -116, -91, -34, -4) * (4.9f + 1.35f * Mathf.Sin(flight.Elapsed * 1.35f));
            float villageMist = Searching ? .006f : .00155f;
            float cloud = Band(z,-217,-155,107,154) * Mathf.InverseLerp(37f,69f,flight.HeightAboveGround);
            RenderSettings.fogDensity = Mathf.Lerp(villageMist,.021f,Mathf.Max(RainIntensity,cloud*.82f));
            RenderSettings.fogColor = Color.Lerp(new Color(.63f,.73f,.76f),new Color(.52f,.6f,.65f),RainIntensity);
            rain.transform.position = pos + Vector3.up * 9;
            var emission = rain.emission;
            emission.rateOverTime = RainIntensity * 290;
            if (RainIntensity > .02f && !rain.isPlaying) rain.Play();
            if (RainIntensity <= .02f && rain.isEmitting) rain.Stop();
            Advisory = Searching ? "VISUAL SEARCH" : z < -230 ? "DEPARTURE" :
                RainIntensity > .12f ? "RAIN  /  LOW VISIBILITY" : Crosswind > .2f ? "CROSSWIND  FROM WEST" :
                z < 127 ? "EN ROUTE" : "VILLAGE AHEAD";
            float wireWarningRange = WireWarningActive ? 53f : 43f;
            WireWarningActive = wireVolumes != null && wireVolumes.Length > 0 &&
                WireBounds.SqrDistance(pos) < wireWarningRange * wireWarningRange;
            if (wireVolumes != null && wireVolumes.Length > 0 && Time.time >= wireSampleAt)
            {
                wireSampleAt=Time.time+.10f;
                CheckWires(pos);
            }
        }

        private static float Band(float z, float a, float b, float c, float d) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,z)) * (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(c,d,z)));

        private void FixedUpdate()
        {
            if (flight.State != FlightState.Flying) return;
            // A crosswind rolls an uncompensated airframe and costs lift. Level the tracked view independently.
            Vector3 commanded = Quaternion.Euler(0,flight.transform.eulerAngles.y,0) * flight.controller.Command;
            bool braced = pilot && pilot.Braking;
            float exposure = Mathf.InverseLerp(1.2f, 4.4f, Crosswind);
            float counter = braced ? 1 : Mathf.Clamp01(-commanded.x * 5f);
            float target = exposure * (1 - counter);
            GustLoad = Mathf.MoveTowards(GustLoad, target, Time.fixedDeltaTime * (target < GustLoad ? 1.65f : .52f));
            float pulse = Mathf.Sin(flight.Elapsed * 3.3f);
            flight.Body.AddForce(Vector3.right * (Crosswind * Mathf.Lerp(.71f,.13f,counter)) +
                Vector3.down * (GustLoad * (2.7f + .8f * pulse)), ForceMode.Acceleration);
            flight.Body.AddRelativeTorque(new Vector3(.38f * pulse, 0, -.63f + .75f * pulse) * GustLoad,
                ForceMode.Acceleration);
            UpdateFlock(flight.Elapsed,true);
        }

        private void UpdateFlock(float elapsed,bool testContact)
        {
            if (testContact)
            {
                float inbound = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-49,15,flight.transform.position.z));
                flockApproach = Mathf.MoveTowards(flockApproach,inbound,Time.fixedDeltaTime*.42f);
            }
            float nearest = float.MaxValue;
            Bounds limits = default;
            for (int i=0;i<birds.Length;i++)
            {
                float t = elapsed*.57f+i*.37f;
                Vector3 offset = new Vector3(13f - flockApproach * 23f + Mathf.Sin(t) * 2.1f, Mathf.Sin(t*2+i)*.7f, Mathf.Cos(t)*2);
                var bird = birds[i];
                bird.position = birdHomes[i]+offset;
                bird.rotation = Quaternion.LookRotation(new Vector3(-1f, 0, .22f * Mathf.Sin(t)));
                float flap = Mathf.Sin(elapsed*7.8f+i)*25;
                port[i].localRotation = Quaternion.Euler(0,0,-flap);
                starboard[i].localRotation = Quaternion.Euler(0,0,flap);
                if (i == 0) limits = new Bounds(bird.position, Vector3.zero);
                else limits.Encapsulate(bird.position);
                if (!testContact) continue;
                float gap = (aircraftHull.ClosestPoint(bird.position) - bird.position).sqrMagnitude;
                nearest = Mathf.Min(nearest,gap);
            }
            limits.Expand(3f);
            FlockBounds = limits;
            if (!testContact) return;
            float warningRange = FlockWarningActive ? 48f : 38f;
            FlockWarningActive = nearest < warningRange * warningRange;
            if (nearest < 3.4f * 3.4f)
                flight.Body.AddRelativeTorque(new Vector3(.7f, 0f, Mathf.Sin(elapsed*36f)*2f), ForceMode.Acceleration);
            if (nearest < 1.15f * 1.15f) flight.Fail("Bird strike. Take a wider line around the flock.");
        }

        private void CheckWires(Vector3 position)
        {
            if (position.z < 42f || position.z > 98f) return;
            Vector3 nearest = ClosestWire(position);
            if ((nearest-position).sqrMagnitude < 2.25f * 2.25f)
                flight.Fail("Power line proximity. Arc fault; fly wider around the wires.");
        }

        private Vector3 ClosestWire(Vector3 position)
        {
            if (wireVolumes == null) return position;
            float nearest = float.MaxValue;
            Vector3 point = position;
            foreach (var volume in wireVolumes)
            {
                Vector3 candidate = volume.ClosestPoint(position);
                float gap = (candidate-position).sqrMagnitude;
                if (gap < nearest) { nearest = gap; point = candidate; }
            }
            return point;
        }

        private void PlayArc()
        {
            arcPlayed = true;
            if (!arc)
            {
                var spark = new GameObject("Power line arc", typeof(LineRenderer), typeof(AudioSource));
                spark.transform.SetParent(transform,false);
                arc = spark.GetComponent<LineRenderer>();
                arc.sharedMaterial = guidance.sharedMaterial;
                arc.startWidth = .035f;
                arc.endWidth = .014f;
                arc.startColor = new Color(.57f,.8f,1f,1f);
                arc.endColor = Color.white;
                arc.positionCount = 5;
                arcSpeaker = spark.GetComponent<AudioSource>();
                var samples = new float[4410];
                var noise = new System.Random(119);
                for (int i=0;i<samples.Length;i++)
                    samples[i] = (float)(noise.NextDouble()*2-1)*.45f*Mathf.Exp(-i/1250f);
                arcSpeaker.clip = AudioClip.Create("Arc crack",samples.Length,1,22050,false);
                arcSpeaker.clip.SetData(samples,0);
            }
            Vector3 start = flight.transform.position;
            Vector3 strike = Vector3.ClampMagnitude(ClosestWire(start)-start,2.3f);
            if (strike.sqrMagnitude < .03f) strike = flight.transform.right * 1.25f;
            for (int i=0;i<5;i++)
                arc.SetPosition(i,start + strike*(i/4f) + Vector3.up*(i%2==0 ? 0f : .24f));
            arc.enabled = true;
            arcUntil = Time.time+.19f;
            arcSpeaker.Play();
        }

        public Collider aircraftHull;
        public void BeginCollection()
        {
            guidance.enabled = false;
            BeginPickup(resident, loadedParcel.transform.position);
            RestoreWeather();
        }

        internal Vector3 FindWitnessEye(Vector3 subject, Vector3 offset, float eyeHeight, Transform yard)
        {
            const int angles = 12;
            for (int i = 0; i < angles; i++)
            {
                int turn = i % 2 == 0 ? -i / 2 : (i + 1) / 2;
                Vector3 ground = subject + Quaternion.Euler(0,turn * 30f,0) * offset;
                ground.y = flight.heightfield.Sample(ground.x,ground.z) + .05f;
                Vector3 eye = ground + Vector3.up * eyeHeight;
                if (Physics.CheckCapsule(ground + Vector3.up*.32f,eye,.24f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    continue;
                Vector3 sight = subject - eye;
                if (!Physics.Raycast(eye,sight.normalized,Mathf.Max(0f,sight.magnitude-.30f),
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    return eye;
            }
            return yard.position + Vector3.up * eyeHeight;
        }

        private void BeginPickup(MountainResident receiver, Vector3 parcel)
        {
            activeReceiver = receiver;
            atPickup = leftWithKit = false;
            Vector3 back = Vector3.ProjectOnPlane(receiver.transform.position - parcel, Vector3.up);
            float standOff = receiver == firstResident ? .44f : .51f;
            pickupStance = parcel + (back.sqrMagnitude > .0001f ? back.normalized : -receiver.Facing) * standOff;
            receiver.BeginWalking();
        }

        private void AdvanceCollection()
        {
            var receiver = activeReceiver;
            bool first = receiver == firstResident;
            if (!leftWithKit)
            {
                if (!atPickup) atPickup = receiver.WalkTo(pickupStance, .025f, flight.heightfield);
                Transform parcel = first ? firstParcel.transform : loadedParcel.transform;
                if (!atPickup || !receiver.ReachFor(parcel.position + Vector3.up * .075f, first ? .77f : .50f)) return;
                if (first)
                {
                    parcel.SetParent(receiver.hand, true);
                    Radio?.ConfirmFirstReceipt();
                    firstPickupPosition = firstResident.transform.position;
                    firstReturning = true;
                    activeReceiver = null;
                    return;
                }
                collectedParcel.transform.SetPositionAndRotation(parcel.position, parcel.rotation);
                loadedParcel.SetActive(false);
                collectedParcel.SetActive(true);
                leftWithKit = true;
                return;
            }
            if (!receiver.WalkTo(doorway.position, .16f, flight.heightfield)) return;
            activeReceiver = null;
            receiver.gameObject.SetActive(false);
            DeliveredCount = HasFirstDelivery ? 2 : 1;
            scenario.ConfirmCollection();
        }

        private void AdvanceFirstReturn()
        {
            Vector3 door = firstDoorway ? firstDoorway.position : firstResident.waitingPosition;
            Vector3 target = firstAtDoorway && firstInterior ? firstInterior.position : door;
            bool arrived = firstResident.WalkTo(target, .10f, flight.heightfield);
            bool inside = arrived && (firstAtDoorway || !firstInterior);
            if (arrived) firstAtDoorway = true;
            if (DeliveredCount == 0 && (inside || Vector2.Distance(Plan(firstResident.transform.position), Plan(firstPickupPosition)) >= 1.55f))
                FinishFirstRelease();
            if (!inside) return;
            firstReturning = false;
            if (firstInterior) firstResident.gameObject.SetActive(false);
        }
    }
}
