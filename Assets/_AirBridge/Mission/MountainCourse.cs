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
        public string secondCargo, firstSupplyCorrection;
        public MountainSupplyPurpose[] supplyPurposes;
        public MountainTransmission briefing, firstOrder, secondOrder, request, passHint, firstHint, approachHint,
            secondHint, firstReceipt, delivered, valleyClearance;
    }

    [Serializable]
    internal sealed class MountainSupplyPurpose
    {
        public string id, text;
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
        public Vector3 valleyCheckpoint;
        public GameObject valleyMarker;
        public GameObject wireBypassMarker;
        public const float ValleyHalfWidth = 12f;
        public const float ValleyHalfHeight = 5.5f;
        private const float ValleySideTolerance = 2f;
        private const float ValleyHeightTolerance = 1f;
        private const float FlockStrikeHorizontal = 16f;
        private const float FlockStrikeVertical = 6f;
        private const float FlockSafeHeightAboveValleyGround = 19.5f;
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
        [SerializeField, Min(0f)] private float blanketKitMass = .36f;
        [SerializeField, Min(0f)] private float medicineKitMass = .14f;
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
        public bool ValleyCleared { get; private set; }
        public bool ReturningToValley { get; private set; }
        public bool ApproachingValley { get; private set; }
        private Vector3 previousValleyPosition;
        private float telemetryElapsed;
        private bool valleyAnnounced;
        public bool Guiding => guidance.enabled;
        public float RainIntensity { get; private set; }
        public float Crosswind { get; private set; }
        public float GustLoad { get; private set; }
        private AirBridge.VR.FlightInput pilot;
        private Renderer[] parcelRenderers;
        private bool parcelHidden;
        private MountainLandingArea landingArea;
        private TrainingMarkers trainingMarkers;
        public float VillageDistance => Vector2.Distance(Plan(flight.transform.position), Plan(village.position));
        public enum FlightAdvisory { None, Departure, Rain, Crosswind, EnRoute, Village, Search }
        public FlightAdvisory AdvisoryKind { get; private set; }
        public string Advisory => AdvisoryKind switch
        {
            FlightAdvisory.Departure => "DEPARTURE",
            FlightAdvisory.Rain => "RAIN  |  LOW VISIBILITY",
            FlightAdvisory.Crosswind => "CROSSWIND  FROM WEST",
            FlightAdvisory.EnRoute => "EN ROUTE",
            FlightAdvisory.Village => "VILLAGE AHEAD",
            FlightAdvisory.Search => "VISUAL SEARCH",
            _ => null
        };
        private Vector3[] birdHomes;
        private Transform[] port, starboard;
        private Renderer[][] birdRenderers;
        public Bounds[] BirdFootprints { get; private set; }
        public Bounds[] WireFootprints { get; private set; }
        private MountainGuidancePath route;
        private MountainResident activeReceiver;
        private bool atPickup;
        private float flockApproach;
        private float flockSafeCeiling;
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
        private float aircraftMass;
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
            var woodland = new GameObject("Slope and ridge woodland");
            woodland.transform.SetParent(transform,false);
            woodland.AddComponent<AirBridge.Environment.Mountain.SolgaeWoodland>()
                .Populate(flight.heightfield, corridor, flight.launch.position, valleyCheckpoint.z,
                    wireBypassMarker ? wireBypassMarker.transform.position.z : float.PositiveInfinity);
            aircraftMass = flight.Body.mass;
            resident.Watch(flight.transform);
            flockSafeCeiling = flight.heightfield.Sample(valleyCheckpoint.x,valleyCheckpoint.z) + FlockSafeHeightAboveValleyGround;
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
            trainingMarkers = new TrainingMarkers(transform,guidance.sharedMaterial);
            var wires = GetComponentInChildren<PowerLineHazard>();
            if (!wires) wires = FindFirstObjectByType<PowerLineHazard>();
            if (wires)
            {
                wireVolumes = wires.GetComponentsInChildren<Collider>();
                var wireMeshes = wires.GetComponentsInChildren<MeshRenderer>();
                WireFootprints = Array.ConvertAll(wireMeshes, mesh => mesh.bounds);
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
            birdRenderers = new Renderer[birds.Length][];
            BirdFootprints = new Bounds[birds.Length];
            for (int i = 0; i < birds.Length; i++)
            {
                birdHomes[i] = birds[i].position;
                port[i] = birds[i].Find("Left wing");
                starboard[i] = birds[i].Find("Right wing");
                birdRenderers[i] = birds[i].GetComponentsInChildren<Renderer>();
            }
        }

        private void LateUpdate()
        {
            if (flight.Practicing) trainingMarkers.Paint(flight);
            else trainingMarkers.Hide();
            if (flight.State == FlightState.Flying && !flight.AwaitingDeparture && ValleyCleared && !flight.Practicing && !flight.InChallenge)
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
            trainingMarkers?.Hide();
        }

        public void ResetCourse()
        {
            ShowLoadedKits(0);
            ResetSortie();
        }

        public void ResetSortie()
        {
            Radio?.Clear();
            Telemetry.Reset(flight.launch.position);
            telemetryElapsed = 0f;
            FlockWarningActive = WireWarningActive = false;
            ValleyCleared = !valleyMarker;
            flight.LandingCleared = ValleyCleared;
            ReturningToValley = ApproachingValley = valleyAnnounced = false;
            previousValleyPosition = flight.launch.position;
            if (valleyMarker) valleyMarker.SetActive(false);
            if (wireBypassMarker) wireBypassMarker.SetActive(false);
            wireSampleAt = 0f;
            arcPlayed = false;
            if (arc) arc.enabled = false;
            if (arcSpeaker) arcSpeaker.Stop();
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
            AdvisoryKind = FlightAdvisory.None;
        }

        public void SelectDepartureTarget()
        {
            flight.landingRadius = HasFirstDelivery ? firstLandingRadius : finalLandingRadius;
            flight.Target(HasFirstDelivery ? firstDestination : finalDestination,
                HasFirstDelivery ? firstSurface : finalSurface, HasFirstDelivery);
        }

        public void ShowLoadedKits(int count)
        {
            bool blanket = HasFirstDelivery && count > 0;
            bool medicine = count >= (HasFirstDelivery ? 2 : 1);
            if (firstParcel) firstParcel.SetActive(blanket);
            loadedParcel.SetActive(medicine);
            SetPayloadMass((blanket ? blanketKitMass : 0f) + (medicine ? medicineKitMass : 0f));
        }

        private void SetPayloadMass(float payload) => flight.controller.SetPayloadMass(aircraftMass, payload);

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
            SetPayloadMass(medicineKitMass);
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

        internal void ClearChallengeWeather()
        {
            GustLoad = Crosswind = RainIntensity = 0;
            arcPlayed = false;
            FlockWarningActive = WireWarningActive = false;
            rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            RestoreWeather();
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
            trainingMarkers?.DestroyMesh();
            if (!activeSky) return;
            if (RenderSettings.skybox==activeSky) RenderSettings.skybox=originalSky;
            if (sun) sun.intensity=daylight;
            Destroy(activeSky);
        }

        private void Update()
        {
            if (arc && arc.enabled && Time.time >= arcUntil) arc.enabled = false;
            if (flight.Practicing)
            {
                flight.Training.Sample();
                return;
            }
            if (flight.AwaitingLift) return;
            if (flight.State is (FlightState.Flying or FlightState.ParkedForDelivery or FlightState.Succeeded)
                && flight.Elapsed > telemetryElapsed)
            {
                Telemetry.Sample(flight, flight.Elapsed - telemetryElapsed);
                telemetryElapsed = flight.Elapsed;
            }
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
            if (flight.State == FlightState.Failed && !arcPlayed && flight.FailureCause == FlightFailureCause.PowerLine) PlayArc();
            if (flight.State == FlightState.Failed && Radio && Radio.Caption != null) Radio.Stop();
            if (flight.State != FlightState.Flying)
            {
                FlockWarningActive = WireWarningActive = false;
                guidance.enabled = false;
                if (valleyMarker) valleyMarker.SetActive(false);
                if (wireBypassMarker) wireBypassMarker.SetActive(false);
                if (rain.isEmitting) rain.Stop();
                return;
            }
            Vector3 pos = flight.transform.position;
            if (flight.InChallenge)
            {
                if (flight.Challenge.Phase == ChallengePhase.Run) SampleWeatherAndWires(pos,true);
                return;
            }
            UpdateValley(pos);
            if (!Searching && ValleyCleared && VillageDistance <= searchRadius) Searching = true;
            if (wireBypassMarker)
            {
                float remaining = wireBypassMarker.transform.position.z-pos.z;
                wireBypassMarker.SetActive(ValleyCleared && !Searching && remaining >= -7f && remaining <= 90f);
            }
            guidance.enabled = !Searching;
            if (ReturningToValley) route.DrawReturn(pos, valleyCheckpoint);
            else if (!Searching) route.Draw(pos);
            else guidance.positionCount = 0;
            SampleWeatherAndWires(pos,false);
        }

        private void SampleWeatherAndWires(Vector3 pos, bool arcade)
        {
            float z = pos.z;
            RainIntensity = Band(z, -232, -199, -118, -82);
            Crosswind = Band(z, -116, -91, -34, -4) * (4.9f + 1.35f * Mathf.Sin(flight.Elapsed * 1.35f));
            if (arcade)
            {
                RainIntensity *= .68f;
                Crosswind *= .78f;
            }
            SetStormLight(RainIntensity);
            float villageMist = Searching ? .006f : .00155f;
            float cloud = Band(z,-217,-155,107,154) * Mathf.InverseLerp(37f,69f,flight.HeightAboveGround);
            RenderSettings.fogDensity = Mathf.Lerp(villageMist,.021f,Mathf.Max(RainIntensity,cloud*(arcade ? .58f : .82f)));
            RenderSettings.fogColor = Color.Lerp(new Color(.63f,.73f,.76f),new Color(.52f,.6f,.65f),RainIntensity);
            rain.transform.position = pos + Vector3.up * 9;
            var emission = rain.emission;
            emission.rateOverTime = RainIntensity * 290;
            if (RainIntensity > .02f && !rain.isPlaying) rain.Play();
            if (RainIntensity <= .02f && rain.isEmitting) rain.Stop();
            AdvisoryKind = Searching ? FlightAdvisory.Search : z < -230 ? FlightAdvisory.Departure :
                RainIntensity > .12f ? FlightAdvisory.Rain : Crosswind > .2f ? FlightAdvisory.Crosswind :
                z < 127 ? FlightAdvisory.EnRoute : FlightAdvisory.Village;
            if (arcade && flight.Challenge.Recovering) return;
            if (wireVolumes != null && wireVolumes.Length > 0 && Time.time >= wireSampleAt)
            {
                wireSampleAt=Time.time+.10f;
                float distanceSquared = (ClosestWire(pos)-pos).sqrMagnitude;
                float warn = WireWarningActive ? 60f : 50f;
                WireWarningActive = distanceSquared < warn*warn;
                if (distanceSquared < 2.25f*2.25f)
                    flight.Fail(FlightFailureCause.PowerLine, "Power line proximity. Arc fault; pass right of the crossing.");
            }
        }

        private void UpdateValley(Vector3 position)
        {
            if (ValleyCleared || !valleyMarker) return;
            float plane = valleyCheckpoint.z;
            if (previousValleyPosition.z < plane && position.z >= plane)
            {
                float t = Mathf.InverseLerp(previousValleyPosition.z, position.z, plane);
                Vector3 cross = Vector3.Lerp(previousValleyPosition, position, t) - valleyCheckpoint;
                ValleyCleared = Mathf.Abs(cross.x) <= ValleyHalfWidth + ValleySideTolerance &&
                    Mathf.Abs(cross.y) <= ValleyHalfHeight + ValleyHeightTolerance;
                flight.LandingCleared = ValleyCleared;
            }
            previousValleyPosition = position;
            ReturningToValley = !ValleyCleared && position.z >= plane;
            ApproachingValley = !ValleyCleared && position.z >= plane-112f;
            valleyMarker.SetActive(ApproachingValley);
            if (ApproachingValley && !valleyAnnounced && Radio)
                valleyAnnounced = Radio.AnnounceValley();
        }

        private static float Band(float z, float a, float b, float c, float d) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,z)) * (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(c,d,z)));

        private void FixedUpdate()
        {
            if (flight.Practicing) { flight.Training.Stabilize(); return; }
            if (flight.AwaitingLift || flight.State != FlightState.Flying) return;
            if (flight.InChallenge && (flight.Challenge.Phase != ChallengePhase.Run || flight.Challenge.Recovering)) return;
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
                float approach = flight.transform.position.z-valleyCheckpoint.z;
                float inbound = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-98,-40,approach));
                // The flock comes across the road as the operator clears the first ridge.
                flockApproach = Mathf.MoveTowards(flockApproach,inbound,Time.fixedDeltaTime*.55f);
            }
            float nearest = float.MaxValue;
            float nearestStrike = float.MaxValue;
            // Keep the safe airspace over the valley independent of the guidance marker's height.
            bool abovePass = testContact && flight.transform.position.y > flockSafeCeiling;
            for (int i=0;i<birds.Length;i++)
            {
                float t = elapsed*.64f+i*.91f;
                float crossing = 42f*(1f-flockApproach);
                Vector3 offset = new Vector3(crossing+Mathf.Sin(t)*3.1f, Mathf.Sin(t*.9f+i)*1.8f, Mathf.Cos(t*.8f)*3.2f);
                var bird = birds[i];
                bird.position = birdHomes[i]+offset;
                bird.rotation = Quaternion.LookRotation(new Vector3(-1f, Mathf.Cos(t)*.06f, .25f * Mathf.Sin(t))) *
                    Quaternion.AngleAxis(Mathf.Sin(t*.62f)*11f, Vector3.forward);
                float stroke = Mathf.SmoothStep(.1f,1f,Mathf.InverseLerp(-.68f,.1f,Mathf.Sin(t*.46f+i)));
                float flap = Mathf.Sin(elapsed*(9.2f+i%4*.8f)+i*1.7f)*32f*stroke;
                port[i].localRotation = Quaternion.Euler(0,0,-flap);
                starboard[i].localRotation = Quaternion.Euler(0,0,flap);
                if (!testContact) continue;
                Vector3 gap = aircraftHull.ClosestPoint(bird.position) - bird.position;
                nearest = Mathf.Min(nearest,gap.sqrMagnitude);
                if (abovePass)
                {
                    float horizontal = gap.x * gap.x + gap.z * gap.z;
                    float distance = horizontal / (FlockStrikeHorizontal * FlockStrikeHorizontal) +
                        gap.y * gap.y / (FlockStrikeVertical * FlockStrikeVertical);
                    nearestStrike = Mathf.Min(nearestStrike,distance);
                }
            }
            if (!testContact) { UpdateFlockBounds(); return; }
            float warningRange = FlockWarningActive ? 59f : 48f;
            FlockWarningActive = nearest < warningRange * warningRange;
            if (FlockWarningActive) UpdateFlockBounds();
            if (nearestStrike <= 1f)
            {
                flight.Body.AddRelativeTorque(new Vector3(1.1f,.35f,-1.4f),ForceMode.VelocityChange);
                flight.Fail(FlightFailureCause.BirdStrike, "Bird strike. Cross below the flock.");
            }
            else if (nearestStrike < 1.25f * 1.25f)
                flight.Body.AddRelativeTorque(new Vector3(.7f, 0f, Mathf.Sin(elapsed*36f)*2f), ForceMode.Acceleration);
        }

        private void UpdateFlockBounds()
        {
            Bounds limits = default;
            for (int i = 0; i < birds.Length; i++)
            {
                var parts = birdRenderers[i];
                var footprint = parts[0].bounds;
                for (int part = 1; part < parts.Length; part++) footprint.Encapsulate(parts[part].bounds);
                BirdFootprints[i] = footprint;
                if (i == 0) limits = footprint;
                else limits.Encapsulate(footprint);
            }
            limits.Expand(3f);
            FlockBounds = limits;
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
                if (!atPickup || !receiver.ReachForCase(parcel, first ? .77f : .50f)) return;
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
                SetPayloadMass(0f);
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
