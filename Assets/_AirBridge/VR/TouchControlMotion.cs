using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;

namespace AirBridge.VR
{
    public enum TouchPart { None, Stick, Primary, Secondary, Trigger, Grip, Rest }

    // Tracked controller contacts identify a surface, not the articulated position of a finger.
    internal sealed class TouchControlMotion
    {
        private readonly bool left;
        private readonly Transform grip, thumb, index;
        private readonly Dictionary<TouchPart,Transform> pivots = new();
        private readonly Dictionary<TouchPart,Vector3> rests = new();
        private readonly MeshRenderer squeezeSurface;
        private readonly MaterialPropertyBlock squeezeTint = new();
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private float gripLight;
        private InputDevice device;
        private AxisControl primary, secondary, trigger, squeeze, gripPressed, touchPrimary, touchSecondary,
            touchStick, touchTrigger, touchRest;
        private Vector2Control stick;
        public TouchPart Contact { get; private set; }

        public TouchControlMotion(Transform grip, bool left, Material light)
        {
            this.grip=grip;
            this.left=left;
            foreach (var mesh in grip.GetComponentsInChildren<MeshRenderer>(true))
            {
                TouchPart part = mesh.name switch {
                    "thumbstick" => TouchPart.Stick, "x_button" or "a_button" => TouchPart.Primary,
                    "y_button" or "b_button" => TouchPart.Secondary, "squeeze" => TouchPart.Grip,
                    "trigger" => TouchPart.Trigger, _ => TouchPart.None
                };
                if (part==TouchPart.None) continue;
                if (part==TouchPart.Grip) squeezeSurface=mesh;
                var pivot = new GameObject(mesh.name+" pivot").transform;
                pivot.SetParent(grip,false);
                pivot.position=mesh.transform.TransformPoint(mesh.localBounds.center);
                mesh.transform.SetParent(pivot,true);
                pivots.Add(part,pivot);
                rests.Add(part,pivot.localPosition);
            }
            thumb=MakeTip("Thumb contact",light); index=MakeTip("Index contact",light);
        }

        private Transform MakeTip(string name,Material material)
        {
            // A contact light needs only the built-in render mesh. CreatePrimitive also
            // requests a SphereCollider which IL2CPP may strip from the Android player.
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");
            go.transform.SetParent(grip,false);
            go.transform.localScale=new Vector3(.014f,.009f,.017f);
            var r=go.GetComponent<Renderer>(); r.sharedMaterial=material;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows=false;
            go.SetActive(false);
            return go.transform;
        }

        private void Bind(InputDevice next)
        {
            device=next;
            AxisControl Axis(string name) => next?.TryGetChildControl<AxisControl>(name);
            stick=next?.TryGetChildControl<Vector2Control>("primary2DAxis");
            primary=Axis("primaryButton"); secondary=Axis("secondaryButton");
            trigger=Axis("trigger"); gripPressed=Axis("gripPressed"); squeeze=Axis("grip") ?? gripPressed;
            touchPrimary=Axis("primaryTouched"); touchSecondary=Axis("secondaryTouched");
            touchStick=Axis("thumbstickTouched"); touchTrigger=Axis("triggerTouched"); touchRest=Axis("thumbrestTouched");
        }

        private static float Read(AxisControl control) => control?.ReadValue() ?? 0;
        public void Sample(bool tracked)
        {
            var next=left ? XRController.leftHand : XRController.rightHand;
            if (device!=next) Bind(next);
            Vector2 tilt=tracked ? stick?.ReadValue() ?? Vector2.zero : Vector2.zero;
            float a=tracked ? Read(primary) : 0, b=tracked ? Read(secondary) : 0;
            float pull=tracked ? Read(trigger) : 0, close=tracked ? Read(squeeze) : 0;
            if (pivots.TryGetValue(TouchPart.Stick,out var top))
                top.localRotation=Quaternion.Euler(tilt.y*19,0,-tilt.x*19);
            Move(TouchPart.Primary,Vector3.down*(a*.0022f));
            Move(TouchPart.Secondary,Vector3.down*(b*.0022f));
            Move(TouchPart.Trigger,Vector3.back*(pull*.005f));
            Move(TouchPart.Grip,(left ? Vector3.left : Vector3.right)*(close*.003f));
            bool engaged = tracked && (gripPressed != null ? Read(gripPressed) > .5f : close > .55f);
            UpdateGripLight(close,engaged);
            TouchPart pad=TouchPart.None;
            if (tracked)
            {
                if (a>.15f || Read(touchPrimary)>.5f) pad=TouchPart.Primary;
                else if (b>.15f || Read(touchSecondary)>.5f) pad=TouchPart.Secondary;
                else if (tilt.sqrMagnitude>.025f || Read(touchStick)>.5f) pad=TouchPart.Stick;
                else if (Read(touchRest)>.5f) pad=TouchPart.Rest;
            }
            bool onTrigger=tracked && (pull>.04f || Read(touchTrigger)>.5f);
            SetTip(thumb,pad,pad==TouchPart.Rest ? Vector3.up*.004f : Vector3.up*.007f);
            SetTip(index,onTrigger ? TouchPart.Trigger : TouchPart.None,Vector3.forward*.007f);
            Contact = engaged ? TouchPart.Grip : pull>.3f ? TouchPart.Trigger :
                pad!=TouchPart.None && pad!=TouchPart.Rest ? pad : onTrigger ? TouchPart.Trigger : pad;
        }

        // OpenXR exposes squeeze travel, but no capacitive grip touch. Leave the
        // controller atlas intact at rest, including when tracking is interrupted.
        private void UpdateGripLight(float travel, bool engaged)
        {
            if (!squeezeSurface) return;
            float level = engaged ? Mathf.Lerp(.8f,1f,travel) : .64f*Mathf.InverseLerp(.04f,.55f,travel);
            if (Mathf.Approximately(gripLight,level)) return;
            gripLight=level;
            if (level == 0f) { squeezeSurface.SetPropertyBlock(null); return; }
            squeezeTint.SetTexture(BaseMap,Texture2D.whiteTexture);
            // Scale a single sky-blue tint. Adding green independently shifts the
            // hue with travel, especially when the brightest channel clips.
            float brightness = Mathf.Lerp(1.05f,1.68f,level);
            squeezeTint.SetColor(BaseColor,new Color(.26f*brightness,.8f*brightness,brightness,1f));
            squeezeSurface.SetPropertyBlock(squeezeTint);
        }

        private void Move(TouchPart part,Vector3 offset)
        {
            if (pivots.TryGetValue(part,out var pivot)) pivot.localPosition=rests[part]+offset;
        }
        public Vector3 Point(TouchPart part)
        {
            if (pivots.TryGetValue(part,out var pivot)) return pivot.localPosition;
            return new Vector3(left ? .013f : -.013f,.011f,.011f);
        }
        private void SetTip(Transform tip,TouchPart part,Vector3 offset)
        {
            tip.gameObject.SetActive(part!=TouchPart.None);
            if (part!=TouchPart.None) tip.localPosition=Point(part)+offset;
        }
    }
}
