using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Chihou
{
    /// <summary>
    /// 戦闘の演出（ダメージ数字・火花・衝撃波・斬撃・炎や氷のブレス・玉・渦・画面ゆれ・フラッシュ）。
    /// 座標はステージ座標（左上が原点、下が+y）。
    /// </summary>
    public sealed class Effects : MonoBehaviour
    {
        RectTransform layer;      // 演出を置く層
        RectTransform shakeTarget;
        Image flash;
        int shakeToken;

        public void Setup(RectTransform effectLayer, RectTransform shake, Image flashImage)
        {
            layer = effectLayer;
            shakeTarget = shake;
            flash = flashImage;
        }

        // ------------------------------------------------------------
        // 画面ゆれ・フラッシュ
        // ------------------------------------------------------------

        public void Shake(float amplitude, float duration)
        {
            if (shakeTarget == null) return;
            shakeToken++;
            StartCoroutine(ShakeRoutine(amplitude, duration, shakeToken));
        }

        IEnumerator ShakeRoutine(float amp, float dur, int token)
        {
            float t = 0f;
            while (t < dur)
            {
                if (token != shakeToken) yield break;
                t += Time.unscaledDeltaTime;
                float k = 1f - Mathf.Clamp01(t / dur);
                shakeTarget.anchoredPosition = new Vector2(
                    Random.Range(-1f, 1f) * amp * k,
                    Random.Range(-1f, 1f) * amp * k);
                yield return null;
            }
            if (token == shakeToken) shakeTarget.anchoredPosition = Vector2.zero;
        }

        public void Flash(Color c, float alpha, float duration)
        {
            if (flash == null) return;
            StartCoroutine(FlashRoutine(c, alpha, duration));
        }

        IEnumerator FlashRoutine(Color c, float alpha, float dur)
        {
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float k = 1f - Mathf.Clamp01(t / dur);
                flash.color = new Color(c.r, c.g, c.b, alpha * k);
                yield return null;
            }
            flash.color = new Color(c.r, c.g, c.b, 0f);
        }

        // ------------------------------------------------------------
        // 数字・文字
        // ------------------------------------------------------------

        public void Pop(string text, float x, float y, Color color, int size)
        {
            StartCoroutine(PopRoutine(text, x, y, color, size));
        }

        IEnumerator PopRoutine(string text, float x, float y, Color color, int size)
        {
            Text t = UIKit.Txt(layer, "Pop", text, size, color, TextAnchor.MiddleCenter, true, true);
            UIKit.Center(t.rectTransform, x, y, 420f, size * 1.6f);
            Outline ol = t.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0f, 0f, 0.8f);
            ol.effectDistance = new Vector2(2f, -2f);
            float dur = 1.0f;
            float time = 0f;
            while (time < dur)
            {
                time += Time.unscaledDeltaTime;
                float k = time / dur;
                float rise = 70f * (1f - (1f - k) * (1f - k));
                float pop = k < 0.15f ? Mathf.Lerp(0.4f, 1.35f, k / 0.15f)
                          : k < 0.3f ? Mathf.Lerp(1.35f, 1f, (k - 0.15f) / 0.15f) : 1f;
                t.rectTransform.anchoredPosition = new Vector2(x, -(y - rise));
                t.rectTransform.localScale = new Vector3(pop, pop, 1f);
                float a = k < 0.65f ? 1f : 1f - (k - 0.65f) / 0.35f;
                t.color = UIKit.WithAlpha(color, a);
                ol.effectColor = new Color(0f, 0f, 0f, 0.8f * a);
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
        }

        // ------------------------------------------------------------
        // 火花・衝撃波・斬撃
        // ------------------------------------------------------------

        public void Burst(float x, float y, Color color, int count, float power)
        {
            for (int i = 0; i < count; i++)
            {
                StartCoroutine(SparkRoutine(x, y, color, power));
            }
        }

        IEnumerator SparkRoutine(float x, float y, Color color, float power)
        {
            Image im = UIKit.Img(layer, "Spark", UIKit.Glow, color);
            float size = Random.Range(14f, 34f);
            UIKit.Center(im.rectTransform, x, y, size, size);
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float sp = Random.Range(0.4f, 1f) * power;
            Vector2 v = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * sp;
            float dur = Random.Range(0.35f, 0.7f);
            float t = 0f;
            float px = x;
            float py = y;
            while (t < dur)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt;
                v.y += 600f * dt;                 // 下へ落ちる（+yが下）
                v *= (1f - 2.2f * dt);
                px += v.x * dt;
                py += v.y * dt;
                float k = t / dur;
                im.rectTransform.anchoredPosition = new Vector2(px, -py);
                im.rectTransform.localScale = Vector3.one * (1f - k * 0.7f);
                im.color = UIKit.WithAlpha(color, 1f - k);
                yield return null;
            }
            if (im != null) Destroy(im.gameObject);
        }

        public void Ring(float x, float y, Color color, float endSize, float duration)
        {
            StartCoroutine(RingRoutine(x, y, color, endSize, duration));
        }

        IEnumerator RingRoutine(float x, float y, Color color, float endSize, float dur)
        {
            Image im = UIKit.Img(layer, "Ring", UIKit.Ring, color);
            UIKit.Center(im.rectTransform, x, y, 40f, 40f);
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / dur);
                float e = 1f - (1f - k) * (1f - k);
                float s = Mathf.Lerp(40f, endSize, e);
                im.rectTransform.sizeDelta = new Vector2(s, s);
                im.color = UIKit.WithAlpha(color, 1f - k);
                yield return null;
            }
            if (im != null) Destroy(im.gameObject);
        }

        /// <summary>斜めの斬撃のライン。</summary>
        public void Slash(float x, float y, Color color, float length)
        {
            Slash(x, y, color, length, -35f);
        }

        public void Slash(float x, float y, Color color, float length, float angle)
        {
            StartCoroutine(SlashRoutine(x, y, color, length, angle));
        }

        IEnumerator SlashRoutine(float x, float y, Color color, float length, float angle)
        {
            Image im = UIKit.Img(layer, "Slash", UIKit.White, color);
            UIKit.Center(im.rectTransform, x, y, 4f, 8f);
            im.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            float dur = 0.28f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / dur);
                float lenK = Mathf.Clamp01(k / 0.4f);
                float thick = Mathf.Lerp(16f, 2f, k);
                im.rectTransform.sizeDelta = new Vector2(thick, length * lenK);
                im.color = UIKit.WithAlpha(color, 1f - Mathf.Clamp01((k - 0.4f) / 0.6f));
                yield return null;
            }
            if (im != null) Destroy(im.gameObject);
        }

        /// <summary>3本のひっかき傷。</summary>
        public void Claws(float x, float y, Color color, float length)
        {
            StartCoroutine(ClawsRoutine(x, y, color, length));
        }

        IEnumerator ClawsRoutine(float x, float y, Color color, float length)
        {
            for (int i = 0; i < 3; i++)
            {
                Slash(x + (i - 1) * 46f, y - (i - 1) * 8f, color, length, -62f);
                yield return new WaitForSecondsRealtime(0.07f);
            }
        }

        /// <summary>光の柱（回復・強化・レベルアップ用）。上へ昇る光の粒。</summary>
        public void Rise(float x, float y, Color color, int count)
        {
            for (int i = 0; i < count; i++)
            {
                StartCoroutine(RiseRoutine(x + Random.Range(-60f, 60f), y + Random.Range(-10f, 40f), color, Random.Range(0f, 0.35f)));
            }
        }

        IEnumerator RiseRoutine(float x, float y, Color color, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            Image im = UIKit.Img(layer, "Rise", UIKit.Glow, color);
            float size = Random.Range(18f, 36f);
            UIKit.Center(im.rectTransform, x, y, size, size);
            float dur = Random.Range(0.7f, 1.1f);
            float rise = Random.Range(110f, 190f);
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float k = t / dur;
                im.rectTransform.anchoredPosition = new Vector2(x + Mathf.Sin(k * 9f) * 10f, -(y - rise * k));
                im.color = UIKit.WithAlpha(color, Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            if (im != null) Destroy(im.gameObject);
        }

        // ------------------------------------------------------------
        // ブレス（口から相手へ流れる粒）
        //   kind 0=炎  1=氷のつぶて  2=水  3=ゆらゆらしたあわ・ひとだま・風
        // ------------------------------------------------------------

        public void Stream(Vector2 from, Vector2 to, Color color, int kind, float duration, int count, float spread)
        {
            for (int i = 0; i < count; i++)
            {
                float delay = duration * i / Mathf.Max(1, count);
                StartCoroutine(StreamParticle(from, to, color, kind, delay, Random.Range(0.35f, 0.55f), spread));
            }
        }

        IEnumerator StreamParticle(Vector2 from, Vector2 to, Color color, int kind, float delay, float life, float spread)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            Sprite sp = kind == 1 ? UIKit.Triangle : (kind == 2 ? UIKit.Circle : UIKit.Glow);
            Image im = UIKit.Img(layer, "Particle", sp, color);
            float size0 = Random.Range(28f, 52f);
            UIKit.Center(im.rectTransform, from.x, from.y, size0, size0);
            Vector2 dir = to - from;
            float ang = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;
            Vector2 perp = new Vector2(-dir.y, dir.x).normalized;
            float off = Random.Range(-1f, 1f) * spread;
            float phase = Random.Range(0f, 6.28f);
            float t = 0f;
            while (t < life)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / life);
                Vector2 p = Vector2.Lerp(from, to, k * 0.5f + k * k * 0.5f);
                p += perp * off * k;
                if (kind == 0) p.y -= 40f * Mathf.Sin(k * Mathf.PI);
                if (kind == 3) p += perp * Mathf.Sin(k * 10f + phase) * 34f;

                Color c = color;
                Vector2 sz;
                if (kind == 0)
                {
                    float s = Mathf.Lerp(size0 * 0.6f, size0 * 1.8f, k);
                    sz = new Vector2(s, s);
                    c = Color.Lerp(new Color(1f, 0.95f, 0.5f, 1f), color, k);
                }
                else if (kind == 1)
                {
                    sz = new Vector2(size0 * 0.4f, size0 * 0.95f);
                }
                else
                {
                    float s = Mathf.Lerp(size0 * 0.5f, size0 * 0.9f, k);
                    sz = new Vector2(s, s);
                }
                c.a = Mathf.Clamp01(Mathf.Sin(k * Mathf.PI) * 1.6f);
                im.rectTransform.sizeDelta = sz;
                im.rectTransform.anchoredPosition = new Vector2(p.x, -p.y);
                im.rectTransform.localRotation = kind == 1 ? Quaternion.Euler(0f, 0f, ang - 90f) : Quaternion.identity;
                im.color = c;
                yield return null;
            }
            if (im != null) Destroy(im.gameObject);
        }

        // ------------------------------------------------------------
        // 玉（弧を描いて飛ぶ）。呼び出し側で yield return して到着を待てる。
        // ------------------------------------------------------------

        public IEnumerator Shot(Vector2 from, Vector2 to, Color color, float size, float arc, float dur)
        {
            Image glow = UIKit.Img(layer, "ShotGlow", UIKit.Glow, UIKit.WithAlpha(color, 0.85f));
            UIKit.Center(glow.rectTransform, from.x, from.y, size * 2.4f, size * 2.4f);
            Image core = UIKit.Img(layer, "Shot", UIKit.Circle, Color.Lerp(color, Color.white, 0.35f));
            UIKit.Center(core.rectTransform, from.x, from.y, size, size);
            float t = 0f;
            float trail = 0f;
            while (t < dur)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt;
                trail += dt;
                float k = Mathf.Clamp01(t / dur);
                Vector2 p = Vector2.Lerp(from, to, k);
                p.y -= arc * 4f * k * (1f - k);
                glow.rectTransform.anchoredPosition = new Vector2(p.x, -p.y);
                core.rectTransform.anchoredPosition = new Vector2(p.x, -p.y);
                core.rectTransform.localRotation = Quaternion.Euler(0f, 0f, t * 700f);
                if (trail > 0.03f)
                {
                    trail = 0f;
                    StartCoroutine(PuffRoutine(p, color, size * 1.3f, 0.3f));
                }
                yield return null;
            }
            if (glow != null) Destroy(glow.gameObject);
            if (core != null) Destroy(core.gameObject);
        }

        IEnumerator PuffRoutine(Vector2 p, Color color, float size, float life)
        {
            Image im = UIKit.Img(layer, "Puff", UIKit.Glow, color);
            UIKit.Center(im.rectTransform, p.x, p.y, size, size);
            float t = 0f;
            while (t < life)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / life);
                im.rectTransform.sizeDelta = new Vector2(size * (1f - k * 0.6f), size * (1f - k * 0.6f));
                im.color = UIKit.WithAlpha(color, 0.7f * (1f - k));
                yield return null;
            }
            if (im != null) Destroy(im.gameObject);
        }

        // ------------------------------------------------------------
        // 葉っぱ・花びらの渦（相手のまわりを回りながら中心へ）
        // ------------------------------------------------------------

        public void Swirl(Vector2 center, Color color, float dur, int count)
        {
            for (int i = 0; i < count; i++)
            {
                StartCoroutine(SwirlParticle(center, color, dur, i * (Mathf.PI * 2f / count), Random.Range(0f, 0.2f)));
            }
        }

        IEnumerator SwirlParticle(Vector2 c, Color color, float dur, float a0, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            Image im = UIKit.Img(layer, "Leaf", UIKit.Circle, color);
            float size = Random.Range(26f, 42f);
            UIKit.Center(im.rectTransform, c.x, c.y, size, size * 0.45f);
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / dur);
                float ang = a0 + k * 9f;
                float r = Mathf.Lerp(240f, 30f, k * k);
                Vector2 p = c + new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.55f);
                im.rectTransform.anchoredPosition = new Vector2(p.x, -p.y);
                im.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg);
                float a = k < 0.15f ? k / 0.15f : (k > 0.8f ? (1f - k) / 0.2f : 1f);
                im.color = UIKit.WithAlpha(color, Mathf.Clamp01(a));
                yield return null;
            }
            if (im != null) Destroy(im.gameObject);
        }

        // ------------------------------------------------------------
        // 地面をはう衝撃波（a から b へ輪が並んで進む）
        // ------------------------------------------------------------

        public void Shock(Vector2 a, Vector2 b, Color color, int n, float interval)
        {
            StartCoroutine(ShockRoutine(a, b, color, n, interval));
        }

        IEnumerator ShockRoutine(Vector2 a, Vector2 b, Color color, int n, float interval)
        {
            for (int i = 0; i < n; i++)
            {
                float k = n > 1 ? i / (float)(n - 1) : 0f;
                Vector2 p = Vector2.Lerp(a, b, k);
                Ring(p.x, p.y, color, 240f + 60f * i, 0.35f);
                yield return new WaitForSecondsRealtime(interval);
            }
        }
    }
}
