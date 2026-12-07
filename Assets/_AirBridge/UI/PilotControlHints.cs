using AirBridge.Mission;
using AirBridge.VR;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AirBridge.UI
{
    // A controller label follows its grip pose; the leader originates on the physical button mesh.
    [DefaultExecutionOrder(10)]
    internal sealed class PilotControlHints : MonoBehaviour
    {
        private enum Binding { None, Start, Select, Move, Lift, Precision, Brake, Retry }
        private enum Step { Start, Ground, Listen, Seat, Arm, Fly, Land, Unload, Depart, Failed, Receipt, Complete }
        private FlightQuestPresentation platform;
        private MountainCourse course;
        private GroundRescuePlayer ground;
        private RescuePhase lastPhase;
        private TrackedRescueControllers hands;
        private HandLabel left, right;
        private RectTransform desktopHint;
        private Text keys;
        private InputAction help;
        private Step last;
        private float changedAt;
        private bool initialized;
        private bool landedHintShown;
        private float inspectStarted = -1;
        public bool Showing => desktopHint && desktopHint.gameObject.activeSelf ||
            left != null && (left.Visible || right.Visible);

        public void Initialize(MountainCourse world, GroundRescuePlayer player, FlightQuestPresentation views)
        {
            platform=views;
            course=world;
            ground=player;
            help=new InputAction("Show pilot controls",InputActionType.Button,"<Keyboard>/h");
            help.AddBinding("<XRController>{LeftHand}/secondaryButton");
            help.Enable();
            desktopHint=PilotUi.Panel(views.hud.transform,"Context controls",new Vector2(.5f,0),-193,64,386,40,PilotUi.Dark);
            keys=PilotUi.Text(desktopHint,"Active control",6,-3,374,34,18,PilotUi.White,true);
            keys.alignment=TextAnchor.MiddleCenter;
            keys.resizeTextForBestFit=true;
            keys.resizeTextMinSize=14;
            keys.resizeTextMaxSize=18;
            hands=player.hands;
            left=new HandLabel(hands.leftModel,true,hands.beam.sharedMaterial);
            right=new HandLabel(hands.rightModel,false,hands.beam.sharedMaterial);
            desktopHint.gameObject.SetActive(false);
            initialized=true;
        }

        private void LateUpdate()
        {
            if (!initialized) return;
            var phase=course.scenario.Phase;
            Step step=phase switch {
                RescuePhase.ChooseExercise=>Step.Start,
                RescuePhase.OperatorBriefing or RescuePhase.ListenToReport=>Step.Listen,
                RescuePhase.ReadyToFly=>Step.Seat, RescuePhase.PilotBriefing=>Step.Arm,
                RescuePhase.Flying when course.flight.State==FlightState.Failed=>Step.Failed,
                RescuePhase.Flying when course.flight.State==FlightState.ParkedForDelivery=>Step.Unload,
                RescuePhase.Flying when !course.flight.controller.Running=>Step.Depart,
                RescuePhase.Flying when course.Searching && course.flight.HeightAboveGround<14=>Step.Land,
                RescuePhase.Flying=>Step.Fly, RescuePhase.WitnessFirstCollection or RescuePhase.WitnessCollection=>Step.Receipt,
                RescuePhase.Complete=>Step.Complete, _=>Step.Ground
            };
            float now=Time.unscaledTime;
            if (last!=step || lastPhase!=phase || changedAt==0)
            {
                // Once demonstrated, skimming up and down near a roof must not retrigger the tutorial.
                bool returningToFlight = step==Step.Fly && last==Step.Land;
                changedAt = returningToFlight || (step==Step.Land && landedHintShown) ? now-30 : now;
                if (step==Step.Land) landedHintShown=true;
                if (step==Step.Arm || step==Step.Start) landedHintShown=false;
                last=step;
                lastPhase=phase;
            }
            float age=now-changedAt;
            bool waiting=step is Step.Start or Step.Arm or Step.Seat or Step.Failed;
            bool questFlight=platform.IsQuest && phase==RescuePhase.Flying;
            bool unload=step==Step.Unload && !course.ReleasingKit;
            if (platform.IsQuest) hands.SetFlightCue(questFlight && unload,questFlight && step is (Step.Depart or Step.Failed));
            bool inspecting=platform.IsQuest && !questFlight && (left.Inspecting(platform.questCamera.transform) ||
                right.Inspecting(platform.questCamera.transform));
            if (!inspecting) inspectStarted=-1;
            else if (inspectStarted<0) inspectStarted=now;
            bool manual=help.IsPressed() || (inspectStarted>=0 && now-inspectStarted>.3f);
            bool show = step is not (Step.Listen or Step.Unload or Step.Depart or Step.Receipt) &&
                (step==Step.Start || manual || age<5 || (waiting && age>10 && age<15));
            (Binding l,Binding r,string pc)=step switch {
                Step.Start=>(Binding.Start,Binding.None,"ENTER   Start mission     •     H   Help"),
                Step.Ground or Step.Seat=>(Binding.Move,Binding.Select,"WASD   Walk     •     Click   Select"),
                Step.Arm=>(Binding.Start,Binding.None,"ENTER   Connect and arm"),
                Step.Land=>(Binding.Precision,Binding.Lift,"Shift   Precision     •     Q   Descend"),
                Step.Failed=>(Binding.None,Binding.Retry,"R   Retry flight"),
                Step.Complete=>(Binding.None,Binding.Retry,"R   Repeat mission"),
                _=>(Binding.Move,Binding.Lift,manual ? "WASD   Move    Q/E   Lift    C   View    Space   Brake" :
                    "WASD   Move     •     E   Climb")
            };
            var eye=platform.questCamera.transform;
            var lc=platform.IsQuest ? hands.Contact(true) : TouchPart.None;
            var rc=platform.IsQuest ? hands.Contact(false) : TouchPart.None;
            bool stalled=age>=10f && !ground.Connecting;
            TouchPart nextLeft=unload || step==Step.Complete || (stalled && step is (Step.Start or Step.Arm))
                ? TouchPart.Primary : TouchPart.None;
            TouchPart nextRight=step switch {
                Step.Depart=>TouchPart.Stick,
                Step.Failed or Step.Complete=>TouchPart.Primary,
                Step.Ground or Step.Seat when stalled && ground.CanAdvanceSelection=>TouchPart.Trigger,
                _=>TouchPart.None
            };
            desktopHint.anchoredPosition=new Vector2(-193,step is Step.Fly or Step.Land ? 174 : 64);
            DrawHand(left,true,l,lc,nextLeft);
            DrawHand(right,false,r,rc,nextRight);
            void DrawHand(HandLabel label,bool leftHand,Binding binding,TouchPart actual,TouchPart next)
            {
                bool cue=platform.IsQuest && next!=TouchPart.None;
                var part=cue ? next : actual;
                label.Draw(platform.IsQuest && show ? binding : Binding.None,step,manual,eye,
                    ContactCaption(part,leftHand,step),hands.ContactPoint(leftHand,part),cue);
            }
            // A brief essential key survives loss of tracking at an input gate.
            bool lostRequiredHand=(nextLeft!=TouchPart.None && !left.Visible) ||
                (nextRight!=TouchPart.None && !right.Visible);
            bool fallback=platform.IsQuest && ((waiting && show && !left.Visible && !right.Visible) || lostRequiredHand);
            desktopHint.gameObject.SetActive((!platform.IsQuest && show) || fallback || (questFlight && show));
            if (desktopHint.gameObject.activeSelf)
                keys.text=questFlight ? step switch {
                    Step.Unload => "Left X   Unload kit 01",
                    Step.Depart => "Right stick up   Lift off for delivery 02",
                    Step.Failed => "Right A   Retry flight",
                    Step.Land => "Left grip   Precision     •     Right stick down   Descend",
                    _ => "L stick   Move      R stick   Turn / lift\nL grip   Precision      R grip   Brake      B   View"
                } : fallback ? step switch {
                    Step.Start => "Left X   Start mission",
                    Step.Seat or Step.Ground => "Right trigger   Select",
                    Step.Complete => "Right A   Repeat mission     •     Left X   Start screen",
                    _ => "Left X   Confirm"
                } : pc;
        }

        private static string ContactCaption(TouchPart part,bool left,Step step)
        {
            bool flight=step is Step.Fly or Step.Land;
            bool ground=step is Step.Ground or Step.Seat;
            return part switch {
                TouchPart.Primary when left && step==Step.Start => "X   START MISSION",
                TouchPart.Primary when left && step==Step.Arm => "X   ARM ROTORS",
                TouchPart.Primary when left && step==Step.Unload => "X   UNLOAD KIT 01",
                TouchPart.Primary when left && step==Step.Complete => "X   MISSION START",
                TouchPart.Primary when !left && step==Step.Complete => "A   REPEAT",
                TouchPart.Primary when !left && (flight || step==Step.Failed) => "A   RETRY",
                TouchPart.Secondary when left => "Y   SHOW HELP",
                TouchPart.Secondary when !left && flight => "B   CAMERA VIEW",
                TouchPart.Trigger when !left && ground => "TRIGGER   SELECT",
                TouchPart.Grip when flight => left ? "GRIP   PRECISION" : "GRIP   BRAKE",
                TouchPart.Stick when !left && step==Step.Depart => "STICK ↑   LIFT OFF",
                TouchPart.Stick when flight => left ? "STICK   MOVE" : "STICK   TURN / LIFT",
                TouchPart.Stick when ground => left ? "STICK   WALK" : "STICK   SNAP TURN",
                _ => null
            };
        }

        private void OnDestroy() { help?.Dispose(); }

        private sealed class HandLabel
        {
            private readonly Transform grip;
            private readonly RectTransform face;
            private readonly LineRenderer leader;
            private readonly LineRenderer ring;
            private readonly Text caption;
            private readonly bool isLeft;
            public bool Visible => face.gameObject.activeInHierarchy;

            public HandLabel(Transform trackedGrip,bool leftHand,Material lineMaterial)
            {
                grip=trackedGrip;
                isLeft=leftHand;
                var canvas=new GameObject(leftHand ? "Left button tooltip" : "Right button tooltip",
                    typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
                canvas.gameObject.layer=5;
                canvas.renderMode=RenderMode.WorldSpace;
                face=(RectTransform)canvas.transform;
                face.SetParent(grip,false);
                face.sizeDelta=new Vector2(250,76);
                face.localScale=Vector3.one*.00052f;
                var plate=PilotUi.Panel(face,"Button plate",PilotUi.TopLeft,0,0,250,76,PilotUi.Dark);
                PilotUi.Line(plate,"Key light",0,0,5,70,PilotUi.Mint);
                caption=PilotUi.Text(plate,"Button action",13,-4,232,68,26,PilotUi.White,true);
                caption.resizeTextForBestFit=true;
                caption.resizeTextMinSize=19;
                caption.resizeTextMaxSize=26;
                var wire=new GameObject("Button leader");
                wire.transform.SetParent(grip,false);
                wire.layer=5;
                leader=wire.AddComponent<LineRenderer>();
                leader.sharedMaterial=lineMaterial;
                leader.useWorldSpace=true;
                leader.positionCount=2;
                leader.startWidth=.0024f; leader.endWidth=.0014f;
                leader.startColor=PilotUi.Mint; leader.endColor=PilotUi.White;
                leader.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                leader.receiveShadows=false;
                leader.enabled=false;
                var highlight=new GameObject("Next action ring");
                highlight.layer=5;
                highlight.transform.SetParent(grip,false);
                ring=highlight.AddComponent<LineRenderer>();
                ring.sharedMaterial=lineMaterial;
                ring.useWorldSpace=false;
                ring.loop=true;
                ring.positionCount=24;
                ring.startWidth=ring.endWidth=.0024f;
                ring.startColor=ring.endColor=PilotUi.Amber;
                ring.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                ring.receiveShadows=false;
                for (int i=0;i<ring.positionCount;i++) {
                    float angle=2*Mathf.PI*i/ring.positionCount;
                    ring.SetPosition(i,new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)*.011f);
                }
                ring.enabled=false;
                face.gameObject.SetActive(false);
            }

            public bool Inspecting(Transform eye)
            {
                if (!grip.gameObject.activeInHierarchy) return false;
                Vector3 delta=grip.position-eye.position;
                return delta.y>-.16f && delta.sqrMagnitude>.035f && delta.sqrMagnitude<.48f &&
                    Vector3.Dot(eye.forward,delta.normalized)>.96f;
            }

            public void Draw(Binding binding,Step step,bool manual,Transform eye,string contact,Vector3 contactPoint,bool cue)
            {
                bool visible=(binding!=Binding.None || contact!=null) && grip.gameObject.activeInHierarchy;
                face.gameObject.SetActive(visible);
                leader.enabled=visible;
                ring.enabled=visible && cue;
                if (!visible) return;
                // Centres from the shipped Touch Plus meshes, in Unity grip space.
                Vector3 point=binding switch {
                    Binding.Start or Binding.Retry=>new Vector3(.0021f,.012f,.019f),
                    Binding.Select=>new Vector3(.011f,-.0265f,.026f),
                    Binding.Precision or Binding.Brake=>new Vector3(.009f,.001f,-.016f),
                    _=>new Vector3(-.0093f,.008f,.0346f)
                };
                if (!isLeft) point.x=-point.x;
                string label=binding switch {
                    Binding.Start=>step==Step.Start ? "X   START MISSION\nY   SHOW HELP" : "X   ARM ROTORS",
                    Binding.Retry=>step==Step.Complete ? "A   REPEAT" : "A   RETRY",
                    Binding.Select=>"TRIGGER   SELECT",
                    Binding.Precision=>"GRIP   PRECISION",
                    Binding.Move=>step is Step.Ground or Step.Seat ? "STICK   WALK" :
                        manual ? "STICK   MOVE\nGRIP   PRECISION" : "STICK   MOVE",
                    _=>step==Step.Land ? "STICK   DESCEND" :
                        manual ? "STICK   TURN / LIFT\nB   VIEW    GRIP   BRAKE" : "STICK   TURN / LIFT"
                };
                if (contact!=null) point=contactPoint;
                caption.text=contact ?? label;
                caption.color=cue ? PilotUi.Amber : contact!=null ? PilotUi.Mint : PilotUi.White;
                var tip=grip.TransformPoint(point);
                if (ring.enabled) {
                    var toEye=(eye.position-tip).normalized;
                    ring.transform.SetPositionAndRotation(tip+toEye*.012f,Quaternion.LookRotation(toEye,eye.up));
                    ring.transform.localScale=Vector3.one*(1f+.17f*Mathf.Sin(Time.unscaledTime*4f));
                }
                var offset=eye.right*(isLeft ? -.082f : .082f)+eye.up*.052f;
                face.position=tip+offset;
                face.rotation=Quaternion.LookRotation(face.position-eye.position,eye.up);
                leader.SetPosition(0,tip);
                leader.SetPosition(1,face.position+face.right*(isLeft ? .048f : -.048f)-face.up*.016f);
            }
        }
    }
}
