using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Chihou
{
    /// <summary>地方ごとの背景（空・山・街・海・火山・地面）。Tick で雲や波がゆっくり動く。</summary>
    public sealed class Backdrop
    {
        public const float W = 1280f;
        public const float H = 720f;
        public const float GroundY = 270f;   // 地面の上端（ここより上が空と遠景）

        /// <summary>バトルの足場の色（地方ごとに変わる）。</summary>
        public Color PlatformTop { get; private set; }

        readonly RectTransform host;
        RectTransform root;
        readonly List<RectTransform> clouds = new List<RectTransform>();
        readonly List<float> cloudSpeed = new List<float>();
        readonly List<RectTransform> waves = new List<RectTransform>();
        readonly List<float> waveBase = new List<float>();
        Image lavaGlow;
        float time;

        public Backdrop(Transform parent)
        {
            host = UIKit.Obj(parent, "Backdrop");
            UIKit.Stretch(host);
        }

        static Color Mix(Color a, Color b, float t) { return Color.Lerp(a, b, t); }

        public void Build(Region r)
        {
            if (root != null) Object.Destroy(root.gameObject);
            clouds.Clear();
            cloudSpeed.Clear();
            waves.Clear();
            waveBase.Clear();
            lavaGlow = null;
            time = 0f;

            root = UIKit.Obj(host, "Scene");
            UIKit.Stretch(root);

            Color top = UIKit.Rgb(r.SkyTop);
            Color bottom = UIKit.Rgb(r.SkyBottom);

            Image sky = UIKit.Img(root, "Sky", UIKit.Gradient(top, bottom), Color.white);
            UIKit.TL(sky.rectTransform, 0f, 0f, W, GroundY + 40f);

            // 太陽（ぼんやりした光）
            Image sun = UIKit.Img(root, "Sun", UIKit.Glow, new Color(1f, 0.97f, 0.8f, 0.55f));
            UIKit.Center(sun.rectTransform, 1020f, 120f, 280f, 280f);
            Image sunCore = UIKit.Img(root, "SunCore", UIKit.Circle, new Color(1f, 1f, 0.92f, 0.85f));
            UIKit.Center(sunCore.rectTransform, 1020f, 120f, 70f, 70f);

            // 雲
            System.Random rnd = new System.Random(r.Index * 97 + 13);
            int nCloud = 5;
            for (int i = 0; i < nCloud; i++)
            {
                float cx = (float)rnd.NextDouble() * W;
                float cy = 60f + (float)rnd.NextDouble() * 170f;
                float sc = 0.7f + (float)rnd.NextDouble() * 0.9f;
                RectTransform c = UIKit.Obj(root, "Cloud" + i);
                UIKit.Center(c, cx, cy, 10f, 10f);
                Color cc = new Color(1f, 1f, 1f, 0.55f);
                Image a = UIKit.Img(c, "a", UIKit.Glow, cc);
                UIKit.Center(a.rectTransform, 0f, 0f, 220f * sc, 90f * sc);
                Image b = UIKit.Img(c, "b", UIKit.Glow, cc);
                UIKit.Center(b.rectTransform, -70f * sc, 10f * sc, 150f * sc, 70f * sc);
                Image d = UIKit.Img(c, "c", UIKit.Glow, cc);
                UIKit.Center(d.rectTransform, 75f * sc, 8f * sc, 160f * sc, 70f * sc);
                clouds.Add(c);
                cloudSpeed.Add(6f + (float)rnd.NextDouble() * 12f);
            }

            switch (r.Deco)
            {
                case 1: BuildCity(rnd, top, bottom); break;
                case 2: BuildSea(rnd, top, bottom); break;
                case 3: BuildVolcano(rnd, top, bottom); break;
                default: BuildMountains(rnd, top, bottom); break;
            }

            BuildGround(r, top, bottom);
        }

        // ---- 山 ----
        void BuildMountains(System.Random rnd, Color top, Color bottom)
        {
            Color far = Mix(bottom, new Color(0.35f, 0.45f, 0.6f, 1f), 0.45f);
            Color near = Mix(bottom, new Color(0.18f, 0.3f, 0.32f, 1f), 0.6f);
            for (int layer = 0; layer < 2; layer++)
            {
                Color col = layer == 0 ? far : near;
                float baseY = layer == 0 ? GroundY - 10f : GroundY + 6f;
                int n = layer == 0 ? 5 : 4;
                for (int i = 0; i < n; i++)
                {
                    float w = (layer == 0 ? 360f : 300f) + (float)rnd.NextDouble() * 160f;
                    float h = (layer == 0 ? 110f : 75f) + (float)rnd.NextDouble() * 55f;
                    float cx = (i + 0.5f) * (W / n) + ((float)rnd.NextDouble() - 0.5f) * 90f;
                    Image m = UIKit.Img(root, "Mt" + layer + "_" + i, UIKit.Triangle, col);
                    UIKit.TL(m.rectTransform, cx - w * 0.5f, baseY - h, w, h);
                    // 雪化粧
                    Image cap = UIKit.Img(root, "Cap", UIKit.Triangle, new Color(1f, 1f, 1f, layer == 0 ? 0.85f : 0.6f));
                    UIKit.TL(cap.rectTransform, cx - w * 0.14f, baseY - h, w * 0.28f, h * 0.28f);
                }
            }
        }

        // ---- 街 ----
        void BuildCity(System.Random rnd, Color top, Color bottom)
        {
            for (int layer = 0; layer < 2; layer++)
            {
                Color col = Mix(bottom, layer == 0 ? new Color(0.45f, 0.5f, 0.65f, 1f) : new Color(0.22f, 0.26f, 0.4f, 1f), 0.75f);
                float x = -20f;
                while (x < W)
                {
                    float w = 70f + (float)rnd.NextDouble() * 70f;
                    float h = (layer == 0 ? 70f : 40f) + (float)rnd.NextDouble() * (layer == 0 ? 100f : 60f);
                    Image b = UIKit.Box(root, "Bld", col);
                    UIKit.TL(b.rectTransform, x, GroundY + 6f - h, w, h);
                    // 窓
                    int cols = Mathf.Max(2, (int)(w / 22f));
                    int rows = Mathf.Max(2, (int)(h / 28f));
                    for (int cy = 0; cy < rows; cy++)
                    {
                        for (int cx = 0; cx < cols; cx++)
                        {
                            if (rnd.NextDouble() < 0.45) continue;
                            Image wd = UIKit.Box(b.transform, "w", new Color(1f, 0.92f, 0.55f, layer == 0 ? 0.75f : 0.45f));
                            UIKit.TL(wd.rectTransform, 8f + cx * (w - 16f) / cols, 10f + cy * 26f, 9f, 12f);
                        }
                    }
                    x += w + 4f;
                }
            }
            // 東京タワー風の塔
            Image tower = UIKit.Img(root, "Tower", UIKit.Triangle, new Color(0.85f, 0.25f, 0.2f, 0.9f));
            UIKit.TL(tower.rectTransform, 160f, GroundY - 150f, 50f, 156f);
        }

        // ---- 海 ----
        void BuildSea(System.Random rnd, Color top, Color bottom)
        {
            Image sea = UIKit.Box(root, "Sea", new Color(0.12f, 0.42f, 0.66f, 1f));
            UIKit.TL(sea.rectTransform, 0f, GroundY - 70f, W, 120f);
            Image shine = UIKit.Img(root, "Shine", UIKit.Gradient(new Color(1f, 1f, 1f, 0.35f), new Color(1f, 1f, 1f, 0f)), Color.white);
            UIKit.TL(shine.rectTransform, 0f, GroundY - 70f, W, 40f);
            // 島
            for (int i = 0; i < 3; i++)
            {
                float w = 150f + (float)rnd.NextDouble() * 120f;
                float h = 50f + (float)rnd.NextDouble() * 50f;
                float cx = 200f + i * 380f + (float)rnd.NextDouble() * 80f;
                Image isl = UIKit.Img(root, "Isle", UIKit.Triangle, new Color(0.2f, 0.45f, 0.3f, 1f));
                UIKit.TL(isl.rectTransform, cx - w * 0.5f, GroundY - 70f - h + 8f, w, h);
            }
            // 波
            for (int i = 0; i < 9; i++)
            {
                Image wv = UIKit.RoundBox(root, "Wave" + i, new Color(1f, 1f, 1f, 0.45f), 4);
                float wx = i * 150f + (float)rnd.NextDouble() * 40f;
                float wy = GroundY - 55f + (i % 3) * 22f;
                UIKit.TL(wv.rectTransform, wx, wy, 70f, 8f);
                waves.Add(wv.rectTransform);
                waveBase.Add(wx);
            }
        }

        // ---- 火山 ----
        void BuildVolcano(System.Random rnd, Color top, Color bottom)
        {
            Color col = new Color(0.25f, 0.15f, 0.13f, 1f);
            Image v1 = UIKit.Img(root, "Volcano", UIKit.Triangle, col);
            UIKit.TL(v1.rectTransform, 340f, GroundY - 180f, 600f, 186f);
            Image v2 = UIKit.Img(root, "Volcano2", UIKit.Triangle, new Color(0.18f, 0.1f, 0.1f, 1f));
            UIKit.TL(v2.rectTransform, 60f, GroundY - 110f, 320f, 116f);
            Image v3 = UIKit.Img(root, "Volcano3", UIKit.Triangle, new Color(0.18f, 0.1f, 0.1f, 1f));
            UIKit.TL(v3.rectTransform, 900f, GroundY - 100f, 320f, 106f);
            lavaGlow = UIKit.Img(root, "LavaGlow", UIKit.Glow, new Color(1f, 0.45f, 0.1f, 0.7f));
            UIKit.Center(lavaGlow.rectTransform, 640f, GroundY - 172f, 280f, 150f);
            Image crater = UIKit.Img(root, "Crater", UIKit.Circle, new Color(1f, 0.6f, 0.15f, 0.95f));
            UIKit.Center(crater.rectTransform, 640f, GroundY - 170f, 70f, 18f);
        }

        // ---- 地面 ----
        void BuildGround(Region r, Color top, Color bottom)
        {
            Color g1 = Mix(bottom, new Color(0.25f, 0.4f, 0.25f, 1f), 0.65f);
            Color g2 = Mix(g1, Color.black, 0.35f);
            if (r.Deco == 3) { g1 = new Color(0.33f, 0.2f, 0.16f, 1f); g2 = new Color(0.16f, 0.09f, 0.08f, 1f); }
            if (r.Deco == 2) { g1 = new Color(0.86f, 0.78f, 0.55f, 1f); g2 = new Color(0.55f, 0.46f, 0.3f, 1f); }
            PlatformTop = Mix(g1, Color.white, 0.2f);
            Image ground = UIKit.Img(root, "Ground", UIKit.Gradient(g1, g2), Color.white);
            UIKit.TL(ground.rectTransform, 0f, GroundY, W, H - GroundY);
            Image edge = UIKit.Box(root, "Edge", UIKit.WithAlpha(Color.white, 0.18f));
            UIKit.TL(edge.rectTransform, 0f, GroundY, W, 3f);
            // 影つきの帯（奥行き）
            Image shade = UIKit.Img(root, "Shade", UIKit.Gradient(new Color(0f, 0f, 0f, 0.0f), new Color(0f, 0f, 0f, 0.35f)), Color.white);
            UIKit.TL(shade.rectTransform, 0f, GroundY + 60f, W, H - GroundY - 60f);
        }

        public void Tick(float dt)
        {
            time += dt;
            for (int i = 0; i < clouds.Count; i++)
            {
                Vector2 p = clouds[i].anchoredPosition;
                p.x += cloudSpeed[i] * dt;
                if (p.x > W + 200f) p.x = -200f;
                clouds[i].anchoredPosition = p;
            }
            for (int i = 0; i < waves.Count; i++)
            {
                Vector2 p = waves[i].anchoredPosition;
                p.x = waveBase[i] + Mathf.Sin(time * 0.8f + i) * 26f;
                waves[i].anchoredPosition = p;
            }
            if (lavaGlow != null)
            {
                float k = 0.55f + 0.2f * Mathf.Sin(time * 2.2f);
                lavaGlow.color = new Color(1f, 0.45f, 0.1f, k);
            }
        }
    }

    /// <summary>ふわふわ漂う光の粒（雪・ほこり・火の粉などの雰囲気づくり）。</summary>
    public sealed class MoteField
    {
        readonly RectTransform[] motes;
        readonly Image[] imgs;
        readonly float[] phase;
        readonly float[] speed;
        readonly float[] baseX;
        readonly float[] y;
        float time;

        public MoteField(Transform parent, int count)
        {
            RectTransform root = UIKit.Obj(parent, "Motes");
            UIKit.Stretch(root);
            motes = new RectTransform[count];
            imgs = new Image[count];
            phase = new float[count];
            speed = new float[count];
            baseX = new float[count];
            y = new float[count];
            System.Random rnd = new System.Random(7);
            for (int i = 0; i < count; i++)
            {
                float s = 4f + (float)rnd.NextDouble() * 8f;
                imgs[i] = UIKit.Img(root, "m" + i, UIKit.Glow, Color.white);
                motes[i] = imgs[i].rectTransform;
                UIKit.Center(motes[i], 0f, 0f, s * 2.2f, s * 2.2f);
                phase[i] = (float)rnd.NextDouble() * 6.28f;
                speed[i] = 10f + (float)rnd.NextDouble() * 26f;
                baseX[i] = (float)rnd.NextDouble() * Backdrop.W;
                y[i] = (float)rnd.NextDouble() * Backdrop.H;
            }
        }

        /// <summary>粒の色。rising が true なら上へ、false なら下へ動く。</summary>
        public void Configure(Color c, bool rising)
        {
            for (int i = 0; i < imgs.Length; i++)
            {
                imgs[i].color = UIKit.WithAlpha(c, 0.55f);
            }
            this.rising = rising;
        }

        bool rising;

        public void Tick(float dt)
        {
            time += dt;
            for (int i = 0; i < motes.Length; i++)
            {
                y[i] += (rising ? -1f : 1f) * speed[i] * dt;
                if (y[i] < -20f) y[i] = Backdrop.H + 20f;
                if (y[i] > Backdrop.H + 20f) y[i] = -20f;
                float x = baseX[i] + Mathf.Sin(time * 0.7f + phase[i]) * 30f;
                motes[i].anchoredPosition = new Vector2(x, -y[i]);
            }
        }
    }
}
