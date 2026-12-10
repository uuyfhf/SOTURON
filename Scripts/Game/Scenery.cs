using System.Collections.Generic;
using UnityEngine;

namespace Chihou
{
    /// <summary>
    /// 背景・足場・影などの絵を、ノイズ（自然なムラ）を使ってプログラムで描く。
    /// 画像ファイルを用意しなくても、山の稜線・陰影・かすみ・質感のあるリアル寄りの見た目にする。
    /// 一度描いた絵はキャッシュして使い回す。
    /// </summary>
    public static class Painter
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static void Reset() { cache.Clear(); }

        // ============================================================
        // ノイズ
        // ============================================================

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xffffff) / 16777215f;
            }
        }

        static float Smooth(float t) { return t * t * (3f - 2f * t); }

        public static float Noise(float x, float y, int seed)
        {
            int xi = Mathf.FloorToInt(x);
            int yi = Mathf.FloorToInt(y);
            float fx = Smooth(x - xi);
            float fy = Smooth(y - yi);
            float a = Hash(xi, yi, seed);
            float b = Hash(xi + 1, yi, seed);
            float c = Hash(xi, yi + 1, seed);
            float d = Hash(xi + 1, yi + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        /// <summary>細かさの違うノイズを重ねたもの（0〜1）。</summary>
        public static float Fbm(float x, float y, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Noise(x, y, seed + i * 31) * amp;
                norm += amp;
                x *= 2.03f;
                y *= 2.03f;
                amp *= 0.5f;
            }
            return sum / norm;
        }

        /// <summary>とがった稜線のノイズ（山の形用、0〜1）。</summary>
        static float Ridged(float x, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                float n = 1f - Mathf.Abs(Noise(x, 0.37f * i, seed + i * 17) * 2f - 1f);
                sum += n * n * amp;
                norm += amp;
                x *= 2.1f;
                amp *= 0.5f;
            }
            return sum / norm;
        }

        static float SmoothStep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        // ============================================================
        // 共通
        // ============================================================

        static bool TryGet(string key, out Sprite s)
        {
            return cache.TryGetValue(key, out s) && s != null;
        }

        static Sprite Make(string key, int w, int h, Color32[] px)
        {
            // ドット絵の世界では 1/4 に縮めて描くので、ミップマップを作っておく（縮めたときのちらつき防止）
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.SetPixels32(px);
            t.Apply(true, true);
            Sprite s = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            cache[key] = s;
            return s;
        }

        static Color32 Px(Color c, float a)
        {
            c.a = a;
            return c;
        }

        static Color Mul(Color c, float k)
        {
            return new Color(c.r * k, c.g * k, c.b * k, c.a);
        }

        // ============================================================
        // 空
        // ============================================================

        /// <summary>空のグラデーション。地平線ほど明るく、太陽のまわりがほんのり色づく。</summary>
        public static Sprite Sky(string key, Color zenith, Color horizon, Color glow, float sunU, float sunV)
        {
            Sprite s;
            string k = "sky:" + key;
            if (TryGet(k, out s)) return s;
            int w = 128, h = 256;
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                float t = Mathf.Pow(v, 0.65f);
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    Color c = Color.Lerp(horizon, zenith, t);
                    float du = u - sunU;
                    float dv = v - sunV;
                    float g = Mathf.Exp(-du * du / 0.06f) * Mathf.Pow(1f - v, 2.2f) * 0.55f
                            + Mathf.Exp(-du * du / 0.012f - dv * dv / 0.03f) * 0.3f;
                    c = Color.Lerp(c, glow, Mathf.Clamp01(g));
                    float dn = (Hash(x, y, 5) - 0.5f) * (2f / 255f);   // 色の段差（バンディング）を消す
                    c.r += dn; c.g += dn; c.b += dn;
                    px[y * w + x] = Px(c, 1f);
                }
            }
            return Make(k, w, h, px);
        }

        /// <summary>太陽から差し込む光の筋。光源はテクスチャの (0.5, 0.92)。</summary>
        public static Sprite Rays
        {
            get
            {
                Sprite s;
                if (TryGet("rays", out s)) return s;
                int w = 256, h = 256;
                Color32[] px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        float dx = (x + 0.5f) / w - 0.5f;
                        float dy = (y + 0.5f) / h - 0.92f;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float ang = Mathf.Atan2(dy, dx);
                        float streak = Noise(ang * 9f + 20f, 0.5f, 77);
                        streak = Mathf.Pow(streak, 3f);
                        float fall = Mathf.Pow(Mathf.Clamp01(1f - dist / 0.9f), 1.6f);
                        float down = dy < 0f ? 1f : 0.35f;
                        float a = Mathf.Clamp01(streak * fall * down * 1.6f);
                        px[y * w + x] = Px(Color.white, a);
                    }
                }
                return Make("rays", w, h, px);
            }
        }

        /// <summary>もこもこした雲。上が明るく、下が青みがかった影になる。</summary>
        public static Sprite Cloud(int variant)
        {
            Sprite s;
            string k = "cloud:" + variant;
            if (TryGet(k, out s)) return s;
            int w = 320, h = 128;
            Color32[] px = new Color32[w * h];
            Color shadow = new Color(0.64f, 0.68f, 0.78f, 1f);
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float ex = (u - 0.5f) / 0.5f;
                    float ey = (v - 0.36f) / (v < 0.36f ? 0.22f : 0.64f);
                    float m = 1f - (ex * ex + ey * ey);
                    float n = Fbm(u * 6f + variant * 13f, v * 2.6f, 5, 101 + variant);
                    float d = Mathf.Clamp01((m * 0.9f + n - 0.72f) * 3.2f);
                    if (d <= 0f)
                    {
                        px[y * w + x] = new Color32(255, 255, 255, 0);
                        continue;
                    }
                    float lit = Mathf.Clamp01(0.3f + v * 0.8f + (n - 0.5f) * 0.9f + (u - 0.5f) * 0.25f);
                    px[y * w + x] = Px(Color.Lerp(shadow, Color.white, lit), d);
                }
            }
            return Make(k, w, h, px);
        }

        // ============================================================
        // 山並み
        // ============================================================

        public sealed class RidgeStyle
        {
            public int Seed = 1;
            public float Base = 0.25f;          // いちばん低いところの高さ（0〜1）
            public float Peak = 0.9f;           // いちばん高いところ
            public float Freq = 3f;             // 山の数の多さ
            public float Rough = 1f;            // 1=とがった岩山、0=なだらかな丘
            public Color Lit = new Color(0.62f, 0.6f, 0.62f, 1f);
            public Color Shade = new Color(0.3f, 0.32f, 0.4f, 1f);
            public Color Haze = Color.white;
            public float HazeTop = 0f;          // 稜線あたりのかすみ
            public float HazeBottom = 0.5f;     // ふもとのかすみ
            public float SnowLine = 2f;         // これより高いところに雪（2=雪なし）
            public float SnowMax = 1f;
            public Color SnowLit = new Color(0.98f, 0.99f, 1f, 1f);
            public Color SnowShade = new Color(0.6f, 0.68f, 0.85f, 1f);
            public bool Forest;
            public Color ForestA = new Color(0.3f, 0.48f, 0.28f, 1f);
            public Color ForestB = new Color(0.1f, 0.2f, 0.14f, 1f);
            public float Cone;                  // 1=ひとつの円すい（火山・島）
            public bool Crater;
            public bool Lava;
        }

        /// <summary>
        /// 山並みのシルエット。光は右上（太陽の方）から当たり、右向きの斜面が明るい。
        /// ふもとほど空の色にかすんで、遠近感が出る。
        /// </summary>
        public static Sprite Ridge(string key, RidgeStyle st)
        {
            Sprite s;
            string k = "ridge:" + key;
            if (TryGet(k, out s)) return s;
            int w = 1024, h = 256;
            float[] hg = new float[w];
            for (int x = 0; x < w; x++)
            {
                float u = x / (w - 1f);
                float sharp = Ridged(u * st.Freq + st.Seed * 0.71f, 4, st.Seed);
                float soft = Fbm(u * st.Freq * 0.8f + st.Seed * 1.3f, 0.5f, 3, st.Seed + 3);
                float r = Mathf.Lerp(soft, sharp, st.Rough);
                float env = Fbm(u * 1.6f + st.Seed * 0.37f, 7.7f, 2, st.Seed + 5);   // 大きな山と低い谷の起伏
                float shape = Mathf.Clamp01((r - 0.2f) * 2.2f) * 0.5f + Mathf.Clamp01((env - 0.28f) * 2.6f) * 0.65f;
                float detail = (Noise(u * 90f, 2.2f, st.Seed + 8) - 0.5f) * 0.025f * st.Rough;  // 岩のごつごつ
                float hh = st.Base + (st.Peak - st.Base) * Mathf.Clamp01(shape * 1.4f) + detail;
                if (st.Cone > 0f)
                {
                    float cone = Mathf.Clamp01(1f - Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 0.8f));
                    float coneH = st.Base * 0.2f + (st.Peak - st.Base * 0.2f) * cone;
                    if (st.Crater) coneH -= Mathf.Exp(-(u - 0.5f) * (u - 0.5f) / 0.0005f) * 0.05f;
                    hh = Mathf.Lerp(hh, coneH + (r - 0.5f) * 0.04f, st.Cone);
                }
                if (st.Forest)
                {
                    hh += (Noise(u * 220f, 3.3f, st.Seed + 9) - 0.5f) * 0.03f
                        + (Noise(u * 70f, 1.1f, st.Seed + 4) - 0.5f) * 0.03f;
                }
                hg[x] = Mathf.Clamp(hh, 0f, 0.99f);
            }

            // 陰影用に、なめらかにした高さ（細かい凹凸で縞模様にならないように）
            float[] hs = new float[w];
            for (int x = 0; x < w; x++)
            {
                float sum = 0f;
                int cnt = 0;
                for (int j = -10; j <= 10; j++)
                {
                    int xx = Mathf.Clamp(x + j, 0, w - 1);
                    sum += hg[xx];
                    cnt++;
                }
                hs[x] = sum / cnt;
            }

            Color32[] px = new Color32[w * h];
            Color lava = new Color(1f, 0.55f, 0.15f, 1f);
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                for (int x = 0; x < w; x++)
                {
                    float top = hg[x] * h;
                    float a = Mathf.Clamp01(top - y);
                    if (a <= 0f)
                    {
                        px[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }
                    float slope = (hs[Mathf.Min(x + 4, w - 1)] - hs[Mathf.Max(x - 4, 0)]) * h / 8f;
                    // 稜線から下へ向かう谷すじ（斜面ごとに明暗が分かれる）
                    float gully = Fbm(x * 0.012f, y * 0.006f, 3, st.Seed + 90);
                    slope += (gully - 0.5f) * 1.2f * st.Rough;
                    float n = Fbm(x * 0.025f, y * 0.05f, 4, st.Seed + 50);
                    float str = Noise(x * 0.16f, y * 0.018f, st.Seed + 77);   // 縦の岩のすじ
                    float lit = 0.55f - slope * 0.45f + (n - 0.5f) * 0.6f + (str - 0.5f) * 0.1f * st.Rough;
                    lit = Mathf.Clamp01(lit);
                    Color c = Color.Lerp(st.Shade, st.Lit, lit);

                    if (st.Forest)
                    {
                        float f = Fbm(x * 0.09f, y * 0.14f, 3, st.Seed + 60);
                        float fl = Mathf.Clamp01(f * 1.3f - 0.2f + (lit - 0.5f) * 0.7f);
                        c = Color.Lerp(st.ForestB, st.ForestA, fl);
                    }

                    float alt = v + (n - 0.5f) * 0.12f;
                    if (alt > st.SnowLine && Mathf.Abs(slope) < 2.4f)
                    {
                        float sk = Mathf.Clamp01((alt - st.SnowLine) * 16f) * st.SnowMax;
                        Color sc = Color.Lerp(st.SnowShade, st.SnowLit, Mathf.Clamp01((lit - 0.25f) * 1.6f));
                        c = Color.Lerp(c, sc, sk);
                    }

                    if (st.Lava)
                    {
                        float u = (x + 0.5f) / w;
                        float glow = 0f;
                        for (int i = 0; i < 3; i++)
                        {
                            float cx = 0.5f + (i - 1) * 0.04f + 0.014f * Mathf.Sin(v * 26f + i * 2f)
                                     + (Noise(v * 9f, i, st.Seed) - 0.5f) * 0.03f;
                            float end = st.Peak - 0.22f - i % 2 * 0.12f;
                            float dx = u - cx;
                            glow += Mathf.Exp(-dx * dx / 0.00005f) * SmoothStep(end, end + 0.08f, v);
                        }
                        float rim = Mathf.Exp(-(u - 0.5f) * (u - 0.5f) / 0.002f) * SmoothStep(st.Peak - 0.1f, st.Peak, v);
                        glow = Mathf.Clamp01(glow + rim * 0.8f);
                        c = Color.Lerp(c, lava, glow);
                    }

                    float hz = Mathf.Lerp(st.HazeTop, st.HazeBottom, Mathf.Clamp01(1f - v / Mathf.Max(0.05f, hg[x])));
                    c = Color.Lerp(c, st.Haze, hz);
                    px[y * w + x] = Px(c, a);
                }
            }
            return Make(k, w, h, px);
        }

        // ============================================================
        // 街
        // ============================================================

        /// <summary>ビル街のシルエット。右側の壁が明るく、窓の明かりがところどころ灯る。</summary>
        public static Sprite Skyline(string key, int seed, Color body, Color lit, Color haze, float hazeAmt,
                                     float minH, float maxH, float lights)
        {
            Sprite s;
            string k = "sky line:" + key;
            if (TryGet(k, out s)) return s;
            int w = 1024, h = 256;
            Color32[] px = new Color32[w * h];
            System.Random r = new System.Random(seed);
            Color warm = new Color(1f, 0.86f, 0.55f, 1f);
            Color glass = new Color(0.6f, 0.7f, 0.85f, 1f);
            int x0 = 0;
            while (x0 < w)
            {
                int bw = 16 + r.Next(42);
                int bh = (int)(h * (minH + (float)r.NextDouble() * (maxH - minH)));
                int gap = r.Next(3);
                float tone = 0.85f + (float)r.NextDouble() * 0.3f;
                bool stepped = r.NextDouble() < 0.3;
                int antenna = r.NextDouble() < 0.25 ? 6 + r.Next(22) : 0;
                for (int bx = 0; bx < bw && x0 + bx < w; bx++)
                {
                    int colH = bh;
                    if (stepped && (bx < bw / 4 || bx > bw * 3 / 4)) colH = (int)(bh * 0.86f);
                    if (antenna > 0 && (bx == bw / 2)) colH = bh + antenna;
                    float side = bx / (float)bw;
                    for (int y = 0; y < colH && y < h; y++)
                    {
                        float v = y / (float)h;
                        Color c = Mul(Color.Lerp(body, lit, Mathf.Clamp01(side * 0.75f - 0.15f + y / (float)colH * 0.25f)), tone);
                        if (y >= colH - 2 && bx > 0 && bx < bw - 1) c = Color.Lerp(c, lit, 0.5f);   // 屋上のふち
                        bool win = bx > 2 && bx < bw - 2 && y > 4 && y < bh - 5 && (bx % 5) < 3 && (y % 7) < 4;
                        if (win)
                        {
                            float hv = Hash((x0 + bx) / 5, y / 7, seed);
                            if (hv < lights) c = Color.Lerp(c, warm, 0.5f + hv * 0.6f);
                            else c = Color.Lerp(c, glass, 0.16f + (1f - side) * 0.05f);
                        }
                        float hz = hazeAmt + (1f - v) * 0.3f * hazeAmt;
                        c = Color.Lerp(c, haze, Mathf.Clamp01(hz));
                        px[y * w + x0 + bx] = Px(c, 1f);
                    }
                }
                x0 += bw + gap;
            }
            return Make(k, w, h, px);
        }

        /// <summary>赤と白の電波塔（格子状）。</summary>
        public static Sprite Tower(Color haze, float hazeAmt)
        {
            Sprite s;
            if (TryGet("tower", out s)) return s;
            int w = 128, h = 384;
            Color32[] px = new Color32[w * h];
            Color red = new Color(0.86f, 0.24f, 0.16f, 1f);
            Color white = new Color(0.95f, 0.94f, 0.92f, 1f);
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                float hw = 0.44f * Mathf.Pow(1f - v, 2.4f) + 0.018f;
                bool deck = (v > 0.38f && v < 0.42f) || (v > 0.66f && v < 0.685f);
                if (deck) hw = Mathf.Max(hw, v < 0.5f ? 0.14f : 0.08f);
                bool white1 = (v > 0.7f && ((int)(v * 40f) % 2 == 0)) || (v < 0.12f && v > 0.08f);
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float du = Mathf.Abs(u - 0.5f);
                    float a = Mathf.Clamp01((hw - du) * w);
                    if (a <= 0f || v > 0.97f) { px[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                    // 足のあいだのアーチ
                    if (v < 0.3f && !deck)
                    {
                        float leg = 0.07f * (1f - v) + 0.02f;
                        float archTop = 0.3f * Mathf.Sqrt(Mathf.Clamp01(1f - du / Mathf.Max(0.001f, hw - leg)));
                        if (du < hw - leg && v < archTop) { px[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                    }
                    // 格子
                    float l1 = Mathf.Repeat((x + y) / 7f, 1f);
                    float l2 = Mathf.Repeat((x - y) / 7f, 1f);
                    bool bar = l1 < 0.28f || l2 < 0.28f || du > hw - 0.015f || deck || v > 0.85f;
                    if (!bar) a *= 0.2f;
                    Color c = white1 ? white : red;
                    c = Mul(c, 0.75f + (u - 0.5f) * 0.9f + 0.15f);
                    c = Color.Lerp(c, haze, hazeAmt);
                    px[y * w + x] = Px(c, a);
                }
            }
            return Make("tower", w, h, px);
        }

        /// <summary>五重塔のシルエット。</summary>
        public static Sprite Pagoda(Color haze, float hazeAmt)
        {
            Sprite s;
            if (TryGet("pagoda", out s)) return s;
            int w = 128, h = 320;
            Color32[] px = new Color32[w * h];
            Color body = new Color(0.55f, 0.2f, 0.13f, 1f);
            Color roof = new Color(0.2f, 0.22f, 0.27f, 1f);
            Color stone = new Color(0.6f, 0.58f, 0.54f, 1f);
            Color bronze = new Color(0.62f, 0.5f, 0.28f, 1f);
            int cx = w / 2;

            System.Action<int, int, int, int, Color> fill = (xa, xb, ya, yb, col) =>
            {
                for (int y = Mathf.Max(0, ya); y < Mathf.Min(h, yb); y++)
                {
                    for (int x = Mathf.Max(0, xa); x < Mathf.Min(w, xb); x++)
                    {
                        float side = (x - xa) / (float)Mathf.Max(1, xb - xa);
                        Color c = Mul(col, 0.8f + side * 0.4f);
                        px[y * w + x] = Px(Color.Lerp(c, haze, hazeAmt), 1f);
                    }
                }
            };

            fill(cx - 44, cx + 44, 0, 8, stone);
            int yc = 8;
            for (int i = 0; i < 5; i++)
            {
                int bw = 23 - i * 3;
                int bh = 24 - i;
                fill(cx - bw, cx + bw, yc, yc + bh, body);
                for (int x = cx - bw + 3; x < cx + bw - 2; x += 5) fill(x, x + 1, yc + 2, yc + bh - 2, Mul(body, 0.6f));
                yc += bh;
                int rw = 50 - i * 6;
                for (int dx = -rw; dx <= rw; dx++)
                {
                    float t = Mathf.Abs(dx) / (float)rw;
                    int yb = yc - (int)(7f * t * t) + (int)(7f * Mathf.Pow(t, 10f));
                    int yt = yc + 9 - (int)(4f * t);
                    Color rc = Mul(roof, 0.8f + (dx + rw) / (2f * rw) * 0.45f);
                    for (int y = Mathf.Max(0, yb); y < Mathf.Min(h, yt); y++)
                    {
                        Color c = y == yt - 1 ? Mul(rc, 1.5f) : ((y - yb) % 3 == 0 ? Mul(rc, 0.85f) : rc);
                        px[y * w + cx + dx] = Px(Color.Lerp(c, haze, hazeAmt), 1f);
                    }
                }
                yc += 7;
            }
            fill(cx - 2, cx + 2, yc, h - 8, bronze);
            for (int y = yc + 4; y < h - 14; y += 7) fill(cx - 6, cx + 6, y, y + 2, bronze);
            fill(cx - 3, cx + 3, h - 8, h - 4, bronze);
            return Make("pagoda", w, h, px);
        }

        /// <summary>瓦屋根の町並み。</summary>
        public static Sprite Town(string key, int seed, Color wall, Color roof, Color haze, float hazeAmt)
        {
            Sprite s;
            string k = "town:" + key;
            if (TryGet(k, out s)) return s;
            int w = 1024, h = 96;
            Color32[] px = new Color32[w * h];
            System.Random r = new System.Random(seed);
            int x0 = -4;
            while (x0 < w)
            {
                int bw = 26 + r.Next(36);
                int wallH = 18 + r.Next(16);
                int roofH = 12 + r.Next(10);
                float tone = 0.85f + (float)r.NextDouble() * 0.25f;
                for (int bx = -4; bx < bw + 4; bx++)
                {
                    int x = x0 + bx;
                    if (x < 0 || x >= w) continue;
                    float t = (bx + 4f) / (bw + 8f);
                    int rh = (int)(roofH * (1f - Mathf.Pow(Mathf.Abs(t - 0.5f) * 2f, 1.5f))) + 3;
                    for (int y = 0; y < wallH + rh && y < h; y++)
                    {
                        Color c;
                        if (y < wallH - 2)
                        {
                            if (bx < 0 || bx >= bw) continue;
                            c = Mul(wall, tone * (0.85f + bx / (float)bw * 0.3f));
                            if (bx % 6 == 0 || y < 3) c = Mul(c, 0.55f);         // 柱と土台
                        }
                        else
                        {
                            c = Mul(roof, tone * (0.8f + t * 0.4f));
                            if ((y - wallH) % 3 == 0) c = Mul(c, 0.8f);         // 瓦の段
                            if (y == wallH + rh - 1) c = Mul(c, 1.4f);
                        }
                        px[y * w + x] = Px(Color.Lerp(c, haze, hazeAmt), 1f);
                    }
                }
                x0 += bw + r.Next(4);
            }
            return Make(k, w, h, px);
        }

        // ============================================================
        // 海
        // ============================================================

        /// <summary>海面。沖ほど空を映して明るく、手前ほど深い色。太陽の下に光の道ができる。</summary>
        public static Sprite Sea(string key, Color deep, Color far, Color sky, Color glint, float sunU)
        {
            Sprite s;
            string k = "sea:" + key;
            if (TryGet(k, out s)) return s;
            int w = 512, h = 160;
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                float d = 1f - v;                       // 0=沖（地平線）、1=手前
                float z = 1f / (0.06f + d);
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float n = Fbm(u * 26f * (1.4f - d), z * 1.6f, 4, 300);
                    Color c = Color.Lerp(far, deep, Mathf.Pow(d, 0.7f));
                    c = Color.Lerp(c, sky, Mathf.Pow(1f - d, 4f) * 0.6f);
                    float hi = Mathf.Clamp01((n - 0.6f) * 4f);
                    float lo = Mathf.Clamp01((0.4f - n) * 4f);
                    c = Color.Lerp(c, Color.Lerp(sky, Color.white, 0.4f), hi * 0.45f);
                    c = Mul(c, 1f - lo * 0.15f);
                    float du = u - sunU;
                    float g = Mathf.Exp(-du * du / (0.002f + 0.025f * d)) * (0.35f + 0.65f * (1f - d));
                    c = Color.Lerp(c, glint, Mathf.Clamp01(g * Mathf.Clamp01((n - 0.42f) * 3f)));
                    px[y * w + x] = Px(c, 1f);
                }
            }
            return Make(k, w, h, px);
        }

        // ============================================================
        // 地面
        // ============================================================

        public const int GroundGrass = 0, GroundSnow = 1, GroundSand = 2, GroundRock = 3, GroundPaving = 4;

        /// <summary>
        /// 奥行きのある地面。遠くほど模様が細かく、地平線は空の色にかすむ。
        /// kind: 0=草地 1=雪原 2=砂 3=溶岩の岩場
        /// </summary>
        public static Sprite Ground(string key, int kind, Color near, Color far, Color accent, Color haze)
        {
            Sprite s;
            string k = "ground:" + key;
            if (TryGet(k, out s)) return s;
            int w = 512, h = 256;
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;              // 0=手前、1=地平線
                float persp = 1f / (0.12f + (1f - v) * 0.88f);
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float gx = (u - 0.5f) * 16f * persp;
                    float gy = persp * 6f;
                    float n = Fbm(gx, gy, 5, 400 + kind);
                    Color c = Color.Lerp(near, far, Mathf.Pow(v, 0.8f));
                    float amp = kind == GroundSnow || kind == GroundPaving ? 0.2f : 0.44f;
                    c = Mul(c, 1f - amp * 0.5f + n * amp);
                    switch (kind)
                    {
                        case GroundGrass:
                        {
                            float blade = Noise(gx * 16f, gy * 2.2f, 405);
                            float bk = Mathf.Clamp01((blade - 0.55f) * 3f) * (1f - v) * 0.6f;
                            c = Color.Lerp(c, accent, bk);
                            float tip = Mathf.Clamp01((Noise(gx * 16f, gy * 2.2f + 0.5f, 406) - 0.8f) * 5f) * (1f - v);
                            c = Color.Lerp(c, Color.Lerp(near, Color.white, 0.35f), tip * 0.35f);
                            break;
                        }
                        case GroundSnow:
                        {
                            float rip = Mathf.Sin(gy * 2.5f + n * 6f) * 0.5f + 0.5f;
                            c = Mul(c, 0.94f + rip * 0.08f);
                            if (Hash(x, y, 9) > 0.996f && v < 0.6f) c = Color.white * 1.05f;
                            break;
                        }
                        case GroundSand:
                        {
                            float rip = Mathf.Sin(gy * 9f + gx * 0.6f + n * 5f);
                            c = Mul(c, 0.93f + 0.07f * rip);
                            break;
                        }
                        case GroundPaving:
                        {
                            // 石だたみ：奥へ向かって細かくなる目地
                            float fy = Mathf.Repeat(gy * 1.2f, 1f);
                            float row = Mathf.Floor(gy * 1.2f);
                            float fx = Mathf.Repeat(gx * 0.9f + row * 0.5f, 1f);
                            float joint = Mathf.Max(SmoothStep(0.06f, 0f, fy), SmoothStep(0.05f, 0f, fx)) * (1f - v * 0.8f);
                            c = Mul(c, 1f - joint * 0.3f + (Hash((int)(gx * 0.9f + row * 0.5f), (int)row, 41) - 0.5f) * 0.08f);
                            break;
                        }
                        default:
                        {
                            float cr = 1f - Mathf.Abs(Noise(gx * 1.6f, gy * 1.6f, 407) * 2f - 1f);
                            float crack = Mathf.Clamp01((cr - 0.9f) * 12f);
                            c = Color.Lerp(c, Mul(far, 0.35f), crack * 0.8f);
                            c = Color.Lerp(c, accent, crack * Mathf.Clamp01((n - 0.55f) * 4f) * 0.6f);
                            break;
                        }
                    }
                    c = Color.Lerp(c, haze, Mathf.Pow(v, 3f) * 0.65f);
                    px[y * w + x] = Px(c, 1f);
                }
            }
            return Make(k, w, h, px);
        }

        // ============================================================
        // キャラクターまわり・画面の仕上げ
        // ============================================================

        /// <summary>足場（踏み固められた地面のだ円）。白黒で描くので、Image の色で地面の色をつける。</summary>
        public static Sprite Disc
        {
            get
            {
                Sprite s;
                if (TryGet("disc", out s)) return s;
                int w = 256, h = 96;
                Color32[] px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                {
                    float v = (y + 0.5f) / h;
                    for (int x = 0; x < w; x++)
                    {
                        float u = (x + 0.5f) / w;
                        float ex = (u - 0.5f) * 2f;
                        float ey = (v - 0.5f) * 2f;
                        float r = Mathf.Sqrt(ex * ex + ey * ey);
                        float n = Fbm(u * 18f, v * 7f, 4, 900);
                        float edge = 1f - r + (n - 0.5f) * 0.12f;
                        float a = Mathf.Clamp01(edge * 14f);
                        float b = 0.8f + v * 0.15f + (u - 0.5f) * 0.12f;
                        b *= 1f - 0.35f * SmoothStep(0.6f, 1f, r);
                        b *= 0.86f + n * 0.28f;
                        px[y * w + x] = Px(new Color(b, b, b, 1f), a);
                    }
                }
                return Make("disc", w, h, px);
            }
        }

        /// <summary>足元の影（中心が濃く、ふちはやわらかい）。</summary>
        public static Sprite ShadowBlob
        {
            get
            {
                Sprite s;
                if (TryGet("shadow", out s)) return s;
                int w = 128, h = 64;
                Color32[] px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        float ex = ((x + 0.5f) / w - 0.5f) * 2f;
                        float ey = ((y + 0.5f) / h - 0.5f) * 2f;
                        float r2 = ex * ex + ey * ey;
                        float a = Mathf.Pow(Mathf.Clamp01(1f - r2), 1.6f);
                        px[y * w + x] = Px(Color.black, a);
                    }
                }
                return Make("shadow", w, h, px);
            }
        }

        /// <summary>画面の四隅を暗くする（ビネット）。</summary>
        public static Sprite Vignette
        {
            get
            {
                Sprite s;
                if (TryGet("vignette", out s)) return s;
                int w = 160, h = 90;
                Color32[] px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        float ex = ((x + 0.5f) / w - 0.5f) * 2f;
                        float ey = ((y + 0.5f) / h - 0.5f) * 2f;
                        float r = Mathf.Sqrt(ex * ex * 0.8f + ey * ey);
                        float a = SmoothStep(0.55f, 1.4f, r);
                        px[y * w + x] = Px(Color.white, a);
                    }
                }
                return Make("vignette", w, h, px);
            }
        }

        /// <summary>火山の噴煙。下ほど濃く、上に行くほど広がって薄くなる。</summary>
        public static Sprite Smoke(int variant)
        {
            Sprite s;
            string k = "smoke:" + variant;
            if (TryGet(k, out s)) return s;
            int w = 192, h = 256;
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                float cu = 0.5f + 0.14f * v * v;
                float hw = 0.07f + v * 0.36f;
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float du = (u - cu) / hw;
                    float mask = 1f - du * du;
                    float n = Fbm(u * 5f + variant * 7f, v * 4f, 5, 600 + variant);
                    float a = Mathf.Clamp01((n * 0.9f + mask * 0.6f - 0.62f) * 2.6f) * (1f - v * 0.7f);
                    float lit = Mathf.Clamp01(0.45f + du * 0.25f + (n - 0.5f) * 0.8f);
                    Color c = Color.Lerp(new Color(0.28f, 0.26f, 0.27f, 1f), new Color(0.72f, 0.7f, 0.7f, 1f), lit);
                    c = Color.Lerp(c, new Color(1f, 0.5f, 0.2f, 1f), Mathf.Clamp01(1f - v * 7f) * 0.7f);
                    px[y * w + x] = Px(c, a);
                }
            }
            return Make(k, w, h, px);
        }
    }
}
