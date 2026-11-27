using AirBridge.Mission;
using AirBridge.VR;
using UnityEngine;

namespace AirBridge.UI
{
    public sealed class FlightHud : MonoBehaviour
    {
        public FlightMission mission;
        public FlightCamera cameraView;
        public FlightQuestPresentation presentation;
        public UnityEngine.UI.Text state,telemetry,navigation,instructions,buttonText;
        public UnityEngine.UI.Button actionButton;
        public GameObject controllerGuide;
        public RescueScenario rescueScenario;
        public GroundRescuePlayer groundPlayer;
        public UnityEngine.UI.Text interactionTarget;
        private static readonly string[] MenuRows = { "PRESET", "DISPATCH", "ROUTE", "HANDOVER", "PLAY MODE" };

        private void Start() { actionButton.onClick.AddListener(Act); }
        private void Act()
        {
            if (rescueScenario != null && rescueScenario.Phase != RescuePhase.FlightOnly)
            {
                rescueScenario.ResetFlight();
                return;
            }
            if (mission.State==FlightState.Ready)mission.BeginFlight();
            else { mission.ResetFlight(); cameraView.ResetLook(); }
        }
        private void Update()
        {
            bool quest=presentation!=null && presentation.IsQuest;
            if (rescueScenario != null && rescueScenario.IsGroundPhase)
            {
                ShowGround(quest);
                return;
            }
            actionButton.gameObject.SetActive(true);
            telemetry.transform.parent.gameObject.SetActive(true);
            if (interactionTarget != null) interactionTarget.gameObject.SetActive(false);
            bool flying=mission.State==FlightState.Flying;
            if (controllerGuide != null) controllerGuide.SetActive(mission.State == FlightState.Ready);
            state.text=mission.State switch {
                FlightState.Ready=>"READY  /  HOSPITAL LAUNCH",
                FlightState.Flying=>"IN FLIGHT  /  SUPPLY DELIVERY",
                FlightState.Succeeded=>"MISSION COMPLETE  /  SAFE ARRIVAL",
                _=>"FLIGHT ENDED  /  RETRY AVAILABLE"};
            state.color=mission.State==FlightState.Failed?new Color(1,0.45f,0.35f):new Color(0.45f,1,0.75f);
            telemetry.text=$"SPEED   {mission.Speed,5:0.0} m/s\nAGL     {mission.HeightAboveGround,5:0.0} m\nLEFT    {mission.TimeLeft,5:0} s\nVIEW    {(cameraView.IsThirdPerson?"CHASE":"FIRST")}\nRUN     {mission.RunNumber}";
            Vector3 direction=mission.destination.position-mission.transform.position;direction.y=0;
            float angle=Vector3.SignedAngle(Quaternion.Euler(0,mission.transform.eulerAngles.y,0)*Vector3.forward,direction,Vector3.up);
            string turn=Mathf.Abs(angle)<5?"AHEAD":(angle>0?"RIGHT":"LEFT")+" "+Mathf.Abs(angle).ToString("0")+" deg";
            float heading = Mathf.Repeat(mission.transform.eulerAngles.y, 360);
            string compass = $"HEADING  {heading:000}°   |   N 000° / E 090°";
            string routeClue = "Head northeast (~036°).\nLook for a farmhouse near the farm road.";
            if (rescueScenario != null && rescueScenario.Phase == RescuePhase.Flying)
            {
                Vector3 course = mission.destination.position - mission.launch.position;
                float bearing = Mathf.Repeat(Mathf.Atan2(course.x, course.z) * Mathf.Rad2Deg, 360);
                routeClue = $"Departure bearing ~{bearing:000}°\n{rescueScenario.RouteClue}";
            }
            navigation.text = mission.Distance > 120
                ? $"{compass}\n{routeClue}"
                : $"{compass}\nDESTINATION  /  {mission.Distance:0} m   |   {turn}\nLook for the caller and the green landing ring.";
            if (mission.Distance < 15 && flying)
                navigation.text += "\n" + (quest ? "LEFT GRIP + RIGHT STICK DOWN" : "HOLD SHIFT + Q TO LAND SLOWLY")
                    + $"   |   Settled: {Mathf.Clamp01(mission.LandingProgress/mission.landingHoldSeconds)*100:0}%";
            instructions.text=mission.State==FlightState.Ready?"1  Press ENTER or START FLIGHT\n2  Hold E to rise above buildings\n3  Follow the route clue and compass\n4  Hold SHIFT + Q for landing\n\nScenario cargo: "+string.Join(", ",mission.loadedItems)+"\nDeliver before time expires.":
                flying?"WASD  move   |   Q / E  down / up\nARROWS  yaw / camera pitch\nSHIFT  precision   |   SPACE  brake\nC  first / chase   |   R  reset\n\nLand inside the glowing ring.\nPassing overhead does not finish.":mission.Outcome+$"\n\nFlight time: {mission.Elapsed:0.0} s\nPress R or RETRY to return to hospital.";
            buttonText.text=mission.State==FlightState.Ready?"START FLIGHT  [ENTER]":flying?"RESET  [R]":"RETRY  [R]";
            if(quest)
            {
                instructions.text=mission.State==FlightState.Ready?"1  Press LEFT X to start\n2  RIGHT STICK up to take off\n3  Follow the route clue and compass\n4  LEFT GRIP + right stick down\n\nCargo: "+string.Join(", ",mission.loadedItems)+"\nDeliver before time expires.":
                    flying?"LEFT STICK  move\nRIGHT STICK  yaw / height\nLEFT GRIP  precision\nRIGHT GRIP  brake\nRIGHT B  first / chase\nRIGHT A  reset\nLook around with your head.":mission.Outcome+$"\n\nFlight time: {mission.Elapsed:0.0} s\nPress RIGHT A to retry at hospital.";
                buttonText.text=mission.State==FlightState.Ready?"START FLIGHT  [LEFT X]":flying?"RESET  [RIGHT A]":"RETRY  [RIGHT A]";
            }
        }

        private void ShowGround(bool quest)
        {
            var phase = rescueScenario.Phase;
            state.color = new Color(.45f, 1, .75f);
            actionButton.gameObject.SetActive(false);
            if (controllerGuide != null) controllerGuide.SetActive(false);
            if (phase == RescuePhase.ChooseExercise)
            {
                ShowExerciseMenu(quest);
                return;
            }

            state.text = phase == RescuePhase.Complete ? "EXERCISE COMPLETE"
                : rescueScenario.AtDestination ? "03  /  HANDOVER" : "01  /  DISPATCH & LOADING";
            bool supplyKnown = phase is RescuePhase.CollectSupply or RescuePhase.LoadSupply or RescuePhase.ReadyToFly
                or RescuePhase.UnloadSupply or RescuePhase.HandoverSupply;
            telemetry.transform.parent.gameObject.SetActive(supplyKnown);
            telemetry.text = phase == RescuePhase.HandoverSupply
                ? $"IN HAND\n{rescueScenario.RequestedQuantity} × {rescueScenario.SupplyLabel}"
                : $"DRONE CARGO\n{rescueScenario.SupplyLabel}\n{rescueScenario.LoadedCount} / {rescueScenario.RequestedQuantity}";
            navigation.text = phase switch
            {
                RescuePhase.AnswerPhone => "INCOMING CALL\nPick up the ringing handset at the dispatch desk.",
                RescuePhase.ListenToReport => $"CALLER\n{rescueScenario.ReportSubtitle}",
                RescuePhase.ConfirmReport => $"DISPATCH\n{rescueScenario.ReportSubtitle}",
                RescuePhase.CollectSupply => $"REQUEST CONFIRMED\nCollect {rescueScenario.SupplyLabel} from the supply table.",
                RescuePhase.LoadSupply => $"Bring the {rescueScenario.SupplyLabel} to the drone on the launch pad.",
                RescuePhase.ReadyToFly => "LOAD CONFIRMED\nReturn toward dispatch and take the seat at PILOT CONSOLE.",
                RescuePhase.UnloadSupply => $"LANDED\nTake the {rescueScenario.SupplyLabel} out of the drone.",
                RescuePhase.HandoverSupply => rescueScenario.HandoverClue,
                _ => rescueScenario.ResultSummary
            };
            if (!string.IsNullOrEmpty(rescueScenario.Feedback) && phase != RescuePhase.Complete)
                navigation.text += $"\n{rescueScenario.Feedback}";
            instructions.text = phase == RescuePhase.Complete
                ? quest ? "RIGHT A  repeat\nLEFT X  choose another" : "R  repeat\nENTER  choose another"
                : quest ? "LEFT STICK  walk\nRIGHT STICK  turn\nLook at a nearby object\nRIGHT TRIGGER  interact"
                : "WASD  walk\nMOUSE  look\nAim at a nearby object\nLEFT CLICK  interact\nESC  release the mouse";
            interactionTarget.gameObject.SetActive(phase != RescuePhase.Complete);
            interactionTarget.text = groundPlayer.TargetPrompt is string prompt ? $"+\n{prompt}" : "+";
        }

        private void ShowExerciseMenu(bool quest)
        {
            state.text = "AIRBRIDGE  /  CHOOSE AN EXERCISE";
            telemetry.transform.parent.gameObject.SetActive(false);
            navigation.text = "";
            for (int row = 0; row < MenuRows.Length; row++)
            {
                string option = $"{MenuRows[row]}  /  {rescueScenario.MenuValue(row)}";
                navigation.text += row == rescueScenario.MenuRow ? $"<b>> {option}</b>\n" : $"{option}\n";
            }
            instructions.text = quest ? "RIGHT STICK\nUp / down: choose row\nLeft / right: change option\n\nLEFT X  start"
                : "ARROW KEYS\nUp / down: choose row\nLeft / right: change option\n\nENTER  start";
            interactionTarget.gameObject.SetActive(false);
        }
    }
}
