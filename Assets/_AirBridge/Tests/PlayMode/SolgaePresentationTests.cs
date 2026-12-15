using System.Collections;
using System.Reflection;
using AirBridge.Mission;
using AirBridge.VR;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AirBridge.Tests
{
    public sealed class SolgaePresentationTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTest]
        public IEnumerator GroundTurnsKeepAnOffsetHeadInPlace()
        {
            yield return SceneManager.LoadSceneAsync("RescueMission");
            yield return null;
            var views = Object.FindFirstObjectByType<FlightQuestPresentation>();
            var player = Object.FindFirstObjectByType<GroundRescuePlayer>();
            var mission = Object.FindFirstObjectByType<MountainCourse>().scenario;
            views.ConfigureForPlatform(true);
            mission.StartScenario();
            mission.BeginExercise();
            yield return null;
            var eye = views.questCamera.transform;
            eye.localPosition += new Vector3(.34f, .08f, .18f);
            Vector3 pivot = eye.position;
            var origin = views.questOrigin.transform;
            var turn = (System.Action<float, float>)typeof(GroundRescuePlayer).GetMethod("TurnOnFoot", Private)
                .CreateDelegate(typeof(System.Action<float, float>), player);

            float Rotate(float stick, int frames)
            {
                float start = origin.eulerAngles.y;
                for (int i = 0; i < frames; ++i)
                {
                    turn(stick, 1f / frames);
                    Assert.That(Vector3.Distance(eye.position, pivot), Is.LessThan(.002f));
                }
                return Mathf.DeltaAngle(start, origin.eulerAngles.y);
            }

            Assert.That(Rotate(.2f, 30), Is.Zero);
            Assert.That(Rotate(.4f, 30), Is.InRange(1f, 18f));
            Assert.That(Rotate(1f, 30), Is.EqualTo(75f).Within(.01f));
            Assert.That(Rotate(-1f, 90), Is.EqualTo(-75f).Within(.01f));
            Assert.That(Rotate(0f, 30), Is.Zero);

            var options = typeof(RescueScenario).GetProperty("Options", Private).GetValue(mission);
            options.GetType().GetField("SnapTurn", Private).SetValue(options, true);
            Assert.That(Rotate(1f, 30), Is.EqualTo(30f).Within(.01f));
            Assert.That(Rotate(1f, 30), Is.Zero);
            Rotate(0f, 1);
            Assert.That(Rotate(-1f, 30), Is.EqualTo(-30f).Within(.01f));
        }

        [UnityTest]
        public IEnumerator DesktopInstrumentsLeaveTheCentreClear()
        {
            yield return SceneManager.LoadSceneAsync("RescueMission");
            yield return null;
            var views = Object.FindFirstObjectByType<FlightQuestPresentation>();
            views.ConfigureForPlatform(false);
            var canvas = (RectTransform)views.hud.transform;
            yield return new WaitForSecondsRealtime(.2f);
            var radio = (RectTransform)canvas.Find("Pilot radio");
            Assert.That(radio.anchoredPosition, Is.EqualTo(new Vector2(-radio.rect.width * .5f, radio.rect.height + 36f)));
            Assert.That(((RectTransform)canvas.Find("Flight instruments")).anchoredPosition.y, Is.EqualTo(64f));
            if (canvas.rect.width < 960f) yield break;
            var centre = (RectTransform)canvas.Find("Flight coaching");
            var left = (RectTransform)canvas.Find("Flight instruments");
            var right = (RectTransform)canvas.Find("Navigation");
            float half = (canvas.rect.width - centre.rect.width) * .5f;
            Assert.That(left.anchoredPosition.x + left.rect.width, Is.LessThan(half));
            Assert.That(-right.anchoredPosition.x, Is.LessThan(half));
        }

        [UnityTest]
        public IEnumerator QuestFlightReadoutsLeaveRoomBelowTheHorizon()
        {
            yield return SceneManager.LoadSceneAsync("RescueMission");
            yield return null;
            var views = Object.FindFirstObjectByType<FlightQuestPresentation>();
            var mission = Object.FindFirstObjectByType<MountainCourse>().scenario;
            views.ConfigureForPlatform(true);
            mission.StartScenario();
            yield return null;
            mission.BeginExercise();
            yield return null;
            mission.StopAllCoroutines();
            typeof(RescueScenario).GetMethod("PrepareSortie", Private).Invoke(mission, null);
            yield return new WaitForSecondsRealtime(.3f);

            RectTransform Panel(string name) => (RectTransform)views.hud.transform.Find(name);
            var diagram = Panel("Input overlay");
            var radio = Panel("Pilot radio");
            void CheckFlightLayout()
            {
                var objective = Panel("Mission");
                Assert.That(objective.anchoredPosition + objective.rect.center, Is.EqualTo(new Vector2(-286,-366)));
                Assert.That(Panel("Flight instruments").anchoredPosition.y, Is.EqualTo(-76f));
                Assert.That(Panel("Vertical speed scale").anchoredPosition.y, Is.EqualTo(-188f));
                Assert.That(Panel("Navigation").anchoredPosition, Is.EqualTo(new Vector2(-351,-60)));
                float bottom = views.hud.transform.InverseTransformPoint(objective.TransformPoint(objective.rect.min)).y;
                Assert.That(bottom, Is.GreaterThan(Panel("Flight coaching").anchoredPosition.y));
                Assert.That(radio.anchoredPosition.x, Is.EqualTo(-radio.rect.width * .5f));
                Assert.That(Panel("Flight clock").anchoredPosition, Is.EqualTo(new Vector2(198f, 151f)));
                Assert.That(diagram.gameObject.activeInHierarchy, Is.True);
                Assert.That(diagram.anchoredPosition.y, Is.EqualTo(61f));
                Assert.That(radio.anchoredPosition.y - radio.rect.height, Is.EqualTo(-69f).Within(.01f));
                // Estimate against the low frame of the team's 1080p Quest clip.
                // Its optical center is at row 429 and one pitch step spans 100 px.
                foreach (var panel in new[] { diagram, radio })
                {
                    float y = views.hud.transform.InverseTransformPoint(panel.TransformPoint(panel.rect.min)).y;
                    Assert.That(1080f - (429f - y*100f/70f), Is.GreaterThan(20f), panel.name);
                }
            }
            Assert.That(diagram.gameObject.activeSelf, Is.False, "Training only is the mission default");
            foreach (var mode in new[] { "Auto", "Always", "Off", "Training only" })
            {
                PreflightTests.CycleOverlay(mission, true);
                yield return new WaitForSecondsRealtime(.15f);
                if (mode is "Auto" or "Always") CheckFlightLayout();
                else Assert.That(diagram.gameObject.activeSelf, Is.False, mode);
                Assert.That(radio.gameObject.activeInHierarchy, Is.True, mode);
            }
        }

        [UnityTest]
        public IEnumerator ResidentsWavePalmOutAndHookTheCaseSeam()
        {
            yield return SceneManager.LoadSceneAsync("RescueMission");
            yield return null;
            var course = Object.FindFirstObjectByType<MountainCourse>();
            var reach = typeof(MountainResident).GetMethod("ReachForCase", Private);
            var parcel = new GameObject("Angled case").transform;
            foreach (var resident in new[] {course.firstResident, course.resident})
            {
                resident.ResetPose();
                var hand = resident.hand;
                var fingertip = hand.Find("middle_01_r/middle_02_r/middle_03_r").GetChild(0);
                yield return null;
                // Local +X points out of the palm on the authored Quaternius rig.
                Assert.That(Vector3.Dot(hand.right, resident.Facing), Is.GreaterThan(.8f));
                Assert.That(fingertip.position.y, Is.GreaterThan(hand.position.y));
                resident.BeginWalking();
                bool first = resident == course.firstResident;
                Vector3 at = resident.transform.position + resident.Facing * (first ? .44f : .51f);
                parcel.SetPositionAndRotation(at + Vector3.up * (first ? .11f : .45f),
                    Quaternion.LookRotation(resident.Facing) * Quaternion.Euler(0f, first ? 25f : 80f, 0f));
                object[] args = {parcel, first ? .77f : .50f};
                float deadline = Time.time + 3f;
                while (!(bool)reach.Invoke(resident, args))
                {
                    Assert.That(Time.time, Is.LessThan(deadline), "Unreachable grip");
                    yield return null;
                }
                Assert.That(Vector3.Dot(hand.right, Vector3.down), Is.GreaterThan(.95f));
                Assert.That(hand.position.y - parcel.position.y, Is.EqualTo(.085f).Within(.025f));
                Assert.That(fingertip.position.y, Is.LessThan(hand.position.y - .025f));
            }
            Object.Destroy(parcel.gameObject);
        }
    }
}
