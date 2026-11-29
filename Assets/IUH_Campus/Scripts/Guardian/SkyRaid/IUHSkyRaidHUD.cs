using UnityEngine;
using UnityEngine.UI;

namespace IUHCampus.Guardian.SkyRaid
{
    /// <summary>Top-centre raid status bar plus a red flash for the raid siren. Built in code, destroyed with the raid.</summary>
    public sealed class IUHSkyRaidHUD : MonoBehaviour
    {
        private Text m_Status;
        private Image m_Flash;
        private float m_FlashUntil;

        public static IUHSkyRaidHUD Create()
        {
            var go = new GameObject("SkyRaid HUD", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            var hud = go.AddComponent<IUHSkyRaidHUD>();

            hud.m_Flash = new GameObject("Flash", typeof(RectTransform)).AddComponent<Image>();
            hud.m_Flash.transform.SetParent(go.transform, false);
            Stretch(hud.m_Flash.rectTransform, Vector2.zero, Vector2.one);
            hud.m_Flash.color = new Color(1f, 0f, 0.1f, 0f);
            hud.m_Flash.raycastTarget = false;

            var panel = new GameObject("Panel", typeof(RectTransform)).AddComponent<Image>();
            panel.transform.SetParent(go.transform, false);
            Stretch(panel.rectTransform, new Vector2(0.26f, 0.915f), new Vector2(0.74f, 0.975f));
            panel.color = new Color(0.05f, 0.02f, 0.08f, 0.78f);
            panel.raycastTarget = false;

            hud.m_Status = new GameObject("Status", typeof(RectTransform)).AddComponent<Text>();
            hud.m_Status.transform.SetParent(panel.transform, false);
            Stretch(hud.m_Status.rectTransform, Vector2.zero, Vector2.one);
            hud.m_Status.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hud.m_Status.fontSize = 30;
            hud.m_Status.alignment = TextAnchor.MiddleCenter;
            hud.m_Status.color = new Color(1f, 0.85f, 0.9f);
            hud.m_Status.raycastTarget = false;
            return hud;
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public void SetText(string text) => m_Status.text = text;

        public void Flash(float seconds) => m_FlashUntil = Time.time + seconds;

        public static string Bar(int value, int max)
        {
            int filled = max <= 0 ? 0 : Mathf.Clamp(Mathf.RoundToInt(10f * value / max), 0, 10);
            return new string('█', filled) + new string('░', 10 - filled);
        }

        private void Update()
        {
            float alpha = Time.time < m_FlashUntil ? 0.28f * (0.5f + 0.5f * Mathf.Sin(Time.time * 14f)) : 0f;
            m_Flash.color = new Color(1f, 0f, 0.1f, alpha);
        }
    }
}
