using UnityEngine;

namespace AirBridge.Mission
{
    public enum MountainMapFix { Precise, Estimated, Unavailable }

    /// <summary>Repeatable training instruments. The sky directions and radio losses are simulated.</summary>
    public sealed class MountainTelemetry
    {
        private static readonly Vector3[] Sky = MakeSkyDirections();
        private float nextSample, nextMap;
        private Vector3 lastAircraftPosition;
        public int Satellites { get; private set; }
        public float Strength { get; private set; }
        public float Battery { get; private set; }
        public float MapSampleTime { get; private set; }
        public MountainMapFix MapFix { get; private set; }
        public Vector3 MapPosition { get; private set; }
        public float MapHeading { get; private set; }
        public bool LinkWeak => Strength < -84f;
        public float EstimateRadius => Mathf.Clamp(19f + (5 - Satellites) * 7f, 19f, 45f);

        public void Reset(Vector3 launch)
        {
            lastAircraftPosition = MapPosition = launch;
            nextSample = nextMap = MapSampleTime = 0f;
            Battery = 1f;
            Satellites = Sky.Length;
            Strength = -48f;
            MapFix = MountainMapFix.Precise;
        }

        public void Sample(FlightMission flight, float delta)
        {
            Vector3 position = flight.transform.position;
            float climbing = Mathf.Max(0f, position.y - lastAircraftPosition.y);
            Battery = Mathf.Clamp01(Battery - delta * .00265f - climbing * .0010f);
            lastAircraftPosition = position;
            float elapsed = flight.Elapsed;
            if (elapsed < nextSample) return;
            nextSample = elapsed + .5f;

            Vector3 probe = position + Vector3.up * .56f;
            int visible = 0;
            foreach (var direction in Sky)
                if (!Physics.Raycast(probe, direction, 1600f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) visible++;
            Satellites = visible;

            Vector3 toStation = flight.launch.position + Vector3.up * 9f - probe;
            float distance = Mathf.Max(10f, toStation.magnitude);
            bool screened = Physics.Raycast(probe, toStation.normalized, Mathf.Max(0f, toStation.magnitude - 1f),
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float sample = -41f - 20f * Mathf.Log10(distance / 10f) - (screened ? 23f : 0f);
            Strength = Mathf.Lerp(Strength, sample, .55f);

            MapFix = Satellites <= 2 || Strength < -99f ? MountainMapFix.Unavailable :
                Satellites < 6 ? MountainMapFix.Estimated : MountainMapFix.Precise;
            if (elapsed < nextMap || MapFix != MountainMapFix.Precise) return;
            MapPosition = position;
            MapHeading = flight.transform.eulerAngles.y;
            MapSampleTime = elapsed;
            nextMap = elapsed + (LinkWeak ? 2f : .5f);
        }

        private static Vector3[] MakeSkyDirections()
        {
            var directions = new Vector3[12];
            for (int i = 0; i < directions.Length; i++)
            {
                float azimuth = i * 2.399963f;
                float elevation = (11f + i * 5.5f) * Mathf.Deg2Rad;
                directions[i] = new Vector3(Mathf.Cos(azimuth) * Mathf.Cos(elevation), Mathf.Sin(elevation),
                    Mathf.Sin(azimuth) * Mathf.Cos(elevation));
            }
            return directions;
        }
    }
}
