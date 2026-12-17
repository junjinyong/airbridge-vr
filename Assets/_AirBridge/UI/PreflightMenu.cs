using AirBridge.Mission;
using UnityEngine;
using UnityEngine.UI;
using static AirBridge.UI.PilotUi;

namespace AirBridge.UI
{
    /// <summary>One stationary panel, with the same hit rectangles for screen and tracked rays.</summary>
    internal sealed class PreflightMenu
    {
        private readonly RescueScenario scenario;
        private readonly RectTransform panel;
        private readonly Text title, subtitle, shortcut;
        private readonly RectTransform[] rows = new RectTransform[7];
        private readonly Text[] labels = new Text[7], values = new Text[7];
        private static readonly Color Navy = new Color32(10, 28, 40, 253);
        private static readonly Color Slate = new Color32(36, 62, 76, 250);
        private bool settings;
        private readonly RectTransform face;
        private LeaderboardPanel leaderboard;
        private bool viewing;
        internal bool EditingSettings => (settings || viewing) && panel.gameObject.activeSelf;
        private int hover = -1;

        internal PreflightMenu(RescueScenario owner)
        {
            scenario = owner;
            var canvas = new GameObject("Solgae preflight", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            canvas.gameObject.layer = 5;
            canvas.renderMode = RenderMode.WorldSpace;
            panel = (RectTransform)canvas.transform;
            panel.SetParent(owner.transform, false);
            panel.sizeDelta = new Vector2(780, 304);
            panel.localScale = Vector3.one * .0023f;
            BuildEnclosure();
            face = Panel(panel, "Flight desk", TopLeft, 0, 0, 780, 304, Navy);
            Line(face,"Signal",30,-28,6,59,Mint);
            title = Text(face,"Title",54,-18,500,46,36,White,true);
            subtitle = Text(face,"Detail",55,-62,610,32,22,Muted);
            shortcut = Text(face,"Shortcut",500,-22,248,36,19,Mint,true);
            shortcut.alignment = TextAnchor.MiddleRight;
            for (int i=0;i<rows.Length;i++)
            {
                var row = rows[i] = Panel(face,"Option " + i,TopLeft,0,0,0,0,Slate);
                labels[i] = Text(row,"Label",0,0,0,0,25,White,true);
                values[i] = Text(row,"Value",0,0,0,0,21,Mint,true);
                values[i].alignment = TextAnchor.MiddleRight;
            }
        }

        private void BuildEnclosure()
        {
            var bezel = new Color32(23,35,42,255);
            var steel = new Color32(69,86,94,255);
            var rim = new Color32(124,143,147,255);
            Panel(panel,"Pedestal",TopLeft,318,-310,144,300,bezel);
            Line(panel,"Pedestal inset",328,-325,124,280,steel);
            Line(panel,"Chamfer",328,-325,5,280,rim);
            Panel(panel,"Case",TopLeft,-19,18,818,355,bezel);
            Panel(panel,"Brushed rim",TopLeft,-16,15,812,346,steel);
            Line(panel,"Upper edge",-16,15,801,3,rim);
            Panel(panel,"Glass recess",TopLeft,-10,9,800,321,bezel);
            for (int i=0;i<9;i++) Line(panel,"Vent",358+8*i,-317,4,8,bezel);
            Line(panel,"Ready LED",733,-320,31,3,Mint);
        }

        internal void Open(Vector3 eye, Quaternion heading, bool quest)
        {
            panel.SetPositionAndRotation(eye + heading * new Vector3(0,-.70f,2.06f), heading);
            panel.gameObject.SetActive(true);
            viewing = settings = false;
            leaderboard?.Close();
            face.gameObject.SetActive(true);
            Refresh(quest);
        }

        internal void Hide() => panel.gameObject.SetActive(false);

        private void Refresh(bool quest)
        {
            var options = scenario.Options;
            shortcut.text = quest ? "POINT + R TRIGGER" : "HOLD RMB → LOOK";
            title.text = settings ? "Flight settings" : "Solgae Village";
            subtitle.text = settings ? "Settings apply to this session." :
                "Tutorial   →   Free Flight   →   Score Challenge";
            rows[2].gameObject.SetActive(true);
            rows[3].gameObject.SetActive(settings);
            rows[4].gameObject.SetActive(settings);
            rows[5].gameObject.SetActive(settings && quest);
            rows[6].gameObject.SetActive(!settings);
            shortcut.gameObject.SetActive(!settings);
            if (settings)
            {
                Option(0,30,quest ? 93 : 110,430,"Turn sensitivity",options.GentleTurn ? "Gentle" : "Standard");
                Option(1,30,quest ? 161 : 201,430,"Starting view",options.ChaseView ? "Third person" : "First person");
                if (quest) Option(5,30,229,430,"Ground turning",options.SnapTurn ? "Snap 30°" : "Smooth");
                Option(2,474,93,276,"Captions",options.LargeCaptions ? "Large" : "Standard");
                Option(3,610,20,140,"Back","‹");
                Option(4,474,161,276,"Input overlay",options.Overlay switch
                {
                    InputOverlayMode.Off => "Off",
                    InputOverlayMode.Auto => "Auto",
                    InputOverlayMode.Always => "Always",
                    _ => "Training only"
                });
            }
            else
            {
                Option(0,30,110,353,"Start Mission",quest ? "X" : "ENTER");
                Option(1,397,110,353,"Flight Challenge","›");
                Option(6,30,201,353,"Leaderboard","›");
                Option(2,397,201,353,"Settings","›");
            }
            Highlight(-1);
        }

        private void Option(int i,float x,float y,float width,string label,string value)
        {
            float h = settings && (i == 3 || x == 474 || rows[5].gameObject.activeSelf) ? 58 : 77;
            rows[i].sizeDelta = new Vector2(width,h);
            rows[i].anchoredPosition = new Vector2(x,-y);
            labels[i].text = label;
            values[i].text = value;
            labels[i].rectTransform.anchoredPosition = new Vector2(23,0);
            values[i].rectTransform.anchoredPosition = new Vector2(width-179,0);
            labels[i].rectTransform.sizeDelta = new Vector2(width-40,h);
            values[i].rectTransform.sizeDelta = new Vector2(156,h);
            if (i == 4)
            {
                labels[i].fontSize = values[i].fontSize = 20;
                labels[i].alignment = values[i].alignment = TextAnchor.MiddleLeft;
                labels[i].rectTransform.sizeDelta = values[i].rectTransform.sizeDelta = new Vector2(width-40,32);
                labels[i].rectTransform.anchoredPosition = new Vector2(23,0);
                values[i].rectTransform.anchoredPosition = new Vector2(23,-25);
            }
        }

        private void Highlight(int selected)
        {
            hover = selected;
            for (int i=0;i<rows.Length;i++)
            {
                bool primary = !settings && i == 0;
                bool hot = i == selected;
                rows[i].GetComponent<PilotPanel>().color = hot ? Amber : primary ? Mint : Slate;
                labels[i].color = primary || hot ? Navy : White;
                values[i].color = primary || hot ? Navy : Mint;
            }
        }

        internal bool Point(Ray ray, out float distance)
        {
            int hit = -1;
            bool inside = new Plane(-panel.forward,panel.position).Raycast(ray,out distance) && distance < 6f;
            if (inside)
            {
                var point = ray.GetPoint(distance);
                inside = panel.rect.Contains(panel.InverseTransformPoint(point));
                for (int i=0;inside && i<rows.Length;i++)
                    if (rows[i].gameObject.activeSelf && rows[i].rect.Contains(rows[i].InverseTransformPoint(point)))
                    { hit=i; break; }
            }
            if (viewing)
            {
                leaderboard.Point(ray.GetPoint(distance),inside);
                return inside;
            }
            if (hit != hover)
            {
                Highlight(hit);
                if (!settings) subtitle.text = hit == 0 ? "Emergency delivery    |    2 stops    |    4 min" :
                    hit == 6 ? "Top five pilots on this device" : hit == 2 ? "Controls, camera and display" :
                    "Tutorial   →   Free Flight   →   Score Challenge";
            }
            return inside;
        }

        private void ReturnHome(bool quest)
        {
            viewing=false;
            face.gameObject.SetActive(true);
            Refresh(quest);
        }

        internal void ReadKeyboard()
        {
            if (viewing && leaderboard.ReadKeyboard(UnityEngine.InputSystem.Keyboard.current)) ReturnHome(false);
        }

        internal void Select(bool shortcutPressed, bool quest)
        {
            if (viewing)
            {
                if (leaderboard.Select(shortcutPressed)) ReturnHome(quest);
                return;
            }
            if (shortcutPressed)
            {
                if (!settings) scenario.BeginExercise();
                return;
            }
            if (hover < 0) return;
            if (!settings)
            {
                if (hover==6)
                {
                    viewing=true;
                    hover=-1;
                    face.gameObject.SetActive(false);
                    leaderboard ??= new LeaderboardPanel(panel,scenario.Leaderboard);
                    leaderboard.Open();
                    return;
                }
                if (hover==0) { scenario.BeginExercise(); return; }
                if (hover==1) { scenario.BeginTutorial(); return; }
                settings=true;
            }
            else
            {
                var options = scenario.Options;
                switch (hover)
                {
                    case 0: options.GentleTurn = !options.GentleTurn; break;
                    case 1: options.ChaseView = !options.ChaseView; break;
                    case 2: options.LargeCaptions = !options.LargeCaptions; break;
                    case 3: settings=false; break;
                    case 4: options.CycleOverlay(quest); break;
                    case 5: options.SnapTurn = !options.SnapTurn; break;
                }
            }
            Refresh(quest);
        }
    }
}
