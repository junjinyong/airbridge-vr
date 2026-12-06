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
        public MountainResident resident;
        public Transform[] birds;
        public GameObject loadedParcel, collectedParcel;
        public bool Searching { get; private set; }
        public bool Guiding => guidance.enabled;
        public float RainIntensity { get; private set; }
        public float Crosswind { get; private set; }
        public float GustLoad { get; private set; }
        private AirBridge.VR.FlightInput pilot;
        private Renderer[] parcelRenderers;
        private bool parcelHidden;
        public float VillageDistance => Vector2.Distance(Plan(flight.transform.position), Plan(village.position));
        public string Advisory { get; private set; }
        private Vector3[] birdHomes;
        private Transform[] port, starboard;
        private MountainGuidancePath route;
        private bool collecting;
        private bool atPickup;
        private float flockApproach;
        private Vector3 pickupStance;
        private Material originalSky, activeSky;
        private Light sun;
        private float daylight;
        private static readonly int Storm=Shader.PropertyToID("_Storm");
        private bool leftWithKit;

        public static Vector2 Plan(Vector3 position) => new Vector2(position.x,position.z);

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
            route = new MountainGuidancePath(corridor, guidance);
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
            SetParcelHidden(scenario.Phase == RescuePhase.Flying && !pilot.cameraView.IsThirdPerson);
        }

        private void SetParcelHidden(bool hidden)
        {
            if (hidden == parcelHidden) return;
            parcelHidden = hidden;
            foreach (var part in parcelRenderers)
                if (part) part.forceRenderingOff = hidden; // The aircraft may unload before the course.
        }

        private void OnDisable() => SetParcelHidden(false);

        public void ResetCourse()
        {
            loadedParcel.SetActive(false);
            ResetSortie();
        }

        public void ResetSortie()
        {
            collecting = atPickup = leftWithKit = Searching = false;
            route.Draw(flight.launch.position);
            flockApproach = GustLoad = Crosswind = RainIntensity = 0;
            guidance.enabled = false;
            RestoreWeather();
            collectedParcel.SetActive(false);
            resident.ResetPose();
            rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            UpdateFlock(0,false);
            Advisory = null;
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
            if (!activeSky) return;
            if (RenderSettings.skybox==activeSky) RenderSettings.skybox=originalSky;
            if (sun) sun.intensity=daylight;
            Destroy(activeSky);
        }

        private void Update()
        {
            if (collecting) { AdvanceCollection(); return; }
            if (flight.State != FlightState.Flying)
            {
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
            RenderSettings.fogDensity = Mathf.Lerp(.00155f,.021f,RainIntensity);
            RenderSettings.fogColor = Color.Lerp(new Color(.63f,.73f,.76f),new Color(.52f,.6f,.65f),RainIntensity);
            rain.transform.position = pos + Vector3.up * 9;
            var emission = rain.emission;
            emission.rateOverTime = RainIntensity * 290;
            if (RainIntensity > .02f && !rain.isPlaying) rain.Play();
            if (RainIntensity <= .02f && rain.isEmitting) rain.Stop();
            Advisory = Searching ? "VISUAL SEARCH" : z < -230 ? "DEPARTURE" :
                RainIntensity > .12f ? "RAIN  /  LOW VISIBILITY" : Crosswind > .2f ? "CROSSWIND  FROM WEST" :
                z < 48 ? "FLOCK CROSSING" : z < 127 ? "POWER LINES" : "VILLAGE AHEAD";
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
                // A moving bird has a small body. Use the aircraft hull, not a trigger over the whole flock.
                if (testContact && (aircraftHull.ClosestPoint(bird.position)-bird.position).sqrMagnitude < .45f*.45f)
                    flight.Fail("Bird strike. Take a wider line around the flock.");
            }
        }

        public Collider aircraftHull;
        public void BeginCollection()
        {
            guidance.enabled = false;
            collecting = true;
            Vector3 parcel = loadedParcel.transform.position;
            Vector3 back = Vector3.ProjectOnPlane(resident.transform.position - parcel, Vector3.up);
            pickupStance = parcel + (back.sqrMagnitude > .0001f ? back.normalized : -resident.Facing) * .51f;
            resident.BeginWalking();
            RestoreWeather();
        }

        private void AdvanceCollection()
        {
            if (!leftWithKit)
            {
                if (!atPickup) atPickup = resident.WalkTo(pickupStance, .025f, flight.heightfield);
                if (!atPickup || !resident.ReachFor(loadedParcel.transform.position + Vector3.up * .075f)) return;
                collectedParcel.transform.SetPositionAndRotation(loadedParcel.transform.position, loadedParcel.transform.rotation);
                loadedParcel.SetActive(false);
                collectedParcel.SetActive(true);
                leftWithKit = true;
                return;
            }
            if (!resident.WalkTo(doorway.position, .16f, flight.heightfield)) return;
            resident.gameObject.SetActive(false);
            collecting = false;
            scenario.ConfirmCollection();
        }
    }
}
