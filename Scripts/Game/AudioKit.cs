using System.Collections.Generic;
using UnityEngine;

namespace Chihou
{
    public enum Sfx
    {
        Move,
        Confirm,
        Cancel,
        Hit,
        Crit,
        Hurt,
        Heal,
        Buff,
        Warn,
        Down,
        LevelUp,
        Win,
        Lose,
        Start,
        Whoosh
    }

    /// <summary>
    /// 効果音・BGM。音声ファイルがなくても、プログラムで作った効果音が鳴る。
    /// Assets/Resources/Audio/ に se_hit.wav のような名前で置くと差し替えられる。
    ///   se_move se_confirm se_cancel se_hit se_crit se_hurt se_heal se_buff se_warn se_down se_levelup se_win se_lose se_start se_whoosh
    ///   bgm_title  bgm_field  bgm_boss   （ループ再生。なければ無音）
    /// </summary>
    public static class AudioKit
    {
        const int Rate = 44100;

        static AudioSource se;
        static AudioSource bgm;
        static readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        static string bgmName = "";

        public static float SeVolume = 0.8f;
        public static float BgmVolume = 0.5f;

        public static void Reset()
        {
            se = null;
            bgm = null;
            clips.Clear();
            bgmName = "";
        }

        public static void Init(GameObject host)
        {
            if (se != null) return;
            se = host.AddComponent<AudioSource>();
            se.playOnAwake = false;
            bgm = host.AddComponent<AudioSource>();
            bgm.playOnAwake = false;
            bgm.loop = true;
            bgm.volume = BgmVolume;
        }

        public static void Play(Sfx s)
        {
            if (se == null) return;
            AudioClip c;
            if (!clips.TryGetValue(s, out c) || c == null)
            {
                c = Resources.Load<AudioClip>("Audio/se_" + s.ToString().ToLowerInvariant());
                if (c == null) c = Make(s);
                clips[s] = c;
            }
            if (c != null) se.PlayOneShot(c, SeVolume);
        }

        /// <summary>BGMを切り替える（同じ名前なら何もしない）。ファイルがなければ止める。</summary>
        public static void PlayBgm(string name)
        {
            if (bgm == null) return;
            if (name == bgmName) return;
            bgmName = name;
            AudioClip c = Resources.Load<AudioClip>("Audio/" + name);
            if (c == null)
            {
                bgm.Stop();
                return;
            }
            bgm.clip = c;
            bgm.volume = BgmVolume;
            bgm.Play();
        }

        // ------------------------------------------------------------
        // 効果音の合成
        // ------------------------------------------------------------

        sealed class Note
        {
            public float Start;     // 開始（秒）
            public float Len;       // 長さ（秒）
            public float F0;        // 開始周波数
            public float F1;        // 終了周波数
            public float Vol;
            public int Wave;        // 0=矩形 1=サイン 2=ノコギリ 3=ノイズ
        }

        static Note N(float start, float len, float f0, float f1, float vol, int wave)
        {
            Note n = new Note();
            n.Start = start;
            n.Len = len;
            n.F0 = f0;
            n.F1 = f1;
            n.Vol = vol;
            n.Wave = wave;
            return n;
        }

        static AudioClip Make(Sfx s)
        {
            List<Note> ns = new List<Note>();
            switch (s)
            {
                case Sfx.Move:
                    ns.Add(N(0f, 0.05f, 900f, 900f, 0.25f, 0));
                    break;
                case Sfx.Confirm:
                    ns.Add(N(0f, 0.06f, 660f, 660f, 0.3f, 0));
                    ns.Add(N(0.06f, 0.09f, 990f, 990f, 0.3f, 0));
                    break;
                case Sfx.Cancel:
                    ns.Add(N(0f, 0.07f, 520f, 520f, 0.3f, 0));
                    ns.Add(N(0.07f, 0.09f, 350f, 350f, 0.3f, 0));
                    break;
                case Sfx.Hit:
                    ns.Add(N(0f, 0.12f, 0f, 0f, 0.55f, 3));
                    ns.Add(N(0f, 0.12f, 260f, 90f, 0.4f, 2));
                    break;
                case Sfx.Crit:
                    ns.Add(N(0f, 0.18f, 0f, 0f, 0.65f, 3));
                    ns.Add(N(0f, 0.2f, 420f, 70f, 0.5f, 2));
                    ns.Add(N(0.05f, 0.25f, 1200f, 1800f, 0.25f, 1));
                    break;
                case Sfx.Hurt:
                    ns.Add(N(0f, 0.16f, 0f, 0f, 0.5f, 3));
                    ns.Add(N(0f, 0.2f, 180f, 60f, 0.55f, 0));
                    break;
                case Sfx.Heal:
                    ns.Add(N(0f, 0.12f, 523f, 523f, 0.28f, 1));
                    ns.Add(N(0.1f, 0.12f, 659f, 659f, 0.28f, 1));
                    ns.Add(N(0.2f, 0.12f, 784f, 784f, 0.28f, 1));
                    ns.Add(N(0.3f, 0.25f, 1047f, 1047f, 0.28f, 1));
                    break;
                case Sfx.Buff:
                    ns.Add(N(0f, 0.28f, 330f, 880f, 0.3f, 2));
                    ns.Add(N(0.2f, 0.2f, 880f, 1100f, 0.25f, 1));
                    break;
                case Sfx.Warn:
                    ns.Add(N(0f, 0.18f, 220f, 220f, 0.4f, 0));
                    ns.Add(N(0.22f, 0.18f, 220f, 220f, 0.4f, 0));
                    ns.Add(N(0.44f, 0.3f, 165f, 110f, 0.4f, 0));
                    break;
                case Sfx.Down:
                    ns.Add(N(0f, 0.5f, 400f, 50f, 0.45f, 2));
                    ns.Add(N(0f, 0.4f, 0f, 0f, 0.35f, 3));
                    break;
                case Sfx.LevelUp:
                    ns.Add(N(0f, 0.1f, 523f, 523f, 0.3f, 0));
                    ns.Add(N(0.1f, 0.1f, 659f, 659f, 0.3f, 0));
                    ns.Add(N(0.2f, 0.1f, 784f, 784f, 0.3f, 0));
                    ns.Add(N(0.3f, 0.35f, 1047f, 1047f, 0.3f, 0));
                    break;
                case Sfx.Win:
                    ns.Add(N(0f, 0.14f, 523f, 523f, 0.3f, 0));
                    ns.Add(N(0.14f, 0.14f, 523f, 523f, 0.3f, 0));
                    ns.Add(N(0.28f, 0.14f, 523f, 523f, 0.3f, 0));
                    ns.Add(N(0.42f, 0.3f, 659f, 659f, 0.3f, 0));
                    ns.Add(N(0.72f, 0.14f, 587f, 587f, 0.3f, 0));
                    ns.Add(N(0.86f, 0.5f, 784f, 784f, 0.3f, 0));
                    break;
                case Sfx.Lose:
                    ns.Add(N(0f, 0.3f, 330f, 330f, 0.35f, 1));
                    ns.Add(N(0.3f, 0.3f, 262f, 262f, 0.35f, 1));
                    ns.Add(N(0.6f, 0.6f, 196f, 160f, 0.35f, 1));
                    break;
                case Sfx.Whoosh:
                    ns.Add(N(0f, 0.4f, 0f, 0f, 0.3f, 3));
                    ns.Add(N(0f, 0.4f, 180f, 720f, 0.18f, 2));
                    break;
                default: // Start
                    ns.Add(N(0f, 0.12f, 392f, 392f, 0.3f, 0));
                    ns.Add(N(0.12f, 0.12f, 523f, 523f, 0.3f, 0));
                    ns.Add(N(0.24f, 0.12f, 659f, 659f, 0.3f, 0));
                    ns.Add(N(0.36f, 0.4f, 784f, 784f, 0.3f, 0));
                    break;
            }
            return Build(s.ToString(), ns);
        }

        static AudioClip Build(string name, List<Note> notes)
        {
            float total = 0.1f;
            for (int i = 0; i < notes.Count; i++) total = Mathf.Max(total, notes[i].Start + notes[i].Len);
            int count = Mathf.CeilToInt(total * Rate) + 64;
            float[] data = new float[count];
            System.Random rnd = new System.Random(name.GetHashCode());
            for (int i = 0; i < notes.Count; i++)
            {
                Note n = notes[i];
                int s0 = Mathf.RoundToInt(n.Start * Rate);
                int len = Mathf.RoundToInt(n.Len * Rate);
                double phase = 0.0;
                for (int j = 0; j < len; j++)
                {
                    int idx = s0 + j;
                    if (idx >= count) break;
                    float k = j / (float)len;
                    float f = Mathf.Lerp(n.F0, n.F1, k);
                    phase += f / Rate;
                    float frac = (float)(phase - System.Math.Floor(phase));
                    float v;
                    switch (n.Wave)
                    {
                        case 0: v = frac < 0.5f ? 1f : -1f; break;
                        case 1: v = Mathf.Sin(frac * Mathf.PI * 2f); break;
                        case 2: v = frac * 2f - 1f; break;
                        default: v = (float)(rnd.NextDouble() * 2.0 - 1.0); break;
                    }
                    float attack = Mathf.Clamp01(j / 120f);
                    float env = attack * (1f - k) * (1f - k * 0.2f);
                    data[idx] += v * env * n.Vol;
                }
            }
            for (int i = 0; i < count; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
            AudioClip clip = AudioClip.Create("se_" + name, count, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
