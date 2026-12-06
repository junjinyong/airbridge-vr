using AirBridge.Mission;
using AirBridge.VR;
using UnityEngine;
using UnityEngine.UI;
using static AirBridge.UI.PilotUi;

namespace AirBridge.UI
{
    /// <summary>Solgae's field display uses the same flight data on desktop and both Quest eyes.</summary>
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
        private Image ratePointer, settle;
        private RectTransform reticle;
        private MountainChart chart;
        private CameraRain droplets;
        private RectTransform radioDeck;
        private FlightCamera cameraView;
        private float nextPaint;
        private bool wasSearching;
        private float searchBeganAt;
        public bool LandingMode { get; private set; }
        public PilotStationLink StationLink { get; private set; }

        private void Start()
        {
            var canvas=presentation.hud.transform;
            cameraView=presentation.desktopCamera.GetComponent<FlightCamera>();
            var lens=Rect(canvas,"FPV lens rain",TopLeft,0,0,0,0);
            lens.anchorMin=Vector2.zero; lens.anchorMax=Vector2.one;
            lens.offsetMin=lens.offsetMax=Vector2.zero;
            droplets=lens.gameObject.AddComponent<CameraRain>();
            droplets.raycastTarget=false;
            const float radioWidth=268f;
            float radioHeight=radioWidth*radioFace.height/radioFace.width;
            radioDeck=Rect(canvas,"Pilot radio",new Vector2(.5f,0),-radioWidth/2,radioHeight+5,radioWidth,radioHeight);
            var face=radioDeck.gameObject.AddComponent<PilotRadioFace>();
            face.texture=radioFace;
            face.raycastTarget=false;
            var gimbals=Rect(radioDeck,"Transmitter controls",TopLeft,0,0,radioWidth,radioHeight);
            var transmitter=gimbals.gameObject.AddComponent<PilotTransmitter>();
            transmitter.Bind(FindFirstObjectByType<FlightInput>(FindObjectsInactive.Include), face);
            var title=Panel(canvas,"Mission",TopLeft,23,-21,312,65,Glass);
            Line(title,"Status edge",0,-3,3,54,Mint);
            phaseName=Text(title,"Call sign",13,-4,288,21,14,Mint,true);
            objective=Text(title,"Objective",13,-25,288,32,24,White,true);

            dispatch=Panel(canvas,"Dispatch caption",TopLeft,23,-93,409,89,Dark);
            Line(dispatch,"Radio signal",0,-2,3,77,Mint);
            message=Text(dispatch,"Radio message",13,-5,383,76,18,White);

            map=Panel(canvas,"Navigation",TopRight,-201,-21,179,170,Glass);
            heading=Text(map,"Heading",9,-4,164,20,14,Mint,true);
            var terrain=Rect(map,"Contour map",TopLeft,8,-28,163,131);
            var image=terrain.gameObject.AddComponent<RawImage>();
            image.texture=chartTexture; image.raycastTarget=false;
            chart=Rect(terrain,"Search area and aircraft",TopLeft,0,0,163,131).gameObject.AddComponent<MountainChart>();
            chart.course=course;
            chart.raycastTarget=false;

            instruments=Panel(canvas,"Flight instruments",BottomLeft,23,104,353,82,Glass);
            modeLabel=Text(instruments,"Instrument mode",12,-3,325,17,13,Mint,true);
            firstCaption=Text(instruments,"Motion units",12,-24,122,16,13,Muted,true);
            firstValue=Text(instruments,"Motion value",12,-38,114,35,28,White,true);
            Line(instruments,"Divider one",137,-24,1,43,Muted);
            Text(instruments,"Altitude units",150,-24,96,16,13,Muted,true).text="HEIGHT  /  m";
            heightValue=Text(instruments,"Height above ground",150,-38,92,35,28,White,true);
            Line(instruments,"Divider two",247,-24,1,43,Muted);
            Text(instruments,"Clock units",261,-24,83,16,13,Muted,true).text="TIME LEFT";
            timeValue=Text(instruments,"Flight clock",261,-38,79,35,25,White,true);
            settle=Line(instruments,"Stable ground contact",9,-77,0,3,Mint);

            rateTape=Panel(canvas,"Vertical speed scale",BottomLeft,23,140,353,31,Glass);
            Text(rateTape,"Scale legend",11,-3,109,24,14,Mint,true).text="DESCENT  m/s";
            Line(rateTape,"Scale",125,-17,207,2,Muted);
            for (int i=0;i<=8;i++)
                Line(rateTape,"Tick",125+i*25.875f,-11,1,i%2==0 ? 12 : 7,i<4 ? Mint : Amber);
            ratePointer=Line(rateTape,"Descent needle",125,-6,3,21,White);

            weather=Panel(canvas,"Flight advisory",TopLeft,23,-92,257,33,Glass);
            var shaft=Rect(weather,"Wind bearing",TopLeft,18,-16,1,1);
            windArrow=shaft;
            Line(shaft,"Shaft",-1,8,2,17,Amber);
            var wing1=Line(shaft,"Tip left",-1,8,2,7,Amber).rectTransform;
            var wing2=Line(shaft,"Tip right",-1,8,2,7,Amber).rectTransform;
            wing1.localRotation=Quaternion.Euler(0,0,-38); wing2.localRotation=Quaternion.Euler(0,0,38);
            weatherText=Text(weather,"Advisory",33,-3,218,26,15,Amber,true);

            context=Panel(canvas,"Interaction",new Vector2(.5f,.5f),-147,-36,294,32,Dark);
            keyPrompt=Text(context,"Interaction target",4,-2,286,27,17,White,true);
            keyPrompt.alignment=TextAnchor.MiddleCenter;
            reticle=Rect(canvas,"Desktop reticle",new Vector2(.5f,.5f),0,0,0,0);
            var outline=new Color32(12,17,20,245);
            Line(reticle,"Horizontal outline",-16,4,32,8,outline);
            Line(reticle,"Vertical outline",-4,16,8,32,outline);
            Line(reticle,"Horizontal stroke",-14,2,28,4,Color.white);
            Line(reticle,"Vertical stroke",-2,14,4,28,Color.white);

            var hints=gameObject.AddComponent<PilotControlHints>();
            hints.Initialize(course,player,presentation);
            StationLink=gameObject.AddComponent<PilotStationLink>();
            StationLink.Initialize(course.scenario,cameraView,presentation);
            player.StationLink=StationLink;
            foreach (var graphic in canvas.GetComponentsInChildren<Graphic>(true))
                graphic.material=presentation.questHudMaterial;
            Paint();
        }

        private void Update()
        {
            if (!objective || Time.unscaledTime < nextPaint) return;
            nextPaint=Time.unscaledTime+.09f;
            Paint();
        }

        private void Paint()
        {
            var mission=course.scenario;
            var flight=course.flight;
            var phase=mission.Phase;
            bool air=phase==RescuePhase.Flying;
            bool failed=air && flight.State==FlightState.Failed;
            bool searching=air && !failed && course.Searching;
            if (searching && !wasSearching) searchBeganAt=Time.unscaledTime;
            wasSearching=searching;
            droplets.Sample(air && !failed ? course.RainIntensity*(cameraView.IsThirdPerson ? .85f : 1) : 0);
            radioDeck.gameObject.SetActive(air && !failed);
            LandingMode=air && !failed && course.Searching && flight.HeightAboveGround<14;
            string caption=null;
            string title=phase switch {
                RescuePhase.ChooseExercise=>"Mountain delivery",
                RescuePhase.AnswerPhone=>"Answer 119 dispatch",
                RescuePhase.ListenToReport=>"Incoming order",
                RescuePhase.CollectSupply=>"Select the medicine kit",
                RescuePhase.LoadSupply=>"Load the aircraft",
                RescuePhase.ReadyToFly=>"Take the pilot seat",
                RescuePhase.PilotBriefing=>"Connect to aircraft",
                RescuePhase.Flying when failed=>"Flight interrupted",
                RescuePhase.Flying when LandingMode=>"Land in the yard",
                RescuePhase.Flying when course.Searching=>"Find the waving resident",
                RescuePhase.Flying=>"Fly to Solgae",
                RescuePhase.WitnessCollection=>"Resident collecting kit",
                _=>"Delivery confirmed"
            };
            objective.text=title;
            int step=phase is RescuePhase.WitnessCollection or RescuePhase.Complete ? 4 :
                air && course.Searching ? 3 : air || phase==RescuePhase.PilotBriefing ? 2 : 1;
            string stage=step==1 ? "DISPATCH" : step==3 ? "VISUAL SEARCH" : step==4 ? "RECEIPT" :
                air ? "FLIGHT" : "PILOT LINK";
            phaseName.text=$"AIRBRIDGE 119     /     {step:00}   {stage}";
            if (failed) caption=flight.Outcome;
            else if (phase==RescuePhase.ListenToReport) caption=mission.ReportSubtitle;
            else if (phase==RescuePhase.CollectSupply) caption=mission.Feedback;
            else if (phase==RescuePhase.ChooseExercise) caption="One sealed kit for Solgae village. Check the order, fly the pass and identify the receiving yard.";
            else if (phase==RescuePhase.Complete) caption=mission.ResultSummary;
            else if (searching && !LandingMode && Time.unscaledTime-searchBeganAt<3)
                caption="Roadside red roof. Look for the resident.";
            dispatch.gameObject.SetActive(!string.IsNullOrEmpty(caption));
            if (caption!=null) message.text=caption;
            var prompt=player.TargetPrompt;
            context.gameObject.SetActive(!air && phase is not (RescuePhase.PilotBriefing or RescuePhase.Complete or RescuePhase.WitnessCollection) && !string.IsNullOrEmpty(prompt));
            keyPrompt.text=prompt;
            reticle.gameObject.SetActive(!presentation.IsQuest && !failed && phase is not
                (RescuePhase.ChooseExercise or RescuePhase.PilotBriefing or RescuePhase.WitnessCollection or RescuePhase.Complete));
            map.gameObject.SetActive(air && !failed);
            instruments.gameObject.SetActive(air && !failed);
            rateTape.gameObject.SetActive(LandingMode);

            bool windy=air && course.Crosswind>.2f;
            string advisory=air && !failed && !course.Searching ? course.Advisory : null;
            bool showWeather=advisory is "RAIN  /  LOW VISIBILITY" or "CROSSWIND  FROM WEST" or "FLOCK CROSSING" or "POWER LINES";
            weather.gameObject.SetActive(showWeather);
            windArrow.gameObject.SetActive(windy);
            if (showWeather)
            {
                weatherText.rectTransform.anchoredPosition=new Vector2(windy ? 33 : 12,-3);
                weatherText.text=windy ? (course.GustLoad>.65f ? "LIFT LOSS   /   BRAKE" : course.Crosswind>2 ? "CROSSWIND   /   STRONG" : "CROSSWIND   /   LIGHT") : advisory=="FLOCK CROSSING" ? "FLOCK RIGHT   /   KEEP LEFT" : advisory=="POWER LINES" ? "WIRES LEFT   /   PASS RIGHT" : advisory;
                windArrow.localRotation=Quaternion.Euler(0,0,flight.transform.eulerAngles.y-90);
            }
            if (!air || failed) return;
            chart.SetVerticesDirty();
            heading.text=$"N  ↑     SOLGAE      {Mathf.RoundToInt(flight.transform.eulerAngles.y)%360:000}°";
            var velocity=flight.Body.linearVelocity;
            modeLabel.text=LandingMode ? "APPROACH    /    PRECISION" : "AIRCRAFT 01    /    TELEMETRY";
            firstCaption.text=LandingMode ? "VERTICAL  /  m/s" : "SPEED  /  m/s";
            firstValue.text=LandingMode ? velocity.y.ToString("+0.0;-0.0;0.0") : new Vector2(velocity.x,velocity.z).magnitude.ToString("0.0");
            firstValue.color=LandingMode && -velocity.y>flight.maximumLandingImpact ? Amber : White;
            heightValue.text=flight.HeightAboveGround.ToString("0.0");
            int t=Mathf.CeilToInt(flight.TimeLeft);
            timeValue.text=$"{t/60}:{t%60:00}";
            if (LandingMode)
            {
                ratePointer.rectTransform.anchoredPosition=new Vector2(125+207*Mathf.Clamp01(-velocity.y/4f),-6);
                ratePointer.color=firstValue.color;
            }
            settle.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,334*Mathf.Clamp01(flight.LandingProgress/flight.landingHoldSeconds));
        }
    }
}
