using System.Collections.Generic;
using UnityEngine;

namespace IUHCampus.UI
{
    internal static class IUHMobileIconFactory
    {
        private const int IconSize = 64;
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite GetCircleFill()
        {
            if (Cache.TryGetValue("circle_fill", out var cached) && cached != null) return cached;

            var tex = NewTex();
            float c = (IconSize - 1) * 0.5f;
            float r = c - 1.5f;
            for (int y = 0; y < IconSize; y++)
            {
                for (int x = 0; x < IconSize; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    float a = Mathf.Clamp01(r - d + 1f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            return Finalize("circle_fill", tex);
        }

        public static Sprite GetCircleRing()
        {
            if (Cache.TryGetValue("circle_ring", out var cached) && cached != null) return cached;

            var tex = NewTex();
            float c = (IconSize - 1) * 0.5f;
            float outer = c - 1f;
            float inner = outer - 3.2f;
            for (int y = 0; y < IconSize; y++)
            {
                for (int x = 0; x < IconSize; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    float a = Mathf.Clamp01(outer - d + 0.8f) * Mathf.Clamp01(d - inner + 0.8f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            return Finalize("circle_ring", tex);
        }

        public static Sprite GetIcon(string kind)
        {
            if (Cache.TryGetValue(kind, out var cached) && cached != null) return cached;

            var tex = NewTex();
            switch (kind)
            {
                case "drone": DrawDrone(tex); break;
                case "ar_camera": DrawCameraAR(tex); break;
                case "missile": DrawMissile(tex); break;
                case "jump": DrawJump(tex); break;
                case "up": DrawChevron(tex, 1f); break;
                case "down": DrawChevron(tex, -1f); break;
                case "exit": DrawCross(tex); break;
            }
            return Finalize(kind, tex);
        }

        private static Texture2D NewTex()
        {
            var tex = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var clear = new Color[IconSize * IconSize];
            tex.SetPixels(clear);
            return tex;
        }

        private static Sprite Finalize(string key, Texture2D tex)
        {
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, IconSize, IconSize), new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = sprite;
            return sprite;
        }

        private static void DrawDrone(Texture2D tex)
        {
            DrawLine(tex, new Vector2(16, 16), new Vector2(48, 48), 2.5f);
            DrawLine(tex, new Vector2(16, 48), new Vector2(48, 16), 2.5f);
            DrawDisc(tex, new Vector2(32, 32), 7f);
            DrawRing(tex, new Vector2(15, 15), 8.5f, 2.4f);
            DrawRing(tex, new Vector2(49, 15), 8.5f, 2.4f);
            DrawRing(tex, new Vector2(15, 49), 8.5f, 2.4f);
            DrawRing(tex, new Vector2(49, 49), 8.5f, 2.4f);
        }

        private static void DrawCameraAR(Texture2D tex)
        {
            DrawBox(tex, 10, 14, 54, 42, 2.6f);
            DrawLine(tex, new Vector2(22, 42), new Vector2(26, 49), 2.6f);
            DrawLine(tex, new Vector2(26, 49), new Vector2(38, 49), 2.6f);
            DrawLine(tex, new Vector2(38, 49), new Vector2(42, 42), 2.6f);
            DrawRing(tex, new Vector2(32, 28), 9.5f, 2.5f);
            DrawDisc(tex, new Vector2(32, 28), 3.2f);
            DrawDisc(tex, new Vector2(47, 36), 2.2f);
        }

        private static void DrawMissile(Texture2D tex)
        {
            DrawLine(tex, new Vector2(18, 18), new Vector2(46, 46), 5.0f);
            DrawDisc(tex, new Vector2(47, 47), 4.2f);
            DrawLine(tex, new Vector2(22, 22), new Vector2(14, 30), 3.0f);
            DrawLine(tex, new Vector2(22, 22), new Vector2(30, 14), 3.0f);
            DrawLine(tex, new Vector2(13, 13), new Vector2(20, 20), 2.6f);
        }

        private static void DrawJump(Texture2D tex)
        {
            DrawLine(tex, new Vector2(32, 16), new Vector2(32, 48), 3.4f);
            DrawLine(tex, new Vector2(32, 48), new Vector2(19, 35), 3.4f);
            DrawLine(tex, new Vector2(32, 48), new Vector2(45, 35), 3.4f);
            DrawLine(tex, new Vector2(18, 13), new Vector2(46, 13), 2.8f);
        }

        private static void DrawChevron(Texture2D tex, float dir)
        {
            float tipY = dir > 0 ? 44f : 20f;
            float baseY = dir > 0 ? 24f : 40f;
            DrawLine(tex, new Vector2(32, tipY), new Vector2(16, baseY), 3.5f);
            DrawLine(tex, new Vector2(32, tipY), new Vector2(48, baseY), 3.5f);
        }

        private static void DrawCross(Texture2D tex)
        {
            DrawLine(tex, new Vector2(18, 18), new Vector2(46, 46), 3.5f);
            DrawLine(tex, new Vector2(18, 46), new Vector2(46, 18), 3.5f);
        }

        private static void DrawDisc(Texture2D tex, Vector2 center, float radius)
        {
            for (int y = 0; y < IconSize; y++)
            {
                for (int x = 0; x < IconSize; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center);
                    if (d <= radius + 0.8f) BlendPixel(tex, x, y, Mathf.Clamp01(radius - d + 0.8f));
                }
            }
        }

        private static void DrawRing(Texture2D tex, Vector2 center, float radius, float thickness)
        {
            float half = thickness * 0.5f;
            for (int y = 0; y < IconSize; y++)
            {
                for (int x = 0; x < IconSize; x++)
                {
                    float d = Mathf.Abs(Vector2.Distance(new Vector2(x, y), center) - radius);
                    if (d <= half + 0.8f) BlendPixel(tex, x, y, Mathf.Clamp01(half - d + 0.8f));
                }
            }
        }

        private static void DrawLine(Texture2D tex, Vector2 a, Vector2 b, float thickness)
        {
            float half = thickness * 0.5f;
            Vector2 ab = b - a;
            float lenSq = Mathf.Max(0.001f, ab.sqrMagnitude);
            for (int y = 0; y < IconSize; y++)
            {
                for (int x = 0; x < IconSize; x++)
                {
                    var p = new Vector2(x, y);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
                    float d = Vector2.Distance(p, a + ab * t);
                    if (d <= half + 0.8f) BlendPixel(tex, x, y, Mathf.Clamp01(half - d + 0.8f));
                }
            }
        }

        private static void DrawBox(Texture2D tex, float x0, float y0, float x1, float y1, float thickness)
        {
            DrawLine(tex, new Vector2(x0, y0), new Vector2(x1, y0), thickness);
            DrawLine(tex, new Vector2(x1, y0), new Vector2(x1, y1), thickness);
            DrawLine(tex, new Vector2(x1, y1), new Vector2(x0, y1), thickness);
            DrawLine(tex, new Vector2(x0, y1), new Vector2(x0, y0), thickness);
        }

        private static void BlendPixel(Texture2D tex, int x, int y, float alpha)
        {
            if (x < 0 || x >= IconSize || y < 0 || y >= IconSize) return;
            Color cur = tex.GetPixel(x, y);
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Max(cur.a, alpha)));
        }
    }
}
