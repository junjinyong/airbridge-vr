using AirBridge.Mission;
using AirBridge.VR;
using UnityEngine;
using UnityEngine.UI;
using static AirBridge.UI.PilotUi;

namespace AirBridge.UI
{
    internal enum PilotLesson { None, Lift, Precision }

    /// <summary>Solgae's field display uses the same flight data on desktop and both Quest eyes.</summary>
    [DefaultExecutionOrder(20)]
    public sealed class MountainHud : MonoBehaviour
    {
        public MountainCourse course;
        public GroundRescuePlayer player;
        public FlightQuestPresentation presentation;
        public Texture chartTexture;
        public Texture2D radioFace;
        private Text phaseName, objective, message, keyPrompt, heading, weatherText;
        private Text modeLabel, firstCaption, firstValue, heightValue, timeValue;
        private RectTransform dispatch, map, instruments, weather, rateTape, windArrow, context;
        private RectTransform flightClock, failure, success;
        private RectTransform supplyCard;
        private Text supplyName, supplyPurpose;
        private RectTransform hazardCanvas;
        private MountainHazardFrame flockFrame, wireFrame;
        private Text failureCause, failureAction, deliveredResult, timeResult, batteryResult, firstTouchdown, finalTouchdown;
        private Text telemetry;
        private Image radioHold;
        private Image ratePointer, settle;
        private RectTransform reticle;
        private MountainChart chart;
        private CameraRain droplets;
        private SkipPrompt dispatchHold, freeHold;
        private ChallengeHud challengeHud;
        private FlightCamera cameraView;
        private FlightInput pilot;
        private PilotTransmitter transmitter;
        private PilotTrainingPanel tutorial;
        private TrainingGateCue gateCue;
        private PilotInputOverlay inputs;
        private RectTransform lessonPanel;
        private Text lessonInput, lessonPayload;
        private PilotLesson shownLesson;
        private bool tookOff, practicedDescent, lessonForQuest;
        private CanvasGroup radioOpacity;
        private RectTransform radioDeck;
        private float sideShift = float.NaN;
        private bool questLayout, flyingLayout;
        private float nextPaint;
        private RescuePhase paintedPhase;
        private FlightState paintedFlightState;
        public bool LandingMode { get; private set; }
        public PilotStationLink StationLink { get; private set; }

        private void Start()
        {
            var canvas=presentation.hud.transform;
            cameraView=presentation.desktopCamera.GetComponent<FlightCamera>();
            pilot=FindFirstObjectByType<FlightInput>(FindObjectsInactive.Include);
            var topCenter = new Vector2(.5f,1f);
            var bottomCenter = new Vector2(.5f,0f);
            var lens=Rect(canvas,"FPV lens rain",TopLeft,0,0,0,0);
            lens.anchorMin=Vector2.zero; lens.anchorMax=Vector2.one;
            lens.offsetMin=lens.offsetMax=Vector2.zero;
            droplets=lens.gameObject.AddComponent<CameraRain>();
            droplets.raycastTarget=false;
            hazardCanvas = (RectTransform)canvas;
            var screenCenter = new Vector2(.5f,.5f);
            flockFrame = HazardFrame("Flock warning frame", "! FLOCK");
            wireFrame = HazardFrame("Wire warning frame", "! WIRES");

            MountainHazardFrame HazardFrame(string name, string caption)
            {
                var rect = Rect(canvas,name,screenCenter,0,0,0,0);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.pivot = screenCenter;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                var frame = rect.gameObject.AddComponent<MountainHazardFrame>();
                frame.raycastTarget = false;
                frame.SetBadge(caption);
                rect.gameObject.SetActive(false);
                return frame;
            }
            const float radioWidth=268f;
            float radioHeight=radioWidth*radioFace.height/radioFace.width;
            radioDeck=Rect(canvas,"Pilot radio",bottomCenter,-radioWidth/2,radioHeight+36,radioWidth,radioHeight);
            radioOpacity=radioDeck.gameObject.AddComponent<CanvasGroup>();
            var face=radioDeck.gameObject.AddComponent<PilotRadioFace>();
            face.texture=radioFace;
            face.raycastTarget=false;
            var gimbals=Rect(radioDeck,"Transmitter controls",TopLeft,0,0,radioWidth,radioHeight);
            transmitter=gimbals.gameObject.AddComponent<PilotTransmitter>();
            transmitter.Bind(pilot, face);
            radioHold=Line(radioDeck,"Radio hold",0,1,0,3,Mint);
            var title=Panel(canvas,"Mission",topCenter,-175,-96,350,55,Glass);
            phaseName=Text(title,"Call sign",4,-2,342,20,14,Mint,true);
            objective=Text(title,"Objective",5,-22,340,29,22,White,true);
            phaseName.alignment=objective.alignment=TextAnchor.MiddleCenter;

            flightClock=Rect(canvas,"Flight clock",screenCenter,-65,89,130,35);
            timeValue=Text(flightClock,"Time left",0,0,130,35,27,White,true);
            timeValue.alignment=TextAnchor.MiddleCenter;
            var clockOutline=timeValue.gameObject.AddComponent<Outline>();
            clockOutline.effectColor=new Color32(8,17,20,175);
            clockOutline.effectDistance=new Vector2(1.25f,-1.25f);

            dispatch=Rect(canvas,"Dispatch caption",bottomCenter,-243,267,486,74);
            message=Text(dispatch,"Radio message",13,-3,460,67,18,White);
            var captionOutline=message.gameObject.AddComponent<Outline>();
            captionOutline.effectColor=new Color32(10,20,25,230);
            captionOutline.effectDistance=new Vector2(1.5f,-1.5f);
            message.alignment=TextAnchor.MiddleCenter;
            message.resizeTextForBestFit=true;
            message.resizeTextMinSize=15;
            message.resizeTextMaxSize=18;

            CreateResultPanels(canvas, screenCenter);
            lessonPanel=Panel(canvas,"Flight coaching",screenCenter,-238,-23,476,57,Dark);
            lessonInput=CenteredLabel(lessonPanel,"Current pilot input",8,-3,460,24,17,Amber);
            lessonPayload=CenteredLabel(lessonPanel,"Payload effect",8,-28,460,23,16,White);
            lessonPayload.text="Two kits make the aircraft slower to climb and accelerate.";
            lessonPanel.gameObject.SetActive(false);

            map=Panel(canvas,"Navigation",new Vector2(1,.5f),-329,94,179,170,Glass);
            heading=Text(map,"Heading",9,-4,164,20,14,Mint,true);
            var terrain=Rect(map,"Contour map",TopLeft,8,-28,163,131);
            var image=terrain.gameObject.AddComponent<RawImage>();
            image.texture=chartTexture; image.raycastTarget=false;
            chart=Rect(terrain,"Search area and aircraft",TopLeft,0,0,163,131).gameObject.AddComponent<MountainChart>();
            chart.course=course;
            chart.raycastTarget=false;
            terrain.gameObject.AddComponent<RectMask2D>();

            instruments=Panel(canvas,"Flight instruments",new Vector2(0,.5f),151,64,217,106,Glass);
            modeLabel=Text(instruments,"Instrument mode",8,-3,200,17,13,Mint,true);
            firstCaption=Text(instruments,"Motion units",12,-24,122,16,13,Muted,true);
            firstValue=Text(instruments,"Motion value",12,-38,114,35,28,White,true);
            Line(instruments,"Divider one",111,-24,1,43,Muted);
            Text(instruments,"Altitude units",122,-24,91,16,13,Muted,true).text="HEIGHT (m)";
            heightValue=Text(instruments,"Height above ground",122,-38,90,35,28,White,true);
            settle=Line(instruments,"Stable ground contact",9,-77,0,3,Mint);
            telemetry=Text(instruments,"Simulated battery and signal",8,-83,200,19,12,White,true);

            rateTape=Panel(canvas,"Vertical speed scale",new Vector2(0,.5f),151,-48,217,31,Glass);
            Text(rateTape,"Scale legend",8,-3,96,24,12,Mint,true).text="DESCENT (m/s)";
            Line(rateTape,"Scale",103,-17,101,2,Muted);
            for (int i=0;i<=8;i++)
                Line(rateTape,"Tick",103+i*12.625f,-11,1,i%2==0 ? 12 : 7,i<4 ? Mint : Amber);
            ratePointer=Line(rateTape,"Descent needle",103,-6,3,21,White);

            weather=Panel(canvas,"Flight advisory",topCenter,-128.5f,-159,257,33,Glass);
            var shaft=Rect(weather,"Wind bearing",TopLeft,18,-16,1,1);
            windArrow=shaft;
            Line(shaft,"Shaft",-1,8,2,17,Amber);
            var wing1=Line(shaft,"Tip left",-1,8,2,7,Amber).rectTransform;
            var wing2=Line(shaft,"Tip right",-1,8,2,7,Amber).rectTransform;
            wing1.localRotation=Quaternion.Euler(0,0,-38); wing2.localRotation=Quaternion.Euler(0,0,38);
            weatherText=Text(weather,"Advisory",0,-3,257,26,15,Amber,true);
            weatherText.alignment=TextAnchor.MiddleCenter;

            context=Panel(canvas,"Interaction",new Vector2(.5f,.5f),-147,-36,294,32,Dark);
            keyPrompt=Text(context,"Interaction target",4,-2,286,27,17,White,true);
            keyPrompt.alignment=TextAnchor.MiddleCenter;
            supplyCard=Panel(canvas,"Supply card",screenCenter,-188,-30,376,54,Dark);
            supplyName=Text(supplyCard,"Supply name",8,-2,360,25,18,Mint,true);
            supplyPurpose=Text(supplyCard,"Supply purpose",8,-27,360,23,16,White);
            supplyName.alignment=supplyPurpose.alignment=TextAnchor.MiddleCenter;
            reticle=Rect(canvas,"Desktop reticle",new Vector2(.5f,.5f),0,0,0,0);
            var outline=new Color32(12,17,20,245);
            Line(reticle,"Horizontal outline",-16,4,32,8,outline);
            Line(reticle,"Vertical outline",-4,16,8,32,outline);
            Line(reticle,"Horizontal stroke",-14,2,28,4,Color.white);
            Line(reticle,"Vertical stroke",-2,14,4,28,Color.white);

            freeHold=SkipPrompt.Create(canvas,"Free flight skip");
            dispatchHold=SkipPrompt.Create(canvas, "Dispatch hold");
            gameObject.AddComponent<PilotFlightInstruments>().Initialize((RectTransform)canvas,course,presentation,cameraView);
            // Instruments insert the attitude ladder at the back. The lens is behind that too.
            lens.SetAsFirstSibling();
            var hints=gameObject.AddComponent<PilotControlHints>();
            hints.Initialize(course,player,presentation,radioDeck.gameObject);
            tutorial=new PilotTrainingPanel(canvas);
            inputs=PilotInputOverlay.Create(canvas);
            var cue = Rect(canvas,"Tutorial gate bearing",screenCenter,0,0,48,48);
            cue.pivot = screenCenter;
            gateCue = cue.gameObject.AddComponent<TrainingGateCue>();
            gateCue.Bind(hazardCanvas,tutorial.Header,tutorial.Data,inputs.rectTransform,instruments,rateTape,
                radioDeck,canvas.Find("Aircraft heading") as RectTransform);
            challengeHud=new ChallengeHud(canvas,player.hands,pilot);
            StationLink=gameObject.AddComponent<PilotStationLink>();
            StationLink.Initialize(course.scenario,cameraView,presentation);
            player.StationLink=StationLink;
            foreach (var graphic in canvas.GetComponentsInChildren<Graphic>(true))
                graphic.material=presentation.questHudMaterial;
            Paint();
        }

        private void CreateResultPanels(Transform canvas, Vector2 center)
        {
            failure = Panel(canvas, "Flight failure result", center, -250, 65, 500, 130, Dark);
            CenteredLabel(failure, "Failure title", 0, -7, 500, 39, 29, Amber).text = "MISSION INTERRUPTED";
            Line(failure, "Failure divider", 20, -48, 460, 1, Amber);
            Text(failure, "Cause label", 22, -58, 94, 23, 14, Muted, true).text = "CAUSE";
            Text(failure, "Action label", 22, -88, 94, 23, 14, Muted, true).text = "NEXT TRY";
            failureCause = Text(failure, "Failure cause", 118, -58, 360, 23, 18, White, true);
            failureAction = Text(failure, "Failure action", 118, -88, 360, 23, 18, White);

            success = Panel(canvas, "Delivery result", center, -244, 96, 488, 192, Dark);
            CenteredLabel(success, "Delivery result title", 0, -7, 488, 40, 30, Mint).text = "DELIVERY SUCCESSFUL";
            Line(success, "Delivery divider", 18, -52, 452, 1, Mint);
            deliveredResult = Metric("Deliveries", "DELIVERIES", 18, -61, 144);
            timeResult = Metric("Mission time", "MISSION TIME", 162, -61, 164);
            batteryResult = Metric("Final battery", "FINAL BATTERY", 326, -61, 144);
            CenteredLabel(success, "Mission time interval", 147, -108, 194, 17, 13, Muted).text = "Liftoff to final landing";
            Line(success, "Touchdown divider", 18, -132, 452, 1, Muted);
            firstTouchdown = Metric("First touchdown speed", "YARD 01 TOUCHDOWN", 18, -139, 226);
            finalTouchdown = Metric("Final touchdown speed", "FINAL YARD TOUCHDOWN", 244, -139, 226);
            firstTouchdown.transform.parent.gameObject.SetActive(course.HasFirstDelivery);

            Text Metric(string name, string caption, float x, float y, float width)
            {
                var column = Rect(success, name, TopLeft, x, y, width, 46);
                CenteredLabel(column, name + " label", 0, 0, width, 18, 14, Muted).text = caption;
                return CenteredLabel(column, name + " value", 0, -17, width, 31, 25, White);
            }
        }

        private static Text CenteredLabel(Transform panel, string name, float x, float y, float width,
            float height, int size, Color color)
        {
            var label = Text(panel, name, x, y, width, height, size, color, true);
            label.alignment = TextAnchor.MiddleCenter;
            return label;
        }

        private void PaintResult(FlightMission flight, bool failed, bool completed)
        {
            failure.gameObject.SetActive(failed);
            success.gameObject.SetActive(completed);
            if (failed)
            {
                (failureCause.text, failureAction.text) = flight.FailureCause switch
                {
                    FlightFailureCause.BirdStrike => ("Bird strike", "Cross below the flock through the low gate."),
                    FlightFailureCause.PowerLine => ("Power line encounter", "Use the bypass to the right of the towers."),
                    FlightFailureCause.HardLanding => ("Touchdown speed exceeded the limit", "Brake and descend in precision mode."),
                    FlightFailureCause.TimeExpired => ("Delivery time expired", "Follow the route early and watch the timer."),
                    FlightFailureCause.OutOfBounds => (flight.Outcome, "Stay inside the mapped training area."),
                    FlightFailureCause.BelowTerrain => (flight.Outcome, "Keep clearance above the ground."),
                    FlightFailureCause.AltitudeLimit => (flight.Outcome, "Stay below the training ceiling."),
                    FlightFailureCause.ObstacleCollision or FlightFailureCause.Collision =>
                        (flight.Outcome, "Slow down and leave room around obstacles."),
                    _ => (flight.Outcome, "Retry from the launch pad.")
                };
            }
            if (!completed) return;
            int seconds = Mathf.FloorToInt(flight.Elapsed);
            deliveredResult.text = $"{course.DeliveredCount}/{course.scenario.RequestedQuantity}";
            timeResult.text = $"{seconds / 60}:{seconds % 60:00}";
            batteryResult.text = $"{Mathf.RoundToInt(course.Telemetry.Battery * 100)}%";
            firstTouchdown.text = TouchdownText(flight.FirstTouchdownSpeed);
            finalTouchdown.text = TouchdownText(flight.FinalTouchdownSpeed);
        }

        private static string TouchdownText(float? speed) => speed is float value ? $"{value:0.00} m/s" : "—";

        private void Update()
        {
            if (!objective) return;
            dispatchHold.Show(player.DispatchSkipProgress, presentation.IsQuest, course.scenario.Phase == RescuePhase.ListenToReport);
            tutorial.Paint(course.flight,presentation.IsQuest,course.scenario.Options.LargeCaptions);
            var game = course.flight.Challenge;
            freeHold.Show(game?.SkipProgress ?? 0,presentation.IsQuest,game?.Phase==ChallengePhase.FreeFlight,
                presentation.IsQuest ? 225 : 175);
            challengeHud.Paint(course.flight,presentation.IsQuest);
            PaintLesson();
            if (Time.unscaledTime < nextPaint && paintedPhase == course.scenario.Phase &&
                paintedFlightState == course.flight.State) return;
            nextPaint=Time.unscaledTime+.09f;
            Paint();
        }

        private void PaintLesson()
        {
            var flight = course.flight;
            if (flight.State == FlightState.Ready || flight.AwaitingLift)
                tookOff = practicedDescent = false;
            var lesson = CurrentLesson(flight);
            transmitter.SetDrill(flight.Training?.Recommended ?? PadDrill.Off);
            bool quest = presentation.IsQuest;
            if (shownLesson == lesson && lessonForQuest == quest) return;
            shownLesson = lesson;
            lessonForQuest = quest;
            transmitter.SetLesson(quest ? lesson : PilotLesson.None);
            lessonPanel.gameObject.SetActive(lesson != PilotLesson.None);
            lessonPayload.gameObject.SetActive(!flight.Practicing && lesson == PilotLesson.Lift && course.HasFirstDelivery);
            lessonPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, lessonPayload.gameObject.activeSelf ? 57 : 32);
            lessonInput.text = lesson switch
            {
                PilotLesson.Lift => quest ? "RIGHT STICK ↑  →  LIFT OFF" : "E  →  LIFT OFF",
                PilotLesson.Precision => quest ? "LEFT GRIP + RIGHT STICK ↓  →  SLOW DESCENT" : "LEFT SHIFT + Q  →  SLOW DESCENT",
                _ => string.Empty
            };
        }

        private PilotLesson CurrentLesson(FlightMission flight)
        {
            if (!pilot || course.scenario.Phase != RescuePhase.Flying || flight.State != FlightState.Flying ||
                flight.AwaitingDeparture || course.DeliveredCount > 0 || player.ResetHeld)
                return PilotLesson.None;

            if (flight.Practicing || flight.InChallenge) return PilotLesson.None;
            if (course.Searching && !practicedDescent && flight.Distance <= 28f && flight.HeightAboveGround < 14f)
            {
                practicedDescent = pilot.Precision && flight.controller.Command.y < -.02f;
                return practicedDescent ? PilotLesson.None : PilotLesson.Precision;
            }

            tookOff |= flight.HeightAboveGround >= 1.2f ||
                MountainCourse.Plan(flight.transform.position - flight.launch.position).sqrMagnitude > 18f * 18f;
            return tookOff ? PilotLesson.None : PilotLesson.Lift;
        }

        private void PlaceReadouts(bool air)
        {
            bool quest=presentation.IsQuest;
            float shift=quest ? -22f : Mathf.Clamp((1280f-hazardCanvas.rect.width)*.5f,0f,142f);
            if (sideShift == shift && questLayout == quest && flyingLayout == air) return;
            sideShift=shift;
            questLayout=quest;
            flyingLayout=air;
            // Only reposition information panels. The world horizon, nose and
            // hazard projections depend on the original tracking-space canvas.
            float drop=quest ? 2f*QuestPitchStep : 0f;
            instruments.anchoredPosition=new Vector2(151f-shift,64f-drop);
            rateTape.anchoredPosition=new Vector2(151f-shift,-48f-drop);
            radioDeck.anchoredPosition=new Vector2(-radioDeck.rect.width/2,
                radioDeck.rect.height+36f-(quest ? QuestControlDrop : 0f));
            map.anchoredPosition=new Vector2(-329f+shift,quest ? 80f-drop : 94f);
            // Leave the middle of the ladder visible. Wrap long flight objectives
            // above the lift cue instead of scaling the type down to one line.
            bool compact=quest && air;
            var title=(RectTransform)objective.transform.parent;
            title.sizeDelta=compact ? new Vector2(272,80) : new Vector2(350,55);
            title.anchoredPosition=compact ? new Vector2(QuestObjectiveCenterX-title.rect.width/2,-326) :
                new Vector2(-175,quest ? -188 : -96);
            phaseName.rectTransform.sizeDelta=new Vector2(title.rect.width-8,20);
            objective.rectTransform.sizeDelta=new Vector2(title.rect.width-10,compact ? 56 : 29);
            objective.fontSize=compact ? 23 : 22;
            lessonPanel.anchoredPosition=new Vector2(-238,quest ? -57 : -23);
            flightClock.anchoredPosition=quest ? new Vector2(198,151) : new Vector2(-65,89);
            weather.anchoredPosition=new Vector2(-128.5f,quest ? -263 : -159);
        }

        private void Paint()
        {
            var mission=course.scenario;
            var flight=course.flight;
            var phase=mission.Phase;
            PlaceReadouts(phase==RescuePhase.Flying);
            paintedPhase=phase;
            paintedFlightState=flight.State;
            bool air=phase==RescuePhase.Flying && flight.Challenge?.Phase!=ChallengePhase.Results;
            bool firstReceipt=phase==RescuePhase.WitnessFirstCollection;
            bool observing=firstReceipt || phase is RescuePhase.WitnessCollection or RescuePhase.Complete;
            bool failed=air && flight.State==FlightState.Failed;
            droplets.Sample(air && !failed ? course.RainIntensity*(cameraView.IsThirdPerson ? .85f : 1) : 0);
            bool parked=air && flight.State==FlightState.ParkedForDelivery;
            bool staged=air && flight.AwaitingDeparture;
            LandingMode=air && !failed && !parked && !staged && (flight.Practicing
                ? flight.Training.Landing
                : (flight.InChallenge ? flight.LandingCleared && flight.Distance<22 : course.Searching) && flight.HeightAboveGround<14);
            bool showingControls=pilot && (shownLesson!=PilotLesson.None || pilot.Precision || pilot.Braking || pilot.RadioHold > 0f || staged || parked);
            radioOpacity.alpha=showingControls ? .9f : .59f;
            radioHold.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,268f*(pilot ? pilot.RadioHold : 0f));
            flightClock.gameObject.SetActive((air && !failed && !flight.Practicing && !flight.InChallenge) || firstReceipt);
            int seconds=Mathf.CeilToInt(flight.TimeLeft);
            timeValue.text=$"{seconds/60}:{seconds%60:00}";
            Color32 clockTint=seconds<=30 ? Amber : White;
            clockTint.a=seconds<=30 ? (byte)220 : (byte)184;
            timeValue.color=clockTint;
            PaintResult(flight, failed && !flight.Practicing && !flight.InChallenge, phase==RescuePhase.Complete);
            string caption=null;
            string title=phase switch {
                RescuePhase.ChooseExercise=>"Emergency Drone Center",
                RescuePhase.OperatorBriefing=>"Mission briefing",
                RescuePhase.AnswerPhone=>"Answer 119 dispatch",
                RescuePhase.ListenToReport=>"Incoming order",
                RescuePhase.CollectSupply when mission.ChoosingFirstSupply=>"Select supplies for delivery 01",
                RescuePhase.CollectSupply=>$"Select the {mission.SupplyLabel}",
                RescuePhase.LoadSupply=>"Load the aircraft",
                RescuePhase.ReadyToFly=>"Take the pilot seat",
                RescuePhase.PilotBriefing=>"Connect to aircraft",
                RescuePhase.Flying when failed=>"Retry from launch",
                RescuePhase.Flying when parked=>course.ReleasingKit ? "Lowering blanket kit" : "Unload the first kit",
                RescuePhase.Flying when staged=>questLayout ? "Lift off for\ndelivery 02" : "Lift off for delivery 02",
                RescuePhase.Flying when course.ReturningToValley=>questLayout ? "Return to the\nvalley gate" : "Return to the valley gate",
                RescuePhase.Flying when course.ApproachingValley=>questLayout ? "Descend to the\namber gate" : "Descend to the amber gate",
                RescuePhase.Flying when course.wireBypassMarker && course.wireBypassMarker.activeSelf=>
                    questLayout ? "Pass right of\nthe power lines" : "Pass right of the power lines",
                RescuePhase.Flying when LandingMode=>"Land in the yard",
                RescuePhase.Flying when course.Searching && course.DeliveredCount==0=>"Find the farmyard",
                RescuePhase.Flying when course.Searching=>questLayout ? "Find the waving\nresident" : "Find the waving resident",
                RescuePhase.Flying when flight.HeightAboveGround < 1.2f=>"Raise the aircraft",
                RescuePhase.Flying=>"Fly to Solgae",
                RescuePhase.WitnessFirstCollection when course.ReleasingKit=>"Unloading blanket kit",
                RescuePhase.WitnessFirstCollection=>"Resident collecting blanket kit",
                RescuePhase.WitnessCollection=>"Resident collecting kit",
                RescuePhase.Complete=>"Replay or return to start",
                _=>"Delivery confirmed"
            };
            objective.transform.parent.gameObject.SetActive(phase != RescuePhase.ChooseExercise && !flight.Practicing && !flight.InChallenge);
            objective.text=title;
            int step=observing ? 4 :
                air && course.Searching ? 3 : air || phase==RescuePhase.PilotBriefing ? 2 : 1;
            string stage=step==1 ? "DISPATCH" : step==3 ? "VISUAL SEARCH" : step==4 ? "RECEIPT" :
                air ? "FLIGHT" : "PILOT LINK";
            phaseName.text=$"AIRBRIDGE  |  {stage}  |  {course.DeliveredCount}/{course.scenario.RequestedQuantity}";
            if (phase==RescuePhase.ListenToReport) caption=mission.ReportSubtitle;
            else if (phase==RescuePhase.CollectSupply) caption=mission.Feedback;
            else if (phase==RescuePhase.OperatorBriefing) caption=course.Radio?.Caption;
            else if (parked) caption=course.ReleasingKit ? "UNLOADING" : null;
            else if (staged) caption="1/2 DELIVERED";
            else if ((air && !failed) || firstReceipt) caption=course.Radio?.Caption;
            var captionAnchor = new Vector2(.5f, parked || staged ? 1f : 0f);
            dispatch.anchorMin = dispatch.anchorMax = captionAnchor;
            float captionY = air && presentation.IsQuest ? 234f : 267f;
            if (parked || staged) captionY = presentation.IsQuest ? -264f : -164f;
            dispatch.anchoredPosition = new Vector2(-243, captionY);
            dispatch.gameObject.SetActive(!string.IsNullOrEmpty(caption));
            if (caption!=null)
            {
                bool large = mission.Options.LargeCaptions;
                message.resizeTextMaxSize = large ? 23 : 18;
                message.resizeTextMinSize = large ? 18 : 15;
                message.rectTransform.sizeDelta = large ? new Vector2(534,110) : new Vector2(460,67);
                message.rectTransform.anchoredPosition = new Vector2(large ? -24 : 13,-3);
                message.text=caption;
            }
            var prompt=player.TargetPrompt;
            bool inspectingSupply=phase==RescuePhase.CollectSupply && !string.IsNullOrEmpty(player.TargetSupplyPurpose);
            supplyCard.gameObject.SetActive(inspectingSupply);
            if (inspectingSupply)
            {
                supplyName.text=prompt;
                supplyPurpose.text=player.TargetSupplyPurpose;
            }
            context.gameObject.SetActive(!flight.InChallenge && !air && !observing && phase!=RescuePhase.PilotBriefing &&
                !inspectingSupply && !string.IsNullOrEmpty(prompt));
            keyPrompt.text=prompt;
            reticle.gameObject.SetActive(!presentation.IsQuest && !flight.InChallenge && !air && !observing && phase is not
                (RescuePhase.ChooseExercise or RescuePhase.PilotBriefing));
            map.gameObject.SetActive(air && !failed && !flight.Practicing);
            instruments.gameObject.SetActive(air && !failed);
            rateTape.gameObject.SetActive(LandingMode);

            bool showAdvisory=air && !failed;
            bool flock=showAdvisory && course.FlockWarningActive;
            bool wires=showAdvisory && course.WireWarningActive;
            bool hazardClose=flock || wires;
            var advisory=showAdvisory && !course.Searching ? course.AdvisoryKind : MountainCourse.FlightAdvisory.None;
            bool windy=advisory==MountainCourse.FlightAdvisory.Crosswind && !hazardClose;
            bool showWeather=windy || advisory==MountainCourse.FlightAdvisory.Rain;
            weather.gameObject.SetActive(showWeather || hazardClose);
            windArrow.gameObject.SetActive(windy);
            if (showWeather || hazardClose)
            {
                bool flockFirst=flock && (!wires ||
                    course.FlockBounds.SqrDistance(flight.transform.position)<=course.WireBounds.SqrDistance(flight.transform.position));
                weatherText.rectTransform.anchoredPosition=new Vector2(windy ? 27 : 0,-3);
                weatherText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,windy ? 230 : 257);
                weatherText.text=hazardClose ? (flockFirst ? "FLOCK NEARBY   |   CROSS BELOW" : "WIRES NEARBY   |   PASS RIGHT") :
                    windy ? (course.GustLoad>.65f ? "LIFT LOSS   |   BRAKE" : course.Crosswind>2 ? "CROSSWIND   |   STRONG" : "CROSSWIND   |   LIGHT") : course.Advisory;
                windArrow.localRotation=Quaternion.Euler(0,0,flight.transform.eulerAngles.y-90);
            }
            if (!air || failed) return;
            if (!flight.Practicing) chart.SetVerticesDirty();
            var signal=course.Telemetry;
            heading.text=signal.MapFix switch
            {
                MountainMapFix.Unavailable=>"N ↑  |  NO RELIABLE FIX",
                MountainMapFix.Estimated=>"N ↑  |  POSITION EST.",
                _ when signal.LinkWeak=>$"N ↑  |  LINK WEAK  {Mathf.FloorToInt(flight.Elapsed-signal.MapSampleTime)}s",
                _=>"N ↑  |  SOLGAE"
            };
            telemetry.color=signal.LinkWeak || signal.Battery<=.24f || signal.Satellites<6 ? Amber : White;
            telemetry.text=$"{(signal.Battery<=.24f ? "LOW" : "BAT")} {Mathf.RoundToInt(signal.Battery*100)}%   GPS {signal.Satellites}   LINK {Mathf.RoundToInt(signal.Strength)}";
            var velocity=flight.Body.linearVelocity;
            modeLabel.text=LandingMode ? "APPROACH    |    PRECISION" : "AIRCRAFT 01    |    TELEMETRY";
            firstCaption.text=LandingMode ? "VERTICAL (m/s)" : "SPEED (m/s)";
            firstValue.text=LandingMode ? velocity.y.ToString("+0.0;-0.0;0.0") : new Vector2(velocity.x,velocity.z).magnitude.ToString("0.0");
            firstValue.color=LandingMode && -velocity.y>flight.maximumLandingImpact ? Amber : White;
            heightValue.text=flight.HeightAboveGround.ToString("0.0");
            if (LandingMode)
            {
                ratePointer.rectTransform.anchoredPosition=new Vector2(103+101*Mathf.Clamp01(-velocity.y/4f),-6);
                ratePointer.color=firstValue.color;
            }
            settle.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,199*Mathf.Clamp01(flight.LandingProgress/flight.landingHoldSeconds));
        }

        private void LateUpdate()
        {
            if (!hazardCanvas) return;
            // PilotControlHints selects the 3D models earlier in this same LateUpdate.
            inputs.Paint(course.scenario,presentation.IsQuest,player.hands && player.hands.UsesHandModels);
            gateCue.Track(course.flight,presentation);
            var camera=presentation.IsQuest ? presentation.questCamera : presentation.desktopCamera;
            bool flying=course.scenario.Phase==RescuePhase.Flying && course.flight.State==FlightState.Flying;
            if (flying && course.FlockWarningActive)
                flockFrame.Track(camera,course.BirdFootprints,hazardCanvas,presentation.IsQuest);
            else flockFrame.gameObject.SetActive(false);
            if (flying && course.WireWarningActive)
                wireFrame.Track(camera,course.WireFootprints,hazardCanvas,presentation.IsQuest);
            else wireFrame.gameObject.SetActive(false);
        }
    }
}
