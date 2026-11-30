using UnityEngine;
using UnityEngine.UI;

namespace IUHCampus.Guardian.Basketball
{
    /// <summary>
    /// Basketball minigame HUD, built in code: balls and best score (top left), [Esc] hint (top right),
    /// HƯỚNG bar (bottom centre), LỰC bar (right), result banner (centre) and the [E] prompt.
    /// </summary>
    public sealed class IUHBasketballHUD : MonoBehaviour
    {
        static readonly Color Green = new Color(.18f, .8f, .25f), Orange = new Color(1f, .6f, .1f), Red = new Color(.86f, .16f, .14f);
        static readonly Color Panel = new Color(.04f, .05f, .09f, .82f);

        GameObject m_Game, m_Prompt;
        Text m_Status, m_Result;
        Bar m_Direction, m_Power;
        float m_ResultUntil;

        public string StatusText => m_Status.text;
        public string ResultText => m_Result.text;

        sealed class Bar
        {
            public RectTransform Root;
            public Image[] Zones = new Image[5];
            public RectTransform Cursor;
            public CanvasGroup Group;
            public bool Vertical;
        }

        public static IUHBasketballHUD Create()
        {
            var go = new GameObject("Basketball HUD", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 880;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            var hud = go.AddComponent<IUHBasketballHUD>();

            hud.m_Prompt = Box(go.transform, "Prompt", new Vector2(.4f, .16f), new Vector2(.6f, .22f)).gameObject;
            Label(hud.m_Prompt.transform, "[E] Ném bóng rổ", 30, TextAnchor.MiddleCenter, Color.white);

            hud.m_Game = new GameObject("Game", typeof(RectTransform));
            hud.m_Game.transform.SetParent(go.transform, false);
            Stretch((RectTransform)hud.m_Game.transform, Vector2.zero, Vector2.one);

            // Below the drone-supply line that sits in the top-left corner.
            var status = Box(hud.m_Game.transform, "Status", new Vector2(.015f, .72f), new Vector2(.27f, .84f));
            hud.m_Status = Label(status, "", 28, TextAnchor.MiddleCenter, Color.white);
            hud.m_Status.supportRichText = true;

            var exit = Box(hud.m_Game.transform, "Exit", new Vector2(.89f, .92f), new Vector2(.985f, .975f));
            Label(exit, "<color=#FFC940>[Esc]</color> Thoát", 24, TextAnchor.MiddleCenter, Color.white).supportRichText = true;

            var dirPanel = Box(hud.m_Game.transform, "Direction", new Vector2(.3f, .05f), new Vector2(.7f, .19f));
            Label(Child(dirPanel, new Vector2(0, .68f), new Vector2(1, 1)), "HƯỚNG", 26, TextAnchor.MiddleCenter, Color.white);
            hud.m_Direction = MakeBar(Child(dirPanel, new Vector2(.03f, .3f), new Vector2(.97f, .66f)), false);
            hud.m_Direction.Group = dirPanel.gameObject.AddComponent<CanvasGroup>();
            Label(Child(dirPanel, new Vector2(0, 0), new Vector2(1, .28f)), "[Space / Click] Chốt", 20, TextAnchor.MiddleCenter, new Color(.85f, .85f, .9f));

            var powPanel = Box(hud.m_Game.transform, "Power", new Vector2(.885f, .25f), new Vector2(.96f, .8f));
            Label(Child(powPanel, new Vector2(0, 0), new Vector2(.42f, 1)), "L\nỰ\nC", 26, TextAnchor.MiddleCenter, Color.white);
            hud.m_Power = MakeBar(Child(powPanel, new Vector2(.45f, .04f), new Vector2(.9f, .96f)), true);
            hud.m_Power.Group = powPanel.gameObject.AddComponent<CanvasGroup>();

            var result = new GameObject("Result", typeof(RectTransform));
            result.transform.SetParent(hud.m_Game.transform, false);
            Stretch((RectTransform)result.transform, new Vector2(.3f, .55f), new Vector2(.7f, .68f));
            hud.m_Result = Label(result.transform, "", 52, TextAnchor.MiddleCenter, Color.white);
            hud.m_Result.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .8f);

            hud.m_Prompt.SetActive(false);
            hud.m_Game.SetActive(false);
            return hud;
        }

        public void SetPrompt(bool visible) { if (m_Prompt.activeSelf != visible) m_Prompt.SetActive(visible); }

        public void ShowGame(bool visible) { if (m_Game.activeSelf != visible) m_Game.SetActive(visible); if (!visible) m_Result.text = ""; }

        /// <summary>ball: 1-based ball being thrown; results: per ball, true = basket, false = missed, null = not thrown.</summary>
        public void SetStatus(int ball, bool?[] results, int best)
        {
            var dots = new System.Text.StringBuilder();
            foreach (var r in results)
                dots.Append(r == true ? "<color=#FF9F1C>●</color> " : r == false ? "<color=#5A5A66>●</color> " : "<color=#C9C9D1>○</color> ");
            m_Status.text = $"{dots.ToString().TrimEnd()}\nBóng {Mathf.Min(ball, results.Length)}/{results.Length} · Kỷ lục {best}/{results.Length}" +
                            $" · <color=#FFC940>+{BasketballRules.GoldPerBasket} Vàng</color>/quả";
        }

        public void SetDirection(float cursor, float green, bool active) => SetBar(m_Direction, cursor, green, active);
        public void SetPower(float cursor, float green, bool active) => SetBar(m_Power, cursor, green, active);

        public void ShowResult(string text, Color color, float seconds)
        {
            m_Result.text = text;
            m_Result.color = color;
            m_ResultUntil = Time.time + seconds;
        }

        void Update()
        {
            if (m_Result.text.Length > 0 && Time.time > m_ResultUntil) m_Result.text = "";
        }

        static void SetBar(Bar bar, float cursor, float green, bool active)
        {
            bar.Group.alpha = active ? 1f : .45f;
            float o = BasketballRules.OrangeWidth, g0 = .5f - green * .5f, g1 = .5f + green * .5f;
            float[] edges = { 0f, Mathf.Max(0f, g0 - o), g0, g1, Mathf.Min(1f, g1 + o), 1f };
            for (int i = 0; i < 5; i++) Place(bar.Zones[i].rectTransform, edges[i], edges[i + 1], bar.Vertical);
            Place(bar.Cursor, cursor - .008f, cursor + .008f, bar.Vertical, -.25f, 1.25f);
        }

        static void Place(RectTransform rect, float from, float to, bool vertical, float crossMin = 0f, float crossMax = 1f)
        {
            rect.anchorMin = vertical ? new Vector2(crossMin, from) : new Vector2(from, crossMin);
            rect.anchorMax = vertical ? new Vector2(crossMax, to) : new Vector2(to, crossMax);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static Bar MakeBar(RectTransform root, bool vertical)
        {
            var bar = new Bar { Root = root, Vertical = vertical };
            Color[] colors = { Red, Orange, Green, Orange, Red };
            for (int i = 0; i < 5; i++)
            {
                var img = new GameObject("Zone" + i, typeof(RectTransform)).AddComponent<Image>();
                img.transform.SetParent(root, false);
                img.color = colors[i];
                img.raycastTarget = false;
                bar.Zones[i] = img;
            }
            var cursor = new GameObject("Cursor", typeof(RectTransform)).AddComponent<Image>();
            cursor.transform.SetParent(root, false);
            cursor.color = Color.white;
            cursor.raycastTarget = false;
            bar.Cursor = cursor.rectTransform;
            return bar;
        }

        static RectTransform Box(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var img = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(parent, false);
            Stretch(img.rectTransform, min, max);
            img.color = Panel;
            img.raycastTarget = false;
            return img.rectTransform;
        }

        static RectTransform Child(Transform parent, Vector2 min, Vector2 max)
        {
            var go = new GameObject("Area", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Stretch((RectTransform)go.transform, min, max);
            return (RectTransform)go.transform;
        }

        static Text Label(Transform parent, string text, int size, TextAnchor anchor, Color color)
        {
            var label = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            label.transform.SetParent(parent, false);
            Stretch(label.rectTransform, Vector2.zero, Vector2.one);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.alignment = anchor;
            label.color = color;
            label.text = text;
            label.supportRichText = true;
            label.raycastTarget = false;
            return label;
        }

        static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
