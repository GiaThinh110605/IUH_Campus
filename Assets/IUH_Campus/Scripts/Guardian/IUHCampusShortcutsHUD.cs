using System;
using System.Collections.Generic;
using IUHCampus.Combat;
using IUHCampus.Guardian.Basketball;
using IUHCampus.Guardian.Match3;
using IUHCampus.Guardian.Story;
using IUHCampus.Guardian.Wardrobe;
using IUHCampus.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IUHCampus.Guardian
{
    /// <summary>
    /// Top-right circular icon menu (Kho đồ [I], Nâng cấp [B], Tủ đồ [R], Hướng dẫn [H], Demo [F12]).
    /// Clicking [Demo] or pressing [F12] expands a compact story-checkpoint strip (Alt+1..8, F10, F9, F7, F11).
    /// Auto-hides during combat, basketball, wardrobe, shop, dialogue or intro camera.
    /// </summary>
    public sealed class IUHCampusShortcutsHUD : MonoBehaviour
    {
        const string CampusSceneName = "IUH_SharedCampus_Concept";

        static readonly Color CircleBg = new Color(.06f, .10f, .18f, .78f);
        static readonly Color CyanRing = new Color(.22f, .86f, .98f, 1f);
        static readonly Color LockedRing = new Color(.48f, .54f, .64f, .75f);
        static readonly Color ActiveGreenRing = new Color(.28f, .92f, .48f, 1f);
        static readonly Color BadgeBg = new Color(.04f, .07f, .13f, .95f);
        static readonly Color KeyGold = new Color(1f, .84f, .28f, 1f);
        static readonly Color DrawerBg = new Color(.05f, .08f, .15f, .88f);

        static readonly string[] StageNames =
        {
            "Mở đầu", "Biến cố", "Nhà E", "Vườn",
            "Sân chính", "Trùm cuối", "Kết thúc", "Tự do"
        };

        enum IconKind { CameraAR, Backpack, Upgrade, Wardrobe, Guide, Gear }

        GameObject m_RootGroup;
        GameObject m_DemoDrawer;
        Image m_WardrobeRing, m_WardrobeIcon, m_DemoRing;
        readonly Image[] m_StageBgs = new Image[8];
        readonly Text[] m_StageTexts = new Text[8];
        readonly List<UnityEngine.Object> m_OwnedAssets = new List<UnityEngine.Object>();

        Sprite m_CircleFillSprite, m_CircleRingSprite, m_RoundedRectSprite;
        bool m_DemoOpen;
        float m_NextRefresh;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoSpawn()
        {
            if (Application.isMobilePlatform) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            TryCreateForScene(SceneManager.GetActiveScene());
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => TryCreateForScene(scene);

        static void TryCreateForScene(Scene scene)
        {
            if (scene.name != CampusSceneName) return;
            if (FindFirstObjectByType<IUHCampusShortcutsHUD>() != null) return;
            var go = new GameObject("IUH_ShortcutsHUD", typeof(RectTransform));
            go.AddComponent<IUHCampusShortcutsHUD>();
        }

        void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 450;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            gameObject.AddComponent<GraphicRaycaster>();

            m_CircleFillSprite = CreateCircleFillSprite(128);
            m_CircleRingSprite = CreateCircleRingSprite(128, 7f);
            m_RoundedRectSprite = CreateRoundedRectSprite(64, 64, 12);

            m_RootGroup = new GameObject("CircularMenuRoot", typeof(RectTransform));
            m_RootGroup.transform.SetParent(transform, false);
            Stretch((RectTransform)m_RootGroup.transform, Vector2.zero, Vector2.one);

            // Top-right horizontal row of 5 circular buttons
            const float btnSize = 66f;
            const float spacing = 88f;
            const float rightMargin = 28f;
            const float topMargin = 22f;

            var items = new (string label, string key, IconKind icon, Action action)[]
            {
                ("Camera AR", "K",   IconKind.CameraAR, OpenLiveAR),
                ("Kho đồ",    "I",   IconKind.Backpack, () => OpenShopTab(1)),
                ("Nâng cấp",  "B",   IconKind.Upgrade,  () => OpenShopTab(0)),
                ("Tủ đồ",     "R",   IconKind.Wardrobe, OpenWardrobe),
                ("Hướng dẫn", "H",   IconKind.Guide,    ToggleGuide),
                ("Demo",      "F12", IconKind.Gear,     ToggleDemoDrawer)
            };

            for (int i = 0; i < items.Length; i++)
            {
                int fromRight = items.Length - 1 - i;
                float x = -(rightMargin + btnSize * .5f + fromRight * spacing);
                float y = -(topMargin + btnSize * .5f);
                var (ring, icon) = CreateCircularButton(m_RootGroup.transform, items[i].label, items[i].key, items[i].icon, new Vector2(x, y), btnSize, items[i].action);
                if (items[i].icon == IconKind.Wardrobe) { m_WardrobeRing = ring; m_WardrobeIcon = icon; }
                if (items[i].icon == IconKind.Gear) { m_DemoRing = ring; }
            }

            BuildDemoDrawer(m_RootGroup.transform, rightMargin, topMargin + btnSize + 36f);
            m_DemoDrawer.SetActive(false);
            RefreshVisualState();
        }

        void OnDestroy()
        {
            for (int i = 0; i < m_OwnedAssets.Count; i++)
                if (m_OwnedAssets[i] != null) Destroy(m_OwnedAssets[i]);
            m_OwnedAssets.Clear();
        }

        void Update()
        {
            if (IsDemoTogglePressed())
            {
                ToggleDemoDrawer();
            }

            bool hidden = ShouldHide();
            if (m_RootGroup.activeSelf == hidden) m_RootGroup.SetActive(!hidden);

            if (!hidden && IsKeyKPressed())
            {
                OpenLiveAR();
            }

            if (!hidden && Time.unscaledTime >= m_NextRefresh)
            {
                m_NextRefresh = Time.unscaledTime + .35f;
                RefreshVisualState();
            }
        }

        void ToggleDemoDrawer()
        {
            m_DemoOpen = !m_DemoOpen;
            if (m_DemoDrawer != null) m_DemoDrawer.SetActive(m_DemoOpen);
            RefreshVisualState();
        }

        static void OpenLiveAR()
        {
            var arCtrl = IUHCampus.Guardian.AR.IUHLiveARController.Instance;
            if (arCtrl == null)
            {
                var liveObj = new GameObject("IUH_LIVE_AR_CONTROLLER", typeof(IUHCampus.Guardian.AR.IUHLiveARController));
                arCtrl = liveObj.GetComponent<IUHCampus.Guardian.AR.IUHLiveARController>();
            }
            if (arCtrl != null && !arCtrl.IsARActive)
            {
                arCtrl.OpenARMode();
            }
        }

        static bool IsKeyKPressed()
        {
            if (UnityEngine.EventSystems.EventSystem.current != null &&
                UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject != null &&
                UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.GetComponent<InputField>() != null)
                return false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.K);
#else
            return false;
#endif
        }

        static void OpenShopTab(int tab)
        {
            var shop = IUHUpgradeShopUI.Instance;
            if (shop != null) shop.OpenShop(tab);
        }

        static void OpenWardrobe()
        {
            var wb = FindFirstObjectByType<IUHWardrobe>();
            if (wb != null) wb.TryOpen();
        }

        static void ToggleGuide()
        {
            var hud = IUHCombatHUD.Instance;
            if (hud != null) hud.ToggleGuide();
        }

        void RefreshVisualState()
        {
            var story = IUHStoryDirector.Instance;
            bool freeRoam = story != null && story.IsFreeRoam;
            int currentIdx = story != null ? story.CurrentCheckpointIndex : -1;

            if (m_WardrobeRing != null) m_WardrobeRing.color = freeRoam ? CyanRing : LockedRing;
            if (m_WardrobeIcon != null) m_WardrobeIcon.color = freeRoam ? Color.white : new Color(1f, 1f, 1f, .45f);
            if (m_DemoRing != null) m_DemoRing.color = m_DemoOpen ? KeyGold : CyanRing;

            if (m_DemoDrawer != null && m_DemoDrawer.activeSelf)
            {
                for (int i = 0; i < m_StageBgs.Length; i++)
                {
                    bool active = i == currentIdx;
                    if (m_StageBgs[i] != null)
                        m_StageBgs[i].color = active ? new Color(.14f, .46f, .26f, .95f) : new Color(.10f, .15f, .25f, .92f);
                    if (m_StageTexts[i] != null)
                        m_StageTexts[i].color = active ? ActiveGreenRing : new Color(.90f, .93f, .98f);
                }
            }
        }

        static bool ShouldHide()
        {
            if (Time.timeScale <= 0f) return true;
            if (IUHBasketballCourt.BlocksExplorationInput) return true;
            if (IUHWardrobe.BlocksExplorationInput) return true;
            if (IUHConceptPreviewController.IsAnyUIOpen()) return true;

            var match3 = Match3CombatManager.Instance;
            if (match3 != null && match3.BlocksExplorationInput) return true;

            var shop = IUHUpgradeShopUI.Instance;
            if (shop != null && shop.IsOpen) return true;

            var story = IUHStoryDirector.Instance;
            if (story != null && story.IsDialogueBusy) return true;

            var combatHud = IUHCombatHUD.Instance;
            if (combatHud != null && combatHud.IsGuideOpen) return true;

            return false;
        }

        // ---- Circular button & Demo drawer builders ----------------------------------------------------------

        (Image ring, Image icon) CreateCircularButton(Transform parent, string labelText, string keyText, IconKind kind, Vector2 anchoredPos, float size, Action onClick)
        {
            var root = new GameObject("Btn_" + labelText, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rt = (RectTransform)root.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = anchoredPos;

            // Dark translucent circle background (clickable)
            var bg = root.AddComponent<Image>();
            bg.sprite = m_CircleFillSprite;
            bg.color = CircleBg;

            var btn = root.AddComponent<Button>();
            var cols = btn.colors;
            cols.normalColor = Color.white;
            cols.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            cols.pressedColor = new Color(.85f, .85f, .85f, 1f);
            btn.colors = cols;
            btn.targetGraphic = bg;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            // Crisp cyan outer ring
            var ringImg = new GameObject("Ring", typeof(RectTransform)).AddComponent<Image>();
            ringImg.transform.SetParent(root.transform, false);
            Stretch(ringImg.rectTransform, Vector2.zero, Vector2.one);
            ringImg.sprite = m_CircleRingSprite;
            ringImg.color = CyanRing;
            ringImg.raycastTarget = false;

            // White symbol icon centered inside the circle
            var iconImg = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            iconImg.transform.SetParent(root.transform, false);
            iconImg.rectTransform.anchorMin = iconImg.rectTransform.anchorMax = new Vector2(.5f, .5f);
            iconImg.rectTransform.sizeDelta = new Vector2(size * .52f, size * .52f);
            iconImg.rectTransform.anchoredPosition = Vector2.zero;
            iconImg.sprite = CreateIconSprite(96, kind);
            iconImg.preserveAspect = true;
            iconImg.color = Color.white;
            iconImg.raycastTarget = false;

            // Small keycap badge at top-right of the circle
            var badge = new GameObject("KeyBadge", typeof(RectTransform)).AddComponent<Image>();
            badge.transform.SetParent(root.transform, false);
            badge.rectTransform.anchorMin = badge.rectTransform.anchorMax = new Vector2(.88f, .88f);
            badge.rectTransform.pivot = new Vector2(.5f, .5f);
            badge.rectTransform.sizeDelta = new Vector2(keyText.Length > 1 ? 34f : 24f, 22f);
            badge.rectTransform.anchoredPosition = Vector2.zero;
            badge.sprite = m_RoundedRectSprite;
            badge.type = Image.Type.Sliced;
            badge.color = BadgeBg;
            badge.raycastTarget = false;

            var badgeTxt = MakeLabel(badge.transform, keyText, 12, TextAnchor.MiddleCenter, KeyGold, FontStyle.Bold);
            Stretch(badgeTxt.rectTransform, Vector2.zero, Vector2.one);

            // Crisp white label directly beneath the circle with dark outline (matching reference style)
            var lbl = MakeLabel(root.transform, labelText, 15, TextAnchor.UpperCenter, Color.white, FontStyle.Bold);
            lbl.rectTransform.anchorMin = lbl.rectTransform.anchorMax = new Vector2(.5f, 0f);
            lbl.rectTransform.pivot = new Vector2(.5f, 1f);
            lbl.rectTransform.sizeDelta = new Vector2(92f, 24f);
            lbl.rectTransform.anchoredPosition = new Vector2(0f, -4f);
            var ol = lbl.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0f, 0f, .92f);
            ol.effectDistance = new Vector2(1.4f, -1.4f);

            return (ringImg, iconImg);
        }

        void BuildDemoDrawer(Transform parent, float rightMargin, float topOffset)
        {
            var drawer = new GameObject("DemoDrawer", typeof(RectTransform)).AddComponent<Image>();
            drawer.transform.SetParent(parent, false);
            var rt = drawer.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(416f, 224f);
            rt.anchoredPosition = new Vector2(-rightMargin, -topOffset);
            drawer.sprite = m_RoundedRectSprite;
            drawer.type = Image.Type.Sliced;
            drawer.color = DrawerBg;
            m_DemoDrawer = drawer.gameObject;

            var header = MakeLabel(drawer.transform, "DEMO CỐT TRUYỆN  <color=#94A3B8>(Alt + 1..8 hoặc bấm chọn)</color>", 14, TextAnchor.MiddleLeft, CyanRing, FontStyle.Bold);
            header.rectTransform.anchorMin = new Vector2(0f, 1f);
            header.rectTransform.anchorMax = new Vector2(1f, 1f);
            header.rectTransform.pivot = new Vector2(.5f, 1f);
            header.rectTransform.offsetMin = new Vector2(14f, -32f);
            header.rectTransform.offsetMax = new Vector2(-14f, -6f);

            // 4 rows x 2 columns of clickable checkpoint buttons
            for (int i = 0; i < StageNames.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                int cpIndex = i;

                var cell = new GameObject("Stage_" + i, typeof(RectTransform)).AddComponent<Image>();
                cell.transform.SetParent(drawer.transform, false);
                var crt = cell.rectTransform;
                crt.anchorMin = crt.anchorMax = new Vector2(0f, 1f);
                crt.pivot = new Vector2(0f, 1f);
                crt.sizeDelta = new Vector2(190f, 30f);
                crt.anchoredPosition = new Vector2(14f + col * 198f, -38f - row * 36f);
                cell.sprite = m_RoundedRectSprite;
                cell.type = Image.Type.Sliced;
                cell.color = new Color(.10f, .15f, .25f, .92f);

                var b = cell.gameObject.AddComponent<Button>();
                b.targetGraphic = cell;
                b.onClick.AddListener(() =>
                {
                    var story = IUHStoryDirector.Instance;
                    if (story != null) story.JumpToCheckpoint(cpIndex);
                });

                var txt = MakeLabel(cell.transform, $"<color=#FFC940><b>Alt+{i + 1}</b></color>  {StageNames[i]}", 14, TextAnchor.MiddleLeft, Color.white, FontStyle.Normal);
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = Vector2.one;
                txt.rectTransform.offsetMin = new Vector2(10f, 0f);
                txt.rectTransform.offsetMax = new Vector2(-6f, 0f);

                m_StageBgs[i] = cell;
                m_StageTexts[i] = txt;
            }

            // Footer extra hotkeys
            var footer = MakeLabel(drawer.transform,
                "<color=#FFC940><b>[E]</b></color> Tưới hoa / Bóng rổ   ·   <color=#FFC940><b>[N]</b></color> Album   ·   <color=#FFC940><b>[T]</b></color> Drone\n" +
                "<color=#59DBFF><b>[F10]</b></color> Kế tiếp   ·   <color=#59DBFF><b>[F9]</b></color> Chơi lại   ·   <color=#59DBFF><b>[F7]</b></color> Máy chủ   ·   <color=#59DBFF><b>[F11]</b></color> Tập kích",
                12, TextAnchor.MiddleLeft, new Color(.84f, .88f, .94f), FontStyle.Normal);
            footer.lineSpacing = 1.25f;
            footer.rectTransform.anchorMin = new Vector2(0f, 0f);
            footer.rectTransform.anchorMax = new Vector2(1f, 0f);
            footer.rectTransform.pivot = new Vector2(.5f, 0f);
            footer.rectTransform.offsetMin = new Vector2(14f, 6f);
            footer.rectTransform.offsetMax = new Vector2(-14f, 44f);
        }

        // ---- Procedural anti-aliased sprites (circles + crisp white vector-like icons) -----------------------

        Sprite CreateCircleFillSprite(int size)
        {
            var tex = NewTex(size, size);
            float c = (size - 1) * .5f, r = size * .48f;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                float a = 1f - Smoothstep(r - 1.5f, r + .5f, d);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
            return FinishSprite(tex, px, Vector4.zero);
        }

        Sprite CreateCircleRingSprite(int size, float thickness)
        {
            var tex = NewTex(size, size);
            float c = (size - 1) * .5f, outer = size * .485f, inner = outer - thickness;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                float a = Smoothstep(inner - 1.4f, inner + .4f, d) * (1f - Smoothstep(outer - .6f, outer + 1.2f, d));
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
            return FinishSprite(tex, px, Vector4.zero);
        }

        Sprite CreateRoundedRectSprite(int w, int h, int r)
        {
            var tex = NewTex(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (w - 1 - r)));
                float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (h - 1 - r)));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = 1f - Smoothstep(r - 1.2f, r + .5f, d);
                px[y * w + x] = new Color(1f, 1f, 1f, a);
            }
            return FinishSprite(tex, px, new Vector4(r, r, r, r));
        }

        Sprite CreateIconSprite(int size, IconKind kind)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // Normalized coords u,v in [-1, 1] (v up)
                float u = (x / (float)(size - 1)) * 2f - 1f;
                float v = (y / (float)(size - 1)) * 2f - 1f;
                float alpha = EvaluateIcon(u, v, kind);
                px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            }
            return FinishSprite(tex, px, Vector4.zero);
        }

        static float EvaluateIcon(float u, float v, IconKind kind)
        {
            switch (kind)
            {
                case IconKind.CameraAR:
                {
                    // Clean camera body + top viewfinder hump + circular lens ring
                    bool body = SdRoundBox(u, v + .10f, .68f, .44f, .14f) <= 0f;
                    bool hump = SdRoundBox(u, v - .44f, .28f, .14f, .06f) <= 0f;
                    float lensD = Mathf.Sqrt(u * u + (v + .10f) * (v + .10f));
                    bool lensCut = lensD <= .26f && lensD >= .13f;
                    return ((body || hump) && !lensCut) ? 1f : 0f;
                }
                case IconKind.Backpack:
                {
                    // Rounded backpack body + top handle loop + front pocket cutout + clasp dot
                    bool body = SdRoundBox(u, v + .10f, .52f, .60f, .18f) <= 0f;
                    float hDist = Mathf.Sqrt(u * u + (v - .56f) * (v - .56f));
                    bool handle = v >= .46f && hDist <= .30f && hDist >= .17f;
                    bool pocketCut = SdRoundBox(u, v + .28f, .30f, .24f, .07f) <= 0f;
                    bool claspCut = Mathf.Sqrt(u * u + (v - .18f) * (v - .18f)) <= .075f;
                    return (handle || (body && !pocketCut && !claspCut)) ? 1f : 0f;
                }
                case IconKind.Upgrade:
                {
                    // Bold crisp upward arrow (matching reference)
                    bool stem = Mathf.Abs(u) <= .24f && v >= -.74f && v <= .05f;
                    bool head = v >= .0f && v <= .78f && Mathf.Abs(u) <= (.78f - v) * .88f;
                    return (stem || head) ? 1f : 0f;
                }
                case IconKind.Wardrobe:
                {
                    // T-shirt / outfit silhouette with collar cutout
                    bool torso = Mathf.Abs(u) <= .42f && v >= -.72f && v <= .58f;
                    bool sleeves = v >= .06f && v <= .58f && Mathf.Abs(u) <= .82f && (v >= .06f + (Mathf.Abs(u) - .42f) * .35f);
                    bool collar = Mathf.Sqrt(u * u + (v - .62f) * (v - .62f)) <= .24f;
                    bool hemRound = SdRoundBox(u, v + .07f, .42f, .65f, .10f) <= 0f;
                    return ((torso && hemRound) || sleeves) && !collar ? 1f : 0f;
                }
                case IconKind.Guide:
                {
                    // Clean "?" question mark icon
                    float dArc = Mathf.Sqrt(u * u + (v - .30f) * (v - .30f));
                    bool topCurve = dArc <= .46f && dArc >= .22f && (v >= .26f || u >= 0f);
                    bool stem = Mathf.Abs(u) <= .12f && v >= -.22f && v <= .14f;
                    bool join = u >= 0f && u <= .34f && v >= .02f && v <= .28f && dArc <= .46f && dArc >= .20f;
                    bool dot = Mathf.Sqrt(u * u + (v + .56f) * (v + .56f)) <= .145f;
                    return (topCurve || stem || join || dot) ? 1f : 0f;
                }
                case IconKind.Gear:
                default:
                {
                    // Crisp 8-tooth gear (matching reference)
                    float r = Mathf.Sqrt(u * u + v * v);
                    float ang = Mathf.Atan2(v, u);
                    float toothWave = Mathf.Cos(ang * 8f);
                    float outer = toothWave > .15f ? .82f : .60f;
                    bool ring = r <= outer && r >= .26f;
                    return ring ? 1f : 0f;
                }
            }
        }

        static float SdRoundBox(float x, float y, float bx, float by, float r)
        {
            float qx = Mathf.Abs(x) - bx + r;
            float qy = Mathf.Abs(y) - by + r;
            return Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                   + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        static float Smoothstep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / Mathf.Max(.0001f, b - a));
            return t * t * (3f - 2f * t);
        }

        Texture2D NewTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            m_OwnedAssets.Add(tex);
            return tex;
        }

        Sprite FinishSprite(Texture2D tex, Color32[] pixels, Vector4 border)
        {
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, border);
            m_OwnedAssets.Add(sp);
            return sp;
        }

        static Text MakeLabel(Transform parent, string content, int size, TextAnchor align, Color color, FontStyle style)
        {
            var t = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            t.transform.SetParent(parent, false);
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.fontStyle = style;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.text = content;
            return t;
        }

        static void Stretch(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static bool IsDemoTogglePressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.f12Key.wasPressedThisFrame) return true;
#endif
            try { return Input.GetKeyDown(KeyCode.F12); } catch { return false; }
        }
    }
}
