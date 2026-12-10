using UnityEngine;

namespace Chihou
{
    /// <summary>
    /// ドット絵の見た目にするための道具。
    /// ・バトルの世界（背景・足場・キャラ・演出）は、画面の 1/Scale の大きさで描いてから拡大する（GameManager）。
    /// ・キャラの絵は、その粗さに合わせて小さく縮め、色数をしぼり、まわりに1ドットのふちを付ける（Character）。
    /// </summary>
    public static class PixelArt
    {
        /// <summary>1ドットが画面（1280×720）の何ピクセルぶんか。</summary>
        public const int Scale = 4;

        /// <summary>色の段階数（1チャンネルあたり）。少ないほどドット絵らしくなる。</summary>
        const int Levels = 8;

        /// <summary>
        /// キャラの絵をドット絵にする。size は出来上がりの横幅（ドット数）。
        /// 元の画像は読み取り不可（インポート設定のまま）でもよい。
        /// </summary>
        public static Sprite Character(Sprite src, int size)
        {
            if (src == null) return null;
            Texture tex = src.texture;
            int w = tex.width, h = tex.height;

            // 半分ずつ縮めていく（いきなり小さくすると、線が途切れてガタガタになる）
            RenderTexture prevActive = RenderTexture.active;
            Texture cur = tex;
            RenderTexture tmp = null;
            while (w / 2 >= size * 2)
            {
                w /= 2;
                h /= 2;
                RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
                rt.filterMode = FilterMode.Bilinear;
                Graphics.Blit(cur, rt);
                if (tmp != null) RenderTexture.ReleaseTemporary(tmp);
                tmp = rt;
                cur = rt;
            }
            int tw = size;
            int th = Mathf.Max(1, Mathf.RoundToInt(size * (float)h / w));
            RenderTexture fin = RenderTexture.GetTemporary(tw, th, 0, RenderTextureFormat.ARGB32);
            fin.filterMode = FilterMode.Bilinear;
            Graphics.Blit(cur, fin);
            if (tmp != null) RenderTexture.ReleaseTemporary(tmp);

            Texture2D read = new Texture2D(tw, th, TextureFormat.RGBA32, false);
            RenderTexture.active = fin;
            read.ReadPixels(new Rect(0, 0, tw, th), 0, 0, false);
            read.Apply(false);
            RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(fin);
            Color32[] src32 = read.GetPixels32();
            Object.Destroy(read);

            // ふち用に上下左右1ドットずつ広げる
            int ow = tw + 2, oh = th + 2;
            Color32[] px = new Color32[ow * oh];
            bool[] solid = new bool[ow * oh];
            for (int y = 0; y < th; y++)
            {
                for (int x = 0; x < tw; x++)
                {
                    Color32 c = src32[y * tw + x];
                    if (c.a < 115) continue;                       // 半透明はなくす（ふちをくっきり）
                    float a = c.a / 255f;
                    // 縮めたときに混ざった「透明部分の黒」を取り除いてから色数をしぼる
                    float r = Mathf.Clamp01(c.r / 255f / a);
                    float g = Mathf.Clamp01(c.g / 255f / a);
                    float b = Mathf.Clamp01(c.b / 255f / a);
                    int i = (y + 1) * ow + x + 1;
                    px[i] = new Color32(Q(r), Q(g), Q(b), 255);
                    solid[i] = true;
                }
            }

            // まわりに暗いふちを付ける（となりのドットの色を暗くしたもの）
            Color32[] outPx = (Color32[])px.Clone();
            for (int y = 0; y < oh; y++)
            {
                for (int x = 0; x < ow; x++)
                {
                    int i = y * ow + x;
                    if (solid[i]) continue;
                    int n = -1;
                    if (x > 0 && solid[i - 1]) n = i - 1;
                    else if (x < ow - 1 && solid[i + 1]) n = i + 1;
                    else if (y > 0 && solid[i - ow]) n = i - ow;
                    else if (y < oh - 1 && solid[i + ow]) n = i + ow;
                    if (n < 0) continue;
                    Color32 nc = px[n];
                    outPx[i] = new Color32((byte)(nc.r * 0.22f + 8), (byte)(nc.g * 0.2f + 6), (byte)(nc.b * 0.25f + 12), 255);
                }
            }

            Texture2D t = new Texture2D(ow, oh, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Point;
            t.SetPixels32(outPx);
            t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, ow, oh), new Vector2(0.5f, 1f / oh), 100f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>色を Levels 段階にまとめる。</summary>
        static byte Q(float v)
        {
            float q = Mathf.Round(v * (Levels - 1)) / (Levels - 1);
            return (byte)Mathf.RoundToInt(q * 255f);
        }
    }
}
