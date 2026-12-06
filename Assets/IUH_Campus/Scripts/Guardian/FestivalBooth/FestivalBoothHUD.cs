using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IUHCampus.Guardian.FestivalBooth
{
    /// <summary>
    /// Runtime HUD for the Festival Claw Machine: scoreboard, holdable 4-way claw directional pad,
    /// Grab button, Exit button, result banner, and clickable proximity prompt.
    /// </summary>
    public sealed class IUHFestivalBoothHUD : MonoBehaviour
    {
        private static readonly Color PanelBg = new Color(0.06f, 0.08f, 0.14f, 0.88f);
        private static readonly Color AccentGold = new Color(1f, 0.84f, 0.25f);
        private static readonly Color BallActive = new Color(0.95f, 0.42f, 0.14f);
        private static readonly Color BallSpent = new Color(0.32f, 0.35f, 0.42f, 0.65f);

        public event Action OnPromptClicked;
        public event Action OnGrabClicked;
        public event Action OnExitClicked;

        public Vector2 MoveInput { get; private set; }

        private GameObject m_GameRoot;
        private GameObject m_PromptRoot;
        private Text m_ScoreLabel;
        private Text m_CollectionLabel;
        private Text m_PhaseHint;
        private Text m_ResultLabel;
        private readonly Image[] m_CoinIcons = new Image[FestivalBoothRules.PlaysPerRound];
        private float m_ResultUntil;
        private bool m_LeftHeld, m_RightHeld, m_UpHeld, m_DownHeld;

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

        private void Update()
        {
            float x = (m_RightHeld ? 1f : 0f) - (m_LeftHeld ? 1f : 0f);
            float y = (m_UpHeld ? 1f : 0f) - (m_DownHeld ? 1f : 0f);
            MoveInput = new Vector2(x, y);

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
            if (!visible)
            {
                m_LeftHeld = m_RightHeld = m_UpHeld = m_DownHeld = false;
                MoveInput = Vector2.zero;
                if (m_ResultLabel != null) m_ResultLabel.gameObject.SetActive(false);
            }
        }

        public void UpdateScoreboard(int grabbedCount, int playsLeft, int collectionCount)
        {
            if (m_ScoreLabel != null)
            {
                m_ScoreLabel.text = $"ĐÃ GẮP: {grabbedCount} THÚ";
            }
            if (m_CollectionLabel != null)
            {
                m_CollectionLabel.text = $"BỘ SƯU TẬP: {collectionCount}/{FestivalBoothRules.Plushies.Length}";
            }
            for (int i = 0; i < m_CoinIcons.Length; i++)
            {
                if (m_CoinIcons[i] != null)
                {
                    m_CoinIcons[i].color = i < playsLeft ? BallActive : BallSpent;
                }
            }
        }

        public void SetPhase(BoothPhase phase)
        {
            if (m_PhaseHint == null) return;
            switch (phase)
            {
                case BoothPhase.Aiming:
                    m_PhaseHint.text = Application.isMobilePlatform
                        ? "Di chuyển cần gắp rồi chạm GẮP!"
                        : "WASD di chuyển cần gắp · SPACE để GẮP!";
                    break;
                case BoothPhase.Lowering:
                    m_PhaseHint.text = "Đang hạ càng gắp...";
                    break;
                case BoothPhase.Lifting:
                    m_PhaseHint.text = "Đang kéo thú lên...";
                    break;
                case BoothPhase.Returning:
                    m_PhaseHint.text = "Đưa về cửa nhận thưởng...";
                    break;
                default:
                    m_PhaseHint.text = string.Empty;
                    break;
            }
        }

        public void ShowResult(string message, Color color, float durationSeconds = 2.0f)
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
            BuildControls(m_GameRoot.transform);
            BuildResultBanner(m_GameRoot.transform);
            BuildPrompt(root);
        }

        private void BuildScoreboard(Transform parent)
        {
            var box = CreatePanel(parent, "Scoreboard", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -28f), new Vector2(390f, 128f), PanelBg);
            box.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);

            m_ScoreLabel = CreateText(box.transform, "Score", new Vector2(18f, -14f), new Vector2(354f, 36f),
                25, FontStyle.Bold, AccentGold, TextAnchor.MiddleLeft);
            m_CollectionLabel = CreateText(box.transform, "Collection", new Vector2(18f, -50f), new Vector2(354f, 28f),
                19, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);

            for (int i = 0; i < m_CoinIcons.Length; i++)
            {
                var dotGo = new GameObject($"Coin_{i}", typeof(RectTransform), typeof(Image));
                dotGo.transform.SetParent(box.transform, false);
                var dotRt = dotGo.GetComponent<RectTransform>();
                dotRt.anchorMin = Vector2.zero;
                dotRt.anchorMax = Vector2.zero;
                dotRt.pivot = Vector2.zero;
                dotRt.anchoredPosition = new Vector2(20f + i * 36f, 14f);
                dotRt.sizeDelta = new Vector2(24f, 24f);
                var img = dotGo.GetComponent<Image>();
                img.color = BallActive;
                img.raycastTarget = false;
                m_CoinIcons[i] = img;
            }
        }

        private void BuildExitButton(Transform parent)
        {
            var btnObj = CreatePanel(parent, "ExitButton", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -28f), new Vector2(170f, 52f), PanelBg);
            btnObj.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            btnObj.GetComponent<Image>().raycastTarget = true;
            btnObj.AddComponent<Button>().onClick.AddListener(() => OnExitClicked?.Invoke());
            var lbl = CreateText(btnObj.transform, "Label", Vector2.zero, Vector2.zero, 20, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter);
            Stretch(lbl.rectTransform);
            lbl.text = Application.isMobilePlatform ? "THOÁT" : "[ESC] THOÁT";
        }

        private void BuildControls(Transform parent)
        {
            var hintBox = CreatePanel(parent, "HintBox", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 24f), new Vector2(560f, 44f), PanelBg);
            hintBox.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            m_PhaseHint = CreateText(hintBox.transform, "Hint", Vector2.zero, Vector2.zero, 20, FontStyle.Bold,
                AccentGold, TextAnchor.MiddleCenter);
            Stretch(m_PhaseHint.rectTransform);

            // 4-way claw D-pad (bottom-left)
            var dpad = CreatePanel(parent, "ClawDPad", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(40f, 36f), new Vector2(220f, 220f), Color.clear);
            dpad.GetComponent<RectTransform>().pivot = Vector2.zero;

            AddHoldButton(dpad.transform, "Up", new Vector2(75f, 145f), "▲", d => m_UpHeld = d);
            AddHoldButton(dpad.transform, "Down", new Vector2(75f, 5f), "▼", d => m_DownHeld = d);
            AddHoldButton(dpad.transform, "Left", new Vector2(5f, 75f), "◀", d => m_LeftHeld = d);
            AddHoldButton(dpad.transform, "Right", new Vector2(145f, 75f), "▶", d => m_RightHeld = d);

            // Big Grab button (bottom-right)
            var grabObj = CreatePanel(parent, "GrabButton", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-44f, 44f), new Vector2(170f, 170f), new Color(0.95f, 0.36f, 0.14f, 0.95f));
            grabObj.GetComponent<RectTransform>().pivot = new Vector2(1f, 0f);
            grabObj.GetComponent<Image>().raycastTarget = true;
            grabObj.AddComponent<Button>().onClick.AddListener(() => OnGrabClicked?.Invoke());
            var gTxt = CreateText(grabObj.transform, "Lbl", Vector2.zero, Vector2.zero, 30, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter);
            Stretch(gTxt.rectTransform);
            gTxt.text = "GẮP!";
        }

        private static void AddHoldButton(Transform parent, string name, Vector2 pos, string symbol, Action<bool> onHold)
        {
            var go = CreatePanel(parent, name, Vector2.zero, Vector2.zero, pos, new Vector2(70f, 70f), PanelBg);
            go.GetComponent<RectTransform>().pivot = Vector2.zero;
            go.GetComponent<Image>().raycastTarget = true;
            var trigger = go.AddComponent<EventTrigger>();

            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => onHold(true));
            trigger.triggers.Add(down);

            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => onHold(false));
            trigger.triggers.Add(up);

            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => onHold(false));
            trigger.triggers.Add(exit);

            var lbl = CreateText(go.transform, "Lbl", Vector2.zero, Vector2.zero, 28, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(lbl.rectTransform);
            lbl.text = symbol;
        }

        private void BuildResultBanner(Transform parent)
        {
            m_ResultLabel = CreateText(parent, "ResultBanner", Vector2.zero, new Vector2(760f, 110f),
                38, FontStyle.Bold, AccentGold, TextAnchor.MiddleCenter);
            m_ResultLabel.rectTransform.anchorMin = new Vector2(0.5f, 0.65f);
            m_ResultLabel.rectTransform.anchorMax = new Vector2(0.5f, 0.65f);
            m_ResultLabel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            m_ResultLabel.gameObject.SetActive(false);
        }

        private void BuildPrompt(Transform parent)
        {
            m_PromptRoot = CreatePanel(parent, "PromptRoot", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 110f), new Vector2(420f, 56f), PanelBg);
            m_PromptRoot.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            m_PromptRoot.GetComponent<Image>().raycastTarget = true;
            m_PromptRoot.AddComponent<Button>().onClick.AddListener(() => OnPromptClicked?.Invoke());
            var txt = CreateText(m_PromptRoot.transform, "PromptText", Vector2.zero, Vector2.zero,
                22, FontStyle.Bold, AccentGold, TextAnchor.MiddleCenter);
            Stretch(txt.rectTransform);
            txt.text = Application.isMobilePlatform ? "Chạm để Chơi Gắp Thú" : "[E / Chạm] Chơi Gắp Thú";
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
