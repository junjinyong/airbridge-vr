using AirBridge.Mission;
using AirBridge.VR;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using static AirBridge.UI.PilotUi;

namespace AirBridge.UI
{
    internal sealed class ChallengeResults
    {
        private static readonly Color Gold = new Color32(255,209,89,255);
        private static readonly Color Ink = new Color32(9,27,38,248);
        private static readonly Color Rail = new Color32(54,83,91,255);
        private readonly RectTransform panel, footer, prompt, cursor;
        private readonly Text total, rank, tieNote, record, tip, field, saveHint;
        private readonly Text[] rows = new Text[4], amounts = new Text[4], buttons = new Text[3];
        private readonly Text[] places = new Text[ChallengeLeaderboard.Capacity], names = new Text[ChallengeLeaderboard.Capacity],
            scores = new Text[ChallengeLeaderboard.Capacity];
        private readonly TrackedRescueControllers hands;
        private readonly FlightInput pilot;
        private ChallengeKeyboard keyboard;
        private readonly Image[] backgrounds = new Image[3], markers = new Image[3];
        private readonly ChallengeStar[] stars = new ChallengeStar[3];
        private int lastTotal, lastChoice, hover=-1;
        private string lastName;
        private bool revealFinished;

        internal ChallengeResults(Transform canvas,TrackedRescueControllers hands,FlightInput pilot)
        {
            this.hands=hands;
            this.pilot=pilot;
            panel = Panel(canvas,"Challenge result",new Vector2(.5f,.5f),-352,208,704,416,Ink);
            Line(panel,"Finish flag",24,-1,78,5,Mint);
            Text(panel,"Finish",24,-11,360,47,30,White,true).text="FLIGHT COMPLETE";
            rank=Right(panel,"Rank",374,-14,305,40,20,Mint);
            tieNote=Right(panel,"Tie note",328,-31,351,26,17,White);
            tieNote.text="Earlier entries take priority.";
            Line(panel,"Rule",24,-60,656,1,Rail);

            total = Text(panel,"Score",24,-64,160,79,57,Gold,true);
            for (int i=0;i<3;i++)
            {
                var star=Rect(panel,"Rating "+i,TopLeft,207+51*i,-101,45,45);
                star.pivot=new Vector2(.5f,.5f);
                stars[i]=star.gameObject.AddComponent<ChallengeStar>();
                stars[i].raycastTarget=false;
            }
            record=Text(panel,"Best",182,-124,180,27,16,Mint,true);
            record.text="NEW RECORD!";
            record.alignment=TextAnchor.MiddleCenter;
            for (int i=0;i<4;i++)
            {
                float y=-153-38*i;
                rows[i]=Text(panel,"Measure "+i,25,y,240,35,19,Muted);
                amounts[i]=Right(panel,"Points "+i,266,y,92,35,22,i==3 ? Amber : White);
            }
            var board=Panel(panel,"Local top five",TopLeft,386,-77,295,232,new Color32(22,52,63,235));
            Text(board,"Header",18,-6,260,37,17,Mint,true).text="TOP 5   |   THIS DEVICE";
            for (int i=0;i<names.Length;i++)
            {
                float y=-45-36*i;
                places[i]=Text(board,"Rank "+i,17,y,37,34,18,Muted,true);
                names[i]=Text(board,"Pilot "+i,57,y,155,34,18,White,true);
                scores[i]=Right(board,"Score "+i,212,y,65,34,20,White);
                if (i<names.Length-1) Line(board,"Divider",17,y-35,260,1,Rail);
            }
            Line(panel,"Rule",24,-320,656,1,Rail);
            prompt=Rect(panel,"Name entry",TopLeft,24,-331,656,76);
            Text(prompt,"Label",0,0,160,44,20,Mint,true).text="PILOT NAME";
            Line(prompt,"Field",157,0,289,44,Rail);
            Line(prompt,"Underline",157,-42,289,2,Mint);
            field=Text(prompt,"Name",171,0,264,42,22,White,true);
            saveHint=Right(prompt,"Action",455,0,200,44,20,Mint);
            Text(prompt,"Help",157,-46,485,27,16,Muted).text="A–Z and 0–9, up to 8 characters. Leave blank to skip.";
            footer=Rect(panel,"Finish actions",TopLeft,24,-331,656,76);
            string[] actions={"Retry Challenge","Free Flight","Main Menu"};
            for (int i=0;i<3;i++)
            {
                backgrounds[i]=Line(footer,actions[i],222*i,0,212,44,Rail);
                markers[i]=Line(footer,"Focus "+i,222*i,-41,212,3,Mint);
                buttons[i]=Text(footer,actions[i]+" Label",222*i,0,212,44,19,White,true);
                buttons[i].alignment=TextAnchor.MiddleCenter;
                buttons[i].text=actions[i];
            }
            cursor=Line(panel,"Pointer",0,0,7,7,White).rectTransform;
            cursor.pivot=Vector2.one*.5f;
            cursor.gameObject.SetActive(false);
            tip=Text(footer,"Input",0,-45,656,30,16,Muted);
            tip.alignment=TextAnchor.MiddleCenter;
        }

        private static Text Right(Transform parent,string name,float x,float y,float w,float h,int size,Color color)
        {
            var text=Text(parent,name,x,y,w,h,size,color,true);
            text.alignment=TextAnchor.MiddleRight;
            return text;
        }

        internal void Hide()
        {
            if (footer.gameObject.activeSelf && panel.gameObject.activeSelf && hands && hands.presentation.IsQuest)
                hands.HideRay();
            panel.gameObject.SetActive(false);
            cursor.gameObject.SetActive(false);
            keyboard?.Hide();
        }

        private void PaintBoard(ChallengeLeaderboard board)
        {
            int place=1;
            for (int i=0;i<names.Length;i++)
            {
                int points=board.Entry(i);
                if (i>0 && points!=board.Entry(i-1)) place=i+1;
                places[i].text=points<0 ? "–" : "#"+place;
                names[i].text=points<0 ? "" : board.Name(i);
                scores[i].text=points<0 ? "" : points.ToString();
                bool mine=board.CurrentSlot==i;
                places[i].color=mine ? Gold : Muted;
                names[i].color=scores[i].color=mine ? Gold : White;
            }
        }

        private void Reveal(FlightChallenge game)
        {
            var score=game.Score;
            float t=game.PhaseTime;
            int sum=0;
            for (int i=0;i<4;i++)
            {
                int value=i switch {0=>score.Collection,1=>score.Speed,2=>score.Precision,_=>-score.Penalty};
                float fraction=Mathf.InverseLerp(.1f+.63f*i,.7f+.63f*i,t);
                int partial=Mathf.RoundToInt(value*Mathf.SmoothStep(0,1,fraction));
                sum+=partial;
                amounts[i].text=partial>0 ? "+"+partial : partial.ToString();
            }
            sum=Mathf.Clamp(sum,0,ChallengeScore.Maximum);
            if (sum!=lastTotal) total.text=(lastTotal=sum).ToString();
            for (int i=0;i<3;i++)
            {
                float since=t-FlightChallenge.StarTime(i);
                bool earned=since>=0 && i<score.Stars;
                stars[i].color=earned ? Gold : Rail;
                stars[i].transform.localScale=Vector3.one*(earned ? 1+.46f*Mathf.Exp(-since*9) : .84f);
            }
            record.gameObject.SetActive(game.Board.Record && t>=4);
            revealFinished=game.Revealed;
        }

        internal void Paint(FlightChallenge game,bool quest,bool changed)
        {
            var score=game.Score;
            var board=game.Board;
            if (changed)
            {
                panel.gameObject.SetActive(true);
                footer.gameObject.SetActive(false);
                prompt.gameObject.SetActive(false);
                lastTotal=lastChoice=hover=-1;
                lastName=null;
                revealFinished=false;
                bool tied=board.TiedOutsideBoard;
                rank.text=(tied ? "TIED FOR #" : "YOUR RANK   #")+board.Rank;
                rank.rectTransform.anchoredPosition=new Vector2(374,tied ? -1 : -14);
                tieNote.gameObject.SetActive(tied);
                rows[0].text=$"Coins    {score.Coins} / {ChallengeScore.CoinCount}";
                int tenths=Mathf.RoundToInt(score.Seconds*10);
                rows[1].text=$"Flight time    {tenths/600}:{tenths/10%60:00}.{tenths%10}";
                rows[2].text=$"From center    {score.Distance:0.00} m";
                rows[3].text="Crashes    "+score.Crashes;
                PaintBoard(board);
                tip.text=quest ? "Point + right trigger     |     Left stick + X" : "Click an option     |     A or D + Enter";
            }
            if (!revealFinished) Reveal(game);
            if (game.EnteringName)
            {
                if (quest)
                {
                    panel.gameObject.SetActive(false);
                    keyboard ??= new ChallengeKeyboard(panel.parent,hands,pilot);
                    keyboard.Paint(game);
                }
                else if (lastName!=game.PilotName)
                {
                    lastName=game.PilotName;
                    prompt.gameObject.SetActive(true);
                    field.text=lastName+(lastName.Length<ChallengeLeaderboard.NameLimit ? "_" : "");
                    names[board.CurrentSlot].text=lastName.Length==0 ? ChallengeLeaderboard.Anonymous : lastName;
                    saveHint.text=lastName.Length==0 ? "ENTER   Skip" : "ENTER   Save";
                }
                return;
            }
            if (!game.ShowMenu) return;
            if (lastChoice<0)
            {
                keyboard?.Hide();
                panel.gameObject.SetActive(true);
                prompt.gameObject.SetActive(false);
                PaintBoard(board);
            }
            footer.gameObject.SetActive(true);
            int hit=quest ? ChallengeKeyboard.Point(hands,panel,cursor,backgrounds) : MouseHit();
            bool click=quest ? pilot.TriggerPressed : Mouse.current?.leftButton.wasPressedThisFrame==true;
            // Ignore the input that revealed this footer, including Save and Skip.
            if (lastChoice>=0 && hit>=0 && click)
            {
                game.ActivateResult(hit);
                Hide();
                return;
            }
            if (hit==hover && lastChoice==game.Choice) return;
            hover=hit;
            lastChoice=game.Choice;
            for (int i=0;i<buttons.Length;i++)
            {
                bool selected=i==lastChoice && hover<0;
                markers[i].gameObject.SetActive(hover>=0 && i!=hover && i==lastChoice);
                buttons[i].color=i==hover || selected ? Ink : White;
                backgrounds[i].color=i==hover ? Amber : selected ? Mint : Rail;
            }
        }

        private int MouseHit()
        {
            var mouse=Mouse.current;
            if (mouse==null) return -1;
            var position=mouse.position.ReadValue();
            for (int i=0;i<backgrounds.Length;i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(backgrounds[i].rectTransform,position,null))
                    return i;
            return -1;
        }
    }
}
