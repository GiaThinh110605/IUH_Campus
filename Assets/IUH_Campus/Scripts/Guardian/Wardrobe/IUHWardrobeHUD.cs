using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IUHCampus.Guardian.Wardrobe
{
    /// <summary>
    /// Wardrobe HUD, built in code like the basketball HUD: title and hints (top), outfit card with ◀ name ▶, price,
    /// gold and the [E] action pill (bottom centre), and a short toast for "locked" / "bought" messages.
    /// </summary>
    public sealed class IUHWardrobeHUD : MonoBehaviour
    {
        static readonly Color Panel = new Color(.05f, .07f, .12f, .88f);
        static readonly Color PanelBorder = new Color(1f, 1f, 1f, .16f);
        static readonly Color Accent = new Color(.22f, .91f, 1f);
        static readonly Color Gold = new Color(1f, .82f, .28f);
        static readonly Color BuyGreen = new Color(.16f, .72f, .32f);
        static readonly Color Disabled = new Color(.32f, .34f, .40f);
        static readonly Color WearBlue = new Color(.18f, .48f, .92f);

        GameObject m_Wardrobe;
        Text m_Name, m_Count, m_Price, m_Gold, m_Action, m_Toast;
        Image m_ActionFill;
        CanvasGroup m_ToastGroup;
        float m_ToastUntil;
        Sprite m_Rounded;
        readonly List<Object> m_Owned = new List<Object>();

        public string NameText => m_Name.text;
        public string ActionText => m_Action.text;
        public string ToastText => m_ToastGroup.alpha > 0f ? m_Toast.text : "";

        public event System.Action OnPrevClicked;
        public event System.Action OnNextClicked;
        public event System.Action OnConfirmClicked;
        public event System.Action OnCloseClicked;

        public static IUHWardrobeHUD Create()
        {
            var go = new GameObject("Wardrobe HUD", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 885;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            go.AddComponent<GraphicRaycaster>();
            var hud = go.AddComponent<IUHWardrobeHUD>();
            hud.Build(go.transform);
            return hud;
        }

        void Build(Transform root)
        {
            m_Rounded = RoundedSprite(64, 14);

            m_Wardrobe = new GameObject("Wardrobe", typeof(RectTransform));
            m_Wardrobe.transform.SetParent(root, false);
            Stretch((RectTransform)m_Wardrobe.transform, Vector2.zero, Vector2.one);

            var title = Box(m_Wardrobe.transform, new Vector2(.40f, .885f), new Vector2(.60f, .955f));
            Label(title, "TỦ ĐỒ", 34, TextAnchor.MiddleCenter, Accent).fontStyle = FontStyle.Bold;

            var hints = Box(m_Wardrobe.transform, new Vector2(.80f, .885f), new Vector2(.985f, .955f));
            Label(hints, "<b>[Esc]</b> Thoát", 24, TextAnchor.MiddleCenter, Color.white);
            MakeClickable(hints, () => OnCloseClicked?.Invoke());

            // Right of the player (the camera keeps the player in the centre), so the card never covers the outfit.
            var card = Box(m_Wardrobe.transform, new Vector2(.655f, .34f), new Vector2(.965f, .62f));
            var stripe = Img(card, new Vector2(.03f, .955f), new Vector2(.97f, .985f), Accent);
            stripe.sprite = null;

            var prevArea = Area(card, new Vector2(.02f, .64f), new Vector2(.14f, .92f));
            Label(prevArea, "◀", 44, TextAnchor.MiddleCenter, Accent);
            MakeClickable(prevArea, () => OnPrevClicked?.Invoke());

            var nextArea = Area(card, new Vector2(.86f, .64f), new Vector2(.98f, .92f));
            Label(nextArea, "▶", 44, TextAnchor.MiddleCenter, Accent);
            MakeClickable(nextArea, () => OnNextClicked?.Invoke());

            m_Name = Label(Area(card, new Vector2(.14f, .66f), new Vector2(.86f, .93f)), "", 36, TextAnchor.MiddleCenter, Color.white);
            m_Name.fontStyle = FontStyle.Bold;
            m_Count = Label(Area(card, new Vector2(.14f, .55f), new Vector2(.86f, .68f)), "", 20, TextAnchor.MiddleCenter, new Color(.75f, .78f, .85f));
            m_Price = Label(Area(card, new Vector2(.05f, .38f), new Vector2(.5f, .55f)), "", 24, TextAnchor.MiddleLeft, Gold);
            m_Gold = Label(Area(card, new Vector2(.5f, .38f), new Vector2(.95f, .55f)), "", 24, TextAnchor.MiddleRight, Color.white);

            m_ActionFill = Img(card, new Vector2(.22f, .08f), new Vector2(.78f, .33f), BuyGreen);
            m_Action = Label(m_ActionFill.transform, "", 28, TextAnchor.MiddleCenter, Color.white);
            m_Action.fontStyle = FontStyle.Bold;
            MakeClickable(m_ActionFill.rectTransform, () => OnConfirmClicked?.Invoke());

            var help = Area(m_Wardrobe.transform, new Vector2(.25f, .005f), new Vector2(.75f, .048f));
            Label(help, "<b>[A/D]</b> Đổi bộ   ·   <b>[Kéo chuột]</b> Xoay nhân vật   ·   <b>[E]</b> Mua / Mặc", 20,
                TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, .85f));
            m_Wardrobe.SetActive(false);

            var toast = Box(root, new Vector2(.32f, .76f), new Vector2(.68f, .83f));
            m_ToastGroup = toast.parent.gameObject.AddComponent<CanvasGroup>();
            m_ToastGroup.alpha = 0f;
            m_Toast = Label(toast, "", 28, TextAnchor.MiddleCenter, Color.white);
        }

        void OnDestroy()
        {
            foreach (var o in m_Owned) if (o != null) Destroy(o);
        }

        void Update()
        {
            if (m_ToastGroup.alpha <= 0f) return;
            float left = m_ToastUntil - Time.unscaledTime;
            m_ToastGroup.alpha = Mathf.Clamp01(left / .4f);
        }

        public void ShowWardrobe(bool visible)
        {
            if (m_Wardrobe.activeSelf != visible) m_Wardrobe.SetActive(visible);
            if (visible) m_ToastGroup.alpha = 0f;
        }

        public void SetOutfit(string name, int index, int count, int price, int gold, OutfitButton button)
        {
            m_Name.text = name;
            m_Count.text = (index + 1) + " / " + count;
            bool owned = button == OutfitButton.Wear || button == OutfitButton.Wearing;
            m_Price.text = owned ? "Đã sở hữu" : "Giá: " + price + " vàng";
            m_Gold.text = "Bạn có: <color=#FFD147><b>" + gold + "</b></color> vàng";
            switch (button)
            {
                case OutfitButton.Buy: m_Action.text = "[E] Mua (" + price + " vàng)"; m_ActionFill.color = BuyGreen; break;
                case OutfitButton.CannotAfford: m_Action.text = "Không đủ vàng"; m_ActionFill.color = Disabled; break;
                case OutfitButton.Wear: m_Action.text = "[E] Mặc"; m_ActionFill.color = WearBlue; break;
                default: m_Action.text = "Đang mặc"; m_ActionFill.color = Disabled; break;
            }
        }

        public void Flash(string text, float seconds = 2.5f)
        {
            m_Toast.text = text;
            m_ToastUntil = Time.unscaledTime + seconds;
            m_ToastGroup.alpha = 1f;
        }

        // ---- UI builders ----------------------------------------------------------------------------------------

        RectTransform Box(Transform parent, Vector2 min, Vector2 max)
        {
            var border = Img(parent, min, max, PanelBorder);
            var fill = Img(border.transform, Vector2.zero, Vector2.one, Panel);
            fill.rectTransform.offsetMin = new Vector2(2f, 2f);
            fill.rectTransform.offsetMax = new Vector2(-2f, -2f);
            return fill.rectTransform;
        }

        Image Img(Transform parent, Vector2 min, Vector2 max, Color color)
        {
            var img = new GameObject("Image", typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(parent, false);
            Stretch(img.rectTransform, min, max);
            img.sprite = m_Rounded;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static void MakeClickable(RectTransform target, System.Action onClick)
        {
            var img = target.GetComponent<Image>();
            if (img == null)
            {
                img = target.gameObject.AddComponent<Image>();
                img.color = Color.clear;
            }
            img.raycastTarget = true;
            var btn = target.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
        }

        static RectTransform Area(Transform parent, Vector2 min, Vector2 max)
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

        Sprite RoundedSprite(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            m_Owned.Add(tex);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + .5f, radius, size - radius), cy = Mathf.Clamp(y + .5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(cx, cy));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(radius + .5f - d));
                }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
            m_Owned.Add(sprite);
            return sprite;
        }
    }
}
