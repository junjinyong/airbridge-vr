using AirBridge.Mission;
using AirBridge.VR;
using UnityEngine;
using UnityEngine.UI;
using static AirBridge.UI.PilotUi;

namespace AirBridge.UI
{
    // Same tangent-space centre for the stereo canvas and the desktop overlay.
    internal sealed class ChallengeHud
    {
        private static readonly Vector2 Center = new(.5f,.5f);
        private static readonly Color32 Gold = new(255,207,73,255);
        private static readonly string Pickup="+"+ChallengeScore.CoinPoints;
        private static readonly Color32 Coral = new(255,130,103,255);
        private readonly RectTransform plate, shade, callout;
        private readonly Text state, counter, time, flash, count, help;
        private readonly ChallengeResults results;
        private ChallengePhase displayed;
        private float refresh;

        internal ChallengeHud(Transform canvas,TrackedRescueControllers hands,FlightInput pilot)
        {
            plate = Panel(canvas,"Challenge score",Center,0,0,278,69,Dark);
            Line(plate,"Accent",0,-5,4,58,Gold);
            state = Text(plate,"Stage",14,-4,253,23,15,Mint,true);
            counter = Text(plate,"Progress",13,-25,170,38,23,White,true);
            time = Text(plate,"Elapsed",164,-25,100,38,24,Gold,true);
            time.alignment=TextAnchor.MiddleRight;
            flash = CenterText(canvas,"Pickup",91,64,170,46,24,Gold);
            shade = Panel(canvas,"Recovery veil",Center,0,0,0,0,new Color32(6,18,30,170));
            shade.anchorMin=Vector2.zero;
            shade.anchorMax=Vector2.one;
            shade.offsetMin=shade.offsetMax=Vector2.zero;
            count = CenterText(canvas,"Flight countdown",0,0,600,116,85,Gold);
            callout=Panel(canvas,"Challenge instruction",Center,-225,-78,450,46,Dark);
            help=Text(callout,"Hint",5,-1,440,44,19,White,true);
            help.alignment=TextAnchor.MiddleCenter;
            results=new ChallengeResults(canvas,hands,pilot);
            Hide();
        }

        private static Text CenterText(Transform canvas,string name,float x,float y,float w,float h,int size,Color tint)
        {
            var holder=Rect(canvas,name,Center,x-w/2,y+h/2,w,h);
            var text=Text(holder,"Value",0,0,w,h,size,tint,true);
            text.rectTransform.pivot=Center;
            text.rectTransform.anchoredPosition=new Vector2(w/2,-h/2);
            text.alignment=TextAnchor.MiddleCenter;
            var outline=text.gameObject.AddComponent<Outline>();
            outline.effectDistance=new Vector2(1.4f,-1.4f);
            outline.effectColor=new Color32(12,22,29,210);
            return text;
        }

        private void Hide()
        {
            foreach (var obj in new Transform[]{plate,flash.transform,count.transform,callout,shade}) obj.gameObject.SetActive(false);
            results.Hide();
        }

        internal void Paint(FlightMission flight,bool quest)
        {
            var game=flight.Challenge;
            var phase=game?.Phase ?? ChallengePhase.Off;
            bool changed=phase!=displayed;
            displayed=phase;
            if (changed) Hide();
            if (phase==ChallengePhase.Off) return;
            if (phase==ChallengePhase.Results)
            {
                results.Paint(game,quest,changed);
                return;
            }
            bool free=phase==ChallengePhase.FreeFlight;
            bool run=phase==ChallengePhase.Run;
            bool crash=phase==ChallengePhase.Recovery;
            bool ready=phase==ChallengePhase.Ready;
            bool launch=phase==ChallengePhase.Countdown || run && game.PhaseTime<.8f && flight.Elapsed<1;
            plate.gameObject.SetActive(!crash);
            plate.anchorMin=plate.anchorMax=quest ? Center : new Vector2(0,.5f);
            plate.anchoredPosition=quest ? new Vector2(QuestObjectiveCenterX-139,34) :
                new Vector2(151f-Mathf.Clamp((1280f-((RectTransform)plate.parent).rect.width)*.5f,0,142),151);
            shade.gameObject.SetActive(crash);
            count.gameObject.SetActive(launch || crash);
            if (launch || crash)
            {
                count.color=crash ? Coral : run ? Mint : Gold;
                count.fontSize=crash ? 42 : 85;
                count.text=crash ? $"CRASH   -{ChallengeScore.CrashPenalty}" : run ? "GO!" : game.Countdown.ToString();
                float beat=crash ? game.PhaseTime : game.PhaseTime%1;
                count.transform.localScale=Vector3.one*(1+.16f*Mathf.Exp(-beat*8));
            }
            var pickups = free ? (CoinField)game.Free.Practice : game.Coins;
            float since=run ? flight.Elapsed-pickups.LastTime : free ? Time.time-pickups.LastTime : 99;
            flash.gameObject.SetActive(since<.6f);
            if (since<.6f)
            {
                int streak=pickups.Streak;
                string label=free ? "+1 COIN" : Pickup;
                flash.text=streak%10==0 ? $"{label}   |   {streak} IN A ROW" : label;
                flash.fontSize=streak%10==0 ? 17 : 25;
                flash.color=Color.Lerp(Gold, new Color(1,.8f,.2f,0),Mathf.InverseLerp(.34f,.6f,since));
                flash.rectTransform.anchoredPosition=new Vector2(85,-23+35*since);
            }

            if (!changed && Time.unscaledTime<refresh) return;
            refresh=Time.unscaledTime+.07f;
            if (changed)
            {
                counter.fontSize=free ? 20 : 23;
                counter.rectTransform.sizeDelta=new Vector2(free ? 250 : 150,38);
            }
            string hint=null;
            if (free)
            {
                string hold = game.CanSkipWithBrake ? (quest ? "R Grip or X" : "Space or Enter") :
                    (quest ? "X" : "Enter");
                state.text=flight.AwaitingLift ? "FREE FLIGHT" : quest ? "FREE  |  Hold X to skip" :
                    "FREE  |  Hold Enter to skip";
                counter.text=$"{game.Passed} GATES    {pickups.Count} COINS";
                time.text="";
                if (flight.AwaitingLift) hint=(quest ? "Right stick ↑ to fly" : "E to fly")+"    |    Hold "+hold+" to skip";
                else if ((flight.Elapsed>30 && flight.Elapsed%30<6) || (flight.LandingCleared && flight.Distance<5 && flight.HeightAboveGround<3))
                    hint="Land on the launch pad to start scoring";
                else if (flight.Elapsed<6) hint="Try gates and coins or fly freely";
            }
            else
            {
                int seconds=(int)flight.Elapsed;
                time.text=$"{seconds/60}:{seconds%60:00}";
                state.text=ready || phase==ChallengePhase.Countdown ? "SCORE CHALLENGE" :
                    $"COINS    {game.Coins.Count} / {ChallengeScore.CoinCount}";
                counter.text=$"{game.Points}  PTS";
                if (ready) hint=quest ? "Hold right stick ↑ through GO to lift off" : "Hold E through GO to lift off";
                else if (crash) hint=game.WaitingForNeutral ? (quest ? "Center sticks and release controls" :
                    "Release controls to resume") : "Returning to the last checkpoint";
                else if (run && game.Recovering) hint="Checkpoint restored";
                else if (run && flight.Distance<38)
                {
                    float d=flight.Distance;
                    if (d>ChallengeScore.Radius && flight.HeightAboveGround<1.2f) hint="Outside the target  ·  Lift off and try again";
                    else if (flight.DestinationContact) hint="Hold steady for touchdown";
                    else hint=d>ChallengeScore.Radius ? $"BULLSEYE    |    {d:0.0} m" : $"CENTER   {d:0.0} m    |    {ChallengeScore.LandingPoints(d)} PTS";
                }
                else if (run && game.Coins.Count==0 && flight.HeightAboveGround<2 && flight.Elapsed>=1)
                    hint=quest ? "Right stick ↑ to reach the first coin" : "Hold E to reach the first coin";
                else if (run && flight.Elapsed is >1 and <6) hint="Collect coins. Land on target.";
            }
            callout.gameObject.SetActive(hint!=null);
            // Put flying cues in the side column to leave both the gate opening and point values visible.
            bool side=run || free && !flight.AwaitingLift;
            callout.anchorMin=callout.anchorMax=side ? plate.anchorMin : Center;
            callout.anchoredPosition=side ? plate.anchoredPosition+new Vector2(0,60) : new Vector2(-225,quest ? -69 : -100);
            callout.sizeDelta=side ? new Vector2(278,53) : new Vector2(450,46);
            help.rectTransform.sizeDelta=callout.sizeDelta-new Vector2(10,2);
            help.fontSize=side ? 17 : 19;
            help.text=hint;
            if (game.SkipProgress>0) callout.gameObject.SetActive(false);
        }
    }
}
