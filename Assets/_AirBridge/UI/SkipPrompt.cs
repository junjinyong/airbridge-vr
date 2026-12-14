using UnityEngine;
using UnityEngine.UI;

namespace AirBridge.UI
{
    // The caller owns input, cancellation and completion. Fading the cue never extends a hold.
    [RequireComponent(typeof(CanvasRenderer), typeof(CanvasGroup))]
    internal sealed class SkipPrompt : MaskableGraphic
    {
        private CanvasGroup group;
        private float progress;

        internal static SkipPrompt Create(Transform parent, string name)
        {
            var rect = PilotUi.Rect(parent, name, new Vector2(.5f, 0f), 0, 0, 92, 30);
            rect.pivot = new Vector2(.5f, .5f);
            var prompt = rect.gameObject.AddComponent<SkipPrompt>();
            prompt.raycastTarget = false;
            prompt.group = rect.GetComponent<CanvasGroup>();
            prompt.group.blocksRaycasts = false;
            prompt.group.alpha = 0f;
            var label = PilotUi.Text(rect, "Action", 39, 0, 53, 30, 20, Color.white, true);
            label.text = "SKIP";
            AddShadow(prompt);
            AddShadow(label);
            rect.gameObject.SetActive(false);
            return prompt;

            static void AddShadow(Graphic graphic)
            {
                var shadow = graphic.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, .28f);
                shadow.effectDistance = new Vector2(0f, -1.5f);
            }
        }

        internal void Show(float fraction, bool quest, bool available, float bottom = 0f)
        {
            bool holding = available && fraction > 0f;
            if (!holding && !gameObject.activeSelf) return;
            if (holding)
            {
                rectTransform.anchoredPosition = new Vector2(0f, bottom > 0 ? bottom : quest ? 105f : 58f);
                rectTransform.localScale = Vector3.one * (quest ? 1.12f : 1f);
                if (!gameObject.activeSelf) gameObject.SetActive(true);
                progress = Mathf.Clamp01(fraction);
                SetVerticesDirty();
            }

            group.alpha = available
                ? Mathf.MoveTowards(group.alpha, holding ? 1f : 0f, Time.unscaledDeltaTime / .1f)
                : 0f;
            if (!holding && group.alpha == 0f) gameObject.SetActive(false);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            float radius = rect.height * .5f;
            var center = new Vector2(rect.xMin + radius, rect.center.y);
            Arc(1f, radius, radius - 3f, new Color32(255, 255, 255, 80));
            Arc(progress, radius, radius - 3f, Color.white);

            void Arc(float amount, float outer, float inner, Color32 tint)
            {
                int segments = Mathf.CeilToInt(64f * amount);
                for (int i = 0; i <= segments; i++)
                {
                    float angle = Mathf.Min(i / 64f, amount) * (2f * Mathf.PI);
                    var direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                    int v = mesh.currentVertCount;
                    mesh.AddVert(center + direction * outer, tint, Vector2.zero);
                    mesh.AddVert(center + direction * inner, tint, Vector2.zero);
                    if (i == 0) continue;
                    mesh.AddTriangle(v-2, v, v-1);
                    mesh.AddTriangle(v-1, v, v+1);
                }
            }
        }
    }
}
