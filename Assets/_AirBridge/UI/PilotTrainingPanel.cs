using AirBridge.Mission;
using UnityEngine;
using UnityEngine.UI;
using static AirBridge.UI.PilotUi;

namespace AirBridge.UI
{
    // Two canvases, one set of skill checks. The cockpit version stays on the physical screen.
    internal sealed class PilotTrainingPanel
    {
        private static readonly string[] Waves = { "· · I ·   LISTEN", "· I · I   LISTEN", "I · I ·   LISTEN" };
        private readonly bool station;
        private readonly RectTransform root, fill, information;
        private readonly Text status, action, key, note, detail, feedback;
        private readonly Text[] skills;
        private readonly PilotPanel[] ticks;
        private readonly SkipPrompt skip;
        private readonly PilotPanel chipFace;
        private float refreshAt;

        internal PilotTrainingPanel(Transform canvas, bool monitor)
        {
            station = monitor;
            var top = new Vector2(.5f,1);
            float width = station ? 704 : 566;
            root = Rect(canvas, station ? "Pre-flight checklist" : "Tutorial coach", top,
                -width/2,station ? 0 : -100,width,station ? 396 : 118);
            var strip = Panel(root,"Training header",TopLeft,0,0,width,station ? 39 : 118,Dark);
            status = Text(strip,"Training progress",16,-3,station ? 400 : 296,28,station ? 18 : 16,Mint,true);
            feedback = Text(strip,"Confirmed",width-275,-3,258,28,16,Mint,true);
            feedback.alignment = TextAnchor.MiddleRight;
            var bar = Line(strip,"Progress track",0,station ? -35 : -114,width,4,new Color32(49,78,89,255));
            fill = Line(bar.transform,"Completed",0,0,0,4,Mint).rectTransform;

            var cue = station ? Panel(root,"Control strip",TopLeft,0,-316,width,80,Dark) : strip;
            float start = station ? -5 : -31;
            var chip = Panel(cue,"Highlighted control",TopLeft,16,start,178,32,Mint);
            chipFace = chip.GetComponent<PilotPanel>();
            key = Text(chip,"Button",4,0,170,32,18,Dark,true);
            key.alignment = TextAnchor.MiddleCenter;
            key.resizeTextForBestFit = true;
            key.resizeTextMinSize = 13;
            key.resizeTextMaxSize = 19;
            action = Text(cue,"Instruction",206,start,station ? 480 : 346,32,23,White,true);
            note = Text(cue,"Coaching",16,start-33,width-32,station ? 40 : 48,18,White);
            note.resizeTextForBestFit = true;
            note.resizeTextMinSize = 14;
            information = Panel(root,"Training data",TopLeft,station ? 10 : 53,station ? -48 : -355,460,52,Dark);
            detail = Text(information,"Pad guidance",10,-1,440,50,17,White,true);
            detail.alignment = TextAnchor.MiddleCenter;
            detail.resizeTextForBestFit=true;
            detail.resizeTextMinSize=13;
            if (station)
            {
                var list = Panel(root,"Checks",TopLeft,517,-48,178,257,Dark);
                Text(list,"Checklist label",10,-2,160,26,14,Muted,true).text = "ANY ORDER";
                skills = new Text[9];
                ticks = new PilotPanel[9];
                for (int i = 0; i < skills.Length; i++)
                {
                    float y = -28-25*i;
                    ticks[i] = Panel(list,"Check "+i,TopLeft,11,y-6,11,11,Muted).GetComponent<PilotPanel>();
                    skills[i] = Text(list,"Skill "+i,30,y,146,24,16,White,true);
                    skills[i].text = PilotInstruction.Title((PadDrill)((int)PadDrill.Forward+i));
                }
                skip = SkipPrompt.Create(root,"Ground skip");
            }
            root.gameObject.SetActive(false);
        }

        public void Paint(FlightMission flight, bool quest, bool large)
        {
            var training = flight.Training;
            bool visible = training != null && training.Active && training.Monitor == station;
            if (root.gameObject.activeSelf != visible)
            {
                root.gameObject.SetActive(visible);
                refreshAt = 0;
            }
            if (station) skip.Show(visible ? training.HoldProgress : 0,false,visible && training.CanSkip,112);
            if (!visible || Time.unscaledTime < refreshAt) return;
            refreshAt = Time.unscaledTime + .06f;
            var step = training.Step;
            bool failed = flight.State == FlightState.Failed;
            bool finished = step == PadDrill.Complete;
            bool correct = !string.IsNullOrEmpty(training.Correction) && !failed && !finished;
            var target = training.NeedsHeading ? PadDrill.Orient : training.NeedsLift ? PadDrill.Lift : step;
            float progress = finished ? 1 : training.Completed/(float)training.Count;
            fill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,root.rect.width * progress);
            status.text = station ? "PRE-FLIGHT CHECK    |    2 KITS" : $"TUTORIAL    |    {Mathf.Min(training.Count,training.Completed+(training.Observing ? 0 : 1)):00}/{training.Count}";
            feedback.text = failed ? "TRAINING PAUSED" : finished ? "READY" :
                training.Success != null ? "OK   " + training.Success : station ? $"ALT  {flight.HeightAboveGround:0.0} m     {flight.Speed:0.0} m/s" :
                (quest ? "A  →  EXIT" : "R  →  EXIT");

            chipFace.color = failed || correct ? Amber : training.Idle > 4 && !finished ?
                Color.Lerp(Mint,White,.5f+.5f*Mathf.Sin(Time.unscaledTime*6f)) : Mint;
            key.text = failed ? (quest ? "A" : "R") : finished ? training.Skipped ? "SKIPPED" : "COMPLETE" :
                PilotInstruction.Key(target,quest,station);
            action.text = failed ? "Retry this exercise" : finished ? (station ? "Switching to live flight" : "Well flown, pilot") :
                step == PadDrill.Settle && flight.DestinationContact ? "Release and hold still" :
                station && step == PadDrill.Orient ? "Check the live feed" : PilotInstruction.Title(target);
            if (!station && !finished && !failed)
            {
                if (training.Observing)
                {
                    chipFace.color = new Color32(107,246,167,255);
                    key.text = "CONFIRMED";
                    action.text = PilotInstruction.Title(step);
                }
                else if (training.Listening)
                {
                    chipFace.color = Muted;
                    key.text = Waves[(int)(Time.unscaledTime*5)%Waves.Length];
                }
                else if (training.ReleaseRequired)
                {
                    chipFace.color = Amber;
                    key.text = "RELEASE";
                    action.text = quest ? "Let the controls return to neutral" : "Release the held controls";
                }
                else if (training.NeedsHeading && !quest) key.text = "V";
            }
            note.resizeTextMaxSize = large ? 21 : 18;
            note.color = correct ? Amber : White;
            string message = training.Caption;
            if (station && !finished && !failed)
            {
                if (training.CanSkip && !training.Detailed)
                    message = quest ? "Hold right grip for 1.5 s to skip on the ground." : "Hold Space for 1.5 s to skip on the ground.";
                else if (step == PadDrill.Settle) message = "Continue slowly. Release the controls on touchdown.";
                else if (!training.Detailed && !training.Landing)
                    message = step == PadDrill.Lift ? "Reach 5 m. Release to hover." : "Complete the nine flight checks in any order.";
                else message = training.Instruction;
            }
            if (!station && step == PadDrill.Brake)
                message = quest ? "Center the left stick and squeeze the right grip." : "Release W and hold Space to stop.";
            if (!station && step == PadDrill.Settle && !flight.DestinationContact)
                message = quest ? "Keep the left grip squeezed and right stick down. Release at touchdown." :
                    "Keep holding Shift and Q. Release at touchdown.";
            note.text = correct ? training.Correction : message;

            if (station)
            {
                for (int i=0;i<skills.Length;i++)
                {
                    var item = (PadDrill)((int)PadDrill.Forward+i);
                    bool done = training.Done(item);
                    ticks[i].color = done ? Mint : step == item ? Amber : new Color32(71,91,101,255);
                    skills[i].color = done ? Mint : step == item ? Amber : White;
                }
            }
            bool radio = station && training.RadioText != null;
            bool showPad = training.Landing && !failed;
            var assistance = failed || finished || training.RadioText != null ? null : training.Assistance;
            if (!station && !failed && !training.Observing)
            {
                var offset = training.GateOffset;
                if (step == PadDrill.Gate)
                    assistance = $"GATE     {(offset.z >= 0 ? "AHEAD" : "BACK")} {Mathf.Abs(offset.z):0.0} m      |      {(offset.x >= 0 ? "RIGHT" : "LEFT")} {Mathf.Abs(offset.x):0.0} m";
                if (step == PadDrill.TurnHome)
                    assistance = $"TURN   {(training.TurnToPad < 0 ? "←  LEFT" : "RIGHT  →")}    {Mathf.Abs(training.TurnToPad):0}°    TO PAD";
                if (step == PadDrill.Return) assistance = $"PAD    {flight.Distance:0.0} m    |    {(training.PadOffset.x < 0 ? "LEFT" : "RIGHT")} {Mathf.Abs(training.PadOffset.x):0.0} m";
            }
            information.gameObject.SetActive(radio || showPad || assistance != null);
            if (radio)
            {
                detail.text = training.RadioText;
                if (showPad) feedback.text = $"PAD  {flight.Distance:0.0} m    ALT  {flight.HeightAboveGround:0.0} m";
            }
            else if (assistance != null) detail.text = assistance;
            else if (showPad)
            {
                var offset = training.PadOffset;
                detail.text = !training.InRing ?
                    $"PAD    {flight.Distance:0.0} m     {(offset.z >= 0 ? "FORWARD" : "BACK")} {Mathf.Abs(offset.z):0.0}     {(offset.x >= 0 ? "RIGHT" : "LEFT")} {Mathf.Abs(offset.x):0.0}" :
                    flight.DestinationContact ? $"TOUCHDOWN    {flight.LandingProgress/flight.landingHoldSeconds:P0}" :
                    $"OVER PAD     {flight.Distance:0.0} m     |     ALT  {flight.HeightAboveGround:0.0} m";
            }
        }
    }
}
