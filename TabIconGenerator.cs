using System;
using UnityEngine;

namespace SilksongFishingJournal
{
    /// <summary>
    /// Procedurally generates a crisp, anti-aliased white silhouette fish + hook emblem
    /// matched to Silksong's native InventoryPaneListDisplay icon dimensions.
    /// </summary>
    internal static class TabIconGenerator
    {
        private static Sprite _cachedIcon;

        public static Sprite GetOrCreateIcon(Sprite referenceIcon)
        {
            if (_cachedIcon != null)
            {
                return _cachedIcon;
            }

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "FishingJournalTabIconTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float py = (y + 0.5f) / size * 2f - 1f; // [-1, 1]
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) / size * 2f - 1f; // [-1, 1]
                    float alpha = SampleEmblemAlpha(px, py);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            // Match the exact world bounds of Silksong's native Journal tab icon.
            float targetWorldSize = 0.72f;
            if (referenceIcon != null)
            {
                Vector2 refSize = referenceIcon.bounds.size;
                float refMax = Mathf.Max(refSize.x, refSize.y);
                if (refMax > 0.05f && refMax < 5f)
                {
                    targetWorldSize = refMax;
                }
            }

            float ppu = size / targetWorldSize;
            _cachedIcon = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
            _cachedIcon.name = "FishingJournalTabIcon";
            _cachedIcon.hideFlags = HideFlags.HideAndDontSave;
            return _cachedIcon;
        }

        private static float SampleEmblemAlpha(float x, float y)
        {
            const float aa = 0.035f;

            // --- Part 1: Stylized Hollow-Knight-style Fish / Reelbug silhouette (tilted gracefully) ---
            float angle = -0.32f;
            float ca = Mathf.Cos(angle);
            float sa = Mathf.Sin(angle);
            float fx = x * ca - y * sa;
            float fy = x * sa + y * ca;

            // Shift fish slightly down-left so hook & eyelet crown the upper-right cleanly
            fx += 0.08f;
            fy += 0.10f;

            // Sleek pointed vesica/almond fish body
            float bodyA = 0.50f;
            float bodyB = 0.27f;
            // Taper slightly toward tail (left) and point nicely toward nose (right)
            float taper = 1f - 0.18f * Mathf.Clamp(-fx / bodyA, -1f, 1f);
            float dBody = SdEllipse(fx, fy, bodyA, bodyB * taper);

            // Forked crescent tail fin on the left (-x)
            float dTailUpper = SdTriangle(
                new Vector2(fx, fy),
                new Vector2(-0.34f, 0.02f),
                new Vector2(-0.74f, 0.30f),
                new Vector2(-0.56f, 0.00f));
            float dTailLower = SdTriangle(
                new Vector2(fx, fy),
                new Vector2(-0.34f, -0.02f),
                new Vector2(-0.56f, 0.00f),
                new Vector2(-0.74f, -0.30f));
            float dTail = Mathf.Min(dTailUpper, dTailLower);

            // Swept dorsal & ventral fins
            float dDorsal = SdTriangle(
                new Vector2(fx, fy),
                new Vector2(-0.14f, 0.18f),
                new Vector2(0.14f, 0.20f),
                new Vector2(-0.08f, 0.42f));
            float dVentral = SdTriangle(
                new Vector2(fx, fy),
                new Vector2(-0.08f, -0.18f),
                new Vector2(0.12f, -0.18f),
                new Vector2(-0.12f, -0.34f));

            float dFish = Mathf.Min(Mathf.Min(dBody, dTail), Mathf.Min(dDorsal, dVentral));

            // Cut out a crisp circular eye & curved gill slit for readability at small icon sizes
            float dEye = Vector2.Distance(new Vector2(fx, fy), new Vector2(0.24f, 0.05f)) - 0.065f;
            float dGill = Mathf.Abs(Vector2.Distance(new Vector2(fx, fy), new Vector2(0.28f, 0.0f)) - 0.19f) - 0.022f;
            float gillMask = Mathf.Max(dGill, fx - 0.13f); // keep only the arc behind the eye
            gillMask = Mathf.Max(gillMask, Mathf.Abs(fy) - 0.14f);

            float dFishCarved = Mathf.Max(dFish, -dEye);
            dFishCarved = Mathf.Max(dFishCarved, -gillMask);

            // --- Part 2: Delicate fishing line & hook eyelet curving from top-right to nose ---
            float dLine = SdSegment(new Vector2(x, y), new Vector2(0.46f, 0.80f), new Vector2(0.46f, 0.22f)) - 0.032f;
            // Small eyelet ring at top of hook shaft
            float dEyelet = Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(0.46f, 0.78f)) - 0.085f) - 0.032f;
            // Small J-hook bend near the fish mouth
            float dHookArc = Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(0.57f, 0.22f)) - 0.11f) - 0.032f;
            float dHookMask = Mathf.Max(dHookArc, y - 0.24f); // bottom semicircle of J-hook
            // Tiny barb tip
            float dBarb = SdSegment(new Vector2(x, y), new Vector2(0.68f, 0.22f), new Vector2(0.63f, 0.30f)) - 0.028f;

            float dHook = Mathf.Min(Mathf.Min(dLine, dEyelet), Mathf.Min(dHookMask, dBarb));

            float dFinal = Mathf.Min(dFishCarved, dHook);
            return Mathf.Clamp01(0.5f - dFinal / aa);
        }

        private static float SdEllipse(float x, float y, float a, float b)
        {
            // Smooth approximate SDF for ellipse
            float k0 = Mathf.Sqrt((x / a) * (x / a) + (y / b) * (y / b));
            if (k0 < 1e-5f)
            {
                return -Mathf.Min(a, b);
            }
            float k1 = Mathf.Sqrt((x / (a * a)) * (x / (a * a)) + (y / (b * b)) * (y / (b * b)));
            return k0 * (k0 - 1f) / k1;
        }

        private static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }

        private static float SdTriangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
        {
            Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
            Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;

            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Mathf.Max(1e-6f, Vector2.Dot(e0, e0)));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Mathf.Max(1e-6f, Vector2.Dot(e1, e1)));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Mathf.Max(1e-6f, Vector2.Dot(e2, e2)));

            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d = Vector2.Min(
                Vector2.Min(
                    new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                    new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));

            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }
    }
}
