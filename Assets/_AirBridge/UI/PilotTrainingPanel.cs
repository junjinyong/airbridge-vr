using AirBridge.Mission;
using UnityEngine;
using UnityEngine.UI;
using static AirBridge.UI.PilotUi;

namespace AirBridge.UI
{
    internal sealed class PilotTrainingPanel
    {
        private static readonly string[] Waves = { "· · I ·   LISTEN", "· I · I   LISTEN", "I · I ·   LISTEN" };
        private readonly RectTransform root, fill, information, gauge;
        internal RectTransform Header => root;
        internal RectTransform Data => information;
        private readonly Text status, action, key, note, detail, feedback;
        private readonly SkipPrompt skip;
        private readonly PilotPanel chipFace;
        private float refreshAt;

        internal PilotTrainingPanel(Transform canvas)
        {
            var top = new Vector2(.5f,1);
            const float width = 450;
            root = Rect(canvas, "Tutorial coach", top,
                -width-54,-102,width,137);
            var strip = Panel(root,"Training header",TopLeft,0,0,width,137,Dark);
            status = Text(strip,"Training progress",16,-3,159,28,15,Mint,true);
            feedback = Text(strip,"Confirmed",width-270,-3,254,28,15,Mint,true);
            feedback.alignment = TextAnchor.MiddleRight;
            var bar = Line(strip,"Progress track",0,-133,width,4,new Color32(49,78,89,255));
            fill = Line(bar.transform,"Completed",0,0,0,4,Mint).rectTransform;

            const float start = -31;
            var chip = Panel(strip,"Highlighted control",TopLeft,16,start,146,32,Mint);
            chipFace = chip.GetComponent<PilotPanel>();
            key = Text(chip,"Button",4,0,138,32,18,Dark,true);
            key.alignment = TextAnchor.MiddleCenter;
            key.resizeTextForBestFit = true;
            key.resizeTextMinSize = 13;
            key.resizeTextMaxSize = 19;
            action = Text(strip,"Instruction",173,start,263,32,21,White,true);
            action.resizeTextForBestFit=true;
            action.resizeTextMinSize=14;
            action.resizeTextMaxSize=21;
            note = Text(strip,"Coaching",16,start-33,width-32,67,18,White);
            note.resizeTextForBestFit = true;
            note.resizeTextMinSize = 14;
            information = Panel(root,"Training data",TopLeft,558,0,450,52,Dark);
            detail = Text(information,"Pad guidance",10,-1,430,50,17,White,true);
            detail.alignment = TextAnchor.MiddleCenter;
            detail.resizeTextForBestFit=true;
            detail.resizeTextMinSize=13;
            gauge = Line(information,"Forward speed",0,-48,0,4,Amber).rectTransform;
            skip = SkipPrompt.Create(canvas,"Tutorial skip");
            root.gameObject.SetActive(false);
        }

        public void Paint(FlightMission flight, bool quest, bool large)
        {
            var training = flight.Training;
            bool visible = training != null && training.Active;
            if (root.gameObject.activeSelf != visible)
            {
                root.gameObject.SetActive(visible);
                refreshAt = 0;
            }
            skip.Show(visible ? training.HoldProgress : 0,quest,visible && training.CanSkip,quest ? 225 : 175);
            if (!visible || Time.unscaledTime < refreshAt) return;
            refreshAt = Time.unscaledTime + .06f;
            var step = training.Step;
            // The central gap leaves the projected nose and horizon visible in chase view.
            gauge.gameObject.SetActive(false);
            bool failed = flight.State == FlightState.Failed;
            bool finished = step == PadDrill.Complete;
            bool correct = !string.IsNullOrEmpty(training.Correction) && !failed && !finished;
            var target = training.NeedsHeading ? PadDrill.Orient : step;
            float progress = finished ? 1 : training.Completed/(float)training.Count;
            fill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,root.rect.width * progress);
            status.text = $"TUTORIAL    |    {Mathf.Min(training.Count,training.Completed+(training.Observing ? 0 : 1)):00}/{training.Count}";
            feedback.text = failed ? "TRAINING PAUSED" : finished ? "READY" :
                training.OfferRetry ? (quest ? "X  →  RETRY STEP" : "ENTER  →  RETRY STEP") :
                training.CanSkip ? (quest ? "Hold R grip to skip" : "Hold Space to skip") :
                training.Success != null && step != PadDrill.Brake ? "OK   " + training.Success :
                training.InMission ? (quest ? "A  →  RETRY" : "R  →  RETRY") :
                (quest ? "A  →  EXIT" : "R  →  EXIT");

            chipFace.color = failed || correct ? Amber : training.Idle > 4 && !finished ?
                Color.Lerp(Mint,White,.5f+.5f*Mathf.Sin(Time.unscaledTime*6f)) : Mint;
            key.text = failed ? (quest ? "A" : "R") : finished ? training.Skipped ? "SKIPPED" : "COMPLETE" :
                PilotInstruction.Key(target,quest);
            action.text = failed ? "Retry this exercise" : finished ? ("Well flown, pilot") :
                step == PadDrill.Settle && flight.DestinationContact ? "Hold until confirmed" :
                PilotInstruction.Title(target);
            if (!finished && !failed)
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
                else if (step == PadDrill.Brake)
                {
                    action.text = training.BrakeHeld ? "BRAKING" : "BRAKE NOW";
                    chipFace.color = training.BrakeHeld ? Mint : Amber;
                }
                else if (step == PadDrill.TurnHome)
                {
                    var turn = training.PadTurn;
                    key.text = turn == 0 ? "STEADY" : (quest ? "R STICK  " : "") + (turn < 0 ? "←" : "→");
                }
                else if (training.CheckingHover && training.InRing && training.ApproachHeight > 10)
                {
                    key.text = quest ? "R STICK ↓" : "Q";
                    action.text = "Lower toward 6 m";
                }
                else if (training.CheckingHover && training.InRing && training.AtApproachHeight)
                {
                    bool holding = training.HoverProgress > 0;
                    key.text = holding ? "HOVER" : quest ? "R GRIP" : "SPACE";
                    action.text = holding ? "Hold still over the pad" : "Brake over the landing pad";
                }
                else if (training.NeedsHeading && !quest) key.text = "V";
                else if (!training.NeedsHeading && step == PadDrill.Orient)
                {
                    key.text = training.LookExplored ? "FACE AHEAD" : quest ? "LOOK AROUND" :
                        !training.LookUpNeeded ? "↓   LOWER" : !training.LookDownNeeded ? "↑   RAISE" : "↑   ↓   LOOK";
                    action.text = training.LookExplored ? "Find the white nose marker" : "Explore your view";
                }
                else if (!training.NeedsHeading && (training.Translating || training.Turning))
                    action.text += $"    {Mathf.FloorToInt(training.ManeuverProgress * 100f)}%";
            }
            note.resizeTextMaxSize = large ? 21 : 18;
            note.color = correct ? Amber : White;
            string message = training.Caption;
            if (step == PadDrill.Orient && !training.ControlsLocked)
                message = training.LookExplored ? (quest ? "Face the white marker and pause. Your head moves the view, not the nose." :
                    "Return near your starting view and pause. Press V to center the camera if needed.") :
                    quest ? "Turn your head to one side, then find the white marker." : "Raise and lower the camera. Notice how the marker moves.";
            if (step == PadDrill.Brake && !failed)
                message = quest ? "Center the left stick and squeeze the right grip." : "Release W and hold Space to stop.";
            if (step == PadDrill.Settle && !flight.DestinationContact && !failed)
                message = quest ? "Keep the left grip squeezed and right stick down. Wait for confirmation." :
                    "Keep holding Shift and Q. Wait for confirmation.";
            if (step == PadDrill.Return && !training.ControlsLocked && training.InRing)
                message = training.ApproachHeight > 10 ? "Ease down until you can hold steady above the ring." :
                    training.ApproachHeight < 4 ? "Stay low. Hold still or finish a gentle landing." :
                    "Slow to a hover inside the ring. Let the drone settle.";
            if (flight.DestinationContact && training.InRing && (training.Landing || training.CheckingHover) && !failed)
            {
                key.text = "TOUCHDOWN";
                action.text = "Let the drone settle";
                message = "Stay inside the ring until landing is confirmed.";
            }
            note.text = correct ? training.Correction : message;

            bool showPad = (training.Landing || step == PadDrill.Return) && !failed;
            var assistance = failed || finished || training.RadioText != null ? null : training.Assistance;
            if (!failed && !training.Observing)
            {
                var offset = training.GateOffset;
                if (step == PadDrill.RunUp)
                {
                    float speed = Mathf.Max(0,training.ForwardSpeed);
                    gauge.gameObject.SetActive(true);
                    gauge.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                        information.rect.width * Mathf.Clamp01(speed / PilotTraining.TargetSpeed));
                    assistance = $"FORWARD    {speed:0.0} m/s    |    TARGET   {PilotTraining.TargetSpeed:0.0}";
                }
                else if (step == PadDrill.Brake)
                    assistance = $"SPEED   {flight.Speed:0.0} m/s    |    {(training.BrakeHeld ? "HOLD" : "BRAKE NOW")}";
                else if (training.AtGate)
                {
                    float angle = training.TurnToGate;
                    string turn = Mathf.Abs(angle) < 8 ? "AHEAD" : $"{(angle < 0 ? "LEFT" : "RIGHT")} {Mathf.Abs(angle):0}°";
                    string height = Mathf.Abs(offset.y) < 1.5f ? "LEVEL" : $"{(offset.y > 0 ? "UP" : "DOWN")} {Mathf.Abs(offset.y):0.0} m";
                    assistance = $"{turn}   |   {new Vector2(offset.x,offset.z).magnitude:0.0} m   |   {height}";
                }
                else if (step == PadDrill.TurnHome)
                {
                    float angle = training.TurnToPad;
                    assistance = training.PadTurn == 0 ? "ALIGNED    |    LET THE NOSE SETTLE" :
                        $"TURN   {(angle < 0 ? "←  LEFT" : "RIGHT  →")}    {Mathf.Abs(angle):0}°    TO PAD";
                }
            }
            information.gameObject.SetActive(showPad || assistance != null);
            if (assistance != null) detail.text = assistance;
            else if (showPad)
            {
                var offset = training.PadOffset;
                detail.text = !training.InRing ?
                    $"PAD    {(offset.z >= 0 ? "↑" : "↓")} {Mathf.Abs(offset.z):0.0} m    {(offset.x >= 0 ? "→" : "←")} {Mathf.Abs(offset.x):0.0} m    |    ALT  {flight.HeightAboveGround:0.0} m" :
                    flight.DestinationContact ? $"TOUCHDOWN    {Mathf.FloorToInt(100f*flight.LandingProgress/flight.landingHoldSeconds)}%" :
                    training.CheckingHover && training.ApproachHeight > 10 ? $"AIM FOR 6 m    |    ALT  {flight.HeightAboveGround:0.0} m" :
                    training.CheckingHover ? $"OVER PAD    {flight.Speed:0.0} m/s    |    HOVER  {Mathf.FloorToInt(training.HoverProgress*100)}%" :
                    $"OVER PAD     {flight.Distance:0.0} m     |     ALT  {flight.HeightAboveGround:0.0} m";
            }
        }
    }
}
