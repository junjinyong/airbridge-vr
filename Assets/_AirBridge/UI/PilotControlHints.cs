using AirBridge.Mission;
using AirBridge.VR;
using UnityEngine;
using UnityEngine.UI;

namespace AirBridge.UI
{
    // Show the available buttons without repeating their instructions beside each controller.
    [DefaultExecutionOrder(10)]
    internal sealed class PilotControlHints : MonoBehaviour
    {
        private FlightQuestPresentation platform;
        private MountainCourse course;
        private GroundRescuePlayer ground;
        private TrackedRescueControllers hands;
        private ControllerCue left, right;
        private ControllerGroundGhost groundGhost;
        private GameObject transmitter;
        private Text missionInput;
        private RectTransform resetProgress;

        public void Initialize(MountainCourse world, GroundRescuePlayer player, FlightQuestPresentation views, GameObject transmitterDeck)
        {
            platform = views;
            course = world;
            ground = player;
            hands = player.hands;
            transmitter = transmitterDeck;
            transmitter.SetActive(false);
            Transform hud = views.hud.transform;
            left = new ControllerCue(hands.leftModel,hands.beam.sharedMaterial);
            right = new ControllerCue(hands.rightModel,hands.beam.sharedMaterial);

            var centerBottom = new Vector2(.5f,0f);
            var input = PilotUi.Rect(hud,"Mission input",new Vector2(.5f,1f),180,-109,120,29);
            missionInput = PilotUi.Text(input,"Key",0,0,120,29,18,PilotUi.Amber,true);
            var outline = missionInput.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(10,20,25,230);
            missionInput.gameObject.SetActive(false);
            var progress = PilotUi.Rect(hud,"Restart meter",centerBottom,-48,86,96,3);
            resetProgress = PilotUi.Line(progress,"Restart fill",0,0,0,3,PilotUi.Amber).rectTransform;
            progress.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!course) return;
            var phase = course.scenario.Phase;
            var flight = course.flight;
            bool airbornePhase = phase == RescuePhase.Flying;
            bool failed = airbornePhase && !flight.InChallenge && flight.State == FlightState.Failed;
            bool unload = airbornePhase && flight.State == FlightState.ParkedForDelivery && !course.ReleasingKit;
            bool depart = airbornePhase && flight.AwaitingDeparture;
            bool arm = phase == RescuePhase.PilotBriefing && !ground.Connecting;
            bool start = phase == RescuePhase.ChooseExercise;
            bool complete = phase == RescuePhase.Complete;
            bool results = flight.Challenge?.Revealed == true;
            bool naming = flight.Challenge?.EnteringName == true;
            float hold = ground.ResetHoldProgress;
            bool resetCue = failed || ground.ResetHeld;
            bool retry = flight.Training?.OfferRetry == true;
            bool leftPrimary = !resetCue && ((start && !ground.EditingSettings) || arm || unload || complete || results || retry);

            bool view = flight.Drill is PadDrill.Onboard or PadDrill.View;
            bool replay = flight.Drill == PadDrill.Replay;
            bool showTouch = platform.IsQuest && (view || retry || replay || unload || depart || results || (airbornePhase && resetCue));
            transmitter.SetActive(airbornePhase && flight.State == FlightState.Flying && !depart && !showTouch);
            hands.SetFlightCue(showTouch);

            string glyph;
            if (platform.IsQuest)
            {
                var eye = platform.questCamera;
                bool leftVisible = left.Draw(eye,hands.ContactPoint(true,TouchPart.Primary),leftPrimary);
                TouchPart next = resetCue || complete ? TouchPart.Primary : depart ? TouchPart.Stick :
                    naming ? TouchPart.Trigger :
                    flight.Training?.Recommended == PadDrill.Off ? TouchPart.None :
                    view ? TouchPart.Secondary : replay ? TouchPart.Trigger : TouchPart.None;
                bool rightVisible = right.Draw(eye,hands.ContactPoint(false,next),next!=TouchPart.None);
                // The crash camera has its own clearance. At a receipt keep the low flight
                // view and real grip poses intact, even when the tracking volume crosses the yard.
                if ((unload || depart || complete || phase is RescuePhase.WitnessCollection or RescuePhase.WitnessFirstCollection ||
                     (airbornePhase && !failed && flight.DestinationContact)) &&
                    (NearSoil(hands.leftModel) || NearSoil(hands.rightModel)))
                {
                    groundGhost ??= new ControllerGroundGhost(hands);
                    groundGhost.Draw(eye, flight.heightfield, flight.transform.position,
                        leftVisible ? hands.ContactPoint(true, TouchPart.Primary) : null,
                        rightVisible ? hands.ContactPoint(false, next) : null);
                }
                string rightGlyph = next==TouchPart.None || rightVisible ? null : next==TouchPart.Stick ? "↑" : next==TouchPart.Secondary ? "B" : next==TouchPart.Trigger ? null : "A";
                glyph = leftPrimary && !leftVisible ? rightGlyph==null ? "X" : "X or A" : rightGlyph;
            }
            else glyph = start || unload ? "ENTER" : depart ? "E" : failed ? "R" : complete ? "R or ENTER" : null;

            missionInput.gameObject.SetActive(!results && !start && !flight.Practicing && glyph!=null);
            if (glyph!=null)
            {
                missionInput.text=glyph;
                ((RectTransform)missionInput.transform.parent).anchoredPosition = !platform.IsQuest ?
                    new Vector2(180,-109) : airbornePhase ? new Vector2(PilotUi.QuestObjectiveCenterX-60,-407) : new Vector2(180,-201);
            }
            resetProgress.parent.gameObject.SetActive(hold>0f);
            resetProgress.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,96f*hold);
        }

        private bool NearSoil(Transform model)
        {
            if (!model.gameObject.activeInHierarchy) return false;
            var p = model.position;
            return p.y < course.flight.heightfield.Sample(p.x,p.z) + .2f;
        }

        private void OnDestroy() => groundGhost?.Dispose();

        private sealed class ControllerCue
        {
            private readonly Transform grip;
            private readonly LineRenderer ring;
            public ControllerCue(Transform trackedGrip,Material material)
            {
                grip = trackedGrip;
                var highlight = new GameObject("Next action ring");
                highlight.layer = 5;
                highlight.transform.SetParent(grip,false);
                ring = highlight.AddComponent<LineRenderer>();
                ring.sharedMaterial = material;
                ring.useWorldSpace = false;
                ring.loop = true;
                ring.positionCount = 24;
                ring.startWidth = ring.endWidth = .0024f;
                ring.startColor = ring.endColor = PilotUi.Amber;
                ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ring.receiveShadows = false;
                for (int i=0;i<ring.positionCount;i++)
                {
                    float angle = 2*Mathf.PI*i/ring.positionCount;
                    ring.SetPosition(i,new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)*.011f);
                }
                ring.enabled = false;
            }

            public bool Draw(Camera eye,Vector3 localButton,bool needed)
            {
                if (!needed || !grip.gameObject.activeInHierarchy)
                {
                    ring.enabled = false;
                    return false;
                }
                Vector3 tip = grip.TransformPoint(localButton);
                Vector3 view = eye.WorldToViewportPoint(tip);
                ring.enabled = view.z > eye.nearClipPlane &&
                    view.x > .16f && view.x < .84f && view.y > .17f && view.y < .85f;
                if (!ring.enabled) return false;
                Vector3 toEye = (eye.transform.position-tip).normalized;
                ring.transform.SetPositionAndRotation(tip+toEye*.012f,Quaternion.LookRotation(toEye,eye.transform.up));
                return true;
            }
        }
    }
}
