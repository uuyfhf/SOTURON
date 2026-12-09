using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Chihou
{
    /// <summary>
    /// 地方ごとの背景。空・雲・遠景（山並み／街／海／火山）・地面を、Painter で描いた絵を重ねて作る。
    /// 遠くのものほど空の色にかすませて奥行きを出し、光は右上の太陽から当てている。
    /// Tick で雲・波のきらめき・噴煙がゆっくり動く。
    /// </summary>
    public sealed class Backdrop
    {
        public const float W = 1280f;
        public const float H = 720f;
        public const float GroundY = 270f;   // 地面の上端（ここより上が空と遠景）

        const float SunX = 1020f;
        const float SunY = 120f;

        /// <summary>バトルの足場の色（地方ごとに変わる）。</summary>
        public Color PlatformTop { get; private set; }

        /// <summary>画面全体にかける太陽の光の色（GameManager が使う）。</summary>
        public Color SunWash { get; private set; }

        readonly RectTransform host;
        RectTransform root;
        readonly List<RectTransform> clouds = new List<RectTransform>();
        readonly List<float> cloudSpeed = new List<float>();
        readonly List<Image> sparkles = new List<Image>();
        readonly List<Image> smokes = new List<Image>();
        Image lavaGlow;
        float time;

        public Backdrop(Transform parent)
        {
            host = UIKit.Obj(parent, "Backdrop");
            UIKit.Stretch(host);
        }

        static Color Mix(Color a, Color b, float t) { return Color.Lerp(a, b, t); }

        // ------------------------------------------------------------
        // 地方ごとの見た目の決まりごと
        // ------------------------------------------------------------

        enum Scene { Mountains, City, Town, Sea, Volcano }

        sealed class Look
        {
            public Scene Scene;
            public int Ground;
            public Color Zenith, Horizon, Glow, Haze;
            public Color GroundNear, GroundFar, GroundAccent;
            public float FarSnow = 2f, MidSnow = 2f, NearSnow = 2f, NearSnowMax = 1f;
            public float FarPeak = 0.85f, MidPeak = 0.7f, NearPeak = 0.55f, Rough = 1f;
            public Color ForestA = new Color(0.27f, 0.45f, 0.26f, 1f);
            public Color ForestB = new Color(0.09f, 0.19f, 0.13f, 1f);
            public bool CloudSea, Dunes;
        }

        static Look LookFor(Region r)
        {
            Color top = UIKit.Rgb(r.SkyTop);
            Color bottom = UIKit.Rgb(r.SkyBottom);
            Look k = new Look();
            k.Zenith = Mix(top, new Color(0.3f, 0.5f, 0.85f, 1f), 0.35f);
            k.Horizon = Mix(bottom, Color.white, 0.25f);
            k.Glow = new Color(1f, 0.93f, 0.76f, 1f);
            k.Haze = Mix(k.Horizon, top, 0.25f);
            k.GroundNear = new Color(0.32f, 0.46f, 0.24f, 1f);
            k.GroundFar = new Color(0.45f, 0.56f, 0.36f, 1f);
            k.GroundAccent = new Color(0.14f, 0.26f, 0.12f, 1f);

            switch (r.Deco)
            {
                case 1: k.Scene = Scene.City; break;
                case 2: k.Scene = Scene.Sea; k.Ground = Painter.GroundSand; break;
                case 3: k.Scene = Scene.Volcano; k.Ground = Painter.GroundRock; break;
                default: k.Scene = Scene.Mountains; break;
            }

            string key = r.Key == null ? "" : r.Key.ToLowerInvariant();
            switch (key)
            {
                case "hokkaido":
                    k.FarSnow = 0.2f; k.MidSnow = 0.3f; k.NearSnow = 0.15f; k.NearSnowMax = 0.7f;
                    k.Ground = Painter.GroundSnow;
                    k.ForestA = new Color(0.22f, 0.36f, 0.32f, 1f);
                    k.ForestB = new Color(0.08f, 0.15f, 0.15f, 1f);
                    break;
                case "tohoku":
                    k.FarSnow = 0.78f;
                    k.ForestA = new Color(0.86f, 0.5f, 0.2f, 1f);     // 紅葉
                    k.ForestB = new Color(0.42f, 0.16f, 0.1f, 1f);
                    k.GroundNear = new Color(0.5f, 0.46f, 0.24f, 1f);
                    k.GroundFar = new Color(0.62f, 0.56f, 0.34f, 1f);
                    k.GroundAccent = new Color(0.32f, 0.22f, 0.1f, 1f);
                    break;
                case "chubu":
                    k.FarPeak = 0.97f; k.MidPeak = 0.8f; k.FarSnow = 0.55f; k.MidSnow = 0.68f;
                    k.CloudSea = true;
                    break;
                case "chugoku":
                    k.FarPeak = 0.6f; k.MidPeak = 0.5f; k.Rough = 0.25f; k.Dunes = true;
                    k.Ground = Painter.GroundSand;
                    break;
                case "kinki":
                    k.Scene = Scene.Town;
                    break;
            }

            if (k.Ground == Painter.GroundSnow)
            {
                k.GroundNear = new Color(0.86f, 0.9f, 0.97f, 1f);
                k.GroundFar = new Color(0.92f, 0.95f, 1f, 1f);
            }
            else if (k.Ground == Painter.GroundSand)
            {
                k.GroundNear = new Color(0.82f, 0.7f, 0.5f, 1f);
                k.GroundFar = new Color(0.9f, 0.8f, 0.62f, 1f);
            }
            else if (k.Ground == Painter.GroundRock)
            {
                k.GroundNear = new Color(0.27f, 0.2f, 0.18f, 1f);
                k.GroundFar = new Color(0.4f, 0.3f, 0.26f, 1f);
                k.GroundAccent = new Color(1f, 0.45f, 0.12f, 1f);
                k.Haze = Mix(k.Haze, new Color(0.85f, 0.55f, 0.45f, 1f), 0.3f);
            }
            if (k.Scene == Scene.City)
            {
                k.GroundNear = new Color(0.4f, 0.42f, 0.44f, 1f);
                k.GroundFar = new Color(0.52f, 0.54f, 0.56f, 1f);
                k.Ground = Painter.GroundPaving;
                k.GroundAccent = new Color(0.45f, 0.47f, 0.5f, 1f);
            }
            return k;
        }

        // ------------------------------------------------------------
        // 組み立て
        // ------------------------------------------------------------

        public void Build(Region r)
        {
            if (root != null) Object.Destroy(root.gameObject);
            clouds.Clear();
            cloudSpeed.Clear();
            sparkles.Clear();
            smokes.Clear();
            lavaGlow = null;
            time = 0f;

            root = UIKit.Obj(host, "Scene");
            UIKit.Stretch(root);

            Look k = LookFor(r);
            string id = r.Index + "_" + r.Key;
            SunWash = UIKit.WithAlpha(k.Glow, 0.16f);

            // 空
            float skyH = GroundY + 60f;
            Image sky = UIKit.Img(root, "Sky", Painter.Sky(id, k.Zenith, k.Horizon, k.Glow, SunX / W, 1f - SunY / skyH), Color.white);
            UIKit.TL(sky.rectTransform, 0f, 0f, W, skyH);

            // 太陽（大きな光の輪＋明るい芯）
            Image halo = UIKit.Img(root, "SunHalo", UIKit.Glow, UIKit.WithAlpha(k.Glow, 0.4f));
            UIKit.Center(halo.rectTransform, SunX, SunY, 560f, 560f);
            Image sun = UIKit.Img(root, "Sun", UIKit.Glow, new Color(1f, 0.98f, 0.9f, 0.75f));
            UIKit.Center(sun.rectTransform, SunX, SunY, 190f, 190f);
            Image core = UIKit.Img(root, "SunCore", UIKit.Circle, new Color(1f, 1f, 0.96f, 0.95f));
            UIKit.Center(core.rectTransform, SunX, SunY, 58f, 58f);

            // 高い空の雲
            System.Random rnd = new System.Random(r.Index * 97 + 13);
            Color cloudTint = Mix(Color.white, k.Glow, 0.18f);
            for (int i = 0; i < 5; i++)
            {
                float sc = 0.6f + (float)rnd.NextDouble() * 0.8f;
                float cy = 40f + (float)rnd.NextDouble() * 130f;
                AddCloud(root, i % 3, (float)rnd.NextDouble() * W, cy, 330f * sc, 130f * sc,
                         UIKit.WithAlpha(cloudTint, 0.75f + 0.2f * (float)rnd.NextDouble()), 5f + (float)rnd.NextDouble() * 10f);
            }

            float groundTop = GroundY;
            switch (k.Scene)
            {
                case Scene.City: BuildCity(id, k); break;
                case Scene.Town: BuildTown(id, k); break;
                case Scene.Sea: groundTop = BuildSea(id, k, rnd); break;
                case Scene.Volcano: BuildVolcano(id, k); break;
                default: BuildMountains(id, k, rnd); break;
            }

            BuildGround(id, k, groundTop);

            // 差し込む光の筋（いちばん上に薄く）
            Image rays = UIKit.Img(root, "Rays", Painter.Rays, UIKit.WithAlpha(k.Glow, 0.22f));
            UIKit.Center(rays.rectTransform, SunX, SunY + 0.42f * 1400f, 1400f, 1400f);
        }

        void AddCloud(Transform parent, int variant, float cx, float cy, float w, float h, Color c, float speed)
        {
            Image img = UIKit.Img(parent, "Cloud", Painter.Cloud(variant), c);
            UIKit.Center(img.rectTransform, cx, cy, w, h);
            clouds.Add(img.rectTransform);
            cloudSpeed.Add(speed);
        }

        Image Layer(string name, Sprite s, float x, float y, float w, float h)
        {
            Image img = UIKit.Img(root, name, s, Color.white);
            UIKit.TL(img.rectTransform, x, y, w, h);
            return img;
        }

        Painter.RidgeStyle RockStyle(Look k, int seed, float peak, float hazeTop, float hazeBottom, float snow)
        {
            Painter.RidgeStyle st = new Painter.RidgeStyle();
            st.Seed = seed;
            st.Peak = peak;
            st.Base = peak * 0.3f;
            st.Rough = k.Rough;
            st.Haze = k.Haze;
            st.HazeTop = hazeTop;
            st.HazeBottom = hazeBottom;
            st.SnowLine = snow;
            st.Lit = Mix(new Color(0.66f, 0.63f, 0.62f, 1f), k.Glow, 0.15f);
            st.Shade = Mix(new Color(0.28f, 0.31f, 0.4f, 1f), k.Zenith, 0.15f);
            return st;
        }

        // ---- 山 ----
        void BuildMountains(string id, Look k, System.Random rnd)
        {
            Painter.RidgeStyle far = RockStyle(k, 11, k.FarPeak, 0.3f, 0.75f, k.FarSnow);
            far.Freq = 2.4f;
            Layer("FarRange", Painter.Ridge(id + "far", far), -40f, GroundY - 235f, W + 80f, 255f);

            if (k.CloudSea)
            {
                // 雲海：山のあいだに雲が広がる
                for (int i = 0; i < 7; i++)
                {
                    AddCloud(root, i % 3, i * 210f + (float)rnd.NextDouble() * 60f, GroundY - 55f + (float)rnd.NextDouble() * 20f,
                             420f, 90f, new Color(1f, 1f, 1f, 0.92f), 3f + (float)rnd.NextDouble() * 3f);
                }
            }

            Painter.RidgeStyle mid = RockStyle(k, 23, k.MidPeak, 0.2f, 0.7f, k.MidSnow);
            mid.Freq = 3.2f;
            if (k.Dunes)
            {
                // 砂丘：なだらかな砂の丘
                mid.Rough = 0f;
                mid.Lit = new Color(0.95f, 0.84f, 0.64f, 1f);
                mid.Shade = new Color(0.72f, 0.56f, 0.4f, 1f);
                mid.Freq = 1.8f;
            }
            Layer("MidRange", Painter.Ridge(id + "mid", mid), -40f, GroundY - 165f, W + 80f, 185f);

            if (!k.Dunes)
            {
                Painter.RidgeStyle near = RockStyle(k, 37, k.NearPeak, 0.05f, 0.4f, k.NearSnow);
                near.Forest = true;
                near.ForestA = k.ForestA;
                near.ForestB = k.ForestB;
                near.SnowMax = k.NearSnowMax;
                near.Rough = 0.4f;
                near.Freq = 4f;
                Layer("NearHills", Painter.Ridge(id + "near", near), -40f, GroundY - 95f, W + 80f, 115f);
            }
        }

        // ---- 街 ----
        void BuildCity(string id, Look k)
        {
            Painter.RidgeStyle hills = RockStyle(k, 51, 0.6f, 0.55f, 0.85f, 2f);
            hills.Rough = 0.3f;
            Layer("Hills", Painter.Ridge(id + "hills", hills), -40f, GroundY - 175f, W + 80f, 195f);

            Color body = Mix(k.Haze, new Color(0.34f, 0.4f, 0.52f, 1f), 0.6f);
            Layer("FarCity", Painter.Skyline(id + "far", 7, body, Mix(body, k.Glow, 0.35f), k.Haze, 0.4f, 0.25f, 0.75f, 0.12f),
                  -20f, GroundY - 205f, W + 40f, 215f);

            Layer("Tower", Painter.Tower(k.Haze, 0.2f), 140f, GroundY - 285f, 96f, 290f);

            Color nb = new Color(0.22f, 0.26f, 0.35f, 1f);
            Layer("NearCity", Painter.Skyline(id + "near", 19, nb, new Color(0.5f, 0.55f, 0.66f, 1f), k.Haze, 0.12f, 0.15f, 0.5f, 0.3f),
                  -20f, GroundY - 125f, W + 40f, 135f);
        }

        // ---- 古い町並み ----
        void BuildTown(string id, Look k)
        {
            Painter.RidgeStyle hills = RockStyle(k, 61, 0.75f, 0.45f, 0.8f, 2f);
            hills.Rough = 0.35f;
            Layer("Hills", Painter.Ridge(id + "hills", hills), -40f, GroundY - 200f, W + 80f, 220f);

            Painter.RidgeStyle wood = RockStyle(k, 67, 0.55f, 0.12f, 0.5f, 2f);
            wood.Forest = true;
            wood.Rough = 0.2f;
            wood.ForestA = new Color(0.36f, 0.5f, 0.3f, 1f);
            wood.ForestB = new Color(0.12f, 0.22f, 0.15f, 1f);
            Layer("Woods", Painter.Ridge(id + "woods", wood), -40f, GroundY - 120f, W + 80f, 140f);

            Layer("Pagoda", Painter.Pagoda(k.Haze, 0.12f), 830f, GroundY - 240f, 96f, 245f);

            Layer("Town", Painter.Town(id, 5, new Color(0.9f, 0.86f, 0.76f, 1f), new Color(0.24f, 0.26f, 0.3f, 1f), k.Haze, 0.08f),
                  -20f, GroundY - 66f, W + 40f, 76f);
        }

        // ---- 海 ---- （地面＝砂浜が始まる高さを返す）
        float BuildSea(string id, Look k, System.Random rnd)
        {
            float horizon = GroundY - 50f;
            float beach = GroundY + 34f;

            for (int i = 0; i < 3; i++)
            {
                Painter.RidgeStyle isl = RockStyle(k, 71 + i, 0.9f, 0.3f + i * 0.1f, 0.55f, 2f);
                isl.Cone = 1f;
                isl.Forest = true;
                isl.Rough = 0.5f;
                isl.ForestA = Mix(k.ForestA, k.Haze, 0.25f);
                isl.ForestB = Mix(k.ForestB, k.Haze, 0.25f);
                float iw = 260f + i * 60f;
                float ih = 70f + (2 - i) * 18f;
                float ix = 80f + i * 400f + (float)rnd.NextDouble() * 60f;
                Layer("Island" + i, Painter.Ridge(id + "isle" + i, isl), ix, horizon - ih + 3f, iw, ih);
            }

            Color deep = new Color(0.06f, 0.3f, 0.5f, 1f);
            Color far = Mix(new Color(0.3f, 0.6f, 0.78f, 1f), k.Horizon, 0.3f);
            Layer("Sea", Painter.Sea(id, deep, far, k.Horizon, new Color(1f, 0.97f, 0.88f, 1f), SunX / W),
                  0f, horizon, W, beach - horizon + 6f);

            // 波のきらめき（太陽の下あたりで光ったり消えたりする）
            for (int i = 0; i < 16; i++)
            {
                float sx = SunX + ((float)rnd.NextDouble() - 0.5f) * 260f;
                float sy = horizon + 6f + (float)rnd.NextDouble() * (beach - horizon - 12f);
                float sz = 10f + (sy - horizon) * 0.25f;
                Image sp = UIKit.Img(root, "Sparkle", UIKit.Glow, new Color(1f, 1f, 0.95f, 0f));
                UIKit.Center(sp.rectTransform, sx, sy, sz * 2.4f, sz * 0.6f);
                sparkles.Add(sp);
            }

            // 打ち寄せる波の白い泡
            Image foam = UIKit.Img(root, "Foam", UIKit.Gradient(new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 0.55f)), Color.white);
            UIKit.TL(foam.rectTransform, 0f, beach - 10f, W, 12f);
            return beach;
        }

        // ---- 火山 ----
        void BuildVolcano(string id, Look k)
        {
            Painter.RidgeStyle far = RockStyle(k, 81, 0.5f, 0.5f, 0.85f, 2f);
            far.Rough = 0.5f;
            Layer("FarRange", Painter.Ridge(id + "far", far), -40f, GroundY - 150f, W + 80f, 170f);

            Painter.RidgeStyle vol = RockStyle(k, 83, 0.92f, 0.08f, 0.5f, 2f);
            vol.Cone = 1f;
            vol.Crater = true;
            vol.Lava = true;
            vol.Rough = 0.6f;
            vol.Lit = new Color(0.45f, 0.33f, 0.3f, 1f);
            vol.Shade = new Color(0.17f, 0.11f, 0.12f, 1f);
            float vx = 300f, vy = GroundY - 235f, vw = 680f, vh = 255f;
            Layer("Volcano", Painter.Ridge(id + "volcano", vol), vx, vy, vw, vh);

            float craterX = vx + vw * 0.5f;
            float craterY = vy + vh * (1f - 0.9f);
            lavaGlow = UIKit.Img(root, "LavaGlow", UIKit.Glow, new Color(1f, 0.45f, 0.1f, 0.6f));
            UIKit.Center(lavaGlow.rectTransform, craterX, craterY + 8f, 240f, 120f);

            for (int i = 0; i < 2; i++)
            {
                Image sm = UIKit.Img(root, "Smoke" + i, Painter.Smoke(i), new Color(1f, 1f, 1f, 0.85f));
                UIKit.Feet(sm.rectTransform, craterX, craterY + 6f, 230f, 300f);
                smokes.Add(sm);
            }

            Painter.RidgeStyle near = RockStyle(k, 89, 0.45f, 0.04f, 0.35f, 2f);
            near.Lit = new Color(0.36f, 0.26f, 0.24f, 1f);
            near.Shade = new Color(0.12f, 0.08f, 0.09f, 1f);
            near.Freq = 3.5f;
            Layer("NearRocks", Painter.Ridge(id + "near", near), -40f, GroundY - 80f, W + 80f, 100f);
        }

        // ---- 地面 ----
        void BuildGround(string id, Look k, float top)
        {
            Image ground = Layer("Ground", Painter.Ground(id, k.Ground, k.GroundNear, k.GroundFar, k.GroundAccent, k.Haze),
                                 0f, top, W, H - top);
            // 地平線のかすみ
            Image mist = UIKit.Img(root, "Mist", UIKit.Gradient(UIKit.WithAlpha(k.Haze, 0f), UIKit.WithAlpha(k.Haze, 0.3f)), Color.white);
            UIKit.TL(mist.rectTransform, 0f, top - 30f, W, 32f);
            Image mist2 = UIKit.Img(root, "Mist2", UIKit.Gradient(UIKit.WithAlpha(k.Haze, 0.22f), UIKit.WithAlpha(k.Haze, 0f)), Color.white);
            UIKit.TL(mist2.rectTransform, 0f, top + 2f, W, 30f);

            PlatformTop = Mix(k.GroundNear, Color.white, 0.12f);
        }

        // ------------------------------------------------------------
        // 毎フレーム
        // ------------------------------------------------------------

        public void Tick(float dt)
        {
            time += dt;
            for (int i = 0; i < clouds.Count; i++)
            {
                Vector2 p = clouds[i].anchoredPosition;
                p.x += cloudSpeed[i] * dt;
                if (p.x > W + 250f) p.x = -250f;
                clouds[i].anchoredPosition = p;
            }
            for (int i = 0; i < sparkles.Count; i++)
            {
                float s = Mathf.Sin(time * (2.2f + i % 4 * 0.6f) + i * 1.7f);
                float a = s > 0f ? Mathf.Pow(s, 6f) * 0.85f : 0f;
                sparkles[i].color = new Color(1f, 1f, 0.95f, a);
            }
            for (int i = 0; i < smokes.Count; i++)
            {
                float p = Mathf.Repeat(time * 0.06f + i * 0.5f, 1f);
                RectTransform rt = smokes[i].rectTransform;
                float sc = 0.75f + p * 0.55f;
                rt.localScale = new Vector3(sc, sc, 1f);
                smokes[i].color = new Color(1f, 1f, 1f, Mathf.Sin(p * Mathf.PI) * 0.85f);
            }
            if (lavaGlow != null)
            {
                float k = 0.5f + 0.2f * Mathf.Sin(time * 2.2f) + 0.08f * Mathf.Sin(time * 7.3f);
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
