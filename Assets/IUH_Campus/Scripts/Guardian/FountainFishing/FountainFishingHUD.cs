using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace IUHCampus.Guardian.FountainFishing
{
    /// <summary>
    /// Runtime HUD for Fountain Fishing / Eco-Cleanup: collection counter, timing bar,
    /// touch-friendly Cast/Reel & Prompt buttons, and a toggleable Collection list.
    /// </summary>
    public sealed class FountainFishingHUD : MonoBehaviour
    {
        private static readonly Color PanelBg = new Color(0.05f, 0.08f, 0.14f, 0.90f);
        private static readonly Color GoldColor = new Color(1f, 0.84f, 0.25f);
        private static readonly Color GreenColor = new Color(0.16f, 0.86f, 0.36f);
        private static readonly Color OrangeColor = new Color(0.98f, 0.58f, 0.14f);
        private static readonly Color RedColor = new Color(0.86f, 0.20f, 0.18f);

        public event Action OnPromptClicked;
        public event Action OnActionClicked;
        public event Action OnExitClicked;
        public event Action<int> OnBuyOrEquipRod;
        public event Action<int> OnBuyOrEquipLure;

        private GameObject m_GameRoot;
        private GameObject m_PromptRoot;
        private GameObject m_CollectionModal;
        private GameObject m_ShopModal;
        private Text m_CollectionLabel;
        private Text m_StatusLabel;
        private Text m_ActionButtonLabel;
        private Text m_ResultLabel;
        private Text m_CollectionBody;
        private Text m_ShopGoldLabel;
        private readonly Text[] m_RodBtnLabels = new Text[FishingRules.Rods.Length];
        private readonly Text[] m_LureBtnLabels = new Text[FishingRules.Lures.Length];
        private RectTransform m_Pointer;
        private GameObject m_BarRoot;
        private float m_ResultUntil;

        public static FountainFishingHUD Create()
        {
            var go = new GameObject("Fountain Fishing HUD", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 884;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            go.AddComponent<GraphicRaycaster>();
            var hud = go.AddComponent<FountainFishingHUD>();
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
            if (!visible)
            {
                if (m_CollectionModal != null) m_CollectionModal.SetActive(false);
                if (m_ShopModal != null) m_ShopModal.SetActive(false);
                if (m_ResultLabel != null) m_ResultLabel.gameObject.SetActive(false);
            }
        }

        public void UpdateShop(int gold, HashSet<string> ownedRods, int equippedRod, HashSet<string> ownedLures, int equippedLure)
        {
            if (m_ShopGoldLabel != null) m_ShopGoldLabel.text = $"VÀNG HIỆN CÓ: {gold} G";
            for (int i = 0; i < FishingRules.Rods.Length; i++)
            {
                if (m_RodBtnLabels[i] == null) continue;
                var r = FishingRules.Rods[i];
                bool owned = r.PriceGold == 0 || (ownedRods != null && ownedRods.Contains(r.Id));
                string status = equippedRod == i ? "ĐANG DÙNG" : (owned ? "TRANG BỊ" : $"MUA {r.PriceGold}G");
                m_RodBtnLabels[i].text = $"{r.DisplayName}\n[{status}]";
            }
            for (int i = 0; i < FishingRules.Lures.Length; i++)
            {
                if (m_LureBtnLabels[i] == null) continue;
                var l = FishingRules.Lures[i];
                bool owned = l.PriceGold == 0 || (ownedLures != null && ownedLures.Contains(l.Id));
                string status = equippedLure == i ? "ĐANG DÙNG" : (owned ? "TRANG BỊ" : $"MUA {l.PriceGold}G");
                m_LureBtnLabels[i].text = $"{l.DisplayName}\n[{status}]";
            }
        }

        public void UpdateCollection(IReadOnlyCollection<string> collectedIds, int ecoCount)
        {
            int count = collectedIds != null ? collectedIds.Count : 0;
            if (m_CollectionLabel != null)
            {
                m_CollectionLabel.text = $"BỘ SƯU TẬP: {count}/{FishingRules.TotalCollectionCount}  |  RÁC ĐÃ DỌN: {ecoCount}";
            }
            if (m_CollectionBody != null)
            {
                var sb = new StringBuilder();
                for (int i = 0; i < FishingRules.Catalog.Length; i++)
                {
                    var item = FishingRules.Catalog[i];
                    bool has = collectedIds != null && Contains(collectedIds, item.Id);
                    sb.Append(has ? "✓ " : "○ ");
                    sb.Append(has ? item.DisplayName : "??? (Chưa mở khóa)");
                    if (has) sb.Append($"  (+{item.GoldReward}G)");
                    sb.Append('\n');
                }
                m_CollectionBody.text = sb.ToString();
            }
        }

        public void SetPhase(FishingPhase phase, float cursorT)
        {
            if (m_BarRoot != null) m_BarRoot.SetActive(phase == FishingPhase.Reeling);
            if (m_Pointer != null)
            {
                m_Pointer.anchorMin = new Vector2(cursorT, 0f);
                m_Pointer.anchorMax = new Vector2(cursorT, 1f);
                m_Pointer.anchoredPosition = Vector2.zero;
            }

            if (m_StatusLabel != null && m_ActionButtonLabel != null)
            {
                switch (phase)
                {
                    case FishingPhase.WaitingBite:
                        m_StatusLabel.text = "Đang thả phao... Chờ cá cắn câu!";
                        m_ActionButtonLabel.text = "ĐANG CHỜ...";
                        break;
                    case FishingPhase.Reeling:
                        m_StatusLabel.text = Application.isMobilePlatform
                            ? "CÁ CẮN CÂU! Chạm KÉO CẦN ngay vùng Xanh!"
                            : "CÁ CẮN CÂU! Bấm SPACE / KÉO CẦN ngay vùng Xanh!";
                        m_ActionButtonLabel.text = "KÉO CẦN!";
                        break;
                    case FishingPhase.Result:
                        m_StatusLabel.text = "Chuẩn bị lượt câu mới...";
                        m_ActionButtonLabel.text = "CÂU TIẾP";
                        break;
                    default:
                        m_StatusLabel.text = "Sẵn sàng thả câu tại Đài phun nước";
                        m_ActionButtonLabel.text = "THẢ CÂU";
                        break;
                }
            }
        }

        public void ShowResult(string message, Color color, float duration = 2.2f)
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

            // Top-left status (below Lv.1 & Drone line)
            var topLeft = Panel(m_GameRoot.transform, "TopLeft", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -118f), new Vector2(480f, 56f), PanelBg);
            topLeft.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
            m_CollectionLabel = Label(topLeft.transform, "ColLabel", Vector2.zero, Vector2.zero, 22, FontStyle.Bold, GoldColor, TextAnchor.MiddleCenter);
            Stretch(m_CollectionLabel.rectTransform);

            // Top-right buttons: Shop + Collection + Exit (below circular menu row)
            var shopBtnObj = Panel(m_GameRoot.transform, "ShopBtn", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-416f, -118f), new Vector2(210f, 50f), new Color(0.82f, 0.48f, 0.12f, 0.94f));
            shopBtnObj.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            shopBtnObj.GetComponent<Image>().raycastTarget = true;
            shopBtnObj.AddComponent<Button>().onClick.AddListener(() =>
            {
                if (m_CollectionModal != null) m_CollectionModal.SetActive(false);
                if (m_ShopModal != null) m_ShopModal.SetActive(!m_ShopModal.activeSelf);
            });
            var shopTxt = Label(shopBtnObj.transform, "Lbl", Vector2.zero, Vector2.zero, 18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(shopTxt.rectTransform);
            shopTxt.text = "CỬA HÀNG CẦN/PHAO";

            var colBtnObj = Panel(m_GameRoot.transform, "CollectionBtn", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-216f, -118f), new Vector2(190f, 50f), new Color(0.14f, 0.42f, 0.72f, 0.94f));
            colBtnObj.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            colBtnObj.GetComponent<Image>().raycastTarget = true;
            var colBtn = colBtnObj.AddComponent<Button>();
            colBtn.onClick.AddListener(() =>
            {
                if (m_ShopModal != null) m_ShopModal.SetActive(false);
                if (m_CollectionModal != null) m_CollectionModal.SetActive(!m_CollectionModal.activeSelf);
            });
            var colTxt = Label(colBtnObj.transform, "Lbl", Vector2.zero, Vector2.zero, 19, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(colTxt.rectTransform);
            colTxt.text = "BỘ SƯU TẬP";

            var exitObj = Panel(m_GameRoot.transform, "ExitBtn", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -118f), new Vector2(170f, 50f), PanelBg);
            exitObj.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            exitObj.GetComponent<Image>().raycastTarget = true;
            exitObj.AddComponent<Button>().onClick.AddListener(() => OnExitClicked?.Invoke());
            var exitTxt = Label(exitObj.transform, "Lbl", Vector2.zero, Vector2.zero, 19, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(exitTxt.rectTransform);
            exitTxt.text = Application.isMobilePlatform ? "THOÁT" : "[ESC] THOÁT";

            // Bottom timing bar & action button
            var bottom = Panel(m_GameRoot.transform, "Bottom", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 28f), new Vector2(580f, 165f), PanelBg);
            bottom.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            m_StatusLabel = Label(bottom.transform, "Status", new Vector2(0f, -12f), new Vector2(560f, 34f),
                21, FontStyle.Bold, GoldColor, TextAnchor.MiddleCenter);
            m_StatusLabel.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            m_StatusLabel.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            m_StatusLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            m_StatusLabel.rectTransform.anchoredPosition = new Vector2(0f, -12f);

            m_BarRoot = Panel(bottom.transform, "TimingBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -56f), new Vector2(500f, 32f), RedColor);
            m_BarRoot.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            var orangeBand = Panel(m_BarRoot.transform, "Orange", new Vector2(0.20f, 0f), new Vector2(0.80f, 1f), Vector2.zero, Vector2.zero, OrangeColor);
            orangeBand.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            orangeBand.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            var greenBand = Panel(m_BarRoot.transform, "Green", new Vector2(0.38f, 0f), new Vector2(0.62f, 1f), Vector2.zero, Vector2.zero, GreenColor);
            greenBand.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            greenBand.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            var ptr = Panel(m_BarRoot.transform, "Pointer", new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(10f, 10f), Color.white);
            m_Pointer = ptr.GetComponent<RectTransform>();
            m_Pointer.pivot = new Vector2(0.5f, 0.5f);

            var actObj = Panel(bottom.transform, "ActionBtn", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 14f), new Vector2(260f, 46f), new Color(0.14f, 0.68f, 0.42f, 0.96f));
            actObj.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            actObj.GetComponent<Image>().raycastTarget = true;
            actObj.AddComponent<Button>().onClick.AddListener(() => OnActionClicked?.Invoke());
            m_ActionButtonLabel = Label(actObj.transform, "Lbl", Vector2.zero, Vector2.zero, 22, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(m_ActionButtonLabel.rectTransform);
            m_ActionButtonLabel.text = "THẢ CÂU";

            // Result banner
            m_ResultLabel = Label(m_GameRoot.transform, "Result", Vector2.zero, new Vector2(820f, 110f),
                36, FontStyle.Bold, GoldColor, TextAnchor.MiddleCenter);
            m_ResultLabel.rectTransform.anchorMin = new Vector2(0.5f, 0.62f);
            m_ResultLabel.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
            m_ResultLabel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            m_ResultLabel.gameObject.SetActive(false);

            // Collection modal
            m_CollectionModal = Panel(m_GameRoot.transform, "CollectionModal", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(560f, 420f), new Color(0.05f, 0.08f, 0.14f, 0.96f));
            m_CollectionModal.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            var title = Label(m_CollectionModal.transform, "Title", new Vector2(0f, -14f), new Vector2(520f, 38f), 26, FontStyle.Bold, GoldColor, TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            title.text = "BỘ SƯU TẬP ĐÀI PHUN NƯỚC";
            m_CollectionBody = Label(m_CollectionModal.transform, "Body", new Vector2(28f, -64f), new Vector2(504f, 330f), 22, FontStyle.Normal, Color.white, TextAnchor.UpperLeft);
            m_CollectionModal.SetActive(false);

            BuildShopModal(m_GameRoot.transform);

            // Clickable proximity prompt (works on both PC [E] and iOS touch)
            m_PromptRoot = Panel(root, "PromptRoot", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 175f), new Vector2(400f, 56f), PanelBg);
            m_PromptRoot.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            m_PromptRoot.GetComponent<Image>().raycastTarget = true;
            m_PromptRoot.AddComponent<Button>().onClick.AddListener(() => OnPromptClicked?.Invoke());
            var pTxt = Label(m_PromptRoot.transform, "PromptText", Vector2.zero, Vector2.zero, 22, FontStyle.Bold, GoldColor, TextAnchor.MiddleCenter);
            Stretch(pTxt.rectTransform);
            pTxt.text = Application.isMobilePlatform ? "Chạm để Câu cá & Vớt rác" : "[E / Chạm] Câu cá & Vớt rác";
            m_PromptRoot.SetActive(false);
        }

        private void BuildShopModal(Transform parent)
        {
            m_ShopModal = Panel(parent, "ShopModal", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(720f, 420f), new Color(0.05f, 0.08f, 0.14f, 0.96f));
            m_ShopModal.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);

            var title = Label(m_ShopModal.transform, "Title", new Vector2(20f, -14f), new Vector2(440f, 38f),
                24, FontStyle.Bold, GoldColor, TextAnchor.MiddleLeft);
            title.text = "CỬA HÀNG CẦN CÂU & PHAO";

            m_ShopGoldLabel = Label(m_ShopModal.transform, "Gold", new Vector2(460f, -14f), new Vector2(236f, 38f),
                21, FontStyle.Bold, GreenColor, TextAnchor.MiddleRight);
            m_ShopGoldLabel.text = "VÀNG HIỆN CÓ: 0 G";

            for (int i = 0; i < FishingRules.Rods.Length; i++)
            {
                int idx = i;
                var btn = Panel(m_ShopModal.transform, $"Rod_{i}", new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(28f + i * 224f, -72f), new Vector2(210f, 110f), new Color(0.14f, 0.30f, 0.48f, 0.95f));
                btn.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
                btn.GetComponent<Image>().raycastTarget = true;
                btn.AddComponent<Button>().onClick.AddListener(() => OnBuyOrEquipRod?.Invoke(idx));
                m_RodBtnLabels[i] = Label(btn.transform, "Lbl", Vector2.zero, Vector2.zero, 18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                Stretch(m_RodBtnLabels[i].rectTransform);
            }

            for (int i = 0; i < FishingRules.Lures.Length; i++)
            {
                int idx = i;
                var btn = Panel(m_ShopModal.transform, $"Lure_{i}", new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(28f + i * 224f, -206f), new Vector2(210f, 110f), new Color(0.32f, 0.22f, 0.48f, 0.95f));
                btn.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
                btn.GetComponent<Image>().raycastTarget = true;
                btn.AddComponent<Button>().onClick.AddListener(() => OnBuyOrEquipLure?.Invoke(idx));
                m_LureBtnLabels[i] = Label(btn.transform, "Lbl", Vector2.zero, Vector2.zero, 18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                Stretch(m_LureBtnLabels[i].rectTransform);
            }

            var closeObj = Panel(m_ShopModal.transform, "CloseShop", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 18f), new Vector2(200f, 44f), RedColor);
            closeObj.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            closeObj.GetComponent<Image>().raycastTarget = true;
            closeObj.AddComponent<Button>().onClick.AddListener(() => m_ShopModal.SetActive(false));
            var cTxt = Label(closeObj.transform, "Lbl", Vector2.zero, Vector2.zero, 19, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(cTxt.rectTransform);
            cTxt.text = "ĐÓNG";

            m_ShopModal.SetActive(false);
        }

        private static bool Contains(IReadOnlyCollection<string> set, string id)
        {
            foreach (var item in set)
            {
                if (string.Equals(item, id, StringComparison.Ordinal)) return true;
            }
            return false;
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
