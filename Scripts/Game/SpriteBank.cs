using System.Collections.Generic;
using UnityEngine;

namespace Chihou
{
    /// <summary>
    /// モンスターと主人公の絵を探して返す。
    /// Assets/Resources/Monsters/ に画像（PNG）があればそれを使い、なければ仮の絵を作る。
    /// </summary>
    public static class SpriteBank
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        // ドット絵にしたときの横幅（ドット数）。画面での大きさ ÷ PixelArt.Scale にすると、背景とドットの粗さがそろう。
        const int HeroDots = 330 / PixelArt.Scale;
        const int MonsterDots = 320 / PixelArt.Scale;

        public static void Reset() { cache.Clear(); }

        /// <summary>モンスターの絵。画像がなければ仮の絵。</summary>
        public static Sprite ForMonster(Monster m)
        {
            string key = "m:" + m.Name;
            Sprite s;
            if (cache.TryGetValue(key, out s) && s != null) return s;
            s = null;
            string[] candidates = m.ImageCandidates;
            for (int i = 0; i < candidates.Length && s == null; i++)
            {
                s = LoadSprite("Monsters/" + candidates[i]);
            }
            if (s == null) s = PlaceholderArt.MakeMonster(m);
            s = PixelArt.Character(s, MonsterDots);
            cache[key] = s;
            return s;
        }

        /// <summary>
        /// バトル画面の主人公（うしろ姿）。Resources/Characters/hero_back.png があればそれ、
        /// なければ hero.png、どちらもなければ仮の絵。
        /// </summary>
        public static Sprite HeroBack()
        {
            string key = "heroback";
            Sprite s;
            if (cache.TryGetValue(key, out s) && s != null) return s;
            s = LoadSprite("Characters/hero_back");
            if (s == null) s = LoadSprite("Characters/hero");
            if (s == null) s = PlaceholderArt.MakeHeroBack();
            s = PixelArt.Character(s, HeroDots);
            cache[key] = s;
            return s;
        }

        /// <summary>主人公の絵（Resources/Characters/hero.png）。なければ仮の絵。</summary>
        public static Sprite Hero()
        {
            string key = "hero";
            Sprite s;
            if (cache.TryGetValue(key, out s) && s != null) return s;
            s = LoadSprite("Characters/hero");
            if (s == null) s = PlaceholderArt.MakeHero();
            s = PixelArt.Character(s, HeroDots);
            cache[key] = s;
            return s;
        }

        /// <summary>Resources から絵を読む。画像のインポート設定が Sprite でも Texture でも読めるようにしている。</summary>
        public static Sprite LoadSprite(string path)
        {
            Sprite s = Resources.Load<Sprite>(path);
            if (s != null) return s;
            Texture2D t = Resources.Load<Texture2D>(path);
            if (t != null)
            {
                return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0f), 100f, 0, SpriteMeshType.FullRect);
            }
            return null;
        }
    }

    /// <summary>画像がないときに使う仮の絵を、図形でプログラムから描く。</summary>
    public static class PlaceholderArt
    {
        const int Size = 256;

        delegate float Sdf(float x, float y);

        sealed class Layer
        {
            public Sdf F;
            public Color Fill;
            public bool Outline;
        }

        static readonly Color Gold = new Color(0.91f, 0.73f, 0.14f, 1f);
        static readonly Color Ink = new Color(0.12f, 0.1f, 0.15f, 1f);
        static readonly Color White = new Color(1f, 1f, 1f, 1f);

        // ---- 形（符号付き距離：中は負、外は正） ----

        static float Ell(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx;
            float dy = (y - cy) / ry;
            return (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * Mathf.Min(rx, ry);
        }

        static float RotEll(float x, float y, float cx, float cy, float rx, float ry, float ang)
        {
            float ca = Mathf.Cos(ang);
            float sa = Mathf.Sin(ang);
            float dx = x - cx;
            float dy = y - cy;
            float px = dx * ca + dy * sa;
            float py = -dx * sa + dy * ca;
            return Ell(px + cx, py + cy, cx, cy, rx, ry);
        }

        static float Box(float x, float y, float cx, float cy, float hx, float hy, float r)
        {
            float qx = Mathf.Abs(x - cx) - (hx - r);
            float qy = Mathf.Abs(y - cy) - (hy - r);
            float ox = Mathf.Max(qx, 0f);
            float oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        // ---- 重ね合わせ ----

        static Layer L(Sdf f, Color fill, bool outline)
        {
            Layer l = new Layer();
            l.F = f;
            l.Fill = fill;
            l.Outline = outline;
            return l;
        }

        static Color Over(Color dst, Color src, float a)
        {
            a = Mathf.Clamp01(a * src.a);
            float oa = a + dst.a * (1f - a);
            if (oa <= 0.0001f) return new Color(0f, 0f, 0f, 0f);
            float r = (src.r * a + dst.r * dst.a * (1f - a)) / oa;
            float g = (src.g * a + dst.g * dst.a * (1f - a)) / oa;
            float b = (src.b * a + dst.b * dst.a * (1f - a)) / oa;
            return new Color(r, g, b, oa);
        }

        static Sprite Render(List<Layer> layers)
        {
            return Render(layers, Size);
        }

        /// <summary>形は256×256の座標で書き、resolution の大きさの画像として描く。</summary>
        static Sprite Render(List<Layer> layers, int resolution)
        {
            int res = resolution;
            float k = Size / (float)res;
            Texture2D t = new Texture2D(res, res, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            Color32[] px = new Color32[res * res];
            for (int ty = 0; ty < res; ty++)
            {
                float y = Size - (ty + 0.5f) * k;    // 上が0の座標にする
                for (int tx = 0; tx < res; tx++)
                {
                    float x = (tx + 0.5f) * k;
                    Color acc = new Color(0f, 0f, 0f, 0f);
                    for (int i = 0; i < layers.Count; i++)
                    {
                        Layer l = layers[i];
                        float d = l.F(x, y);
                        if (l.Outline && d < 4.5f)
                        {
                            Color edge = new Color(l.Fill.r * 0.45f, l.Fill.g * 0.45f, l.Fill.b * 0.45f, 1f);
                            acc = Over(acc, edge, Mathf.Clamp01(4.5f - d));
                        }
                        if (d < 0.5f)
                        {
                            Color fill = l.Outline ? Lit(l, x, y, d) : l.Fill;
                            acc = Over(acc, fill, Mathf.Clamp01(0.5f - d));
                        }
                    }
                    px[ty * res + tx] = acc;
                }
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, res, res), new Vector2(0.5f, 0f), 100f);
        }

        /// <summary>
        /// 形にふくらみがあるとみなして陰影をつける。光は右上（背景の太陽の方向）から当て、
        /// 反対側のふちに弱い照り返し、明るい面に小さなツヤを入れる。
        /// </summary>
        static Color Lit(Layer l, float x, float y, float d)
        {
            float gx = l.F(x + 1f, y) - l.F(x - 1f, y);
            float gy = l.F(x, y + 1f) - l.F(x, y - 1f);
            float gl = Mathf.Sqrt(gx * gx + gy * gy) + 0.0001f;
            gx /= gl;
            gy /= gl;
            float t = Mathf.Clamp01(-d / 22f);
            float bulge = Mathf.Sqrt(1f - (1f - t) * (1f - t));
            float nx = gx * (1f - bulge);
            float ny = gy * (1f - bulge);
            float nz = bulge;
            float nl = Mathf.Sqrt(nx * nx + ny * ny + nz * nz) + 0.0001f;
            nx /= nl;
            ny /= nl;
            nz /= nl;
            const float lx = 0.45f, ly = -0.55f, lz = 0.7f;    // 右上手前からの光（y は下向きが+）
            float diff = Mathf.Max(0f, nx * lx + ny * ly + nz * lz);
            float rim = Mathf.Pow(1f - nz, 3f) * Mathf.Max(0f, -nx * 0.8f + ny * 0.2f);
            float spec = Mathf.Pow(diff, 28f) * 0.3f;
            float k = 0.5f + 0.62f * diff;
            Color f = l.Fill;
            return new Color(
                Mathf.Clamp01(f.r * k + rim * 0.3f + spec),
                Mathf.Clamp01(f.g * k + rim * 0.32f + spec),
                Mathf.Clamp01(f.b * k + rim * 0.4f + spec),
                f.a);
        }

        static Color Shade(Color c, float k)
        {
            return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), 1f);
        }

        static void Eyes(List<Layer> ls, float lx, float rx, float y, float r)
        {
            ls.Add(L((x, yy) => Ell(x, yy, lx, y, r, r * 1.1f), White, false));
            ls.Add(L((x, yy) => Ell(x, yy, rx, y, r, r * 1.1f), White, false));
            ls.Add(L((x, yy) => Ell(x, yy, lx + 3f, y + 3f, r * 0.5f, r * 0.58f), Ink, false));
            ls.Add(L((x, yy) => Ell(x, yy, rx + 3f, y + 3f, r * 0.5f, r * 0.58f), Ink, false));
        }

        // ------------------------------------------------------------
        // モンスター
        // ------------------------------------------------------------

        public static Sprite MakeMonster(Monster m)
        {
            Color body = UIKit.Rgb(m.ColorRgb);
            Color light = Color.Lerp(body, White, 0.45f);
            light.a = 0.6f;
            List<Layer> ls = new List<Layer>();

            // ボスは金色のツノ（体より後ろに描く）
            if (m.IsBoss)
            {
                float hy = 90f, hx = 88f, ang = 0.5f, ry = 34f;
                switch (m.Shape)
                {
                    case 1: hy = 34f; hx = 82f; ry = 32f; break;
                    case 2: hy = 32f; hx = 100f; ry = 30f; break;
                    case 3: hy = 58f; hx = 78f; ry = 32f; break;
                }
                float lx = hx;
                float rx2 = 256f - hx;
                float hyy = hy;
                float rry = ry;
                float aa = ang;
                ls.Add(L((x, y) => RotEll(x, y, lx, hyy, 10f, rry, -aa), Gold, true));
                ls.Add(L((x, y) => RotEll(x, y, rx2, hyy, 10f, rry, aa), Gold, true));
            }

            switch (m.Shape)
            {
                case 0: // スライム
                    ls.Add(L((x, y) => Mathf.Max(Ell(x, y, 128f, 175f, 112f, 80f), y - 236f), body, true));
                    ls.Add(L((x, y) => Ell(x, y, 88f, 125f, 22f, 12f), light, false));
                    Eyes(ls, 95f, 161f, 160f, 16f);
                    ls.Add(L((x, y) => Ell(x, y, 128f, 196f, 18f, 7f), new Color(0.35f, 0.14f, 0.14f, 1f), false));
                    break;
                case 1: // おばけ
                    ls.Add(L((x, y) =>
                    {
                        float head = Ell(x, y, 128f, 100f, 82f, 78f);
                        float torso = Box(x, y, 128f, 160f, 82f, 70f, 6f);
                        float u = Mathf.Min(head, torso);
                        float wave = y - (232f + 9f * Mathf.Sin(x * 0.09f));
                        return Mathf.Max(u, wave);
                    }, body, true));
                    ls.Add(L((x, y) => Ell(x, y, 92f, 70f, 22f, 12f), light, false));
                    Eyes(ls, 98f, 158f, 112f, 16f);
                    ls.Add(L((x, y) => Ell(x, y, 128f, 160f, 14f, 11f), new Color(0.35f, 0.14f, 0.14f, 1f), false));
                    break;
                case 2: // ゴーレム
                    ls.Add(L((x, y) => Box(x, y, 36f, 170f, 26f, 46f, 12f), Shade(body, 0.9f), true));
                    ls.Add(L((x, y) => Box(x, y, 220f, 170f, 26f, 46f, 12f), Shade(body, 0.9f), true));
                    ls.Add(L((x, y) => Box(x, y, 128f, 172f, 80f, 58f, 14f), body, true));
                    ls.Add(L((x, y) => Box(x, y, 128f, 88f, 56f, 42f, 12f), body, true));
                    ls.Add(L((x, y) => Ell(x, y, 128f, 172f, 14f, 14f), light, false));
                    ls.Add(L((x, y) => Ell(x, y, 106f, 90f, 11f, 8f), new Color(1f, 0.75f, 0.2f, 1f), false));
                    ls.Add(L((x, y) => Ell(x, y, 150f, 90f, 11f, 8f), new Color(1f, 0.75f, 0.2f, 1f), false));
                    break;
                default: // けもの
                    ls.Add(L((x, y) => RotEll(x, y, 62f, 92f, 22f, 42f, -0.4f), Shade(body, 0.85f), true));
                    ls.Add(L((x, y) => RotEll(x, y, 194f, 92f, 22f, 42f, 0.4f), Shade(body, 0.85f), true));
                    ls.Add(L((x, y) => Box(x, y, 78f, 232f, 18f, 16f, 6f), Shade(body, 0.85f), true));
                    ls.Add(L((x, y) => Box(x, y, 178f, 232f, 18f, 16f, 6f), Shade(body, 0.85f), true));
                    ls.Add(L((x, y) => Ell(x, y, 128f, 168f, 108f, 68f), body, true));
                    ls.Add(L((x, y) => Ell(x, y, 128f, 192f, 52f, 34f), light, false));
                    Eyes(ls, 92f, 164f, 150f, 15f);
                    ls.Add(L((x, y) => RotEll(x, y, 92f, 128f, 18f, 4f, 0.4f), Ink, false));
                    ls.Add(L((x, y) => RotEll(x, y, 164f, 128f, 18f, 4f, -0.4f), Ink, false));
                    ls.Add(L((x, y) => Ell(x, y, 128f, 176f, 14f, 9f), new Color(0.3f, 0.12f, 0.12f, 1f), false));
                    break;
            }
            return Render(ls);
        }

        // ------------------------------------------------------------
        // 主人公（うしろ姿。バトル画面用）
        // ------------------------------------------------------------

        public static Sprite MakeHeroBack()
        {
            Color skin = new Color(0.95f, 0.8f, 0.64f, 1f);
            Color blue = new Color(0.24f, 0.44f, 0.69f, 1f);
            Color navy = new Color(0.23f, 0.25f, 0.36f, 1f);
            Color red = new Color(0.72f, 0.12f, 0.26f, 1f);
            Color darkRed = new Color(0.5f, 0.08f, 0.18f, 1f);
            Color hair = new Color(0.23f, 0.16f, 0.12f, 1f);
            Color steel = new Color(0.84f, 0.87f, 0.91f, 1f);
            List<Layer> ls = new List<Layer>();
            ls.Add(L((x, y) => Box(x, y, 108f, 226f, 15f, 28f, 5f), navy, true));              // あし
            ls.Add(L((x, y) => Box(x, y, 148f, 226f, 15f, 28f, 5f), navy, true));
            ls.Add(L((x, y) => Ell(x, y, 66f, 138f, 17f, 34f), blue, true));                   // うで
            ls.Add(L((x, y) => Ell(x, y, 190f, 138f, 17f, 34f), blue, true));
            ls.Add(L((x, y) => Ell(x, y, 66f, 170f, 11f, 11f), skin, true));
            ls.Add(L((x, y) => Ell(x, y, 190f, 170f, 11f, 11f), skin, true));
            ls.Add(L((x, y) => Box(x, y, 128f, 160f, 54f, 74f, 20f), red, true));              // マント
            ls.Add(L((x, y) => Box(x, y, 128f, 168f, 5f, 60f, 2f), darkRed, false));
            ls.Add(L((x, y) => RotEll(x, y, 128f, 156f, 6f, 70f, 0.75f), steel, true));        // せなかの剣
            ls.Add(L((x, y) => Ell(x, y, 80f, 98f, 8f, 8f), new Color(0.9f, 0.73f, 0.14f, 1f), true));
            ls.Add(L((x, y) => Box(x, y, 128f, 104f, 40f, 12f, 6f), darkRed, true));           // えり
            ls.Add(L((x, y) => Ell(x, y, 128f, 98f, 14f, 10f), skin, true));                   // くび
            ls.Add(L((x, y) => Ell(x, y, 90f, 68f, 7f, 10f), skin, true));                     // みみ
            ls.Add(L((x, y) => Ell(x, y, 166f, 68f, 7f, 10f), skin, true));
            ls.Add(L((x, y) => Ell(x, y, 128f, 64f, 40f, 40f), hair, true));                   // あたま
            ls.Add(L((x, y) => Box(x, y, 128f, 74f, 38f, 5f, 2f), red, false));                // はちまき
            ls.Add(L((x, y) => Ell(x, y, 112f, 46f, 16f, 8f), new Color(0.4f, 0.3f, 0.24f, 0.9f), false));
            return Render(ls, 384);
        }

        // ------------------------------------------------------------
        // 主人公
        // ------------------------------------------------------------

        public static Sprite MakeHero()
        {
            Color skin = new Color(0.95f, 0.8f, 0.64f, 1f);
            Color blue = new Color(0.24f, 0.44f, 0.69f, 1f);
            Color navy = new Color(0.23f, 0.25f, 0.36f, 1f);
            Color red = new Color(0.72f, 0.12f, 0.26f, 1f);
            Color hair = new Color(0.23f, 0.16f, 0.12f, 1f);
            Color steel = new Color(0.84f, 0.87f, 0.91f, 1f);
            List<Layer> ls = new List<Layer>();
            ls.Add(L((x, y) => RotEll(x, y, 100f, 150f, 34f, 74f, 0.25f), red, true));          // マント
            ls.Add(L((x, y) => Box(x, y, 106f, 214f, 15f, 34f, 5f), navy, true));               // あし
            ls.Add(L((x, y) => Box(x, y, 150f, 214f, 15f, 34f, 5f), navy, true));
            ls.Add(L((x, y) => Box(x, y, 128f, 146f, 48f, 48f, 12f), blue, true));              // からだ
            ls.Add(L((x, y) => Box(x, y, 128f, 176f, 48f, 7f, 2f), new Color(0.48f, 0.33f, 0.16f, 1f), false));
            ls.Add(L((x, y) => RotEll(x, y, 212f, 110f, 7f, 64f, 0.55f), steel, true));         // 剣
            ls.Add(L((x, y) => Ell(x, y, 190f, 150f, 12f, 12f), skin, true));                   // 手
            ls.Add(L((x, y) => Ell(x, y, 128f, 70f, 40f, 38f), skin, true));                    // 頭
            ls.Add(L((x, y) => Mathf.Max(Ell(x, y, 128f, 62f, 44f, 38f), y - 64f), hair, true)); // 髪
            ls.Add(L((x, y) => Ell(x, y, 114f, 82f, 5f, 7f), Ink, false));                      // 目
            ls.Add(L((x, y) => Ell(x, y, 142f, 82f, 5f, 7f), Ink, false));
            return Render(ls);
        }
    }
}
