using UnityEngine;

namespace AirBridge.Mission
{
    // Fixed slots: three isolated targets, a short trail, and one pair straddling a gate.
    // Each group refreshes independently, even if a pilot leaves a trail half finished.
    internal sealed class PracticeCoins : CoinField
    {
        internal const int Trail=3, Pair=8;
        private readonly FreeFlightCourse gates;
        private readonly Vector3 pad;
        private readonly Vector3[] candidates = new Vector3[5];
        private const float TrailIdle = 60f, GateGrace = 8f, OutsideTime = 2.5f;
        private const float ProtectRadius = 22f, Margin = .12f, RefillDelay = 1.1f;
        private const int GateGroup = 4;
        private readonly float[] outsideSince = new float[5];
        private float detachedAt;
        private readonly float[] retry = new float[5];
        private readonly float[] appeared = new float[10];
        private System.Random random;
        private int linked;

        internal PracticeCoins(Transform parent,ChallengeEffects effects,FreeFlightCourse gates,Vector3 pad)
            : base(parent,effects,10,"Practice coins",float.PositiveInfinity)
        {
            this.gates=gates;
            this.pad=pad;
        }

        internal void Reset(bool visible,bool keepCount,System.Random rng)
        {
            ResetPool(visible,pad,keepCount);
            for (int i=0;i<Positions.Length;i++) Retire(i);
            if (!visible) return;
            System.Array.Fill(appeared,float.NegativeInfinity);
            random=rng;
            linked=-1;
            detachedAt=float.PositiveInfinity;
            System.Array.Clear(retry,0,retry.Length);
            System.Array.Fill(outsideSince,-1f);
            // The first gate demonstrates passing through the centre without obscuring its rim.
            for (int group=4;group>=0;group--) Refill(group,pad,Time.time,null,true);
        }

        private static bool InsideFrame(Vector3 delta,Quaternion rotation)
        {
            var local=Quaternion.Inverse(rotation)*delta;
            return Mathf.Abs(local.z)<3 && Mathf.Abs(local.x)<6.5f && Mathf.Abs(local.y)<4.5f;
        }

        internal bool AllowsFrame(Vector3 center,Quaternion rotation)
        {
            for (int i=0;i<Positions.Length;i++)
                if (Available(i) && InsideFrame(Positions[i]-center,rotation)) return false;
            return true;
        }

        private bool Safe(Vector3 point,Vector3 aircraft,int first,int end,bool initial)
        {
            if ((point-aircraft).sqrMagnitude<144 || (point-pad).sqrMagnitude<64) return false;
            for (int i=0;i<3;i++)
            {
                var gate=gates.Opening(i);
                if (InsideFrame(point-gate.position,gate.rotation)) return false;
            }
            for (int i=0;i<Positions.Length;i++)
            {
                if (i>=first && i<end)
                {
                    if (!initial && (point-Positions[i]).sqrMagnitude<36) return false;
                }
                else if (Available(i) && (point-Positions[i]).sqrMagnitude<49) return false;
            }
            return !Physics.CheckSphere(point,3,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        }

        private static int First(int group) => group==4 ? Pair : group;
        private static int End(int group) => group==4 ? 10 : group==3 ? Pair : group+1;

        private void Refill(int group,Vector3 aircraft,float now,Camera eye,bool initial=false,bool allowCenter=false)
        {
            int first=First(group), end=End(group);
            // Validate the whole replacement before touching any remaining coins.
            int start=initial ? 0 : random.Next(3);
            for (int attempt=0;attempt<(group==4 ? 3 : 48);attempt++)
            {
                int slot=(start+attempt)%3;
                if (group==4)
                {
                    if (!gates.Open(slot)) continue;
                    var gate=gates.Opening(slot);
                    candidates[0]=gate.position-gate.forward*7;
                    candidates[1]=gate.position+gate.forward*7;
                }
                else
                {
                    // Stay over the flat clearing. Trails slope gently and retain race spacing.
                    bool trail=group==3;
                    var center=pad+new Vector3(random.Next(-29,30),random.Next(9,19),random.Next(-34,30));
                    Vector3 step=Quaternion.Euler(random.Next(-9,10),random.Next(180),0)*Vector3.forward*5.69f;
                    for (int j=0;j<end-first;j++) candidates[j]=trail ? center+step*(j-2) : center;
                }
                bool clear=true;
                for (int j=0;j<end-first;j++)
                    if ((!initial && !allowCenter && InView(eye,candidates[j],-.22f)) ||
                        !Safe(candidates[j],aircraft,first,end,initial)) { clear=false; break; }
                if (!clear) continue;
                for (int i=first;i<end;i++)
                {
                    Place(i,candidates[i-first]);
                    if (!initial)
                    {
                        appeared[i]=now;
                        Grow(i,0);
                    }
                }
                if (group==GateGroup) { linked=slot; detachedAt=float.PositiveInfinity; }
                outsideSince[group]=-1;
                retry[group]=0;
                return;
            }
            retry[group]=now+.6f;
        }

        // The pilot may be looking across the aircraft's course. Protect both eye frusta
        // on device, and use the actual orbit/first-person projection on desktop.
        private static bool InView(Camera eye,Vector3 point,float margin)
        {
            if (!eye) return true;
            if (!eye.stereoEnabled) return Inside(eye.WorldToViewportPoint(point),margin);
            return Inside(eye.WorldToViewportPoint(point,Camera.MonoOrStereoscopicEye.Left),margin) ||
                   Inside(eye.WorldToViewportPoint(point,Camera.MonoOrStereoscopicEye.Right),margin);
        }

        private static bool Inside(Vector3 p,float margin) =>
            p.z>0 && p.x>=-margin && p.x<=1+margin && p.y>=-margin && p.y<=1+margin;

        internal void Sample(Vector3 aircraft,float now,Camera eye)
        {
            Vector3 travel=aircraft-Previous;
            for (int i=0;i<appeared.Length;i++)
                if (Available(i) && !float.IsNegativeInfinity(appeared[i]))
                {
                    float age=now-appeared[i];
                    Grow(i,Mathf.SmoothStep(0,1,age/.35f));
                    if (age>=.35f) appeared[i]=float.NegativeInfinity;
                }
            SampleCoins(aircraft,now,true);
            if (linked>=0 && !gates.Open(linked))
            {
                linked=-1;
                detachedAt=now;
            }
            for (int g=0;g<=GateGroup;g++)
            {
                int first=First(g),end=End(g),remaining=0;
                float latest=-1;
                for (int i=first;i<end;i++)
                {
                    if (Available(i)) remaining++;
                    else if (!float.IsPositiveInfinity(PickedAt(i))) latest=Mathf.Max(latest,PickedAt(i));
                }

                if (remaining==0)
                {
                    if (now>=retry[g] && (latest<0 || now-latest>=RefillDelay))
                        // A high, downward-looking camera can cover the entire clearing.
                        Refill(g,aircraft,now,eye,allowCenter:latest<0 || now-latest>=5f);
                    continue;
                }

                // Singles, untouched trails and pairs with a live gate have no expiry.
                if (g<Trail || (g==Trail && latest<0) || (g==GateGroup && linked>=0)) continue;
                float eligibleAt=g==Trail ? latest+TrailIdle : Mathf.Max(detachedAt,latest)+GateGrace;
                if (now<eligibleAt) { outsideSince[g]=-1; continue; }

                bool protectedGroup=false;
                for (int i=first;i<end;i++)
                {
                    if (!Available(i)) continue;
                    Vector3 to=Positions[i]-aircraft;
                    if (to.sqrMagnitude<=ProtectRadius*ProtectRadius ||
                        Vector3.Dot(travel,to.normalized)>.001f || InView(eye,Positions[i],Margin))
                    { protectedGroup=true; break; }
                }
                if (protectedGroup) outsideSince[g]=-1;
                else if (outsideSince[g]<0) outsideSince[g]=now;
                else if (now-outsideSince[g]>=OutsideTime && now>=retry[g])
                    Refill(g,aircraft,now,eye);
            }
        }
    }
}
