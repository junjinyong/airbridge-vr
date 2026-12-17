using AirBridge.Mission;
using AirBridge.VR;
using UnityEngine;
using UnityEngine.UI;
using static AirBridge.UI.PilotUi;

namespace AirBridge.UI
{
    // Created once, only for a qualifying Touch score. Hit-test the visible keys on the stereo HUD plane.
    internal sealed class ChallengeKeyboard
    {
        private static readonly Color Ink = new Color32(9,27,38,252);
        private static readonly Color KeyFace = new Color32(42,71,86,255);
        private const string Characters="1234567890QWERTYUIOPASDFGHJKLZXCVBNM";
        private const int Delete=36, Skip=37, Save=38;
        private readonly TrackedRescueControllers hands;
        private readonly FlightInput input;
        private readonly RectTransform panel, cursor;
        private readonly Text name, summary, limit;
        private readonly Image[] keys = new Image[Save+1];
        private readonly Text[] labels = new Text[Save+1];
        private int hover=-1;
        private string lastName;

        internal ChallengeKeyboard(Transform canvas,TrackedRescueControllers hands,FlightInput input)
        {
            this.hands=hands;
            this.input=input;
            panel=Panel(canvas,"Pilot keyboard",new Vector2(.5f,.5f),-352,208,704,416,Ink);
            Line(panel,"Flag",24,-1,78,5,Mint);
            Text(panel,"Title",24,-12,340,35,25,White,true).text="ENTER PILOT NAME";
            summary=Text(panel,"Score",370,-12,310,35,20,Amber,true);
            summary.alignment=TextAnchor.MiddleRight;
            Line(panel,"Field",25,-53,404,49,KeyFace);
            name=Text(panel,"Name",40,-53,360,49,26,Mint,true);
            limit=Text(panel,"Limit",444,-53,236,49,18,Muted,true);
            limit.alignment=TextAnchor.MiddleRight;
            int[] widths={10,10,9,7};
            int index=0;
            for (int r=0;r<widths.Length;r++)
            {
                float x=352-33*widths[r]+3;
                for (int column=0;column<widths[r];column++)
                {
                    Key(index,Characters[index].ToString(),x,-114-53*r,60);
                    index++;
                    x+=66;
                }
            }
            Key(Delete,"Delete",25,-332,190);
            Key(Skip,"Skip",222,-332,190);
            Key(Save,"Save",419,-332,260);
            var hint=Text(panel,"Hint",24,-382,656,28,16,Muted);
            hint.text="Right trigger to type     |     X to save or skip an empty name";
            hint.alignment=TextAnchor.MiddleCenter;
            cursor=Line(panel,"Pointer",0,0,7,7,White).rectTransform;
            cursor.pivot=Vector2.one*.5f;
            foreach (var graphic in panel.GetComponentsInChildren<Graphic>(true))
                graphic.material=hands.presentation.questHudMaterial;
            panel.gameObject.SetActive(false);
        }

        private void Key(int i,string value,float x,float y,float width)
        {
            keys[i]=Line(panel,"Key "+value,x,y,width,47,KeyFace);
            labels[i]=Text(keys[i].transform,"Letter",0,0,width,47,i<Delete ? 24 : 20,White,true);
            labels[i].text=value;
            labels[i].alignment=TextAnchor.MiddleCenter;
        }

        internal void Hide()
        {
            if (!panel.gameObject.activeSelf) return;
            hands.HideRay();
            panel.gameObject.SetActive(false);
        }

        internal void Paint(FlightChallenge game)
        {
            if (!panel.gameObject.activeSelf)
            {
                panel.gameObject.SetActive(true);
                summary.text=$"RANK  #{game.Board.Rank}     |     {game.Score.Total}";
                lastName=null;
            }
            int hit=Point(hands,panel,cursor,keys);
            if (hit>=0 && input.TriggerPressed)
            {
                if (hit==Skip || hit==Save)
                {
                    if (hit==Skip || game.PilotName.Length>0) game.FinishName(hit==Skip);
                }
                else game.TypeName(hit==Delete ? '\b' : Characters[hit]);
            }
            if (lastName==game.PilotName && hover==hit) return;
            lastName=game.PilotName;
            hover=hit;
            bool full=lastName.Length==ChallengeLeaderboard.NameLimit;
            name.text=lastName+(full ? "" : "_");
            limit.text=$"A–Z    0–9      {lastName.Length} / {ChallengeLeaderboard.NameLimit}";
            for (int i=0;i<keys.Length;i++)
            {
                bool disabled=i<Delete ? full : i!=Skip && lastName.Length==0;
                bool hot=i==hit && !disabled;
                bool primary=i==Save && !disabled;
                keys[i].color=hot ? Amber : primary ? Mint : KeyFace;
                labels[i].color=hot || primary ? Ink : disabled ? Muted : White;
            }
        }

        internal static int Point(TrackedRescueControllers hands,RectTransform panel,RectTransform cursor,Image[] keys)
        {
            if (!hands.TryAim(out Ray ray) || !new Plane(-panel.forward,panel.position).Raycast(ray,out float distance) ||
                distance>4)
            {
                cursor.gameObject.SetActive(false);
                hands.HideRay();
                return -1;
            }
            var point=ray.GetPoint(distance);
            int hit=-1;
            bool inside=panel.rect.Contains(panel.InverseTransformPoint(point));
            if (inside)
            {
                for (int i=0;i<keys.Length;i++)
                {
                    var key=keys[i].rectTransform;
                    if (key.rect.Contains(key.InverseTransformPoint(point))) { hit=i; break; }
                }
                if (hit<0) cursor.position=point;
            }
            cursor.gameObject.SetActive(inside && hit<0);
            hands.DrawRay(ray,distance,hit>=0);
            return hit;
        }
    }
}
