using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Chihou
{
    /// <summary>
    /// 画面部品（四角・文字・パネルなど）をコードで作る道具箱。
    /// 座標は「ステージ（1280×720）の左上が原点、右が+x、下が+y」で指定する。
    /// </summary>
    public static class UIKit
    {
        public static Font MainFont;

        static Sprite white, circle, glow, ring, triangle;
        static readonly Dictionary<int, Sprite> rounds = new Dictionary<int, Sprite>();
        static readonly Dictionary<string, Sprite> grads = new Dictionary<string, Sprite>();

        /// <summary>プレイのたびに初期状態に戻す（Unityの「ドメインリロードなし」設定の対策）。</summary>
        public static void Reset()
        {
            MainFont = null;
            white = circle = glow = ring = triangle = null;
            rounds.Clear();
            grads.Clear();
        }

        public static void Init()
        {
            if (MainFont == null) MainFont = LoadFont();
        }

        // ------------------------------------------------------------
        // フォント
        // ------------------------------------------------------------

        static Font LoadFont()
        {
            // Resources/Fonts/game.ttf があれば最優先（日本語対応フォントを入れたいとき用）
            Font custom = Resources.Load<Font>("Fonts/game");
            if (custom != null) return custom;

            string[] prefer =
            {
                "Yu Gothic UI", "Meiryo UI", "Meiryo", "Yu Gothic", "BIZ UDPGothic", "MS UI Gothic",
                "MS Gothic", "Hiragino Sans", "Hiragino Kaku Gothic ProN", "Noto Sans CJK JP", "Noto Sans JP"
            };
            string[] installed = Font.GetOSInstalledFontNames();
            for (int i = 0; i < prefer.Length; i++)
            {
                for (int j = 0; j < installed.Length; j++)
                {
                    if (installed[j] == prefer[i]) return Font.CreateDynamicFontFromOSFont(prefer[i], 32);
                }
            }
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        // ------------------------------------------------------------
        // 色
        // ------------------------------------------------------------

        public static Color Rgb(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        }

        public static Color WithAlpha(Color c, float a)
        {
            return new Color(c.r, c.g, c.b, a);
        }

        // ------------------------------------------------------------
        // スプライト（プログラムで作った絵）
        // ------------------------------------------------------------

        static Texture2D NewTex(int w, int h)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            return t;
        }

        public static Sprite White
        {
            get
            {
                if (white == null)
                {
                    Texture2D t = NewTex(4, 4);
                    Color32[] px = new Color32[16];
                    for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
                    t.SetPixels32(px);
                    t.Apply();
                    white = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
                }
                return white;
            }
        }

        /// <summary>角丸の四角（9分割で伸ばして使う）。radius は角の丸さ（ピクセル）。</summary>
        public static Sprite RoundSprite(int radius)
        {
            Sprite s;
            if (rounds.TryGetValue(radius, out s) && s != null) return s;
            int size = radius * 2 + 4;
            Texture2D t = NewTex(size, size);
            Color32[] px = new Color32[size * size];
            float c = size * 0.5f;
            float half = size * 0.5f - radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float ax = Mathf.Max(Mathf.Abs(x + 0.5f - c) - half, 0f);
                    float ay = Mathf.Max(Mathf.Abs(y + 0.5f - c) - half, 0f);
                    float d = Mathf.Sqrt(ax * ax + ay * ay) - radius;
                    float a = Mathf.Clamp01(0.5f - d);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            t.SetPixels32(px);
            t.Apply();
            s = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            rounds[radius] = s;
            return s;
        }

        /// <summary>くっきりした丸。</summary>
        public static Sprite Circle
        {
            get
            {
                if (circle == null) circle = MakeRadial(128, 0);
                return circle;
            }
        }

        /// <summary>ふわっとした光の丸。</summary>
        public static Sprite Glow
        {
            get
            {
                if (glow == null) glow = MakeRadial(128, 1);
                return glow;
            }
        }

        static Sprite MakeRadial(int size, int kind)
        {
            Texture2D t = NewTex(size, size);
            Color32[] px = new Color32[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c;
                    float dy = y + 0.5f - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a;
                    if (kind == 0)
                    {
                        a = Mathf.Clamp01(c - d);
                    }
                    else
                    {
                        float k = Mathf.Clamp01(1f - d / c);
                        a = k * k;
                    }
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>輪っか（衝撃波の演出用）。</summary>
        public static Sprite Ring
        {
            get
            {
                if (ring == null)
                {
                    int size = 128;
                    Texture2D t = NewTex(size, size);
                    Color32[] px = new Color32[size * size];
                    float c = size * 0.5f;
                    float outer = c - 1f;
                    float inner = outer - 7f;
                    for (int y = 0; y < size; y++)
                    {
                        for (int x = 0; x < size; x++)
                        {
                            float dx = x + 0.5f - c;
                            float dy = y + 0.5f - c;
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            float a = Mathf.Clamp01(outer - d + 0.5f) * Mathf.Clamp01(d - inner + 0.5f);
                            px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                        }
                    }
                    t.SetPixels32(px);
                    t.Apply();
                    ring = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
                }
                return ring;
            }
        }

        /// <summary>上がとがった三角形（山・ツノ用）。</summary>
        public static Sprite Triangle
        {
            get
            {
                if (triangle == null)
                {
                    int size = 128;
                    Texture2D t = NewTex(size, size);
                    Color32[] px = new Color32[size * size];
                    float c = size * 0.5f;
                    for (int y = 0; y < size; y++)
                    {
                        float ty = (y + 0.5f) / size;          // 下が0、上が1
                        float halfW = (1f - ty) * c;
                        for (int x = 0; x < size; x++)
                        {
                            float a = Mathf.Clamp01(halfW - Mathf.Abs(x + 0.5f - c) + 0.5f);
                            px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                        }
                    }
                    t.SetPixels32(px);
                    t.Apply();
                    triangle = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
                }
                return triangle;
            }
        }

        /// <summary>上から下へ色が変わる背景用の絵。</summary>
        public static Sprite Gradient(Color top, Color bottom)
        {
            string key = ColorUtility.ToHtmlStringRGB(top) + ColorUtility.ToHtmlStringRGB(bottom);
            Sprite s;
            if (grads.TryGetValue(key, out s) && s != null) return s;
            int h = 128;
            Texture2D t = NewTex(2, h);
            Color32[] px = new Color32[2 * h];
            for (int y = 0; y < h; y++)
            {
                Color c = Color.Lerp(bottom, top, y / (float)(h - 1));
                Color32 c32 = c;
                px[y * 2] = c32;
                px[y * 2 + 1] = c32;
            }
            t.SetPixels32(px);
            t.Apply();
            s = Sprite.Create(t, new Rect(0, 0, 2, h), new Vector2(0.5f, 0.5f), 100f);
            grads[key] = s;
            return s;
        }

        // ------------------------------------------------------------
        // 配置
        // ------------------------------------------------------------

        public static RectTransform Obj(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>左上の角を (x, y) に置く。</summary>
        public static RectTransform TL(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>中心を (cx, cy) に置く。</summary>
        public static RectTransform Center(RectTransform rt, float cx, float cy, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(cx, -cy);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>足元の中心を (cx, feetY) に置く（キャラクター用）。</summary>
        public static RectTransform Feet(RectTransform rt, float cx, float feetY, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(cx, -feetY);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        // ------------------------------------------------------------
        // 部品
        // ------------------------------------------------------------

        public static Image Img(Transform parent, string name, Sprite sprite, Color color)
        {
            RectTransform rt = Obj(parent, name);
            Image im = rt.gameObject.AddComponent<Image>();
            im.sprite = sprite;
            im.color = color;
            im.raycastTarget = false;
            return im;
        }

        /// <summary>色つきの四角。</summary>
        public static Image Box(Transform parent, string name, Color color)
        {
            return Img(parent, name, White, color);
        }

        /// <summary>角丸の四角。</summary>
        public static Image RoundBox(Transform parent, string name, Color color, int radius)
        {
            Image im = Img(parent, name, RoundSprite(radius), color);
            im.type = Image.Type.Sliced;
            return im;
        }

        public static Text Txt(Transform parent, string name, string s, int size, Color color,
                               TextAnchor anchor, bool bold, bool shadow)
        {
            RectTransform rt = Obj(parent, name);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = MainFont;
            t.text = s;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = false;
            t.raycastTarget = false;
            t.lineSpacing = 1.15f;
            if (shadow)
            {
                Shadow sh = rt.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
                sh.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }

        /// <summary>文字を左上基準で置く（幅・高さの枠の中に表示）。</summary>
        public static Text TxtAt(Transform parent, string name, string s, int size, Color color,
                                 TextAnchor anchor, bool bold, float x, float y, float w, float h)
        {
            Text t = Txt(parent, name, s, size, color, anchor, bold, true);
            TL(t.rectTransform, x, y, w, h);
            return t;
        }

        /// <summary>文字を左上基準で置く（影なし。明るい背景の上で使う）。</summary>
        public static Text TxtPlain(Transform parent, string name, string s, int size, Color color,
                                    TextAnchor anchor, bool bold, float x, float y, float w, float h)
        {
            Text t = Txt(parent, name, s, size, color, anchor, bold, false);
            TL(t.rectTransform, x, y, w, h);
            return t;
        }

        /// <summary>明るい情報ボックス（敵・味方の名前とHPを出す部分）。</summary>
        public static RectTransform InfoBox(Transform parent, string name, float x, float y, float w, float h)
        {
            RectTransform root = TL(Obj(parent, name), x, y, w, h);
            Image border = RoundBox(root, "Border", new Color(0.2f, 0.24f, 0.31f, 1f), 16);
            Stretch(border.rectTransform);
            Image fill = RoundBox(root, "Fill", new Color(0.97f, 0.95f, 0.86f, 1f), 12);
            Stretch(fill.rectTransform);
            fill.rectTransform.offsetMin = new Vector2(4f, 4f);
            fill.rectTransform.offsetMax = new Vector2(-4f, -4f);
            return root;
        }

        /// <summary>枠つきのパネル（暗い背景＋白い縁）。中身は返した RectTransform の子にする。</summary>
        public static RectTransform Panel(Transform parent, string name, float x, float y, float w, float h)
        {
            RectTransform root = TL(Obj(parent, name), x, y, w, h);
            Image border = RoundBox(root, "Border", new Color(0.86f, 0.89f, 0.94f, 1f), 16);
            Stretch(border.rectTransform);
            Image fill = RoundBox(root, "Fill", new Color(0.13f, 0.23f, 0.33f, 0.96f), 13);
            Stretch(fill.rectTransform);
            fill.rectTransform.offsetMin = new Vector2(3f, 3f);
            fill.rectTransform.offsetMax = new Vector2(-3f, -3f);
            return root;
        }
    }

    /// <summary>HPバー。Set(0〜1) で長さと色が変わる。</summary>
    public sealed class Bar
    {
        readonly Image fill;
        readonly float w;
        readonly float h;
        bool useFixed;
        Color fixedColor;

        public Bar(Transform parent, string name, float x, float y, float width, float height)
        {
            w = width;
            h = height;
            RectTransform root = UIKit.TL(UIKit.Obj(parent, name), x, y, width, height);
            int rad = Mathf.Max(3, (int)(height * 0.5f));
            Image bg = UIKit.RoundBox(root, "Bg", new Color(0.3f, 0.32f, 0.4f, 1f), rad);
            UIKit.Stretch(bg.rectTransform);
            fill = UIKit.RoundBox(root, "Fill", Color.green, rad);
            UIKit.TL(fill.rectTransform, 0f, 0f, width, height);
            Set(1f);
        }

        /// <summary>HPの残りで色を変えずに、いつも同じ色にする（経験値バー用）。</summary>
        public void SetFixedColor(Color c)
        {
            useFixed = true;
            fixedColor = c;
            fill.color = c;
        }

        public void Set(float frac)
        {
            frac = Mathf.Clamp01(frac);
            fill.enabled = frac > 0.001f;
            fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(h, w * frac), h);
            Color c;
            if (frac > 0.5f) c = new Color(0.30f, 0.69f, 0.43f, 1f);
            else if (frac > 0.25f) c = new Color(0.88f, 0.69f, 0.19f, 1f);
            else c = new Color(0.85f, 0.29f, 0.29f, 1f);
            fill.color = useFixed ? fixedColor : c;
        }
    }
}
