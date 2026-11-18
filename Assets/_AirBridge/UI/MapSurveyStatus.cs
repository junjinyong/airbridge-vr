using AirBridge.Environment.Geography;
using AirBridge.VR;
using UnityEngine;
using UnityEngine.UI;

namespace AirBridge.UI
{
    public sealed class MapSurveyStatus : MonoBehaviour
    {
        public Transform focus;
        public MapHeightfield heightfield;
        public MapTileStreamer streamer;
        public Text[] outputs;
        public DroneCameraView cameraView;
        private float nextRefresh;

        private void LateUpdate()
        {
            Vector3 p = focus.position;
            p.y = Mathf.Max(p.y, heightfield.Sample(p.x, p.z) + 20f);
            focus.position = p;
            if (Time.unscaledTime < nextRefresh)
                return;
            nextRefresh = Time.unscaledTime + 0.2f;
            bool quest = Application.platform == RuntimePlatform.Android && !Application.isEditor;
            string controls = quest
                ? "Left stick: move | Right stick L/R: turn, U/D: height | A: reset | B: view"
                : "WASD: move | Left/Right: turn | Up/Down: look | Q/E: height | R: reset | C: view";
            string view = cameraView != null && cameraView.IsThirdPerson ? "THIRD PERSON" : "FIRST PERSON";
            string text = $"INJE / GANGWON  |  2 x 2 km  |  OSM + 30m DSM\n" +
                controls + "  |  " + view + "\n" +
                $"E {p.x:0}m   N {p.z:0}m   Alt {p.y + heightfield.elevationOffset:0}m  |  " +
                $"Detail tiles {streamer.LoadedTileCount}/9  |  {(streamer.IsBusy ? "STREAMING" : "READY")}\n" +
                "© OpenStreetMap contributors / ODbL / openstreetmap.org/copyright\n" +
                "Produced using Copernicus WorldDEM-30 © DLR e.V. 2010-2014 and\n" +
                "© Airbus Defence and Space GmbH 2014-2018 provided under COPERNICUS\n" +
                "by the European Union and ESA; all rights reserved";
            foreach (Text output in outputs)
                if (output != null)
                    output.text = text;
        }
    }
}
