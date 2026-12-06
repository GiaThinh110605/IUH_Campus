using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IUHCampus.Guardian.Basketball
{
    /// <summary>
    /// Basketball minigame HUD, built in code: scoreboard with 5 basketball icons (top left), [Esc] hint (top right),
    /// motorbike fuel-gauge style semicircular HƯỚNG meter with rotating arrow needle (bottom centre),
    /// vertical LỰC bar (right), result banner (centre) and the [E] prompt.
    /// </summary>
    public sealed class IUHBasketballHUD : MonoBehaviour
    {
        static readonly Color Green = new Color(.16f, .84f, .32f);
        static readonly Color Orange = new Color(1f, .58f, .10f);
        static readonly Color Red = new Color(.88f, .18f, .16f);
        static readonly Color Panel = new Color(.05f, .07f, .12f, .86f);
        static readonly Color PanelBorder = new Color(1f, 1f, 1f, .16f);
        static readonly Color BallOrange = new Color(1f, .56f, .10f);
        static readonly Color Missed = new Color(.34f, .36f, .42f, .75f);
        static readonly Color Pending = new Color(.55f, .58f, .66f, .42f);
        static readonly Color Gold = new Color(1f, .82f, .28f);

        const float GaugeHalfAngle = 78f; // +/- 78 deg sweep like a motorbike fuel gauge

        GameObject m_Game, m_Prompt;
        Text m_Result, m_BallLabel, m_BestLabel;
        readonly Image[] m_BallIcons = new Image[BasketballRules.BallsPerRound];
        RawImage m_GaugeArc;
        RectTransform m_NeedlePivot;
        CanvasGroup m_DirGroup;
        Bar m_Power;
        float m_ResultUntil;
        int m_LastGaugeKey = -1;

        readonly List<Object> m_OwnedAssets = new List<Object>();
        Sprite m_RoundedPanelSprite, m_BallSprite;

        public string StatusText => m_BallLabel.text + " · " + m_BestLabel.text;
        public string ResultText => m_Result.text;
        public event System.Action OnPromptClicked;
        public event System.Action OnExitClicked;

        sealed class Bar
        {
            public RectTransform Root;
            public Image[] Zones = new Image[5];
            public RectTransform Pointer;
            public CanvasGroup Group;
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
            go.AddComponent<GraphicRaycaster>();
            var hud = go.AddComponent<IUHBasketballHUD>();
            hud.Build(go.transform);
            return hud;
        }

        void Build(Transform root)
        {
            m_RoundedPanelSprite = CreateRoundedRectSprite(64, 64, 14);
            m_BallSprite = CreateBasketballIconSprite(96);

            // [E] Prompt pill (clickable on mobile touch)
            var promptPanel = RoundedBox(root, "Prompt", new Vector2(.37f, .14f), new Vector2(.63f, .205f), Panel, PanelBorder);
            // RoundedBox returns the inner fill; hide the outer border too (it stayed on screen as a light bar).
            m_Prompt = promptPanel.parent.gameObject;
            Label(promptPanel, Application.isMobilePlatform ? "Chạm để Ném bóng rổ" : "<color=#38E8FF><b>[E / Chạm]</b></color> Ném bóng rổ", 28, TextAnchor.MiddleCenter, Color.white);
            var promptImg = promptPanel.GetComponent<Image>();
            if (promptImg != null)
            {
                promptImg.raycastTarget = true;
                var promptBtn = promptPanel.gameObject.AddComponent<Button>();
                promptBtn.targetGraphic = promptImg;
                promptBtn.onClick.AddListener(() => OnPromptClicked?.Invoke());
            }

            m_Game = new GameObject("Game", typeof(RectTransform));
            m_Game.transform.SetParent(root, false);
            Stretch((RectTransform)m_Game.transform, Vector2.zero, Vector2.one);

            // Scoreboard (top-left, below drone-supply line)
            var board = RoundedBox(m_Game.transform, "Scoreboard", new Vector2(.015f, .66f), new Vector2(.245f, .855f), Panel, PanelBorder);
            var stripe = new GameObject("Stripe", typeof(RectTransform)).AddComponent<Image>();
            stripe.transform.SetParent(board, false);
            Stretch(stripe.rectTransform, new Vector2(.03f, .96f), new Vector2(.97f, .99f));
            stripe.color = BallOrange;
            stripe.raycastTarget = false;

            Label(Child(board, new Vector2(.06f, .72f), new Vector2(.94f, .94f)), "NÉM BÓNG RỔ", 23, TextAnchor.MiddleLeft, BallOrange).fontStyle = FontStyle.Bold;
            for (int i = 0; i < m_BallIcons.Length; i++)
            {
                float x0 = .065f + i * .176f;
                var iconArea = Child(board, new Vector2(x0, .34f), new Vector2(x0 + .155f, .70f));
                var img = new GameObject("Ball" + i, typeof(RectTransform)).AddComponent<Image>();
                img.transform.SetParent(iconArea, false);
                Stretch(img.rectTransform, Vector2.zero, Vector2.one);
                img.sprite = m_BallSprite;
                img.preserveAspect = true;
                img.color = Pending;
                img.raycastTarget = false;
                m_BallIcons[i] = img;
            }
            m_BallLabel = Label(Child(board, new Vector2(.06f, .05f), new Vector2(.37f, .31f)), "", 21, TextAnchor.MiddleLeft, Color.white);
            m_BestLabel = Label(Child(board, new Vector2(.36f, .05f), new Vector2(.67f, .31f)), "", 21, TextAnchor.MiddleLeft, Color.white);
            Label(Child(board, new Vector2(.64f, .05f), new Vector2(.94f, .31f)), $"+{BasketballRules.GoldPerBasket} Vàng/quả", 19, TextAnchor.MiddleRight, Gold);

            // Exit hint (top-right, clickable)
            var exit = RoundedBox(m_Game.transform, "Exit", new Vector2(.885f, .92f), new Vector2(.985f, .975f), Panel, PanelBorder);
            Label(exit, Application.isMobilePlatform ? "Thoát" : "<color=#FFC940><b>[Esc]</b></color> Thoát", 23, TextAnchor.MiddleCenter, Color.white);
            var exitImg = exit.GetComponent<Image>();
            if (exitImg != null)
            {
                exitImg.raycastTarget = true;
                var exitBtn = exit.gameObject.AddComponent<Button>();
                exitBtn.targetGraphic = exitImg;
                exitBtn.onClick.AddListener(() => OnExitClicked?.Invoke());
            }

            // Direction fuel-gauge (bottom-centre)
            var dirPanel = RoundedBox(m_Game.transform, "DirectionGauge", new Vector2(.34f, .025f), new Vector2(.66f, .285f), Panel, PanelBorder);
            m_DirGroup = dirPanel.gameObject.AddComponent<CanvasGroup>();

            Label(Child(dirPanel, new Vector2(0f, .84f), new Vector2(1f, .98f)), "HƯỚNG NÉM", 22, TextAnchor.MiddleCenter, Color.white).fontStyle = FontStyle.Bold;

            var gaugeArea = Child(dirPanel, new Vector2(.08f, .16f), new Vector2(.92f, .86f));
            m_GaugeArc = new GameObject("GaugeArc", typeof(RectTransform)).AddComponent<RawImage>();
            m_GaugeArc.transform.SetParent(gaugeArea, false);
            Stretch(m_GaugeArc.rectTransform, Vector2.zero, Vector2.one);
            m_GaugeArc.raycastTarget = false;

            // Left/Right fuel-gauge style side labels
            Label(Child(dirPanel, new Vector2(.03f, .16f), new Vector2(.18f, .34f)), "TRÁI", 17, TextAnchor.MiddleCenter, new Color(.95f, .45f, .42f)).fontStyle = FontStyle.Bold;
            Label(Child(dirPanel, new Vector2(.82f, .16f), new Vector2(.97f, .34f)), "PHẢI", 17, TextAnchor.MiddleCenter, new Color(.95f, .45f, .42f)).fontStyle = FontStyle.Bold;

            // Rotating arrow needle anchored at bottom-centre of the semicircle
            var needleGo = new GameObject("NeedlePivot", typeof(RectTransform));
            needleGo.transform.SetParent(gaugeArea, false);
            m_NeedlePivot = (RectTransform)needleGo.transform;
            m_NeedlePivot.anchorMin = new Vector2(.5f, .11f);
            m_NeedlePivot.anchorMax = new Vector2(.5f, .11f);
            m_NeedlePivot.pivot = new Vector2(.5f, .12f);
            m_NeedlePivot.sizeDelta = new Vector2(46f, 172f);
            m_NeedlePivot.anchoredPosition = Vector2.zero;

            var needleImg = needleGo.AddComponent<RawImage>();
            needleImg.texture = CreateNeedleTexture(64, 256);
            needleImg.raycastTarget = false;

            Label(Child(dirPanel, new Vector2(0f, .01f), new Vector2(1f, .16f)), "<color=#FFC940>[Space / Click]</color> Chốt hướng", 18, TextAnchor.MiddleCenter, new Color(.85f, .88f, .94f));

            // Vertical power bar (right)
            var powPanel = RoundedBox(m_Game.transform, "Power", new Vector2(.895f, .24f), new Vector2(.975f, .81f), Panel, PanelBorder);
            Label(Child(powPanel, new Vector2(0f, .91f), new Vector2(1f, .99f)), "LỰC", 24, TextAnchor.MiddleCenter, Color.white).fontStyle = FontStyle.Bold;
            Label(Child(powPanel, new Vector2(0f, .855f), new Vector2(1f, .915f)), "MẠNH", 14, TextAnchor.MiddleCenter, new Color(.95f, .45f, .42f));
            Label(Child(powPanel, new Vector2(0f, .005f), new Vector2(1f, .06f)), "YẾU", 14, TextAnchor.MiddleCenter, new Color(.95f, .45f, .42f));

            var powFrame = Child(powPanel, new Vector2(.28f, .065f), new Vector2(.72f, .85f));
            var powBg = powFrame.gameObject.AddComponent<Image>();
            powBg.color = new Color(0f, 0f, 0f, .55f);
            powBg.raycastTarget = false;
            m_Power = MakePowerBar(Child(powFrame, new Vector2(.09f, .01f), new Vector2(.91f, .99f)));
            m_Power.Group = powPanel.gameObject.AddComponent<CanvasGroup>();

            // Centre result banner
            var result = new GameObject("Result", typeof(RectTransform));
            result.transform.SetParent(m_Game.transform, false);
            Stretch((RectTransform)result.transform, new Vector2(.28f, .56f), new Vector2(.72f, .70f));
            m_Result = Label(result.transform, "", 56, TextAnchor.MiddleCenter, Color.white);
            m_Result.fontStyle = FontStyle.Bold;
            var outline = m_Result.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, .88f);
            outline.effectDistance = new Vector2(3, -3);

            m_Prompt.SetActive(false);
            m_Game.SetActive(false);
        }

        void OnDestroy()
        {
            for (int i = 0; i < m_OwnedAssets.Count; i++)
                if (m_OwnedAssets[i] != null) Destroy(m_OwnedAssets[i]);
            m_OwnedAssets.Clear();
        }

        public void SetPrompt(bool visible) { if (m_Prompt.activeSelf != visible) m_Prompt.SetActive(visible); }

        public void ShowGame(bool visible) { if (m_Game.activeSelf != visible) m_Game.SetActive(visible); if (!visible) m_Result.text = ""; }

        /// <summary>ball: 1-based ball being thrown; results: per ball, true = basket, false = missed, null = not thrown.</summary>
        public void SetStatus(int ball, bool?[] results, int best)
        {
            for (int i = 0; i < m_BallIcons.Length && i < results.Length; i++)
            {
                bool current = results[i] == null && i == ball - 1;
                m_BallIcons[i].color = results[i] == true ? BallOrange
                    : results[i] == false ? Missed
                    : current ? Color.white
                    : Pending;
                m_BallIcons[i].rectTransform.localScale = current ? Vector3.one * 1.14f : Vector3.one;
            }
            m_BallLabel.text = $"Bóng <b>{Mathf.Min(ball, results.Length)}/{results.Length}</b>";
            m_BestLabel.text = $"Kỷ lục <b>{best}/{results.Length}</b>";
        }

        public void SetDirection(float cursor, float green, bool active)
        {
            m_DirGroup.alpha = active ? 1f : .48f;
            int key = Mathf.RoundToInt(green * 1000f);
            if (key != m_LastGaugeKey)
            {
                m_LastGaugeKey = key;
                if (m_GaugeArc.texture != null)
                {
                    m_OwnedAssets.Remove(m_GaugeArc.texture);
                    Destroy(m_GaugeArc.texture);
                }
                m_GaugeArc.texture = CreateGaugeArcTexture(512, 256, green);
            }
            float angle = Mathf.Lerp(GaugeHalfAngle, -GaugeHalfAngle, Mathf.Clamp01(cursor));
            m_NeedlePivot.localEulerAngles = new Vector3(0f, 0f, angle);
        }

        public void SetPower(float cursor, float green, bool active)
        {
            m_Power.Group.alpha = active ? 1f : .48f;
            float o = BasketballRules.OrangeWidth, g0 = .5f - green * .5f, g1 = .5f + green * .5f;
            float[] edges = { 0f, Mathf.Max(0f, g0 - o), g0, g1, Mathf.Min(1f, g1 + o), 1f };
            for (int i = 0; i < 5; i++)
            {
                var rt = m_Power.Zones[i].rectTransform;
                rt.anchorMin = new Vector2(0f, edges[i]);
                rt.anchorMax = new Vector2(1f, edges[i + 1]);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
            float c = Mathf.Clamp01(cursor);
            m_Power.Pointer.anchorMin = new Vector2(-.22f, c - .018f);
            m_Power.Pointer.anchorMax = new Vector2(1.22f, c + .018f);
            m_Power.Pointer.offsetMin = m_Power.Pointer.offsetMax = Vector2.zero;
        }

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

        Bar MakePowerBar(RectTransform root)
        {
            var bar = new Bar { Root = root };
            Color[] colors = { Red, Orange, Green, Orange, Red };
            for (int i = 0; i < 5; i++)
            {
                var img = new GameObject("Zone" + i, typeof(RectTransform)).AddComponent<Image>();
                img.transform.SetParent(root, false);
                img.color = colors[i];
                img.raycastTarget = false;
                bar.Zones[i] = img;
            }

            // Glowing white indicator bar across the power gauge
            var ptr = new GameObject("Pointer", typeof(RectTransform)).AddComponent<Image>();
            ptr.transform.SetParent(root, false);
            ptr.color = Color.white;
            ptr.raycastTarget = false;
            var ol = ptr.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0f, 0f, .92f);
            ol.effectDistance = new Vector2(2f, -2f);
            bar.Pointer = ptr.rectTransform;
            return bar;
        }

        // ---- Procedural UI textures --------------------------------------------------------------------------

        Texture2D CreateGaugeArcTexture(int w, int h, float green)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            m_OwnedAssets.Add(tex);

            float cx = w * .5f;
            float cy = h * .11f;
            float outerR = h * .84f;
            float innerR = h * .50f;
            float border = 3.5f;

            float o = BasketballRules.OrangeWidth;
            float g0 = .5f - green * .5f;
            float g1 = .5f + green * .5f;
            float o0 = Mathf.Max(0f, g0 - o);
            float o1 = Mathf.Min(1f, g1 + o);

            var pixels = new Color32[w * h];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color darkRim = new Color(.08f, .10f, .16f, .95f);
            Color tickCol = new Color(1f, 1f, 1f, .75f);

            for (int y = 0; y < h; y++)
            {
                float dy = y - cy;
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist < innerR - border - 2f || dist > outerR + border + 2f || dy < -4f)
                    {
                        pixels[y * w + x] = clear;
                        continue;
                    }

                    // Angle in degrees: 0 = straight up, negative = left, positive = right
                    float deg = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;
                    float half = GaugeHalfAngle + 2.5f;
                    if (Mathf.Abs(deg) > half + 1.5f)
                    {
                        pixels[y * w + x] = clear;
                        continue;
                    }

                    float alphaR = SmoothAlpha(dist, innerR - border, outerR + border, 1.8f);
                    float alphaA = 1f - Smoothstep(half - .8f, half + 1.2f, Mathf.Abs(deg));
                    float mask = alphaR * alphaA;
                    if (mask <= .005f) { pixels[y * w + x] = clear; continue; }

                    bool insideBand = dist >= innerR && dist <= outerR && Mathf.Abs(deg) <= GaugeHalfAngle;
                    Color col = darkRim;
                    if (insideBand)
                    {
                        float t = (deg + GaugeHalfAngle) / (2f * GaugeHalfAngle); // 0 = left, 1 = right
                        if (t < o0 || t > o1) col = Red;
                        else if (t < g0 || t > g1) col = Orange;
                        else col = Green;

                        // Subtle radial sheen for depth
                        float rNorm = (dist - innerR) / (outerR - innerR);
                        float sheen = Mathf.Lerp(.82f, 1.12f, rNorm);
                        col = new Color(Mathf.Clamp01(col.r * sheen), Mathf.Clamp01(col.g * sheen), Mathf.Clamp01(col.b * sheen), 1f);

                        // Motorbike-gauge tick marks along outer rim
                        if (rNorm > .78f)
                        {
                            float step = (2f * GaugeHalfAngle) / 10f;
                            float nearest = Mathf.Abs(Mathf.DeltaAngle(deg, Mathf.Round(deg / step) * step));
                            if (nearest < .9f) col = Color.Lerp(col, tickCol, .7f);
                        }
                        // Zone divider thin lines
                        float[] div = { o0, g0, g1, o1 };
                        for (int d = 0; d < div.Length; d++)
                        {
                            if (Mathf.Abs(t - div[d]) < .0045f) col = Color.Lerp(col, darkRim, .75f);
                        }
                    }

                    col.a *= mask;
                    pixels[y * w + x] = col;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        Texture2D CreateNeedleTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            m_OwnedAssets.Add(tex);

            float cx = w * .5f;
            float pivotY = h * .12f;
            float tipY = h * .95f;
            float hubR = w * .28f;
            var pixels = new Color32[w * h];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color outline = new Color(.06f, .07f, .11f, .96f);
            Color hubColor = BallOrange;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - cx);
                    float dHub = Mathf.Sqrt((x - cx) * (x - cx) + (y - pivotY) * (y - pivotY));

                    // Pivot cap circle at the base
                    if (dHub <= hubR + 2f)
                    {
                        float a = 1f - Smoothstep(hubR, hubR + 1.8f, dHub);
                        Color c = dHub > hubR - 3.5f ? outline : (dHub < hubR * .42f ? Color.white : hubColor);
                        c.a *= a;
                        pixels[y * w + x] = c;
                        continue;
                    }

                    if (y < pivotY || y > tipY + 2f) { pixels[y * w + x] = clear; continue; }

                    // Tapered arrow needle + arrowhead near the tip
                    float frac = (y - pivotY) / (tipY - pivotY);
                    float halfW;
                    if (frac > .76f)
                    {
                        // Triangular arrowhead
                        float headT = (frac - .76f) / .24f;
                        halfW = Mathf.Lerp(w * .36f, 0f, headT);
                    }
                    else
                    {
                        halfW = Mathf.Lerp(w * .14f, w * .08f, frac / .76f);
                    }

                    float outW = halfW + 2.6f;
                    if (dx > outW + 1.5f) { pixels[y * w + x] = clear; continue; }

                    float alpha = 1f - Smoothstep(outW - .5f, outW + 1.2f, dx);
                    Color col = dx > halfW ? outline : Color.white;
                    col.a *= alpha;
                    pixels[y * w + x] = col;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        Sprite CreateRoundedRectSprite(int w, int h, int r)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            m_OwnedAssets.Add(tex);
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (w - 1 - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (h - 1 - r)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = 1f - Smoothstep(r - 1f, r + .5f, d);
                    pixels[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            m_OwnedAssets.Add(sp);
            return sp;
        }

        Sprite CreateBasketballIconSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            m_OwnedAssets.Add(tex);
            float half = size * .5f, rad = half - 3f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / rad;
                    float ny = (y - half) / rad;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    if (d > 1.06f) { pixels[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                    float alpha = 1f - Smoothstep(.96f, 1.04f, d);
                    // Subtle spherical shading + classic basketball black seams
                    float shade = Mathf.Clamp01(1.08f - .32f * ((nx + .25f) * (nx + .25f) + (ny - .3f) * (ny - .3f)));
                    bool seam = Mathf.Abs(nx) < .065f || Mathf.Abs(ny) < .065f
                        || Mathf.Abs(Mathf.Sqrt((nx - .78f) * (nx - .78f) + ny * ny) - .58f) < .055f
                        || Mathf.Abs(Mathf.Sqrt((nx + .78f) * (nx + .78f) + ny * ny) - .58f) < .055f
                        || d > .90f;
                    Color c = seam ? new Color(.14f, .10f, .08f, alpha) : new Color(shade, shade, shade, alpha);
                    pixels[y * size + x] = c;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
            m_OwnedAssets.Add(sp);
            return sp;
        }

        static float Smoothstep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / Mathf.Max(.0001f, b - a));
            return t * t * (3f - 2f * t);
        }

        static float SmoothAlpha(float v, float min, float max, float feather)
        {
            return Smoothstep(min - feather, min, v) * (1f - Smoothstep(max, max + feather, v));
        }

        // ---- UI builders -------------------------------------------------------------------------------------

        RectTransform RoundedBox(Transform parent, string name, Vector2 min, Vector2 max, Color fill, Color borderColor)
        {
            var border = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            border.transform.SetParent(parent, false);
            Stretch(border.rectTransform, min, max);
            border.sprite = m_RoundedPanelSprite;
            border.type = Image.Type.Sliced;
            border.color = borderColor;
            border.raycastTarget = false;

            var inner = new GameObject("Fill", typeof(RectTransform)).AddComponent<Image>();
            inner.transform.SetParent(border.transform, false);
            Stretch(inner.rectTransform, Vector2.zero, Vector2.one);
            inner.rectTransform.offsetMin = new Vector2(2f, 2f);
            inner.rectTransform.offsetMax = new Vector2(-2f, -2f);
            inner.sprite = m_RoundedPanelSprite;
            inner.type = Image.Type.Sliced;
            inner.color = fill;
            inner.raycastTarget = false;
            return inner.rectTransform;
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
