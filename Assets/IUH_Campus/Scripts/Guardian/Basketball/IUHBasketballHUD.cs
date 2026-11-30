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
        static readonly Color BallOrange = new Color(1f, .62f, .11f), Missed = new Color(.36f, .36f, .42f), Pending = new Color(.78f, .78f, .84f);
        static readonly Color Gold = new Color(1f, .79f, .25f);

        GameObject m_Game, m_Prompt;
        Text m_Result, m_BallLabel, m_BestLabel;
        readonly Text[] m_Dots = new Text[BasketballRules.BallsPerRound];
        Bar m_Direction, m_Power;
        float m_ResultUntil;

        public string StatusText => m_BallLabel.text + " · " + m_BestLabel.text;
        public string ResultText => m_Result.text;

        sealed class Bar
        {
            public RectTransform Root;
            public Image[] Zones = new Image[5];
            public RectTransform Pointer;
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

            // Scoreboard below the drone-supply line in the top-left corner: title, 5 balls, ball / best / reward.
            var board = Box(hud.m_Game.transform, "Scoreboard", new Vector2(.015f, .655f), new Vector2(.235f, .845f));
            var stripe = new GameObject("Stripe", typeof(RectTransform)).AddComponent<Image>();
            stripe.transform.SetParent(board, false);
            Stretch(stripe.rectTransform, new Vector2(0, .97f), Vector2.one);
            stripe.color = BallOrange;
            stripe.raycastTarget = false;
            Label(Child(board, new Vector2(.06f, .72f), new Vector2(.94f, .95f)), "NÉM BÓNG RỔ", 24, TextAnchor.MiddleLeft, BallOrange).fontStyle = FontStyle.Bold;
            for (int i = 0; i < hud.m_Dots.Length; i++)
            {
                float x0 = .06f + i * .176f;
                hud.m_Dots[i] = Label(Child(board, new Vector2(x0, .32f), new Vector2(x0 + .17f, .74f)), "○", 64, TextAnchor.MiddleCenter, Pending);
            }
            hud.m_BallLabel = Label(Child(board, new Vector2(.06f, .04f), new Vector2(.36f, .32f)), "", 22, TextAnchor.MiddleLeft, Color.white);
            hud.m_BestLabel = Label(Child(board, new Vector2(.36f, .04f), new Vector2(.68f, .32f)), "", 22, TextAnchor.MiddleLeft, Color.white);
            Label(Child(board, new Vector2(.64f, .04f), new Vector2(.95f, .32f)), $"+{BasketballRules.GoldPerBasket} Vàng/quả", 20, TextAnchor.MiddleRight, Gold);

            var exit = Box(hud.m_Game.transform, "Exit", new Vector2(.89f, .92f), new Vector2(.985f, .975f));
            Label(exit, "<color=#FFC940>[Esc]</color> Thoát", 24, TextAnchor.MiddleCenter, Color.white).supportRichText = true;

            var dirPanel = Box(hud.m_Game.transform, "Direction", new Vector2(.3f, .05f), new Vector2(.7f, .19f));
            Label(Child(dirPanel, new Vector2(0, .68f), new Vector2(1, 1)), "HƯỚNG", 26, TextAnchor.MiddleCenter, Color.white);
            hud.m_Direction = MakeBar(Child(dirPanel, new Vector2(.03f, .3f), new Vector2(.97f, .66f)), false);
            hud.m_Direction.Group = dirPanel.gameObject.AddComponent<CanvasGroup>();
            Label(Child(dirPanel, new Vector2(0, 0), new Vector2(1, .28f)), "[Space / Click] Chốt", 20, TextAnchor.MiddleCenter, new Color(.85f, .85f, .9f));

            var powPanel = Box(hud.m_Game.transform, "Power", new Vector2(.895f, .25f), new Vector2(.965f, .8f));
            Label(Child(powPanel, new Vector2(0, .91f), new Vector2(1, 1)), "LỰC", 26, TextAnchor.MiddleCenter, Color.white);
            hud.m_Power = MakeBar(Child(powPanel, new Vector2(.22f, .03f), new Vector2(.62f, .89f)), true);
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
            for (int i = 0; i < m_Dots.Length && i < results.Length; i++)
            {
                bool current = results[i] == null && i == ball - 1;
                m_Dots[i].text = results[i] == null && !current ? "○" : "●";
                m_Dots[i].color = results[i] == true ? BallOrange : results[i] == false ? Missed : current ? Color.white : Pending;
            }
            m_BallLabel.text = $"Bóng <b>{Mathf.Min(ball, results.Length)}/{results.Length}</b>";
            m_BestLabel.text = $"Kỷ lục <b>{best}/{results.Length}</b>";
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
            // Arrow pointing at the bar: ▼ above the direction bar, ◄ right of the power bar.
            if (bar.Vertical) Place(bar.Pointer, cursor - .06f, cursor + .06f, true, 1.0f, 2.1f);
            else Place(bar.Pointer, cursor - .05f, cursor + .05f, false, .3f, 1.4f);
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
            var arrow = Label(root, vertical ? "◄" : "▼", 40, vertical ? TextAnchor.MiddleLeft : TextAnchor.LowerCenter, Color.white);
            arrow.name = "Pointer";
            var shadow = arrow.gameObject.AddComponent<Outline>();
            shadow.effectColor = new Color(0, 0, 0, .9f);
            shadow.effectDistance = new Vector2(2, -2);
            bar.Pointer = arrow.rectTransform;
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
