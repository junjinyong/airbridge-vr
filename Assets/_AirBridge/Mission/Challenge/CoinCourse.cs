using System.Collections.Generic;
using UnityEngine;

namespace AirBridge.Mission
{
    internal sealed class CoinCourse : CoinField
    {
        private readonly int[] stations = new int[5];
        internal int Station { get; private set; }
        // Hover between two coins. A respawn on a coin would collect it even with neutral controls.
        internal Vector3 Spawn => (Positions[stations[Station]]+Positions[stations[Station]+1])*.5f;
        internal Quaternion Bearing
        {
            get
            {
                Vector3 direction = Positions[stations[Station]+2]-Spawn;
                direction.y = 0;
                return Quaternion.LookRotation(direction);
            }
        }

        internal CoinCourse(Transform parent, MountainCourse world, Transform target, ChallengeEffects effects)
            : base(parent,effects,ChallengeScore.CoinCount,"Coin trail")
        {
            var launch = world.flight.launch.position;
            var points = new List<Vector3> { launch + Vector3.up*3, launch + new Vector3(1,8,10),
                launch + new Vector3(7,16,28) };
            // Join the road before the first ridge. The delivery line itself starts east of the pad.
            for (int i=2; i<world.corridor.Length; i++) points.Add(world.corridor[i]);
            Vector3 end = target.position;
            points.Add(end + new Vector3(4,16,-35));
            points.Add(end + new Vector3(1,10,-14));
            points.Add(end + Vector3.up*4);
            var path = new MountainGuidancePath(points.ToArray());
            for (int i=0; i<Positions.Length; i++)
                Positions[i] = path.PointAt(path.Length*i/(Positions.Length-1));

            // Virtual cross-sections across the whole valley. A detour never locks out a recovery.
            float[] z = {launch.z,-165,24,117,177};
            for (int i=1; i<stations.Length; i++)
                stations[i] = System.Array.FindIndex(Positions, p=>p.z>=z[i]);
        }

        internal void Reset(bool visible, Vector3 pad)
        {
            Station=0;
            ResetPool(visible,pad);
        }

        internal void Sample(Vector3 aircraft, float time, bool collect)
        {
            // Save only a cleared section. Leave a short buffer so a crash at the boundary
            // cannot advance the spawn. Skip collecting along a respawn teleport.
            if (collect)
                while (Station+1<stations.Length && aircraft.z > Positions[stations[Station+1]].z+3)
                    Station++;
            SampleCoins(aircraft,time,collect);
        }
    }
}
