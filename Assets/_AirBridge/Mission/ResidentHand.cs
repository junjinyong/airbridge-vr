using UnityEngine;

namespace AirBridge.Mission
{
    /// <summary>Bind the Quaternius right hand once, using the wrist and knuckles as a palm frame.</summary>
    internal sealed class ResidentHand
    {
        private readonly Transform wrist;
        private readonly Quaternion rest, palmToWrist;
        private readonly Joint[] fingers = new Joint[13];
        private float pose = -1f;

        private readonly struct Joint
        {
            private readonly Transform bone;
            private readonly Quaternion rest, open, grip;

            public Joint(Transform bone, Quaternion open, Quaternion grip)
            {
                this.bone = bone;
                rest = bone.localRotation;
                this.open = rest * open;
                this.grip = rest * grip;
            }
            public void Set(float amount) => bone.localRotation = amount < 0f ? rest :
                Quaternion.Slerp(open, grip, amount);
        }

        public ResidentHand(Transform wrist)
        {
            this.wrist = wrist;
            rest = wrist.localRotation;
            var index = wrist.Find("index_01_r");
            var little = wrist.Find("pinky_01_r");
            var fingersUp = ((index.position + little.position)*.5f - wrist.position).normalized;
            var thumbSide = (index.position - little.position).normalized;
            var normal = Vector3.Cross(fingersUp, thumbSide).normalized;
            palmToWrist = Quaternion.Inverse(Quaternion.LookRotation(normal, fingersUp)) * wrist.rotation;

            int k = 0;
            foreach (string name in new[] {"index", "middle", "ring", "pinky"})
            {
                var joint = wrist.Find(name + "_01_r");
                float spread = (k/3 - 1.5f)*5f;
                for (int i=0; i<3; i++)
                {
                    Vector3 curl = joint.InverseTransformDirection(Vector3.Cross(fingersUp, normal));
                    Vector3 fan = joint.InverseTransformDirection(normal);
                    fingers[k++] = new Joint(joint,
                        Quaternion.AngleAxis(i == 0 ? spread : 0, fan) * Quaternion.AngleAxis(4f, curl),
                        Quaternion.AngleAxis(i == 0 ? 35f : i == 1 ? 52f : 23f, curl));
                    joint = joint.GetChild(0);
                }
            }
            var thumb = wrist.Find("thumb_01_r");
            fingers[k] = new Joint(thumb, Quaternion.identity,
                Quaternion.AngleAxis(29f, thumb.InverseTransformDirection(thumbSide)));
        }

        public void Relax()
        {
            wrist.localRotation = rest;
            Shape(-1f);
        }

        public void Pose(Vector3 normal, Vector3 fingersUp, float curl, float weight = 1)
        {
            var desired = Quaternion.Slerp(wrist.rotation, Quaternion.LookRotation(normal, fingersUp) * palmToWrist, weight);
            // Let the forearm share pronation instead of twisting the skin entirely at the wrist.
            var forearm = wrist.parent;
            var axis = (wrist.position - forearm.position).normalized;
            float turn = Vector3.SignedAngle(Vector3.ProjectOnPlane(wrist.right, axis),
                Vector3.ProjectOnPlane(desired * Vector3.right, axis), axis);
            forearm.rotation = Quaternion.AngleAxis(turn * .65f, axis) * forearm.rotation;
            wrist.rotation = desired;
            Shape(curl);
        }

        private void Shape(float amount)
        {
            if (pose == amount) return;
            foreach (var finger in fingers) finger.Set(amount);
            pose = amount;
        }
    }
}
