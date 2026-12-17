using System;
using AirBridge.Mission;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using static AirBridge.UI.PilotUi;

namespace AirBridge.UI
{
    // A live diagram of game controls. No global hooks, event log, text input or input routing.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class PilotInputOverlay : MaskableGraphic
    {
        private enum Part { Q,W,E,R,T,G,A,S,D,C,Shift,Space,Up,Left,Down,Right,V,Z,X,Enter,
            MouseL,MouseR, LStick,RStick,XButton,YButton,AButton,BButton,LT,RT,LG,RG,Count }
        private static readonly Key[] Keys = { Key.Q,Key.W,Key.E,Key.R,Key.T,Key.G,Key.A,Key.S,Key.D,Key.C,
            Key.LeftShift,Key.Space,Key.UpArrow,Key.LeftArrow,Key.DownArrow,Key.RightArrow,Key.V,Key.Z,Key.X,Key.Enter };
        private const int Total = (int)Part.Count;
        private readonly Text[] labels = new Text[Total];
        private readonly float[] value = new float[Total], released = new float[Total];
        private readonly bool[] pressed = new bool[Total];
        private readonly Color[] faces = new Color[Total], edges = new Color[Total];
        private readonly Hand left = new(), right = new();
        private bool quest,ground,shown,training;
        private Vector2 leftStick,rightStick,leftCue,rightCue;
        private static readonly Color Base = new Color32(13,31,42,209), Edge = new Color32(175,219,221,143),
            Active = new Color32(95,245,218,255), Grip = new Color32(85,199,255,255),
            Good = new Color32(122,255,141,255), Wrong = new Color32(255,114,95,255);

        private sealed class Hand
        {
            private XRController bound;
            private Vector2Control stick;
            private AxisControl button,secondary,trigger,grip;
            public Vector2 Read(XRController device,float[] parts,bool isLeft)
            {
                if (device != bound)
                {
                    bound = device;
                    AxisControl Axis(string key) => device?.TryGetChildControl<AxisControl>(key);
                    stick = device?.TryGetChildControl<Vector2Control>("primary2DAxis");
                    button = Axis("primaryButton"); secondary = Axis("secondaryButton");
                    trigger = Axis("trigger") ?? Axis("triggerPressed");
                    grip = Axis("grip") ?? Axis("gripPressed");
                }
                var pos = Vector2.ClampMagnitude(stick?.ReadValue() ?? Vector2.zero,1);
                if (pos.sqrMagnitude < .025f) pos = Vector2.zero;
                parts[(int)(isLeft ? Part.LStick : Part.RStick)] = pos.magnitude;
                parts[(int)(isLeft ? Part.XButton : Part.AButton)] = button?.ReadValue() ?? 0;
                parts[(int)(isLeft ? Part.YButton : Part.BButton)] = secondary?.ReadValue() ?? 0;
                parts[(int)(isLeft ? Part.LT : Part.RT)] = trigger?.ReadValue() ?? 0;
                parts[(int)(isLeft ? Part.LG : Part.RG)] = grip?.ReadValue() ?? 0;
                return pos;
            }
        }

        internal static PilotInputOverlay Create(Transform parent)
        {
            var bounds = PilotUi.Rect(parent,"Input overlay",BottomLeft,0,0,280,131);
            var overlay = bounds.gameObject.AddComponent<PilotInputOverlay>();
            overlay.raycastTarget = false;
            void Keycap(Part part,string name,float x,float y,float w=31,float h=30,int size=16)
            {
                var t = PilotUi.Text(bounds,part.ToString(),x,-y,w,h,size,White,true);
                t.text = name;
                t.alignment = TextAnchor.MiddleCenter;
                overlay.labels[(int)part] = t;
            }
            Keycap(Part.Q,"Q",0,0); Keycap(Part.W,"W",35,0); Keycap(Part.E,"E",70,0);
            Keycap(Part.R,"R",105,0); Keycap(Part.T,"T",140,0);
            Keycap(Part.A,"A",8,34); Keycap(Part.S,"S",43,34); Keycap(Part.D,"D",78,34);
            Keycap(Part.G,"G",140,34); Keycap(Part.Z,"Z",30,68); Keycap(Part.X,"X",65,68);
            Keycap(Part.C,"C",100,68); Keycap(Part.V,"V",135,68);
            Keycap(Part.Shift,"SHIFT",1,102,68,29,14); Keycap(Part.Space,"SPACE",73,102,98,29,14);
            Keycap(Part.Up,"↑",215,34); Keycap(Part.Left,"←",180,68); Keycap(Part.Down,"↓",215,68); Keycap(Part.Right,"→",250,68);
            Keycap(Part.Enter,"ENTER",180,102,101,29,14);
            Keycap(Part.MouseL,"L",119,0,27,32,14); Keycap(Part.MouseR,"R",149,0,27,32,14);
            Keycap(Part.XButton,"X",69,60,23,23,15); Keycap(Part.YButton,"Y",79,33,23,23,15);
            Keycap(Part.AButton,"A",148,60,23,23,15); Keycap(Part.BButton,"B",138,33,23,23,15);
            Keycap(Part.LT,"LT",28,0,51,22,14); Keycap(Part.RT,"RT",161,0,51,22,14);
            Keycap(Part.LG,"LG",5,88,30,35,13); Keycap(Part.RG,"RG",205,88,30,35,13);
            bounds.gameObject.SetActive(false);
            return overlay;
        }

        private void Layout(bool touch,bool walking,bool practice)
        {
            quest=touch; ground=walking;
            training=practice;
            rectTransform.localScale = Vector3.one * (touch ? 1.06f : 1f);
            var position = touch ? new Vector2(105,166) :
                practice ? new Vector2(66,208) : new Vector2(32,161);
            if (touch && !walking) position.y-=QuestControlDrop;
            rectTransform.anchoredPosition=position;
            for (int i=0;i<Total;i++)
            {
                var part=(Part)i;
                if (!labels[i]) continue;
                bool visible = touch ? part >= Part.XButton : walking ?
                    part is Part.W or Part.A or Part.S or Part.D or Part.MouseL or Part.MouseR or Part.Space or Part.Enter or Part.R :
                    part <= Part.Enter;
                labels[i].gameObject.SetActive(visible);
            }
            if (!touch)
            {
                labels[(int)Part.R].rectTransform.anchoredPosition = walking ? new Vector2(180,-34) : new Vector2(105,0);
                labels[(int)Part.Space].rectTransform.anchoredPosition = walking ? new Vector2(8,-70) : new Vector2(73,-102);
                labels[(int)Part.Enter].rectTransform.anchoredPosition = walking ? new Vector2(113,-70) : new Vector2(180,-102);
            }
            Array.Clear(released,0,Total);
            SetVerticesDirty();
        }

        internal void Paint(RescueScenario scenario,bool touch,bool usesHandModels)
        {
            var flight=scenario.mountain.flight;
            var drill=flight.Training;
            bool walking=scenario.Phase!=RescuePhase.Flying;
            bool available = scenario.Phase is not (RescuePhase.ChooseExercise or RescuePhase.Complete or
                RescuePhase.WitnessCollection or RescuePhase.WitnessFirstCollection) && !scenario.mountain.ReleasingKit;
            // The interaction phase owns the hands even when tracking drops out.
            bool hands = touch && usesHandModels;
            bool visible = available && flight.Challenge?.Phase != ChallengePhase.Results && (scenario.Options.Overlay switch
            {
                InputOverlayMode.TrainingOnly => flight.Practicing && !hands,
                InputOverlayMode.Auto => touch && !hands,
                InputOverlayMode.Always => true,
                _ => false
            });
            if (shown!=visible)
            {
                shown=visible;
                gameObject.SetActive(visible);
                if (shown) Layout(touch,walking,flight.Practicing);
            }
            if (!shown) return;
            if (quest!=touch || ground!=walking || training!=flight.Practicing)
                Layout(touch,walking,flight.Practicing);
            Array.Clear(value,0,Total);
            Vector2 l=default,r=default;
            if (quest)
            {
                l=left.Read(XRController.leftHand,value,true);
                r=right.Read(XRController.rightHand,value,false);
            }
            else
            {
                var keyboard=Keyboard.current;
                if (keyboard!=null)
                    for (int i=0;i<Keys.Length;i++) value[i]=keyboard[Keys[i]].isPressed ? 1 : 0;
                var mouse=Mouse.current;
                if (mouse!=null)
                {
                    value[(int)Part.MouseL]=mouse.leftButton.isPressed ? 1 : 0;
                    value[(int)Part.MouseR]=mouse.rightButton.isPressed ? 1 : 0;
                }
            }
            bool locked=drill?.ControlsLocked == true && flight.State==FlightState.Flying;
            var step=drill?.Recommended ?? PadDrill.Off;
            bool confirmed=drill?.Observing == true;
            bool error=drill?.Correction != null && !locked;
            Vector2 dir=step switch {
                PadDrill.Lift or PadDrill.Forward or PadDrill.RunUp => Vector2.up,
                PadDrill.Back or PadDrill.Descend or PadDrill.Precision or PadDrill.Settle => Vector2.down,
                PadDrill.Left or PadDrill.YawLeft => Vector2.left,
                PadDrill.Right or PadDrill.YawRight => Vector2.right,
                PadDrill.TurnHome => Vector2.right * drill.PadTurn,
                _ => Vector2.zero };
            bool translate=step is >= PadDrill.Forward and <= PadDrill.Right || step==PadDrill.RunUp;
            Vector2 lc=locked || !translate ? Vector2.zero : dir;
            Vector2 rc=locked || translate ? Vector2.zero : dir;
            bool dirty=l!=leftStick || r!=rightStick || lc!=leftCue || rc!=rightCue;
            leftStick=l; rightStick=r; leftCue=lc; rightCue=rc;
            for (int i=quest ? (int)Part.LStick : 0;i<(quest ? Total : (int)Part.LStick);i++)
            {
                var part=(Part)i;
                bool down=value[i]>.05f;
                bool suggested=flight.State == FlightState.Failed && !flight.InChallenge ? part is Part.AButton or Part.R : step switch {
                    PadDrill.Orient => part == Part.Up && drill.LookUpNeeded || part == Part.Down && drill.LookDownNeeded,
                    PadDrill.Lift => part is Part.E or Part.RStick,
                    PadDrill.Forward or PadDrill.RunUp => part is Part.W or Part.LStick,
                    PadDrill.Back => part is Part.S or Part.LStick,
                    PadDrill.Left => part is Part.A or Part.LStick,
                    PadDrill.Right => part is Part.D or Part.LStick,
                    PadDrill.YawLeft => part is Part.Left or Part.RStick,
                    PadDrill.YawRight => part is Part.Right or Part.RStick,
                    PadDrill.TurnHome => drill.PadTurn != 0 &&
                        (part == Part.RStick || part == (drill.PadTurn < 0 ? Part.Left : Part.Right)),
                    PadDrill.Brake => part is Part.Space or Part.RG,
                    PadDrill.Replay => part is Part.T or Part.RT,
                    PadDrill.Onboard or PadDrill.View => part is Part.C or Part.BButton,
                    // Free flight accepts any route. Show the pilot's real inputs, not a prescribed sequence.
                    PadDrill.Gate or PadDrill.GateClimb or PadDrill.GateDescent or PadDrill.Return => false,
                    PadDrill.Descend => part is Part.Q or Part.RStick,
                    PadDrill.Precision or PadDrill.Settle => part is Part.Shift or Part.Q or Part.LG or Part.RStick,
                    _=>false };
                if (pressed[i]!=down)
                {
                    pressed[i]=down;
                    if (labels[i]) labels[i].rectTransform.localScale=down ? Vector3.one*.94f : Vector3.one;
                    dirty=true;
                }
                if (down) released[i]=Time.unscaledTime+.15f;
                bool opposite=part==Part.LStick && Vector2.Dot(l,lc)<-.1f || part==Part.RStick && Vector2.Dot(r,rc)<-.1f;
                Color tint = confirmed && down ? Good : locked ? Muted :
                    error && (!suggested || opposite) ? Wrong : Active;
                if (part is Part.LG or Part.RG) tint=Grip;
                Color fill = down ? tint : Base;
                Color border = down ? White : released[i]>Time.unscaledTime ? tint :
                    suggested && !locked ? Color.Lerp(Amber,White,.25f+.24f*Mathf.Sin(Time.unscaledTime*6)) : Edge;
                if (part>=Part.LT && down) fill=Color.Lerp(Base,tint,Mathf.Clamp01(.35f+.65f*value[i]));
                if (faces[i]==fill && edges[i]==border) continue;
                faces[i]=fill;
                edges[i]=border;
                if (labels[i]) labels[i].color=down && fill.g>.57f ? Dark : locked ? Muted : White;
                dirty=true;
            }
            if (dirty) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (quest)
            {
                Controller(mesh,true);
                Controller(mesh,false);
            }
            else if (ground) Shape(mesh,147,35,62,67,19,Base);
            for (int i=0;i<Total;i++)
            {
                var label=labels[i];
                if (!label || !label.gameObject.activeSelf) continue;
                var bounds=label.rectTransform;
                float w=bounds.sizeDelta.x,h=bounds.sizeDelta.y;
                float x=bounds.anchoredPosition.x+w/2,y=-bounds.anchoredPosition.y+h/2;
                float radius=quest ? 11 : 6;
                if (pressed[i]) { w-=2f; h-=2f; y+=1f; }
                Shape(mesh,x,y,w,h,radius,edges[i]);
                Shape(mesh,x,y,w-3.8f,h-3.8f,radius-1.9f,faces[i]);
            }
        }

        private void Controller(VertexHelper mesh,bool isLeft)
        {
            int i=(int)(isLeft ? Part.LStick : Part.RStick);
            float center=isLeft ? 58 : 182;
            float sign=isLeft ? 1 : -1;
            TouchShell(mesh,center,sign);
            var origin=new Vector2(center-sign*17,55);
            Vector2 pos=isLeft ? leftStick : rightStick;
            Vector2 cue=isLeft ? leftCue : rightCue;
            Shape(mesh,origin.x,origin.y,43,43,21.5f,edges[i]);
            Shape(mesh,origin.x,origin.y,39,39,19.5f,new Color32(4,16,24,255));
            if (cue!=Vector2.zero)
            {
                var tip=origin+new Vector2(cue.x,-cue.y)*21;
                var side=new Vector2(-cue.y,cue.x)*5;
                int first=mesh.currentVertCount;
                mesh.AddVert(new Vector3(tip.x+cue.x*6,-tip.y+cue.y*6), Amber,Vector2.zero);
                mesh.AddVert(new Vector3(tip.x+side.x,-tip.y-side.y), Amber,Vector2.zero);
                mesh.AddVert(new Vector3(tip.x-side.x,-tip.y+side.y), Amber,Vector2.zero);
                mesh.AddTriangle(first,first+2,first+1);
            }
            var knob=origin+new Vector2(pos.x,-pos.y)*13;
            Shape(mesh,knob.x,knob.y,17,17,8.5f,pos==Vector2.zero ? Muted : faces[i]);
        }

        // A continuous front rim. The handle starts on exactly the same lower arc,
        // so no second layer or hidden rim can show through the translucent face.
        private static void TouchShell(VertexHelper mesh, float center, float sign)
        {
            const int segments=48;
            Vector2 Face(int i,float inset=0)
            {
                float a=i*(2f*Mathf.PI/segments);
                return new Vector2(center+sign*(52-inset)*Mathf.Cos(a), -56-(41-inset)*Mathf.Sin(a));
            }
            void Strip(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
            {
                int n=mesh.currentVertCount;
                mesh.AddVert(a,color,Vector2.zero);
                mesh.AddVert(b,color,Vector2.zero);
                mesh.AddVert(c,color,Vector2.zero);
                mesh.AddVert(d,color,Vector2.zero);
                mesh.AddTriangle(n,n+1,n+2);
                mesh.AddTriangle(n,n+2,n+3);
            }
            for (int i=0;i<segments;i++)
            {
                Vector2 a=Face(i,1.8f), b=Face(i+1,1.8f);
                Strip(Face(i),Face(i+1),b,a,Edge);
                Strip(a,b,new Vector2(center,-56),new Vector2(center,-56),Base);
            }

            // A tapered grip leans outwards, with a round heel and open top.
            Vector2 Heel(int i,float inset=0)
            {
                float a=(i-9)*Mathf.PI/9;
                return new Vector2(center+sign*(-15+(22-inset)*Mathf.Cos(a)), -108-(23-inset)*Mathf.Sin(a));
            }
            for (int i=9;i<18;i++)
            {
                Vector2 a=Heel(i,1.8f), b=Heel(i+1,1.8f);
                Strip(Face(i),Face(i+1),b,a,Base);
                Strip(a,b,Heel(i+1),Heel(i),Edge);
            }
            Strip(Face(9),Heel(9),Heel(9,1.8f),Face(9),Edge);
            Strip(Face(18),Heel(18),Heel(18,1.8f),Face(18),Edge);
        }

        // One batched mesh for rounded keys, bezels, travel and stick caps. Local Y grows downward.
        private static void Shape(VertexHelper mesh,float x,float y,float w,float h,float radius,Color color)
        {
            int start=mesh.currentVertCount;
            mesh.AddVert(new Vector3(x,-y),color,Vector2.zero);
            int n=radius>12 ? 8 : 4;
            for (int corner=0;corner<4;corner++)
            {
                float cx=x+(corner==0 || corner==3 ? 1 : -1)*(w*.5f-radius);
                float cy=-y+(corner<2 ? 1 : -1)*(h*.5f-radius);
                for (int j=0;j<=n;j++)
                {
                    float a=(corner+j/(float)n)*Mathf.PI*.5f;
                    mesh.AddVert(new Vector3(cx+Mathf.Cos(a)*radius,cy+Mathf.Sin(a)*radius),color,Vector2.zero);
                    int v=mesh.currentVertCount-1;
                    if (v>start+1) mesh.AddTriangle(start,v,v-1);
                }
            }
            mesh.AddTriangle(start,start+1,mesh.currentVertCount-1);
        }
    }
}
