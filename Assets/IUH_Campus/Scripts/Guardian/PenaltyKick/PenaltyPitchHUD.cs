using System;
using UnityEngine;
using UnityEngine.UI;

namespace IUHCampus.Guardian.PenaltyKick
{
    /// <summary>
    /// Runtime Canvas HUD for 1v1 Campus Penalty: 5-shot scoreboard, Aim & Power bars,
    /// touch/click Shoot & Exit buttons, result banner and clickable [E] prompt.
    /// </summary>
    public sealed class PenaltyPitchHUD : MonoBehaviour
    {
        private static readonly Color PanelBg = new Color(0.05f, 0.08f, 0.14f, 0.90f);
        private static readonly Color GoldColor = new Color(1f, 0.84f, 0.25f);
        private static readonly Color GreenColor = new Color(0.16f, 0.86f, 0.36f);
        private static readonly Color RedColor = new Color(0.88f, 0.20f, 0.18f);
        private static readonly Color PendingColor = new Color(0.45f, 0.48f, 0.55f, 0.55f);

        public event Action OnPromptClicked;
        public event Action OnActionClicked;
        public event Action OnExitClicked;

        private GameObject m_GameRoot;
        private GameObject m_PromptRoot;
        private Text m_ScoreLabel;
        private Text m_BestLabel;
        private Text m_PhaseHint;
        private Text m_ResultLabel;
        private RectTransform m_AimPointer;
        private RectTransform m_PowerPointer;
        private CanvasGroup m_AimGroup;
        private CanvasGroup m_PowerGroup;
        private readonly Image[] m_ShotDots = new Image[PenaltyRules.ShotsPerRound];
        private float m_ResultUntil;

        public static PenaltyPitchHUD Create()
        {
            var go = new GameObject("Penalty Pitch HUD", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 886;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            go.AddComponent<GraphicRaycaster>();
            var hud = go.AddComponent<PenaltyPitchHUD>();
            hud.Build(go.transform);
            return hud;
        }

        private void Update()
        {
            if (m_ResultLabel != null && m_ResultLabel.gameObject.activeSelf && Time.unscaledTime >= m_ResultUntil)
            {
                m_ResultLabel.gameObject.SetActive(false);
            }
        }

        public void SetPrompt(bool visible)
        {
            if (m_PromptRoot != null) m_PromptRoot.SetActive(visible);
        }

        public void ShowGame(bool visible)
        {
            if (m_GameRoot != null) m_GameRoot.SetActive(visible);
            if (!visible && m_ResultLabel != null) m_ResultLabel.gameObject.SetActive(false);
        }

        public void UpdateScoreboard(int shotIndex, int goals, int bestGoals, bool?[] results)
        {
            if (m_ScoreLabel != null)
            {
                m_ScoreLabel.text = $"PENALTY: {goals}/{PenaltyRules.ShotsPerRound}  (Lượt {Mathf.Min(shotIndex, PenaltyRules.ShotsPerRound)})";
            }
            if (m_BestLabel != null)
            {
                m_BestLabel.text = $"KỶ LỤC: {bestGoals}/{PenaltyRules.ShotsPerRound}";
            }
            for (int i = 0; i < m_ShotDots.Length; i++)
            {
                if (m_ShotDots[i] == null) continue;
                if (results == null || i >= results.Length || !results[i].HasValue)
                    m_ShotDots[i].color = PendingColor;
                else
                    m_ShotDots[i].color = results[i].Value ? GreenColor : RedColor;
            }
        }

        public void SetPhase(PenaltyPhase phase, float aimT, float powerT)
        {
            if (m_AimGroup != null) m_AimGroup.alpha = phase == PenaltyPhase.Aim ? 1f : 0.45f;
            if (m_PowerGroup != null) m_PowerGroup.alpha = phase == PenaltyPhase.Power ? 1f : 0.45f;

            if (m_AimPointer != null)
            {
                m_AimPointer.anchorMin = new Vector2(aimT, 0f);
                m_AimPointer.anchorMax = new Vector2(aimT, 1f);
                m_AimPointer.anchoredPosition = Vector2.zero;
            }
            if (m_PowerPointer != null)
            {
                m_PowerPointer.anchorMin = new Vector2(powerT, 0f);
                m_PowerPointer.anchorMax = new Vector2(powerT, 1f);
                m_PowerPointer.anchoredPosition = Vector2.zero;
            }

            if (m_PhaseHint != null)
            {
                switch (phase)
                {
                    case PenaltyPhase.Aim:
                        m_PhaseHint.text = Application.isMobilePlatform ? "CHỌN HƯỚNG SÚT (CHẠM)" : "CHỌN HƯỚNG SÚT (SPACE / CHẠM)";
                        break;
                    case PenaltyPhase.Power:
                        m_PhaseHint.text = "CHỌN LỰC SÚT (TRÁNH VẠCH ĐỎ)";
                        break;
                    case PenaltyPhase.Flight:
                        m_PhaseHint.text = "ĐANG SÚT...";
                        break;
                    default:
                        m_PhaseHint.text = string.Empty;
                        break;
                }
            }
        }

        public void ShowResult(string message, Color color, float duration = 1.9f)
        {
            if (m_ResultLabel == null) return;
            m_ResultLabel.text = message;
            m_ResultLabel.color = color;
            m_ResultLabel.gameObject.SetActive(true);
            m_ResultUntil = Time.unscaledTime + duration;
        }

        private void Build(Transform root)
        {
            m_GameRoot = Panel(root, "GameRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            m_GameRoot.SetActive(false);

            // Top-left scoreboard
            var box = Panel(m_GameRoot.transform, "Scoreboard", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -28f), new Vector2(400f, 128f), PanelBg);
            box.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);

            m_ScoreLabel = Label(box.transform, "Score", new Vector2(18f, -14f), new Vector2(364f, 36f),
                24, FontStyle.Bold, GoldColor, TextAnchor.MiddleLeft);
            m_BestLabel = Label(box.transform, "Best", new Vector2(18f, -50f), new Vector2(364f, 28f),
                19, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);

            for (int i = 0; i < m_ShotDots.Length; i++)
            {
                var dot = Panel(box.transform, $"Shot_{i}", new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(20f + i * 38f, 14f), new Vector2(24f, 24f), PendingColor);
                dot.GetComponent<RectTransform>().pivot = new Vector2(0f, 0f);
                m_ShotDots[i] = dot.GetComponent<Image>();
            }

            // Top-right exit
            var exitObj = Panel(m_GameRoot.transform, "ExitBtn", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -28f), new Vector2(170f, 52f), PanelBg);
            exitObj.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            exitObj.GetComponent<Image>().raycastTarget = true;
            exitObj.AddComponent<Button>().onClick.AddListener(() => OnExitClicked?.Invoke());
            var exitTxt = Label(exitObj.transform, "Lbl", Vector2.zero, Vector2.zero, 19, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(exitTxt.rectTransform);
            exitTxt.text = Application.isMobilePlatform ? "THOÁT" : "[ESC] THOÁT";

            // Bottom meters
            var meters = Panel(m_GameRoot.transform, "Meters", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 26f), new Vector2(540f, 178f), PanelBg);
            meters.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

            m_PhaseHint = Label(meters.transform, "Hint", new Vector2(0f, -10f), new Vector2(500f, 30f),
                20, FontStyle.Bold, GoldColor, TextAnchor.MiddleCenter);
            m_PhaseHint.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            m_PhaseHint.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            m_PhaseHint.rectTransform.pivot = new Vector2(0.5f, 1f);
            m_PhaseHint.rectTransform.anchoredPosition = new Vector2(0f, -10f);

            m_AimPointer = BuildBar(meters.transform, "AimBar", -52f, GreenColor, 0.08f, 0.92f, out m_AimGroup);
            m_PowerPointer = BuildBar(meters.transform, "PowerBar", -96f, GreenColor, 0f, PenaltyRules.OverbarThreshold, out m_PowerGroup);

            var shootObj = Panel(meters.transform, "ShootBtn", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 12f), new Vector2(240f, 40f), new Color(0.16f, 0.68f, 0.34f, 0.96f));
            shootObj.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            shootObj.GetComponent<Image>().raycastTarget = true;
            shootObj.AddComponent<Button>().onClick.AddListener(() => OnActionClicked?.Invoke());
            var shootTxt = Label(shootObj.transform, "Lbl", Vector2.zero, Vector2.zero, 20, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(shootTxt.rectTransform);
            shootTxt.text = "CHỐT / SÚT";

            // Result banner
            m_ResultLabel = Label(m_GameRoot.transform, "Result", Vector2.zero, new Vector2(760f, 110f),
                38, FontStyle.Bold, GoldColor, TextAnchor.MiddleCenter);
            m_ResultLabel.rectTransform.anchorMin = new Vector2(0.5f, 0.62f);
            m_ResultLabel.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
            m_ResultLabel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            m_ResultLabel.gameObject.SetActive(false);

            // Clickable proximity prompt
            m_PromptRoot = Panel(root, "PromptRoot", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 110f), new Vector2(400f, 56f), PanelBg);
            m_PromptRoot.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            m_PromptRoot.GetComponent<Image>().raycastTarget = true;
            m_PromptRoot.AddComponent<Button>().onClick.AddListener(() => OnPromptClicked?.Invoke());
            var pTxt = Label(m_PromptRoot.transform, "PromptText", Vector2.zero, Vector2.zero, 22, FontStyle.Bold, GoldColor, TextAnchor.MiddleCenter);
            Stretch(pTxt.rectTransform);
            pTxt.text = Application.isMobilePlatform ? "Chạm để Đá Penalty 1v1" : "[E / Chạm] Đá Penalty 1v1";
            m_PromptRoot.SetActive(false);
        }

        private static RectTransform BuildBar(Transform parent, string name, float yOffset, Color goodColor,
            float goodMin, float goodMax, out CanvasGroup group)
        {
            var bar = Panel(parent, name, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, yOffset), new Vector2(460f, 26f), RedColor);
            bar.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            group = bar.AddComponent<CanvasGroup>();

            var good = Panel(bar.transform, "Good", new Vector2(goodMin, 0f), new Vector2(goodMax, 1f), Vector2.zero, Vector2.zero, goodColor);
            Stretch(good.GetComponent<RectTransform>());

            var ptr = Panel(bar.transform, "Pointer", new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(10f, 8f), Color.white);
            var ptrRt = ptr.GetComponent<RectTransform>();
            ptrRt.pivot = new Vector2(0.5f, 0.5f);
            return ptrRt;
        }

        private static GameObject Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        private static Text Label(Transform parent, string name, Vector2 pos, Vector2 size, int fontSize, FontStyle style, Color color, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var txt = go.GetComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.raycastTarget = false;
            return txt;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
