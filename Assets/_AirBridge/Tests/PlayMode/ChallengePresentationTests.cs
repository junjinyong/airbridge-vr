using System.Collections;
using AirBridge.Drone;
using AirBridge.Mission;
using AirBridge.VR;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace AirBridge.Tests
{
    public sealed partial class ChallengeTests
    {
        [UnityTest]
        public IEnumerator PropellersFollowActualFlightAndCoastToRest()
        {
            var view=flight.GetComponent<FlightInput>().cameraView;
            var rotors=view.visual.GetComponentInChildren<RotorVisuals>(true);
            Assert.NotNull(rotors);
            Assert.AreSame(flight.controller,rotors.GetComponentInParent<QuadcopterPid>());
            Assert.IsEmpty(rotors.GetComponentsInChildren<Collider>(true));
            var eye=platform.desktopCamera;
            var mount=rotors.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(0,mount.GetIndexCount(8),"No hubs left in the fixed mesh");
            for (int i=0;i<4;i++)
            {
                var pivot=rotors.pivots[i];
                Assert.Less(Vector3.Distance(pivot.localPosition,
                    new Vector3(i<2 ? .22f : -.22f,.231f,i%2==0 ? .22f : -.22f)),.0001f);
                var mesh=pivot.GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual(168,mesh.GetIndexCount(0),"Two blades");
                Assert.AreEqual(372,mesh.GetIndexCount(1),"Single hub");
                Assert.Less(mesh.GetSubMesh(1).bounds.center.magnitude,.001f);
                foreach (var r in pivot.GetComponentsInChildren<MeshRenderer>())
                    foreach (var mat in r.sharedMaterials)
                        Assert.True(mat && mat.shader && mat.shader.isSupported);
            }

            // The shared lesson already runs the motors on the pad.
            Assert.True(flight.controller.Running);
            yield return Until(()=>rotors.Rate(0)>0,"Tutorial motors on the ground");
            game.StartFree();
            Assert.False(flight.controller.Running);
            yield return new WaitForSeconds(1.2f);
            for (int i=0;i<4;i++)
            {
                Assert.Zero(rotors.Rate(i));
                Assert.False(rotors.trails[i].enabled);
            }
            CloseUp("still",false);
            Keys(Key.E);
            yield return Until(()=>rotors.Rate(0)>0,"No spin up");
            Assert.Less(rotors.Rate(0),1200);
            yield return Until(()=>flight.HeightAboveGround>5,"Take off");
            Keys();
            yield return new WaitForSeconds(.8f);
            Assert.True(flight.controller.Running);
            Capture(eye,"rotors-flight");
            for (int frame=0;frame<4;frame++)
            {
                var prev=new float[4];
                for (int i=0;i<4;i++) prev[i]=rotors.pivots[i].localEulerAngles.y;
                yield return null;
                for (int i=0;i<4;i++)
                {
                    float step=Mathf.DeltaAngle(prev[i],rotors.pivots[i].localEulerAngles.y);
                    Assert.That(step*(i==0 || i==3 ? -1 : 1),Is.InRange(.01f,32.01f));
                    Assert.True(rotors.trails[i].enabled);
                    Assert.AreEqual(ShadowCastingMode.On,rotors.pivots[i].GetComponent<MeshRenderer>().shadowCastingMode);
                }
                CloseUp("spin"+frame,frame==3);
            }
            Keys(Key.W);
            yield return Until(()=>flight.controller.Command.z>.1f,"Missing pitch input");
            float end=Time.time+.8f, differential=0, delta=0;
            while(Time.time<end)
            {
                yield return null;
                var forces=flight.controller.RotorForces;
                for (int i=1;i<4;i++)
                {
                    differential=Mathf.Max(differential,Mathf.Abs(forces[i]-forces[0]));
                    delta=Mathf.Max(delta,Mathf.Abs(rotors.Rate(i)-rotors.Rate(0)));
                }
            }
            Assert.Greater(differential,.001f,"No differential thrust while pitching");
            Assert.Greater(delta,1f,$"No change in visual rates with thrust difference {differential}");
            Keys();
            view.ToggleView();
            yield return null;
            foreach (var pivot in rotors.pivots)
                foreach (var r in pivot.GetComponentsInChildren<MeshRenderer>())
                    Assert.AreEqual(ShadowCastingMode.ShadowsOnly,r.shadowCastingMode);
            Capture(eye,"rotors-first");
            flight.Fail("Rotor coast test");
            float from=rotors.Rate(0);
            yield return Until(()=>rotors.Rate(0)<from,"Rotors failed to coast");
            Assert.Greater(rotors.Rate(0),0);
            yield return new WaitForSeconds(1.3f);
            for (int i=0;i<4;i++)
            {
                Assert.AreEqual(0,rotors.Rate(i));
                Assert.False(rotors.trails[i].enabled);
            }

            void CloseUp(string label,bool side)
            {
                var t=eye.transform;
                var p=t.position;
                var q=t.rotation;
                try
                {
                    Vector3 offset=side ? new Vector3(1.2f,.65f,1.2f) : new Vector3(0,1.9f,-.55f);
                    t.position=flight.transform.TransformPoint(offset);
                    t.LookAt(flight.transform.position,flight.transform.forward);
                    Capture(eye,"rotors-"+label);
                }
                finally { t.SetPositionAndRotation(p,q); }
            }
        }

        [UnityTest]
        public IEnumerator PracticeTargetsWaitForThePilotToLookAndMoveAway()
        {
            game.StartFree();
            var free=game.Free;
            var coins=free.Practice;
            var pad=flight.launch.position;
            float now=Time.time;
            for (int seed=0;seed<32;seed++)
            {
                bool quest=seed%2!=0;
                if (platform.IsQuest!=quest) platform.ConfigureForPlatform(quest);
                var eye=quest ? platform.questCamera : platform.desktopCamera;
                free.Reset(true,false,seed);
                var initial=(Vector3[])coins.Positions.Clone();
                var far=pad+Vector3.up*125;
                eye.transform.SetPositionAndRotation(far,Quaternion.LookRotation(Vector3.up,Vector3.right));
                coins.Resume(far);
                coins.Sample(far,now+90,eye);
                coins.Sample(far,now+180,eye);
                CollectionAssert.AreEqual(initial,coins.Positions);
                Assert.AreEqual(10,GameObject.Find("Practice coins").GetComponentsInChildren<MeshRenderer>().Length);

                // Two pickups at different times. The second one restarts the idle period.
                coins.Resume(initial[3]);
                coins.Sample(initial[3],now+181,eye);
                coins.Sample(initial[4],now+205,eye);
                coins.Resume(far);
                coins.Sample(far,now+242,eye);
                coins.Sample(far,now+249,eye);
                Assert.AreEqual(initial[5],coins.Positions[5]);
                eye.transform.rotation=Quaternion.LookRotation(initial[5]-far);
                coins.Sample(far,now+270,eye);
                coins.Sample(far,now+280,eye);
                Assert.AreEqual(initial[5],coins.Positions[5],"Visible partial trail");
                eye.transform.rotation=Quaternion.LookRotation(Vector3.up,Vector3.right);
                var near=initial[5]+Vector3.up*10;
                coins.Resume(near);
                coins.Sample(near,now+282,eye);
                coins.Sample(near,now+288,eye);
                Assert.AreEqual(initial[5],coins.Positions[5],"Close behind the pilot");
                coins.Resume(far);
                coins.Sample(far,now+290,eye);
                coins.Sample(far-Vector3.up*8,now+294,eye);
                Assert.AreEqual(initial[5],coins.Positions[5],"Moving toward the target");
                coins.Resume(far);
                coins.Sample(far,now+295,eye);
                eye.transform.rotation=Quaternion.LookRotation(initial[6]-far);
                coins.Sample(far,now+297,eye);
                eye.transform.rotation=Quaternion.LookRotation(Vector3.up,Vector3.right);
                coins.Sample(far,now+298,eye);
                Assert.AreEqual(initial[5],coins.Positions[5],"Briefly looking away");
                coins.Sample(far,now+301,eye);
                Assert.AreNotEqual(initial[5],coins.Positions[5]);
                Assert.True(coins.Available(3));
                Assert.AreEqual(2,coins.Count);
                for (int j=0;j<3;j++) Assert.AreEqual(initial[j],coins.Positions[j]);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator DetachedGatePreservesItsExitCoin()
        {
            game.StartFree();
            var free=game.Free;
            var eye=platform.desktopCamera;
            var coins=free.Practice;
            float t=Time.time;
            for (int seed=0;seed<20;seed++)
            {
                free.Reset(true,false,seed);
                Vector3 center=free.Opening(0).position;
                Vector3 exit=coins.Positions[9];
                free.Sample(center+Vector3.forward,t,eye);
                Assert.False(free.Open(0));
                Assert.True(coins.Available(9));
                free.Sample(center+Vector3.forward,t+1,eye);
                var far=exit+Vector3.up*55;
                coins.Resume(far);
                eye.transform.SetPositionAndRotation(far,Quaternion.LookRotation(Vector3.down,Vector3.right));
                coins.Sample(far,t+12,eye);
                coins.Sample(far,t+18,eye);
                Assert.AreEqual(exit,coins.Positions[9]);
                eye.transform.rotation=Quaternion.LookRotation(Vector3.up,Vector3.right);
                coins.Sample(far,t+19,eye);
                coins.Sample(far,t+23,eye);
                Assert.AreNotEqual(exit,coins.Positions[9]);
                Assert.True(coins.Available(8));
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator RepeatedPracticeRefillsWaitForSafeSpace()
        {
            game.StartFree();
            var free=game.Free;
            var coins=free.Practice;
            var eye=platform.desktopCamera;
            Vector3 pad=flight.launch.position, far=pad+Vector3.up*90;
            for (int seed=0;seed<4;seed++)
            {
                free.Reset(true,false,seed);
                float t=Time.time;
                eye.transform.SetPositionAndRotation(far,Quaternion.LookRotation(Vector3.up,Vector3.right));
                for (int cycle=0;cycle<8;cycle++)
                {
                    var first=coins.Positions[3];
                    var last=coins.Positions[7];
                    var single=coins.Positions[0];
                    int before=coins.Count;
                    coins.Resume(single);
                    coins.Sample(single,t,eye);
                    coins.Resume(first);
                    coins.Sample(cycle%2==0 ? first : last,t+.2f,eye);
                    Assert.AreEqual(before+(cycle%2==0 ? 2 : 6),coins.Count);

                    coins.Resume(far);
                    if (cycle==0)
                    {
                        // Temporarily obstruct every candidate. A rejected move must
                        // leave the four uncollected coins visible and collectible.
                        var obstacle=new GameObject("No room for replacements").AddComponent<BoxCollider>();
                        try
                        {
                            obstacle.transform.position=pad+Vector3.up*14;
                            obstacle.size=new Vector3(120,34,120);
                            Physics.SyncTransforms();
                            coins.Sample(far,t+63,eye);
                            coins.Sample(far,t+67,eye);
                            Assert.True(coins.Available(7));
                            Assert.AreEqual(last,coins.Positions[7]);
                            Assert.False(coins.Available(3));
                        }
                        finally
                        {
                            obstacle.enabled=false;
                            Object.Destroy(obstacle.gameObject);
                        }
                    }
                    coins.Sample(far,t+70,eye);
                    coins.Sample(far,t+74,eye);
                    for(int i=0;i<8;i++) Assert.True(coins.Available(i),$"seed {seed}, cycle {cycle}, slot {i}");
                    Assert.AreNotEqual(single,coins.Positions[0]);
                    Assert.AreNotEqual(first,coins.Positions[3]);
                    Assert.AreNotEqual(last,coins.Positions[7]);
                    t+=80;
                }
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator EarlierTiesExplainMissingNamePrompt()
        {
            foreach(bool touch in new[]{false,true})
            {
                platform.ConfigureForPlatform(touch);
                var eye=touch ? platform.questCamera : platform.desktopCamera;
                if(touch)
                {
                    eye.aspect=16f/9;
                    eye.fieldOfView=2*Mathf.Atan(540f/1144)*Mathf.Rad2Deg;
                }
                game.Board.Clear();
                yield return Launch();
                var at=game.Target.Center.position+Vector3.up*.35f;
                Pose(at);
                game.Coins.Resume(at);
                int expected=500+game.Points;
                for (int i=0;i<5;i++)
                {
                    game.Board.Submit(!touch && i<4 ? 900 : expected);
                    game.Board.NameCurrent("PILOT"+i);
                }
                Keys(Key.LeftShift,Key.Q);
                yield return Until(()=>game.Phase==ChallengePhase.Results,"Finish a tied score");
                Keys();
                Assert.AreEqual(expected,game.Score.Total);
                yield return Until(()=>game.ShowMenu,"No name prompt at full capacity",7);
                var rank=GameObject.Find("Challenge result/Rank").GetComponent<UnityEngine.UI.Text>();
                Assert.AreEqual(touch ? "TIED FOR #1" : "TIED FOR #5",rank.text);
                Assert.IsNotNull(GameObject.Find("Challenge result/Tie note"));
                Assert.False(game.Board.Record);
                Capture(eye,"tie");
            }
        }
    }
}
