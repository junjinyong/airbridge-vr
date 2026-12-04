using AirBridge.Mission;
using AirBridge.VR;
using UnityEngine;
using UnityEngine.UI;

namespace AirBridge.UI
{
    /// <summary>One objective, a north-up search chart and flight instruments. Uses the same canvas in both eyes.</summary>
    public sealed class MountainHud : MonoBehaviour
    {
        public MountainCourse course;
        public GroundRescuePlayer player;
        public FlightQuestPresentation presentation;
        public Texture chartTexture, leftLegend, rightLegend;
        private static readonly Color Ink = new Color32(16,34,38,240);
        private static readonly Color Paper = new Color32(241,240,223,248);
        private static readonly Color Mint = new Color32(126,226,189,255);
        private static readonly Color Dim = new Color32(180,203,198,255);
        private static readonly Color Warning = new Color32(255,193,108,255);
        private Font font;
        private Text eyebrow, objective, detail, prompt, advice, metricSpeed, metricHeight, clock, sticks;
        private RectTransform titleCard, detailCard, chartCard, instrumentCard, contextCard, controls;
        private Image[] milestones;
        private Image settle;
        private MountainChart chart;
        private float nextPaint;

        private void Start()
        {
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Transform canvas=presentation.hud.transform;
            titleCard=Panel(canvas,"Mission",new Vector2(0,1),24,-22,356,91,Paper);
            Strip(titleCard,0,0,5,91,new Color32(41,121,104,255));
            eyebrow=Label(titleCard,"Phase",16,-10,329,20,14,Ink,true);
            objective=Label(titleCard,"Objective",16,-31,333,46,26,Ink,true);
            milestones=new Image[4];
            for(int i=0;i<4;i++) milestones[i]=Strip(titleCard,16+i*81,-79,76,4,Mint);
            chartCard=Panel(canvas,"Navigation",new Vector2(1,1),-252,-22,228,243,Ink);
            Label(chartCard,"Map label",11,-7,150,22,15,Paper,true).text="SOLGAE PASS";
            Label(chartCard,"North",183,-7,38,22,15,Mint,true).text="N ↑";
            var map=Place(chartCard,"Valley chart",new Vector2(0,1),10,-33,208,183);
            map.gameObject.AddComponent<RawImage>().texture=chartTexture;
            chart=Place(map,"Search area and aircraft",new Vector2(0,1),0,0,208,183).gameObject.AddComponent<MountainChart>();
            chart.course=course;chart.raycastTarget=false;
            Label(chartCard,"Map key",11,-217,209,22,12,Dim,true).text="▲  DRONE       ◯  VILLAGE";
            detailCard=Panel(canvas,"Dispatch card",new Vector2(0,0),24,143,476,119,Ink);
            advice=Label(detailCard,"Source",15,-10,448,22,15,Mint,true);
            detail=Label(detailCard,"Message",15,-35,448,76,21,Paper);
            instrumentCard=Panel(canvas,"Instruments",new Vector2(0,0),24,103,389,79,Ink);
            string[] labels={"SPEED  m/s","HEIGHT  m","TIME LEFT"};
            var values=new Text[3];
            for(int i=0;i<3;i++)
            {
                if(i>0) Strip(instrumentCard,i*129,-14,1,48,new Color32(87,111,106,255));
                Label(instrumentCard,labels[i],13+i*129,-9,119,19,13,Dim,true).text=labels[i];
                values[i]=Label(instrumentCard,"Reading",13+i*129,-26,115,42,29,Paper,true);
            }
            metricSpeed=values[0];metricHeight=values[1];clock=values[2];
            settle=Strip(instrumentCard,0,-75,0,4,Mint);
            contextCard=Panel(canvas,"Interaction",new Vector2(.5f,.5f),-141,-50,282,34,Ink);
            prompt=Label(contextCard,"Target",5,-2,272,30,18,Paper,true);prompt.alignment=TextAnchor.MiddleCenter;
            controls=Panel(canvas,"Controller reference",new Vector2(1,0),-288,98,264,74,Ink);
            var left=Place(controls,"Left controller",new Vector2(0,1),10,-9,25,51);
            left.gameObject.AddComponent<RawImage>().texture=leftLegend;
            var right=Place(controls,"Right controller",new Vector2(0,1),36,-9,25,51);
            right.gameObject.AddComponent<RawImage>().texture=rightLegend;
            sticks=Label(controls,"Bindings",69,-6,190,63,15,Paper);
            var cross=Label(canvas,"Desktop reticle",0,0,12,18,18,Paper,true);
            cross.rectTransform.anchorMin=cross.rectTransform.anchorMax=Vector2.one*.5f;
            cross.rectTransform.pivot=Vector2.one*.5f;cross.alignment=TextAnchor.MiddleCenter;
            cross.text="·";cross.gameObject.SetActive(!presentation.IsQuest);

            if (presentation.IsQuest)
                foreach(var graphic in canvas.GetComponentsInChildren<Graphic>(true)) graphic.material=presentation.questHudMaterial;
            Paint();
        }

        private void Update()
        {
            if (!objective || Time.unscaledTime<nextPaint) return;
            nextPaint=Time.unscaledTime+.09f;
            Paint();
        }
        private void Paint()
        {
            var scenario=course.scenario;var flight=course.flight;var phase=scenario.Phase;
            bool inAir=phase==RescuePhase.Flying;
            bool failed=inAir && flight.State==FlightState.Failed;
            bool quest=presentation.IsQuest;
            int step=(int)phase<(int)RescuePhase.ReadyToFly?0:phase==RescuePhase.WitnessCollection || phase==RescuePhase.Complete?3:course.Searching?2:1;
            eyebrow.text=failed?"FLIGHT RECORDER":new[]{"AIRBRIDGE    /    119 DISPATCH","AIRBRIDGE    /    PILOT STATION","AIRBRIDGE    /    VISUAL SEARCH","AIRBRIDGE    /    DELIVERY"}[step];
            for(int i=0;i<4;i++)milestones[i].color=i<=step?new Color32(42,133,110,255):new Color32(188,203,188,255);
            chartCard.gameObject.SetActive(inAir || phase==RescuePhase.PilotBriefing);
            chart.SetVerticesDirty();
            instrumentCard.gameObject.SetActive(inAir);
            detailCard.anchoredPosition=new Vector2(24,inAir?232:143);
            bool nearGround=course.Searching && flight.HeightAboveGround<12f;
            if (inAir)
            {
                metricSpeed.text=flight.Speed.ToString("0.0");
                metricHeight.text=flight.HeightAboveGround.ToString("0.0");
                int sec=Mathf.CeilToInt(flight.TimeLeft);clock.text=$"{sec/60:0}:{sec%60:00}";
                settle.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,389*Mathf.Clamp01(flight.LandingProgress/flight.landingHoldSeconds));
            }
            string hint=player.TargetPrompt;
            contextCard.gameObject.SetActive(!inAir && hint!=null && phase!=RescuePhase.PilotBriefing);
            prompt.text=hint;
            advice.color=failed?Warning:Mint;
            switch(phase)
            {
                case RescuePhase.ChooseExercise: Set("Mountain delivery","SOLGAE VILLAGE  /  FIELD EXERCISE","Receive an order from 119, fly the mountain pass and identify the delivery site.");break;
                case RescuePhase.AnswerPhone: Set("Answer dispatch","INCOMING  /  119 CONTROL","Answer the ringing handset on the operations desk.");break;
                case RescuePhase.ListenToReport: Set("Listen to the order","119 CONTROL  /  RADIO",scenario.ReportSubtitle);break;
                case RescuePhase.CollectSupply: Set("Select the kit","SUPPLY SHELF",scenario.Feedback ?? "Collect the sealed medicine kit authorized by 119.");break;
                case RescuePhase.LoadSupply: Set("Load the drone","CARGO  /  IN HAND","Carry the kit through the open bay and place it in the drone.");break;
                case RescuePhase.ReadyToFly: Set("Take the pilot seat","CARGO  /  SECURED","Return to the pilot console inside the operations center.");break;
                case RescuePhase.PilotBriefing: Set("Start the rotors","PREFLIGHT  /  CONTROLS",quest?"Left stick moves. Right stick turns and changes height. Use left grip for a gentle descent.":"WASD moves. E / Q climbs and descends. Arrows turn and tilt the camera. Hold Shift to land gently.");break;
                case RescuePhase.Flying:
                    if(failed) Set("Flight interrupted","RETRY THE SORTIE",flight.Outcome);
                    else if(course.Searching) Set("Find the red roof","VISUAL SEARCH  /  GUIDANCE ENDED",nearGround?"Land gently in the yard beside the waving resident. Hold steady.":"Look beside the road for a red roof and a resident waving outside.");
                    else Set("Fly to Solgae",course.Advisory??"DEPARTURE",course.Advisory switch {
                        "RAIN  /  LOW VISIBILITY"=>"Rain ahead. Slow down and cross-check the chart.",
                        "CROSSWIND  FROM WEST"=>"Wind is pushing right. Correct the drift.",
                        "FLOCK CROSSING"=>"Birds cross the pass. Give the flock room.",
                        "POWER LINES"=>"Follow the bend around the end of the power lines.",
                        _=>"Climb above the trees and follow the red corridor to the village."});
                    break;
                case RescuePhase.WitnessCollection: Set("Observe collection","ARRIVAL  /  MOTORS IDLE","The resident is collecting the kit. Keep the aircraft on the ground.");break;
                case RescuePhase.Complete: Set("Delivery successful","119 CONTROL  /  RECEIPT CONFIRMED",scenario.ResultSummary);break;
            }
            sticks.text=phase switch {
                RescuePhase.ChooseExercise => quest?"Left X   Start mission":"Enter   Start mission",
                RescuePhase.PilotBriefing => quest?"Left X   Arm rotors\nRight stick ↑   Climb":"Enter   Arm rotors\nE   Climb",
                RescuePhase.Complete => quest?"A   Repeat mission":"R   Repeat mission",
                RescuePhase.WitnessCollection => "Resident collecting kit",
                RescuePhase.Flying => failed?(quest?"A   Retry flight":"R   Retry flight") :
                    quest?"L   Move     R   Yaw / lift\nL grip   Precision\nB   Camera     A   Reset":"WASD   Move     Q/E   Lift\nShift   Precision\nC   Camera     R   Reset",
                _=>quest?"Left stick   Walk\nPoint + right trigger":"WASD   Walk\nMouse   Aim / click"};
        }
        private void Set(string title,string heading,string body)
        { objective.text=title;advice.text=heading;detail.text=body; }

        private static RectTransform Place(Transform parent,string name,Vector2 anchor,float x,float y,float w,float h)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=anchor;rect.pivot=new Vector2(0,1);
            rect.anchoredPosition=new Vector2(x,y);rect.sizeDelta=new Vector2(w,h);return rect;
        }
        private static RectTransform Panel(Transform parent,string name,Vector2 anchor,float x,float y,float w,float h,Color color)
        { var rect=Place(parent,name,anchor,x,y,w,h);var image=rect.gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;return rect; }
        private static Image Strip(Transform parent,float x,float y,float w,float h,Color color) =>
            Panel(parent,"Indicator",new Vector2(0,1),x,y,w,h,color).GetComponent<Image>();
        private Text Label(Transform parent,string name,float x,float y,float w,float h,int size,Color color,bool bold=false)
        {
            var t=Place(parent,name,new Vector2(0,1),x,y,w,h).gameObject.AddComponent<Text>();
            t.font=font;t.fontSize=size;t.color=color;t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            t.alignment=TextAnchor.MiddleLeft;t.raycastTarget=false;t.supportRichText=false;return t;
        }
    }
}
