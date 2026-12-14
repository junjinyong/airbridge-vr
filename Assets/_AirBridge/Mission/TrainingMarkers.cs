using UnityEngine;
using UnityEngine.Rendering;

namespace AirBridge.Mission
{
    // Pure visual cues. The geometry and tests share the same opening and pad dimensions.
    internal sealed class TrainingMarkers
    {
        private readonly LineRenderer gate, rim, projection;
        private readonly LineRenderer[] marks = new LineRenderer[4];
        private readonly Transform parent;
        private readonly Material paint;
        private static readonly Color Orange = new Color32(255,148,26,240);
        private static readonly Color Cyan = new Color32(37,238,246,230);
        private static readonly Color Green = new Color32(64,255,134,245);

        internal TrainingMarkers(Transform root, Material material)
        {
            parent = root;
            paint = material;
            gate = Line("Practice gate",4,.16f,true);
            float x = PilotTraining.GateHalfWidth, y = PilotTraining.GateHalfHeight;
            gate.SetPositions(new [] { new Vector3(-x,-y), new Vector3(-x,y), new Vector3(x,y), new Vector3(x,-y) });
            Tint(gate,Orange);
            rim = Line("Practice boundary",96,.12f,true);
            projection = Line("Aircraft ground projection",24,.105f,true);
            Circle(projection,.105f);
            for (int i=0;i<marks.Length;i++) marks[i] = Line("Pad index",2,.12f,false);
        }

        private LineRenderer Line(string name,int count,float width,bool loop)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(parent,true);
            line.sharedMaterial = paint;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.positionCount = count;
            line.useWorldSpace = false;
            line.loop = loop;
            line.numCornerVertices = 3;
            line.widthMultiplier = width;
            line.enabled = false;
            return line;
        }

        private static void Tint(LineRenderer line,Color color) => line.startColor = line.endColor = color;
        private static void Circle(LineRenderer line,float radius)
        {
            for (int i=0; i<line.positionCount; i++)
            {
                float a = i * 2*Mathf.PI / line.positionCount;
                line.SetPosition(i, new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius);
            }
        }

        internal void Hide()
        {
            gate.enabled = rim.enabled = projection.enabled = false;
            foreach (var mark in marks) mark.enabled = false;
        }

        internal void Paint(FlightMission flight)
        {
            var drill = flight.Training;
            bool flying = flight.State == FlightState.Flying;
            gate.enabled = flying && drill.Step == PadDrill.Gate;
            if (gate.enabled)
            {
                gate.transform.SetPositionAndRotation(drill.GateCenter,drill.GateRotation);
                Tint(gate, drill.Observing ? Green : Orange);
            }
            bool visible = (flying || drill.Step == PadDrill.Complete) && (drill.ShowRing || drill.Monitor && drill.Landing);
            if (!visible)
            {
                rim.enabled = projection.enabled = false;
                foreach (var mark in marks) mark.enabled = false;
                return;
            }
            Vector3 center = flight.launch.position;
            center.y = flight.destinationSurface.bounds.max.y + .055f;
            float radius = drill.AlignRadius;
            if (!rim.enabled) Circle(rim,radius);
            rim.enabled = true;
            rim.transform.position = center;
            var color = drill.InRing ? Green : Cyan;
            if (drill.Step == PadDrill.Complete) color.a = Mathf.Clamp01(1-drill.Idle*1.3f);
            Tint(rim,color);
            rim.widthMultiplier = drill.Step == PadDrill.Align && drill.Observing ? .22f : .12f;
            for (int i=0;i<marks.Length;i++)
            {
                var mark = marks[i];
                mark.enabled = true;
                mark.transform.position = center;
                var dir = Quaternion.Euler(0,i*90,0)*Vector3.forward;
                mark.SetPosition(0,dir*(radius-.42f));
                mark.SetPosition(1,dir*(radius+.09f));
                Tint(mark,color);
            }
            projection.enabled = drill.Landing && !flight.DestinationContact;
            var dot = flight.transform.position;
            dot.y = center.y + .05f;
            projection.transform.position = dot;
            Tint(projection,drill.InRing ? Green : Orange);
        }
    }
}
