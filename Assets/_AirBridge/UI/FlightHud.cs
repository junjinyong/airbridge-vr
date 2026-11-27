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
            if (interactionTarget != null) interactionTarget.gameObject.SetActive(false);
            bool flying=mission.State==FlightState.Flying;
            if (controllerGuide != null) controllerGuide.SetActive(mission.State == FlightState.Ready);
            state.text=mission.State switch {
                FlightState.Ready=>"READY  /  HOSPITAL LAUNCH",
                FlightState.Flying=>"IN FLIGHT  /  PATIENT DELIVERY",
                FlightState.Succeeded=>"MISSION COMPLETE  /  SAFE ARRIVAL",
                _=>"FLIGHT ENDED  /  RETRY AVAILABLE"};
            state.color=mission.State==FlightState.Failed?new Color(1,0.45f,0.35f):new Color(0.45f,1,0.75f);
            telemetry.text=$"SPEED   {mission.Speed,5:0.0} m/s\nAGL     {mission.HeightAboveGround,5:0.0} m\nLEFT    {mission.TimeLeft,5:0} s\nVIEW    {(cameraView.IsThirdPerson?"CHASE":"FIRST")}\nRUN     {mission.RunNumber}";
            Vector3 direction=mission.destination.position-mission.transform.position;direction.y=0;
            float angle=Vector3.SignedAngle(Quaternion.Euler(0,mission.transform.eulerAngles.y,0)*Vector3.forward,direction,Vector3.up);
            string turn=Mathf.Abs(angle)<5?"AHEAD":(angle>0?"RIGHT":"LEFT")+" "+Mathf.Abs(angle).ToString("0")+" deg";
            float heading = Mathf.Repeat(mission.transform.eulerAngles.y, 360);
            string compass = $"HEADING  {heading:000}°   |   N 000° / E 090°";
            navigation.text = mission.Distance > 120
                ? compass + "\nFrom the hospital, head northeast (~036°).\nLook for a farmhouse near the farm road."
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
            bool atHospital = phase == RescuePhase.CollectAed || phase == RescuePhase.LoadDrone || phase == RescuePhase.ReadyToFly;
            state.text = phase == RescuePhase.Complete ? "EXERCISE COMPLETE" : atHospital ? "01  /  PREPARE DELIVERY" : "03  /  HAND OVER AED";
            state.color = new Color(.45f, 1, .75f);
            actionButton.gameObject.SetActive(false);
            if (controllerGuide != null) controllerGuide.SetActive(false);
            telemetry.text = rescueScenario.CarryingAed ? "IN HAND\nAED" : rescueScenario.HasCargo ? "DRONE CARGO\nAED" : "IN HAND\nEmpty";
            navigation.text = phase switch
            {
                RescuePhase.CollectAed => "DISPATCH   /   AED REQUEST\nPick up the AED from the table by the hospital.",
                RescuePhase.LoadDrone => "Carry the AED to the drone on the launch pad.",
                RescuePhase.ReadyToFly => quest ? "AED LOADED   /   Press LEFT X to start the flight." : "AED LOADED   /   Press ENTER to start the flight.",
                RescuePhase.UnloadDrone => quest
                    ? "LANDED   /   Look down at the drone and press RIGHT TRIGGER."
                    : "LANDED   /   Left-click when “Remove AED from drone” appears.",
                RescuePhase.DeliverAed => "Bring the AED to the patient beside the caller.",
                _ => quest ? "AED DELIVERED   /   Press RIGHT A to repeat." : "AED DELIVERED   /   Press R to repeat."
            };
            instructions.text = quest
                ? "LEFT STICK  walk\nRIGHT STICK  turn\nLook at a nearby object\nRIGHT TRIGGER  interact"
                : "WASD  walk\nMOUSE  look\nAim at a nearby object\nLEFT CLICK  interact\nESC  release the mouse";
            interactionTarget.gameObject.SetActive(true);
            interactionTarget.text = groundPlayer.TargetPrompt is string prompt ? $"+\n{prompt}" : "+";
        }
    }
}
