using AirBridge.Mission;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static AirBridge.UI.PilotUi;

namespace AirBridge.UI
{
    // The PIN prevents accidental clears at a shared kiosk. It is not an account credential.
    internal sealed class LeaderboardPanel
    {
        private const string ExhibitionPin = "1190";
        private enum Page { Scores, Pin, Confirm }
        private const int Back=10, Clear=11, Delete=12, Unlock=13, Cancel=14, Keep=15, Erase=16;
        private static readonly Color Ink=new Color32(10,28,40,255);
        private static readonly Color KeyFace=new Color32(36,62,76,255);
        private static readonly Color Coral=new Color32(255,149,119,255);
        private readonly RectTransform[] pages=new RectTransform[3], buttons=new RectTransform[17];
        private readonly Text[] captions=new Text[17];
        private readonly Text[] places=new Text[ChallengeLeaderboard.Capacity],
            names=new Text[ChallengeLeaderboard.Capacity], scores=new Text[ChallengeLeaderboard.Capacity];
        private readonly Text total, prompt, mask;
        private readonly ChallengeLeaderboard board;
        private Page page;
        private int hover=-1;
        private string pin="";

        internal LeaderboardPanel(Transform panel, ChallengeLeaderboard board)
        {
            this.board=board;
            for (int i=0;i<pages.Length;i++)
                pages[i]=Panel(panel,"Leaderboard "+(Page)i,TopLeft,0,0,780,304,Ink);
            var list=pages[0];
            Line(list,"Flag",28,-22,6,37,Mint);
            Text(list,"Title",50,-16,356,48,32,White,true).text="Leaderboard";
            total=Text(list,"Total",360,-20,158,40,20,Mint,true);
            total.alignment=TextAnchor.MiddleRight;
            for (int i=0;i<places.Length;i++)
            {
                float y=-74-i*43;
                var row=Panel(list,"Position "+(i+1),TopLeft,28,y,498,39,i==0?KeyFace:Glass);
                places[i]=Text(row,"Rank",16,0,64,39,20,i==0?Amber:Muted,true);
                names[i]=Text(row,"Name",94,0,244,39,23,White,true);
                scores[i]=Text(row,"Score",355,0,121,39,24,i==0?Amber:Mint,true);
                scores[i].alignment=TextAnchor.MiddleRight;
            }
            Button(list,Back,"Back",548,-74,202,65);
            Button(list,Clear,"Clear",548,-217,202,65);
            var padlock=buttons[Clear];
            Line(padlock,"Lock",30,-31,19,15,Amber);
            Line(padlock,"Latch",33,-21,13,3,Amber);
            Line(padlock,"Left",33,-23,3,9,Amber);
            Line(padlock,"Right",43,-23,3,9,Amber);

            var keypad=pages[1];
            Text(keypad,"Title",32,-22,360,49,31,White,true).text="Clear leaderboard";
            prompt=Text(keypad,"Prompt",34,-80,338,40,21,Muted);
            mask=Text(keypad,"Digits",36,-117,302,60,33,Mint,true);
            Button(keypad,Cancel,"Cancel",32,-213,280,65);
            for (int i=0;i<12;i++)
            {
                int key=i<9 ? i+1 : i==9 ? Delete : i==10 ? 0 : Unlock;
                Button(keypad,key,key==Delete?"Delete":key==Unlock?"OK":key.ToString(),
                    365+131*(i%3),-24-66*(i/3),122,58);
            }
            var consent=pages[2];
            Text(consent,"Title",38,-33,690,53,35,White,true).text="Erase all local scores?";
            Text(consent,"Detail",40,-93,690,47,22,Muted).text="Names, scores and the flight count will be lost on this device.";
            // OK on the keypad is over Keep, never over Erase.
            Button(consent,Erase,"Erase all",38,-203,318,68);
            Button(consent,Keep,"Keep scores",374,-203,368,68);
            Close();
        }

        private void Button(Transform parent,int id,string text,float x,float y,float w,float h)
        {
            var rect=buttons[id]=Panel(parent,text,TopLeft,x,y,w,h,KeyFace);
            var label=captions[id]=Text(rect,"Label",0,0,w,h,23,White,true);
            label.alignment=TextAnchor.MiddleCenter;
            label.text=text;
        }

        internal void Close()
        {
            pin="";
            hover=-1;
            foreach (var view in pages) view.gameObject.SetActive(false);
        }

        internal void Open() => Show(Page.Scores);

        private void Show(Page next)
        {
            Close();
            page=next;
            pages[(int)page].gameObject.SetActive(true);
            if (page==Page.Scores)
            {
                total.text=board.Flights==1 ? "1 flight" : board.Flights+" flights";
                int rank=1;
                for (int i=0;i<places.Length;i++)
                {
                    int score=board.Entry(i);
                    if (i>0 && board.Entry(i-1)!=score) rank=i+1;
                    places[i].text="#"+(score<0 ? i+1 : rank);
                    names[i].text=score<0 ? "–" : board.Name(i);
                    scores[i].text=score<0 ? "" : score.ToString();
                }
            }
            if (page==Page.Pin) DisplayPin();
            Highlight(-1);
        }

        private void DisplayPin(bool wrong=false)
        {
            prompt.text=wrong ? "Incorrect PIN. Try again." : "Enter the four-digit PIN";
            prompt.color=wrong ? Coral : Muted;
            mask.text=string.Join("   ",new string('*',pin.Length).PadRight(4,'_').ToCharArray());
        }

        private void Highlight(int selected)
        {
            hover=selected;
            for (int i=0;i<buttons.Length;i++)
            {
                if (!buttons[i].gameObject.activeSelf || !buttons[i].parent.gameObject.activeSelf) continue;
                bool hot=i==selected;
                bool primary=i==Back || i==Keep || i==Unlock && pin.Length==4;
                buttons[i].GetComponent<PilotPanel>().color=hot ? (i==Clear ? new Color32(85,67,42,255) : Amber) : primary ? Mint : KeyFace;
                captions[i].color=hot && i==Clear ? Amber : hot || primary ? Ink : i==Erase ? Coral : White;
            }
        }

        internal void Point(Vector3 point,bool inside)
        {
            int next=-1;
            for (int i=0;inside && i<buttons.Length;i++)
                if (buttons[i].gameObject.activeInHierarchy && buttons[i].rect.Contains(buttons[i].InverseTransformPoint(point)))
                { next=i; break; }
            if (next!=hover) Highlight(next);
        }

        internal bool Select(bool enter) => Act(enter ? (page==Page.Pin ? Unlock : -1) : hover);

        private bool Act(int id)
        {
            if (id<0) return false;
            if (page==Page.Scores)
            {
                if (id==Back) { Close(); return true; }
                if (id==Clear) Show(Page.Pin);
            }
            else if (page==Page.Confirm)
            {
                if (id==Erase) board.Clear();
                if (id==Erase || id==Keep) Open();
            }
            else if (id==Cancel) Open();
            else
            {
                if (id<=9 && pin.Length<4) pin+=id;
                if (id==Delete && pin.Length>0) pin=pin.Substring(0,pin.Length-1);
                if (id==Unlock && pin==ExhibitionPin) { Show(Page.Confirm); return false; }
                bool wrong=id==Unlock && pin.Length==4;
                if (wrong) pin="";
                DisplayPin(wrong);
                Highlight(hover);
            }
            return false;
        }

        internal bool ReadKeyboard(Keyboard keyboard)
        {
            if (keyboard==null) return false;
            if (keyboard.escapeKey.wasPressedThisFrame)
                return Act(page==Page.Pin ? Cancel : page==Page.Confirm ? Keep : Back);
            if (page!=Page.Pin) return false;
            if (keyboard.backspaceKey.wasPressedThisFrame || keyboard.deleteKey.wasPressedThisFrame) Act(Delete);
            if (keyboard.numpadEnterKey.wasPressedThisFrame) { Act(Unlock); return false; }
            for (int i=0;i<10;i++)
            {
                var row=i==0 ? Key.Digit0 : Key.Digit1+i-1;
                if (keyboard[row].wasPressedThisFrame || keyboard[Key.Numpad0+i].wasPressedThisFrame) Act(i);
            }
            return false;
        }
    }
}
