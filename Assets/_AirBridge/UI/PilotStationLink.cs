using System.Collections;
using AirBridge.Mission;
using AirBridge.VR;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace AirBridge.UI
{
    public sealed class PilotStationLink : MonoBehaviour
    {
        private RescueScenario mission;
        private FlightCamera pilotView;
        private FlightQuestPresentation presentation;
        private Camera feed;
        private RawImage picture;
        private Text callsign, prompt, flightControls;
        private Text introductoryMessage;
        private RenderTexture video;
        private Image shutter;
        private AudioSource speaker;
        private AudioClip chime;
        private Coroutine transfer;
        private PilotTrainingPanel checklist;
        private PilotInputOverlay inputs;
        private RectTransform monitor;
        private Vector3 normalScale, normalPosition;
        private bool enlarged;
        private FlightMission flight;
        public bool FeedActive => feed && feed.enabled;
        public bool Linking => transfer != null;
        public float FadeOpacity => shutter ? shutter.color.a : 0f;
        public Camera MonitorCamera => feed;

        public void Initialize(RescueScenario scenario, FlightCamera view, FlightQuestPresentation platform)
        {
            mission = scenario;
            pilotView = view;
            presentation = platform;
            var station = scenario.PilotStation;
            var screen = station.Find("Console screen");
            var canvas = new GameObject("Pilot monitor", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            canvas.gameObject.layer = 5;
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)canvas.transform;
            rect.SetParent(station,false);
            rect.localPosition = screen.localPosition + Vector3.back * (screen.localScale.z * .5f + .003f);
            rect.localRotation = screen.localRotation;
            rect.sizeDelta = new Vector2(704,396);
            rect.localScale = new Vector3(screen.localScale.x/704f,screen.localScale.y/396f,.001f);
            picture = PilotUi.Rect(rect,"Aircraft feed",PilotUi.TopLeft,0,0,704,396).gameObject.AddComponent<RawImage>();
            picture.raycastTarget = false;
            picture.color = Color.black;
            var header = PilotUi.Panel(rect,"Link header",PilotUi.TopLeft,0,0,704,53,PilotUi.Dark);
            callsign = PilotUi.Text(header,"Call sign",20,-4,665,47,28,PilotUi.Mint,true);
            callsign.text = "AIRBRIDGE    |    CAMERA STANDBY";
            introductoryMessage = PilotUi.Text(rect,"Centre briefing",23,-83,658,202,33,PilotUi.White);
            introductoryMessage.text = "EMERGENCY DRONE CENTER\n\nDeliver two kits to Solgae Village while the ambulance is on its way.\nStart at the dispatch phone.";
            var footer = PilotUi.Panel(rect,"Link prompt",PilotUi.TopLeft,0,-330,704,66,PilotUi.Dark);
            prompt = PilotUi.Text(footer,"Arm control",20,-2,667,35,27,PilotUi.White,true);
            flightControls = PilotUi.Text(footer,"Departure controls",20,-36,667,25,21,PilotUi.Muted);
            flightControls.gameObject.SetActive(false);
            prompt.text = "PILOT STATION";
            monitor = rect;
            normalScale = rect.localScale;
            normalPosition = rect.localPosition;
            flight = scenario.mountain.flight;
            checklist = new PilotTrainingPanel(rect,true);
            inputs = PilotInputOverlay.Create(rect,true);
            var cameraObject = new GameObject("Station video camera",typeof(Camera));
            cameraObject.transform.SetParent(station,false);
            feed = cameraObject.GetComponent<Camera>();
            feed.CopyFrom(platform.desktopCamera);
            feed.enabled = false;
            feed.tag = "Untagged";
            feed.stereoTargetEye = StereoTargetEyeMask.None;
            feed.cullingMask &= ~(1 << 5);
            feed.allowHDR = false;
            feed.allowMSAA = false;
            feed.depth = -8;
            var cameraData = feed.GetUniversalAdditionalCameraData();
            cameraData.allowXRRendering = false;
            cameraData.renderPostProcessing = false;
            cameraData.renderShadows = false;

            shutter = PilotUi.Rect(platform.hud.transform,"Video handoff shutter",new Vector2(.5f,.5f),
                -4096,4096,8192,8192).gameObject.AddComponent<Image>();
            shutter.raycastTarget = false;
            shutter.material = platform.questHudMaterial;
            SetFade(0);
            speaker = canvas.gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
            speaker.volume = .18f;
            chime = MakeLinkTone();
        }

        private static AudioClip MakeLinkTone()
        {
            const int hz = 22050;
            var samples = new float[hz/4];
            for (int i=0;i<samples.Length;i++)
            {
                float t = i/(float)hz;
                float local = t < .11f ? t : t-.12f;
                if (local < 0f) continue;
                float envelope = Mathf.Clamp01(local/.008f) * Mathf.Exp(-31f*local);
                samples[i] = Mathf.Sin(2*Mathf.PI*(t<.11f ? 620 : 920)*local)*envelope;
            }
            var clip = AudioClip.Create("Pilot link acquired",samples.Length,1,hz,false);
            clip.SetData(samples,0);
            return clip;
        }

        private void LateUpdate()
        {
            if (!mission) return;
            bool checking = flight.Training?.Monitor == true;
            bool preview = checking || mission.Phase == RescuePhase.PilotBriefing || mission.Phase == RescuePhase.ReadyToFly;
            if (feed.enabled != preview || enlarged != checking)
            {
                if (feed.enabled) SetPreview(false);
                enlarged = checking;
                // Clear the two stick housings at the lower corners of the enlarged panel.
                monitor.localPosition = normalPosition + Vector3.up * (checking ? .035f : 0);
                monitor.localScale = normalScale * (checking ? 1.52f : 1f);
                if (preview) SetPreview(true);
                callsign.transform.parent.gameObject.SetActive(!checking);
                prompt.transform.parent.gameObject.SetActive(!checking);
            }
            inputs.Paint(mission,presentation.IsQuest);
            checklist.Paint(flight,presentation.IsQuest,mission.Options.LargeCaptions);
            if (checking)
            {
                introductoryMessage.gameObject.SetActive(false);
                var live = pilotView.LiveFeedPose;
                feed.transform.SetPositionAndRotation(live.position,live.rotation);
                return;
            }
            bool briefing = mission.Phase == RescuePhase.ChooseExercise;
            bool readyToBoard = mission.Phase == RescuePhase.ReadyToFly;
            bool pilotBriefing = mission.Phase == RescuePhase.PilotBriefing;
            callsign.color = readyToBoard ? PilotUi.Amber : PilotUi.Mint;
            introductoryMessage.gameObject.SetActive(briefing);
            flightControls.gameObject.SetActive(pilotBriefing);
            if (pilotBriefing) flightControls.text = presentation.IsQuest
                ? "Right stick up to lift   ·   Right grip to brake"
                : "E to lift   ·   Space to brake";
            if (!preview)
            {
                callsign.text=briefing ? "AIRBRIDGE 119    |    SHIFT BRIEFING" : "AIRBRIDGE    |    CAMERA STANDBY";
                prompt.text=briefing ? "SOLGAE VILLAGE    |    TWO DELIVERIES" : "PILOT STATION";
            }
            if (!preview) return;
            var pose = pilotView.TakeoffView(presentation.IsQuest);
            feed.transform.SetPositionAndRotation(pose.position,pose.rotation);
            callsign.text = readyToBoard ? "CARGO LOADED    |    AIRCRAFT READY" : "CAM 01    |    LIVE DOWNLINK";
            prompt.text = pilotBriefing
                ? (presentation.IsQuest ? "X  →  START PRE-FLIGHT CHECK" : "ENTER  →  START PRE-FLIGHT CHECK")
                : "TAKE THE PILOT SEAT";
        }

        private void SetPreview(bool on)
        {
            if (on)
            {
                video = new RenderTexture(enlarged ? 1280 : 512,enlarged ? 720 : 288,24) { name="AirBridge mono downlink" };
                video.Create();
                feed.targetTexture = video;
                picture.texture = video;
                picture.color = Color.white;
            }
            else
            {
                picture.color = Color.black;
                picture.texture = null;
                feed.targetTexture = null;
                if (video) { video.Release(); Destroy(video); video=null; }
            }
            feed.enabled = on;
        }

        public void Connect()
        {
            if (!Linking && mission.Phase == RescuePhase.PilotBriefing)
                transfer = StartCoroutine(HandOver());
        }

        internal void FinishTraining()
        {
            if (!Linking && flight.Training.Finished) transfer = StartCoroutine(HandOver());
        }

        internal void CancelTransfer()
        {
            if (!Linking) return;
            StopCoroutine(transfer);
            transfer = null;
            speaker.Stop();
            SetFade(0);
        }

        private IEnumerator HandOver()
        {
            shutter.transform.SetAsLastSibling();
            speaker.PlayOneShot(chime);
            yield return Fade(0,1,.16f);
            if (mission.Phase == RescuePhase.PilotBriefing) mission.BeginFlight();
            else if (flight.Training.Finished) mission.FinishTraining();
            yield return null;
            yield return Fade(1,0,.27f);
            transfer = null;
        }

        private IEnumerator Fade(float from,float to,float seconds)
        {
            float start = Time.unscaledTime;
            while (Time.unscaledTime-start < seconds)
            {
                SetFade(Mathf.SmoothStep(from,to,(Time.unscaledTime-start)/seconds));
                yield return null;
            }
            SetFade(to);
        }

        private void SetFade(float opacity)
        {
            shutter.color = new Color(.025f,.045f,.055f,opacity);
            shutter.enabled = opacity > .001f;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            transfer = null;
            if (shutter) SetFade(0);
            if (video && feed && picture) SetPreview(false);
        }

        private void OnDestroy() { if (chime) Destroy(chime); }
    }
}
