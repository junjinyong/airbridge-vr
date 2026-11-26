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
        private void Start() { actionButton.onClick.AddListener(Act); }
        private void Act() { if(mission.State==FlightState.Ready)mission.BeginFlight();else {mission.ResetFlight();cameraView.ResetLook();} }
        private void Update()
        {
            bool flying=mission.State==FlightState.Flying;
            bool quest=presentation!=null && presentation.IsQuest;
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
            navigation.text=$"DESTINATION  /  {mission.Distance:0} m\n{turn}    |    GREEN LANDING RING";
            if(mission.Distance<15 && flying)navigation.text+="\n"+(quest?"LEFT GRIP + RIGHT STICK DOWN":"HOLD SHIFT + Q TO LAND SLOWLY")+$"\nSettled: {Mathf.Clamp01(mission.LandingProgress/mission.landingHoldSeconds)*100:0}%";
            instructions.text=mission.State==FlightState.Ready?"1  Press ENTER or START FLIGHT\n2  Hold E to rise above buildings\n3  Fly toward the green beacon\n4  Hold SHIFT + Q for landing\n\nScenario cargo: "+string.Join(", ",mission.loadedItems)+"\nDeliver before time expires.":
                flying?"WASD  move   |   Q / E  down / up\nARROWS  yaw / camera pitch\nSHIFT  precision   |   SPACE  brake\nC  first / chase   |   R  reset\n\nLand inside the glowing ring.\nPassing overhead does not finish.":mission.Outcome+$"\n\nFlight time: {mission.Elapsed:0.0} s\nPress R or RETRY to return to hospital.";
            buttonText.text=mission.State==FlightState.Ready?"START FLIGHT  [ENTER]":flying?"RESET  [R]":"RETRY  [R]";
            if(quest)
            {
                instructions.text=mission.State==FlightState.Ready?"1  Press LEFT X to start\n2  RIGHT STICK up to take off\n3  Fly toward the green beacon\n4  LEFT GRIP + right stick down\n\nCargo: "+string.Join(", ",mission.loadedItems)+"\nDeliver before time expires.":
                    flying?"LEFT STICK  move\nRIGHT STICK  yaw / height\nLEFT GRIP  precision\nRIGHT GRIP  brake\nRIGHT B  first / chase\nRIGHT A  reset\nLook around with your head.":mission.Outcome+$"\n\nFlight time: {mission.Elapsed:0.0} s\nPress RIGHT A to retry at hospital.";
                buttonText.text=mission.State==FlightState.Ready?"START FLIGHT  [LEFT X]":flying?"RESET  [RIGHT A]":"RETRY  [RIGHT A]";
            }
        }
    }
}
