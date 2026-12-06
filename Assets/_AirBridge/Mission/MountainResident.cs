using UnityEngine;
using AirBridge.Environment.Geography;

namespace AirBridge.Mission
{
    /// <summary>Pose the actual skin bones. The same right hand carries the sealed pouch into the doorway.</summary>
    public sealed class MountainResident : MonoBehaviour
    {
        public Transform upper, elbow, hand, leftThigh, rightThigh;
        public Vector3 waitingPosition;
        public Quaternion waitingRotation;
        private Quaternion rigHeading, spineRest;
        private Quaternion armRest, elbowRest, leftRest, rightRest;
        private Transform pelvis, spine;
        private Vector3 pelvisRest, pickupLocal;
        private PlantedFoot leftFoot, rightFoot;
        private bool walking, carrying;
        private float reach, steps;
        private float crouchDrop = .50f;

        public Vector3 Facing => transform.rotation * rigHeading * Vector3.forward;
        private Vector3 BodyRight => transform.rotation * rigHeading * Vector3.right;

        private void Awake()
        {
            armRest = upper.localRotation; elbowRest = elbow.localRotation;
            leftRest = leftThigh.localRotation; rightRest = rightThigh.localRotation;
            // The Quaternius skin faces local -Z. Derive its anatomical basis from the hips.
            Vector3 across = transform.InverseTransformDirection(rightThigh.position - leftThigh.position);
            rigHeading = Quaternion.LookRotation(Vector3.Cross(across, Vector3.up));
            pelvis = rightThigh.parent;
            spine = pelvis.Find("spine_01");
            pelvisRest = pelvis.localPosition;
            spineRest = spine.localRotation;
            leftFoot = new PlantedFoot(transform, leftThigh, "l");
            rightFoot = new PlantedFoot(transform, rightThigh, "r");
        }

        public void ResetPose() => ResetPose(waitingPosition, waitingRotation);

        public void ResetPose(Vector3 position, Quaternion rotation)
        {
            gameObject.SetActive(true);
            transform.SetPositionAndRotation(position, rotation * Quaternion.Inverse(rigHeading));
            upper.localRotation=armRest; elbow.localRotation=elbowRest;
            RestoreStandingPose();
            walking=carrying=false; reach=steps=0;
        }
        public void BeginWalking() { walking=true; upper.localRotation=armRest; elbow.localRotation=elbowRest; }

        private void LateUpdate()
        {
            if (walking) return;
            Vector3 outward = BodyRight;
            AimBone(upper,elbow, outward*.68f + Vector3.up*.72f);
            AimBone(elbow,hand,Vector3.up + outward*(.24f+.56f*Mathf.Sin(Time.time*5.4f)));
        }

        private static void AimBone(Transform bone, Transform end, Vector3 dir) =>
            bone.rotation = Quaternion.FromToRotation(end.position-bone.position,dir) * bone.rotation;

        private bool TurnTo(Vector3 target)
        {
            var direction = Vector3.ProjectOnPlane(target - transform.position, Vector3.up);
            if (direction.sqrMagnitude < .00001f) return true;
            var desired = Quaternion.LookRotation(direction) * Quaternion.Inverse(rigHeading);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, 260f * Time.deltaTime);
            return Quaternion.Angle(transform.rotation, desired) < 4f;
        }

        private void RestoreStandingPose()
        {
            pelvis.localPosition = pelvisRest;
            spine.localRotation = spineRest;
            leftThigh.localRotation = leftRest;
            rightThigh.localRotation = rightRest;
            leftFoot.Restore(); rightFoot.Restore();
        }

        private void Crouch(float amount)
        {
            RestoreStandingPose();
            pelvis.position += Vector3.down * (crouchDrop * amount);
            spine.rotation = Quaternion.AngleAxis(54f * amount, BodyRight) * spine.rotation;
            leftFoot.Plant(transform, leftThigh, Facing);
            rightFoot.Plant(transform, rightThigh, Facing);
        }

        // Bend the elbow or knee towards its natural side and place the end of the limb at the target.
        private static void ReachLimb(Transform start, Transform joint, Transform end, Vector3 target, Vector3 bend)
        {
            float a = Vector3.Distance(start.position, joint.position);
            float b = Vector3.Distance(joint.position, end.position);
            Vector3 axis = (target - start.position).normalized;
            float distance = Mathf.Clamp(Vector3.Distance(target, start.position), Mathf.Abs(a - b) + .0001f, a + b - .0001f);
            float along = (a*a + distance*distance - b*b) / (2f * distance);
            float height = Mathf.Sqrt(Mathf.Max(0f, a*a - along*along));
            AimBone(start, joint, axis * along + Vector3.ProjectOnPlane(bend, axis).normalized * height);
            AimBone(joint, end, target - joint.position);
        }

        private sealed class PlantedFoot
        {
            private readonly Transform shin, ankle;
            private readonly Quaternion shinRest, ankleRest, orientation;
            private readonly Vector3 position;
            public PlantedFoot(Transform root, Transform thigh, string side)
            {
                shin = thigh.Find("calf_" + side);
                ankle = shin.Find("foot_" + side);
                shinRest = shin.localRotation; ankleRest = ankle.localRotation;
                position = root.InverseTransformPoint(ankle.position);
                orientation = Quaternion.Inverse(root.rotation) * ankle.rotation;
            }
            public void Restore() { shin.localRotation = shinRest; ankle.localRotation = ankleRest; }
            public void Plant(Transform root, Transform thigh, Vector3 forward)
            {
                ReachLimb(thigh, shin, ankle, root.TransformPoint(position), forward);
                ankle.rotation = root.rotation * orientation;
            }
        }

        public bool ReachFor(Vector3 parcel, float drop = .50f)
        {
            if (!TurnTo(parcel)) return false;
            crouchDrop = drop;
            reach = Mathf.Min(1f, reach + Time.deltaTime / .75f);
            float t = Mathf.SmoothStep(0f, 1f, reach);
            Crouch(t);
            upper.localRotation = armRest; elbow.localRotation = elbowRest;
            ReachLimb(upper, elbow, hand, Vector3.Lerp(hand.position, parcel, t), BodyRight);
            // The hand grasps the top of the case before custody changes.
            if (reach < 1f || Vector3.Distance(hand.position, parcel) > .09f) return false;
            pickupLocal = transform.InverseTransformPoint(parcel);
            carrying = true;
            return true;
        }

        private void HoldParcel(float crouch)
        {
            Vector3 carried = upper.position + Facing * .29f + Vector3.down * .34f;
            ReachLimb(upper, elbow, hand, Vector3.Lerp(carried, transform.TransformPoint(pickupLocal), crouch), BodyRight);
        }

        public bool WalkTo(Vector3 target,float stop,MapHeightfield ground)
        {
            if (carrying && reach > 0f)
            {
                reach = Mathf.Max(0f, reach - Time.deltaTime / .48f);
                float t = Mathf.SmoothStep(0f, 1f, reach);
                Crouch(t);
                HoldParcel(t);
                if (reach == 0f) RestoreStandingPose();
                return false;
            }
            if (!TurnTo(target)) return false;
            Vector3 p=transform.position;
            var direction=Vector3.ProjectOnPlane(target-p,Vector3.up);
            if (direction.magnitude<=stop) return true;
            float step=Mathf.Min(1.6f*Time.deltaTime,direction.magnitude-stop+.001f);
            p+=direction.normalized*step;
            p.y=ground.Sample(p.x,p.z);
            transform.position=p;
            steps+=step*5;
            float stride=Mathf.Sin(steps)*20;
            leftThigh.localRotation=leftRest*Quaternion.Euler(stride,0,0);
            rightThigh.localRotation=rightRest*Quaternion.Euler(-stride,0,0);
            upper.localRotation=armRest*Quaternion.Euler(-stride*.4f,0,0);
            elbow.localRotation=elbowRest;
            if (carrying) HoldParcel(0f);
            return false;
        }
    }
}
