using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IUHCampus.Guardian.FestivalBooth
{
    /// <summary>
    /// Runtime Canvas HUD for the Festival Can-Knockdown booth: scoreboard (top-left),
    /// exit button (top-right), Aim & Power bars with a touch/click throw button (bottom-centre),
    /// result banner (centre) and proximity [E] prompt.
    /// </summary>
    public sealed class IUHFestivalBoothHUD : MonoBehaviour
    {
        private static readonly Color PanelBg = new Color(0.06f, 0.08f, 0.14f, 0.88f);
        private static readonly Color AccentGold = new Color(1f, 0.82f, 0.25f);
        private static readonly Color AccentRed = new Color(0.92f, 0.24f, 0.22f);
        private static readonly Color AccentGreen = new Color(0.18f, 0.85f, 0.36f);
        private static readonly Color BallActive = new Color(0.95f, 0.42f, 0.14f);
        private static readonly Color BallSpent = new Color(0.32f, 0.35f, 0.42f, 0.65f);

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
        private readonly Image[] m_BallIcons = new Image[FestivalBoothRules.ThrowsPerRound];
        private readonly List<UnityEngine.Object> m_OwnedAssets = new List<UnityEngine.Object>();
        private float m_ResultUntil;

        public string ResultText => m_ResultLabel != null ? m_ResultLabel.text : string.Empty;

        public static IUHFestivalBoothHUD Create()
        {
            var go = new GameObject("Festival Booth HUD", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 882;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            go.AddComponent<GraphicRaycaster>();
            var hud = go.AddComponent<IUHFestivalBoothHUD>();
            hud.Build(go.transform);
            return hud;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < m_OwnedAssets.Count; i++)
            {
                if (m_OwnedAssets[i] != null) Destroy(m_OwnedAssets[i]);
            }
            m_OwnedAssets.Clear();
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

        public void UpdateScoreboard(int knockedCans, int throwsLeft, int bestCans)
        {
            if (m_ScoreLabel != null)
            {
                m_ScoreLabel.text = $"LON ĐỔ: {knockedCans}/{FestivalBoothRules.TotalCans}";
            }
            if (m_BestLabel != null)
            {
                m_BestLabel.text = $"KỶ LỤC: {bestCans}/{FestivalBoothRules.TotalCans}";
            }
            for (int i = 0; i < m_BallIcons.Length; i++)
            {
                if (m_BallIcons[i] != null)
                {
                    m_BallIcons[i].color = i < throwsLeft ? BallActive : BallSpent;
                }
            }
        }

        public void SetPhase(BoothPhase phase, float aimT, float powerT)
        {
            if (m_AimGroup != null) m_AimGroup.alpha = phase == BoothPhase.Aim ? 1f : 0.45f;
            if (m_PowerGroup != null) m_PowerGroup.alpha = phase == BoothPhase.Power ? 1f : 0.45f;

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
                    case BoothPhase.Aim:
                        m_PhaseHint.text = "CHỌN HƯỚNG (SPACE / CHẠM)";
                        break;
                    case BoothPhase.Power:
                        m_PhaseHint.text = "CHỌN LỰC NÉM (SPACE / CHẠM)";
                        break;
                    case BoothPhase.Flight:
                        m_PhaseHint.text = "ĐANG NÉM...";
                        break;
                    case BoothPhase.RoundEnd:
                        m_PhaseHint.text = "HOÀN TẤT LƯỢT CHƠI";
                        break;
                    default:
                        m_PhaseHint.text = string.Empty;
                        break;
                }
            }
        }

        public void ShowResult(string message, Color color, float durationSeconds = 2.2f)
        {
            if (m_ResultLabel == null) return;
            m_ResultLabel.text = message;
            m_ResultLabel.color = color;
            m_ResultLabel.gameObject.SetActive(true);
            m_ResultUntil = Time.unscaledTime + durationSeconds;
        }

        private void Build(Transform root)
        {
            m_GameRoot = CreatePanel(root, "GameRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            m_GameRoot.SetActive(false);

            BuildScoreboard(m_GameRoot.transform);
            BuildExitButton(m_GameRoot.transform);
            BuildMeters(m_GameRoot.transform);
            BuildResultBanner(m_GameRoot.transform);
            BuildPrompt(root);
        }

        private void BuildScoreboard(Transform parent)
        {
            var box = CreatePanel(parent, "Scoreboard", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -28f), new Vector2(360f, 128f), PanelBg);
            var rt = box.GetComponent<RectTransform>();
            rt.pivot = new Vector2(0f, 1f);

            m_ScoreLabel = CreateText(box.transform, "Score", new Vector2(18f, -14f), new Vector2(324f, 36f),
                26, FontStyle.Bold, AccentGold, TextAnchor.MiddleLeft);
            m_BestLabel = CreateText(box.transform, "Best", new Vector2(18f, -50f), new Vector2(324f, 28f),
                19, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);

            for (int i = 0; i < m_BallIcons.Length; i++)
            {
                var dotGo = new GameObject($"Ball_{i}", typeof(RectTransform), typeof(Image));
                dotGo.transform.SetParent(box.transform, false);
                var dotRt = dotGo.GetComponent<RectTransform>();
                dotRt.anchorMin = new Vector2(0f, 0f);
                dotRt.anchorMax = new Vector2(0f, 0f);
                dotRt.pivot = new Vector2(0f, 0f);
                dotRt.anchoredPosition = new Vector2(20f + i * 36f, 14f);
                dotRt.sizeDelta = new Vector2(24f, 24f);
                var img = dotGo.GetComponent<Image>();
                img.color = BallActive;
                img.raycastTarget = false;
                m_BallIcons[i] = img;
            }
        }

        private void BuildExitButton(Transform parent)
        {
            var btnObj = CreatePanel(parent, "ExitButton", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -28f), new Vector2(170f, 52f), PanelBg);
            var rt = btnObj.GetComponent<RectTransform>();
            rt.pivot = new Vector2(1f, 1f);
            var btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(() => OnExitClicked?.Invoke());
            var lbl = CreateText(btnObj.transform, "Label", Vector2.zero, Vector2.zero, 20, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter);
            Stretch(lbl.rectTransform);
            lbl.text = "[ESC] THOÁT";
        }

        private void BuildMeters(Transform parent)
        {
            var box = CreatePanel(parent, "Meters", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 26f), new Vector2(540f, 178f), PanelBg);
            var rt = box.GetComponent<RectTransform>();
            rt.pivot = new Vector2(0.5f, 0f);

            m_PhaseHint = CreateText(box.transform, "Hint", new Vector2(20f, -12f), new Vector2(500f, 30f),
                20, FontStyle.Bold, AccentGold, TextAnchor.MiddleCenter);
            m_PhaseHint.rectTransform.anchorMin = new Vector2(0f, 1f);
            m_PhaseHint.rectTransform.anchorMax = new Vector2(1f, 1f);
            m_PhaseHint.rectTransform.pivot = new Vector2(0.5f, 1f);
            m_PhaseHint.rectTransform.anchoredPosition = new Vector2(0f, -10f);

            m_AimPointer = BuildBar(box.transform, "AimBar", -52f, AccentGreen, out m_AimGroup);
            m_PowerPointer = BuildBar(box.transform, "PowerBar", -96f, AccentRed, out m_PowerGroup);

            var throwObj = CreatePanel(box.transform, "ThrowButton", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 12f), new Vector2(240f, 40f), new Color(0.95f, 0.45f, 0.12f, 0.95f));
            var throwRt = throwObj.GetComponent<RectTransform>();
            throwRt.pivot = new Vector2(0.5f, 0f);
            var btn = throwObj.AddComponent<Button>();
            btn.onClick.AddListener(() => OnActionClicked?.Invoke());
            var txt = CreateText(throwObj.transform, "Label", Vector2.zero, Vector2.zero, 20, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter);
            Stretch(txt.rectTransform);
            txt.text = "CHỐT / NÉM";
        }

        private RectTransform BuildBar(Transform parent, string name, float yOffset, Color fillColor, out CanvasGroup group)
        {
            var barObj = CreatePanel(parent, name, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, yOffset), new Vector2(460f, 26f), new Color(0.15f, 0.18f, 0.24f, 1f));
            var rt = barObj.GetComponent<RectTransform>();
            rt.pivot = new Vector2(0.5f, 1f);
            group = barObj.AddComponent<CanvasGroup>();

            var centerBand = CreatePanel(barObj.transform, "CenterZone", new Vector2(0.35f, 0f), new Vector2(0.65f, 1f),
                Vector2.zero, Vector2.zero, fillColor);
            var centerRt = centerBand.GetComponent<RectTransform>();
            centerRt.offsetMin = Vector2.zero;
            centerRt.offsetMax = Vector2.zero;

            var ptrObj = CreatePanel(barObj.transform, "Pointer", new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(10f, 8f), Color.white);
            var ptrRt = ptrObj.GetComponent<RectTransform>();
            ptrRt.pivot = new Vector2(0.5f, 0.5f);
            return ptrRt;
        }

        private void BuildResultBanner(Transform parent)
        {
            m_ResultLabel = CreateText(parent, "ResultBanner", Vector2.zero, new Vector2(760f, 110f),
                38, FontStyle.Bold, AccentGold, TextAnchor.MiddleCenter);
            m_ResultLabel.rectTransform.anchorMin = new Vector2(0.5f, 0.62f);
            m_ResultLabel.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
            m_ResultLabel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            m_ResultLabel.gameObject.SetActive(false);
        }

        private void BuildPrompt(Transform parent)
        {
            m_PromptRoot = CreatePanel(parent, "PromptRoot", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 110f), new Vector2(420f, 54f), PanelBg);
            var rt = m_PromptRoot.GetComponent<RectTransform>();
            rt.pivot = new Vector2(0.5f, 0f);
            m_PromptRoot.GetComponent<Image>().raycastTarget = true;
            m_PromptRoot.AddComponent<Button>().onClick.AddListener(() => OnPromptClicked?.Invoke());
            var txt = CreateText(m_PromptRoot.transform, "PromptText", Vector2.zero, Vector2.zero,
                22, FontStyle.Bold, AccentGold, TextAnchor.MiddleCenter);
            Stretch(txt.rectTransform);
            txt.text = "[E / Chạm] Chơi Bắn Lon Hội Chợ";
            m_PromptRoot.SetActive(false);
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        private static Text CreateText(Transform parent, string name, Vector2 pos, Vector2 size,
            int fontSize, FontStyle style, Color color, TextAnchor align)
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
