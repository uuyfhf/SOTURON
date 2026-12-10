using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Chihou
{
    /// <summary>
    /// ゲーム全体の進行と画面。タイトル → 地方の紹介 → バトル → 地方クリア → … → エンディング。
    /// 進行は1本のコルーチン（Main）で書いてあり、上から読めば遊びの流れが分かる。
    ///
    /// バトル画面の配置（1280×720）
    ///   右上：敵（足場の上）／ 左上：敵の名前とHP
    ///   左下：主人公のうしろ姿（足場の上）／ 右の中ほど：主人公の名前・HP・経験値
    ///   いちばん下：メッセージ窓（左）とコマンド窓（右）
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        // エンディングに表示する名前。ここを書き換える。
        const string TeamNote = "制作：（ここに3人の名前を書く）";

        const float W = 1280f;
        const float H = 720f;

        // 主人公（左下）
        const float HeroX = 290f;
        const float HeroFeet = 548f;
        const float HeroSize = 330f;
        // 敵（右上）
        const float EnemyX = 930f;
        const float EnemyFeet = 350f;
        const float EnemySize = 320f;

        const float AutoAdvance = 1.3f;     // メッセージが自動で進むまでの秒数（Enterで早送り）

        static readonly Color Gold = new Color(1f, 0.84f, 0.29f, 1f);
        static readonly Color DarkText = new Color(0.16f, 0.18f, 0.24f, 1f);
        static readonly Color Orange = new Color(0.85f, 0.5f, 0.1f, 1f);

        // ---- 画面の部品 ----
        Canvas canvas;
        const int PixelLayer = 31;          // ドット絵の世界だけを映すカメラ用のレイヤー
        Camera pixelCam;
        RenderTexture pixelRT;
        RectTransform stage, world, hud, screens, effectLayer;
        Image flashImg, sunWash;
        Backdrop backdrop;
        MoteField motes;
        Effects fx;

        Image heroImg, heroShadow, enemyImg, enemyShadow, enemyAura;
        RectTransform heroRt, enemyRt, auraRt;
        Image[] heroPlat, enemyPlat;

        Text enemyName, bossTag, regionText;
        Text playerTitle, playerLv, playerHpText, statsText, buffText, msgText, itemHp;
        Bar enemyBar, playerBar, expBar;
        RectTransform arrow;
        RectTransform enemyBox, playerBox;
        Menu cmdMenu, itemMenu;
        Text titleText;

        // ---- 見た目の状態 ----
        Vector2 heroOff, enemyOff;
        Vector2 enemyDeform = Vector2.one;
        float heroTint, enemyTint, heroAngle, enemyAngle;
        float heroAlpha = 1f, enemyAlpha = 1f, enemyScale = 1f;
        bool enemyIsBoss;
        Color enemyColor = Color.white;
        bool chargingAura;
        float eHpDisp, eHpTarget, eMax = 1f, pHpDisp, pHpTarget, pMax = 1f;
        int shownP = -1, shownPMax = -1;
        bool arrowOn;
        float time;

        // ---- ゲームの状態 ----
        List<Region> regions;
        GameSession session;
        Battle battle;
        bool lastWon;
        bool toTitle;
        int menuResult;
        int menuSel;
        int cmdSel;
        int itemSel;
        List<Msg> pendingList;

        // ============================================================
        // 組み立て
        // ============================================================

        void Awake()
        {
            Application.targetFrameRate = 60;
            BuildStage();
            StartCoroutine(Main());
        }

        /// <summary>
        /// 小さな絵（W/Scale × H/Scale）に描くための専用カメラとキャンバスを作る。
        /// 返すのは 1280×720 の座標で置ける入れ物（中身は 1/Scale に縮んで描かれる）。
        /// </summary>
        RectTransform BuildPixelLayer(Transform parent)
        {
            int pw = (int)W / PixelArt.Scale, ph = (int)H / PixelArt.Scale;
            pixelRT = new RenderTexture(pw, ph, 0, RenderTextureFormat.ARGB32);
            pixelRT.filterMode = FilterMode.Point;
            pixelRT.name = "PixelWorld";
            pixelRT.Create();

            GameObject camGo = new GameObject("PixelCamera");
            camGo.transform.SetParent(transform, false);
            camGo.transform.position = new Vector3(0f, -10000f, 0f);   // ほかのものが映りこまない場所
            pixelCam = camGo.AddComponent<Camera>();
            pixelCam.clearFlags = CameraClearFlags.SolidColor;
            pixelCam.backgroundColor = Color.black;
            pixelCam.orthographic = true;
            pixelCam.cullingMask = 1 << PixelLayer;
            pixelCam.depth = -100f;
            pixelCam.targetTexture = pixelRT;
            pixelCam.allowMSAA = false;
            pixelCam.allowHDR = false;

            GameObject cgo = new GameObject("PixelCanvas", typeof(RectTransform));
            cgo.layer = PixelLayer;
            cgo.transform.SetParent(transform, false);
            Canvas c = cgo.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = pixelCam;
            c.planeDistance = 1f;
            c.pixelPerfect = false;
            CanvasScaler cs = cgo.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            cs.scaleFactor = 1f / PixelArt.Scale;

            RectTransform root = UIKit.Obj(cgo.transform, "PixelRoot");
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(W, H);
            root.anchoredPosition = Vector2.zero;
            return root;
        }

        void OnDestroy()
        {
            if (pixelRT != null) pixelRT.Release();
        }

        void BuildStage()
        {
            UIKit.Init();
            AudioKit.Init(gameObject);

            GameObject cgo = new GameObject("Canvas", typeof(RectTransform));
            cgo.transform.SetParent(transform, false);
            canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler cs = cgo.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            RectTransform croot = (RectTransform)cgo.transform;

            Image letterbox = UIKit.Box(croot, "Letterbox", Color.black);
            UIKit.Stretch(letterbox.rectTransform);

            stage = UIKit.Obj(croot, "Stage");
            stage.anchorMin = new Vector2(0.5f, 0.5f);
            stage.anchorMax = new Vector2(0.5f, 0.5f);
            stage.pivot = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(W, H);
            stage.anchoredPosition = Vector2.zero;
            stage.gameObject.AddComponent<RectMask2D>();

            // --- ドット絵の世界 ---
            // 背景・足場・キャラ・演出は、画面の 1/PixelArt.Scale の大きさの絵（RenderTexture）に描き、
            // それをくっきり（Point）拡大して表示する。全部が同じドットの粗さになる。HUD や文字はふつうに描く。
            RectTransform pixelRoot = BuildPixelLayer(croot);
            RawImage pixelView = UIKit.Obj(stage, "PixelView").gameObject.AddComponent<RawImage>();
            pixelView.texture = pixelRT;
            pixelView.raycastTarget = false;
            UIKit.Stretch(pixelView.rectTransform);

            // --- 世界（ゆれる部分） ---
            world = UIKit.TL(UIKit.Obj(pixelRoot, "World"), 0f, 0f, W, H);
            backdrop = new Backdrop(world);
            motes = new MoteField(world, 28);

            // 足場（敵は右上、主人公は左下）
            enemyPlat = MakePlatform("EnemyPlatform", EnemyX, EnemyFeet - 2f, 480f, 96f);
            heroPlat = MakePlatform("HeroPlatform", HeroX, HeroFeet - 8f, 580f, 124f);

            auraRt = UIKit.Obj(world, "Aura");
            enemyAura = auraRt.gameObject.AddComponent<Image>();
            enemyAura.sprite = UIKit.Glow;
            enemyAura.raycastTarget = false;
            enemyAura.color = new Color(1f, 1f, 1f, 0f);

            enemyShadow = UIKit.Img(world, "EnemyShadow", Painter.ShadowBlob, new Color(0f, 0f, 0f, 0.42f));
            heroShadow = UIKit.Img(world, "HeroShadow", Painter.ShadowBlob, new Color(0f, 0f, 0f, 0.42f));

            enemyImg = UIKit.Img(world, "Enemy", null, Color.white);
            enemyImg.preserveAspect = true;
            enemyRt = enemyImg.rectTransform;

            heroImg = UIKit.Img(world, "Hero", SpriteBank.HeroBack(), Color.white);
            heroImg.preserveAspect = true;
            heroRt = heroImg.rectTransform;
            UIKit.Feet(heroRt, HeroX, HeroFeet, HeroSize, HeroSize);

            effectLayer = UIKit.Obj(world, "EffectLayer");
            UIKit.Stretch(effectLayer);

            // --- 画面の仕上げ（太陽の光のにじみと、四隅をほんのり暗くするビネット） ---
            sunWash = UIKit.Img(pixelRoot, "SunWash", UIKit.Glow, new Color(1f, 0.93f, 0.76f, 0.16f));
            UIKit.Center(sunWash.rectTransform, 1020f, 120f, 1600f, 1150f);
            Image vignette = UIKit.Img(pixelRoot, "Vignette", Painter.Vignette, new Color(0.03f, 0.02f, 0.06f, 0.6f));
            UIKit.Stretch(vignette.rectTransform);

            // --- HUD ---
            hud = UIKit.Obj(stage, "Hud");
            UIKit.Stretch(hud);
            BuildHud();

            // --- フラッシュと各種画面 ---
            flashImg = UIKit.Box(stage, "Flash", new Color(1f, 1f, 1f, 0f));
            UIKit.Stretch(flashImg.rectTransform);
            screens = UIKit.Obj(stage, "Screens");
            UIKit.Stretch(screens);

            fx = gameObject.AddComponent<Effects>();
            fx.Setup(effectLayer, world, flashImg);

            RefreshPlatforms();
            SetEnemyVisible(false);
            hud.gameObject.SetActive(false);
        }

        Image[] MakePlatform(string name, float cx, float cy, float w, float h)
        {
            // 足場＝踏み固められた地面。まわりの影 → 質感のある地面 → 光の当たり
            Image[] p = new Image[3];
            p[0] = UIKit.Img(world, name + "Rim", Painter.ShadowBlob, Color.black);
            UIKit.Center(p[0].rectTransform, cx, cy + 10f, w * 1.1f, h * 1.15f);
            p[1] = UIKit.Img(world, name + "Top", Painter.Disc, Color.gray);
            UIKit.Center(p[1].rectTransform, cx, cy, w, h);
            p[2] = UIKit.Img(world, name + "Inner", UIKit.Glow, Color.white);
            UIKit.Center(p[2].rectTransform, cx + w * 0.08f, cy - h * 0.08f, w * 0.75f, h * 0.6f);
            return p;
        }

        static void ColorPlatform(Image[] p, Color top)
        {
            p[0].color = new Color(0f, 0f, 0f, 0.3f);
            p[1].color = top;
            p[2].color = UIKit.WithAlpha(Color.Lerp(top, new Color(1f, 0.95f, 0.8f, 1f), 0.6f), 0.22f);
        }

        void RefreshPlatforms()
        {
            Color top = backdrop.PlatformTop;
            if (top.a < 0.5f) top = new Color(0.5f, 0.7f, 0.4f, 1f);
            ColorPlatform(enemyPlat, top);
            ColorPlatform(heroPlat, top);
            if (sunWash != null && backdrop.SunWash.a > 0f) sunWash.color = backdrop.SunWash;
        }

        void BuildHud()
        {
            // 敵の情報（左上）
            enemyBox = UIKit.InfoBox(hud, "EnemyBox", 40f, 36f, 500f, 98f);
            enemyName = UIKit.TxtPlain(enemyBox, "Name", "", 32, DarkText, TextAnchor.MiddleLeft, true, 24f, 8f, 340f, 44f);
            bossTag = UIKit.TxtPlain(enemyBox, "Boss", "BOSS", 20, new Color(0.8f, 0.3f, 0.1f, 1f), TextAnchor.MiddleRight, true, 350f, 16f, 130f, 30f);
            UIKit.TxtPlain(enemyBox, "HpLabel", "HP", 20, Orange, TextAnchor.MiddleLeft, true, 24f, 58f, 44f, 28f);
            enemyBar = new Bar(enemyBox, "EnemyBar", 70f, 64f, 404f, 14f);

            // どの地方の何戦目か（右上）
            regionText = UIKit.TxtAt(hud, "Region", "", 24, Color.white, TextAnchor.MiddleRight, true, 700f, 22f, 540f, 34f);

            // 主人公の情報（右の中ほど）
            playerBox = UIKit.InfoBox(hud, "PlayerBox", 700f, 408f, 540f, 122f);
            playerTitle = UIKit.TxtPlain(playerBox, "Name", "", 28, DarkText, TextAnchor.MiddleLeft, true, 24f, 4f, 200f, 36f);
            buffText = UIKit.TxtPlain(playerBox, "Buff", "", 20, Orange, TextAnchor.MiddleLeft, true, 220f, 6f, 190f, 32f);
            playerLv = UIKit.TxtPlain(playerBox, "Lv", "", 28, DarkText, TextAnchor.MiddleRight, true, 400f, 4f, 118f, 36f);
            UIKit.TxtPlain(playerBox, "HpLabel", "HP", 20, Orange, TextAnchor.MiddleLeft, true, 24f, 40f, 44f, 28f);
            playerBar = new Bar(playerBox, "PlayerBar", 70f, 47f, 448f, 14f);
            statsText = UIKit.TxtPlain(playerBox, "Stats", "", 20, new Color(0.35f, 0.38f, 0.45f, 1f), TextAnchor.MiddleLeft, false, 24f, 64f, 260f, 26f);
            playerHpText = UIKit.TxtPlain(playerBox, "HpText", "", 24, DarkText, TextAnchor.MiddleRight, true, 260f, 62f, 258f, 28f);
            UIKit.TxtPlain(playerBox, "ExpLabel", "EXP", 16, new Color(0.2f, 0.45f, 0.85f, 1f), TextAnchor.MiddleLeft, true, 24f, 90f, 44f, 22f);
            expBar = new Bar(playerBox, "ExpBar", 70f, 96f, 448f, 8f);
            expBar.SetFixedColor(new Color(0.25f, 0.55f, 0.95f, 1f));

            // メッセージ窓（左下）
            RectTransform mp = UIKit.Panel(hud, "MessagePanel", 40f, 536f, 760f, 164f);
            msgText = UIKit.TxtAt(mp, "Text", "", 30, Color.white, TextAnchor.UpperLeft, false, 28f, 18f, 704f, 130f);
            Image arrowImg = UIKit.Img(mp, "Arrow", UIKit.Triangle, Gold);
            arrow = arrowImg.rectTransform;
            UIKit.Center(arrow, 726f, 134f, 22f, 22f);
            arrow.localRotation = Quaternion.Euler(0f, 0f, 180f);
            arrow.gameObject.SetActive(false);

            // コマンド窓（右下）。「攻撃」「道具」が横に並ぶ
            cmdMenu = new Menu(hud, "CommandMenu", 820f, 536f, 420f, 164f, 2, 60f, 52f, 36, 2);
            cmdMenu.Show(false);

            // 道具の窓（バッグ）。HPが見えるように、上の見出しに出す
            itemMenu = new Menu(hud, "ItemMenu", 350f, 80f, 580f, 410f, 5, 60f, 72f, 30, 1);
            UIKit.TxtAt(itemMenu.Root, "Header", "道具", 34, Gold, TextAnchor.MiddleLeft, true, 40f, 14f, 240f, 46f);
            itemHp = UIKit.TxtAt(itemMenu.Root, "HeaderHp", "", 28, Color.white, TextAnchor.MiddleRight, true, 260f, 16f, 290f, 42f);
            itemMenu.Show(false);
        }

        // ============================================================
        // 毎フレーム
        // ============================================================

        void Update()
        {
            float dt = Time.deltaTime;
            time += dt;

            // ステージを画面に合わせて拡大縮小（縦横比は固定。余白は黒）
            float sc = Mathf.Min(Screen.width / W, Screen.height / H);
            if (canvas != null && canvas.scaleFactor > 0f) sc /= canvas.scaleFactor;
            stage.localScale = new Vector3(sc, sc, 1f);

            backdrop.Tick(dt);
            motes.Tick(dt);

            // タイトルの文字をゆっくり脈打たせる
            if (titleText != null)
            {
                float k = 1f + 0.035f * Mathf.Sin(time * 2.1f);
                titleText.rectTransform.localScale = new Vector3(k, k, 1f);
            }

            // ---- 敵（息をするようにふくらんだり縮んだり） ----
            float breathe = Mathf.Sin(time * (enemyIsBoss ? 1.7f : 2.3f));
            float eb = (Mathf.Sin(time * 2.2f) + 1f) * 2.5f;
            enemyRt.anchoredPosition = new Vector2(EnemyX + enemyOff.x, -(EnemyFeet + enemyOff.y - eb));
            enemyRt.localScale = new Vector3(
                enemyScale * enemyDeform.x * (1f - 0.012f * breathe),
                enemyScale * enemyDeform.y * (1f + 0.03f * breathe), 1f);
            enemyRt.localRotation = Quaternion.Euler(0f, 0f, enemyAngle + Mathf.Sin(time * 1.3f) * 1.2f);
            Color ec = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.35f, 1f), enemyTint);
            ec.a = enemyAlpha * (enemyTint > 0.02f && Mathf.Sin(time * 70f) > 0f ? 0.55f : 1f);
            enemyImg.color = ec;
            UIKit.Center(enemyShadow.rectTransform, EnemyX + enemyOff.x, EnemyFeet - 4f, EnemySize * 0.72f, 30f);
            enemyShadow.color = new Color(0f, 0f, 0f, 0.42f * enemyAlpha);

            Color ac;
            float asz;
            if (chargingAura)
            {
                ac = new Color(1f, 0.15f, 0.1f, 0.45f + 0.3f * Mathf.Sin(time * 9f));
                asz = EnemySize * (1.5f + 0.1f * Mathf.Sin(time * 9f));
            }
            else if (enemyIsBoss)
            {
                ac = new Color(enemyColor.r, enemyColor.g, enemyColor.b, 0.28f + 0.08f * Mathf.Sin(time * 2f));
                asz = EnemySize * 1.4f;
            }
            else
            {
                ac = new Color(1f, 1f, 1f, 0f);
                asz = EnemySize;
            }
            ac.a *= enemyAlpha;
            enemyAura.color = ac;
            UIKit.Center(auraRt, EnemyX + enemyOff.x, EnemyFeet - EnemySize * 0.5f + enemyOff.y, asz, asz);

            // ---- 主人公 ----
            float hb = (Mathf.Sin(time * 2.6f + 1f) + 1f) * 2f;
            heroRt.anchoredPosition = new Vector2(HeroX + heroOff.x, -(HeroFeet + heroOff.y - hb));
            heroRt.localRotation = Quaternion.Euler(0f, 0f, heroAngle);
            Color hc = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.35f, 1f), heroTint);
            hc.a = heroAlpha * (heroTint > 0.02f && Mathf.Sin(time * 70f) > 0f ? 0.55f : 1f);
            heroImg.color = hc;
            UIKit.Center(heroShadow.rectTransform, HeroX + heroOff.x, HeroFeet - 10f, HeroSize * 0.7f, 36f);
            heroShadow.color = new Color(0f, 0f, 0f, 0.42f * heroAlpha);

            // ---- HPバー（なめらかに動かす） ----
            eHpDisp = Mathf.MoveTowards(eHpDisp, eHpTarget, Mathf.Max(20f, eMax * 0.9f) * dt);
            pHpDisp = Mathf.MoveTowards(pHpDisp, pHpTarget, Mathf.Max(20f, pMax * 0.9f) * dt);
            enemyBar.Set(eMax > 0f ? eHpDisp / eMax : 0f);
            playerBar.Set(pMax > 0f ? pHpDisp / pMax : 0f);
            int pi = Mathf.CeilToInt(pHpDisp - 0.001f);
            if (pi != shownP || (int)pMax != shownPMax)
            {
                shownP = pi;
                shownPMax = (int)pMax;
                playerHpText.text = pi + " / " + (int)pMax;
            }

            // ---- 「▼」の点滅 ----
            bool showArrow = arrowOn && Mathf.Repeat(time, 0.8f) < 0.55f;
            if (arrow.gameObject.activeSelf != showArrow) arrow.gameObject.SetActive(showArrow);
        }

        // ============================================================
        // 全体の流れ
        // ============================================================

        IEnumerator Main()
        {
            yield return null;
            if (!LoadData()) yield break;

            while (true)
            {
                yield return TitleScreen();

                session = new GameSession(regions, new System.Random());
                toTitle = false;
                while (!session.AllCleared && !toTitle)
                {
                    yield return PlayRegion();
                }
                if (!toTitle) yield return EndingScreen();
            }
        }

        bool LoadData()
        {
            TextAsset ta = Resources.Load<TextAsset>("regions");
            if (ta == null)
            {
                ShowFatal("Assets/Resources/regions.csv が見つかりません。\nフォルダの場所を確認してください。");
                return false;
            }
            try
            {
                regions = DataLoader.Parse(ta.text);
            }
            catch (System.FormatException e)
            {
                ShowFatal("regions.csv の書き方に誤りがあります。\n\n" + e.Message);
                return false;
            }
            if (regions.Count == 0)
            {
                ShowFatal("regions.csv に地方が1つもありません。");
                return false;
            }
            return true;
        }

        void ShowFatal(string message)
        {
            RectTransform s = NewScreen(0.9f);
            UIKit.TxtAt(s, "Error", message, 32, new Color(1f, 0.6f, 0.55f, 1f), TextAnchor.MiddleCenter, true, 100f, 160f, 1080f, 400f);
            s.GetComponent<CanvasGroup>().alpha = 1f;
        }

        IEnumerator PlayRegion()
        {
            session.BeginRegion();
            Region r = session.CurrentRegion;
            backdrop.Build(r);
            RefreshPlatforms();
            ConfigureMotes(r);
            ResetHero();
            SetPlayerBars(session.Player);
            hud.gameObject.SetActive(false);
            SetEnemyVisible(false);

            yield return RegionBanner(r);

            while (true)
            {
                bool lost = false;
                while (true)
                {
                    yield return DoBattle();
                    if (!lastWon) { lost = true; break; }
                    if (session.HasNextEncounter)
                    {
                        session.NextEncounter();
                        continue;
                    }
                    break;
                }
                if (!lost) break;

                yield return GameOverScreen();
                if (toTitle) yield break;
                session.RetryRegion();
                ResetHero();
                SetPlayerBars(session.Player);
            }

            hud.gameObject.SetActive(false);
            SetEnemyVisible(false);
            List<string> lines = session.CompleteRegion();
            yield return ClearScreen(r, lines);
        }

        void ConfigureMotes(Region r)
        {
            switch (r.Deco)
            {
                case 1: motes.Configure(new Color(1f, 0.95f, 0.7f, 1f), true); break;
                case 2: motes.Configure(new Color(0.8f, 0.95f, 1f, 1f), true); break;
                case 3: motes.Configure(new Color(1f, 0.55f, 0.2f, 1f), true); break;
                default: motes.Configure(new Color(1f, 1f, 1f, 1f), false); break;
            }
        }

        // ============================================================
        // バトル
        // ============================================================

        IEnumerator DoBattle()
        {
            Region r = session.CurrentRegion;
            Monster mon = session.CurrentMonster();
            Player pl = session.Player;
            battle = new Battle(pl, mon, session.Rng);

            hud.gameObject.SetActive(true);
            cmdMenu.Show(false);
            itemMenu.Show(false);
            msgText.text = "";
            SetEnemy(mon);
            SetPlayerBars(pl);
            RefreshStats(pl);
            playerTitle.text = pl.Name;
            playerLv.text = "Lv." + pl.Level;
            buffText.text = BuffString(pl.AtkCharges, pl.DefCharges);
            regionText.text = "【" + r.Name + "】  " + (session.EncounterIdx + 1) + " / " + r.EncounterCount + " 戦目";
            AudioKit.PlayBgm(mon.IsBoss ? "bgm_boss" : "bgm_field");

            // 地方の最初の戦いでは、主人公も左から走ってくる
            if (session.EncounterIdx == 0)
            {
                StartCoroutine(Tween(0.7f, t => heroOff.x = Mathf.Lerp(-640f, 0f, 1f - (1f - t) * (1f - t))));
            }

            yield return EnemyEnter(mon);
            yield return PlayMessages(battle.Start(), false);

            while (!battle.IsFinished)
            {
                yield return CommandPhase();
                List<Msg> list = pendingList;
                yield return PlayMessages(list, battle.IsFinished);
            }

            lastWon = battle.IsWon;
            if (lastWon)
            {
                AudioKit.Play(Sfx.Win);
                yield return new WaitForSeconds(0.7f);
            }
        }

        static string BuffString(int atk, int def)
        {
            string b = "";
            if (atk > 0) b += "力 ×" + atk + "  ";
            if (def > 0) b += "守 ×" + def;
            return b;
        }

        void SetEnemy(Monster m)
        {
            enemyIsBoss = m.IsBoss;
            enemyColor = UIKit.Rgb(m.ColorRgb);
            enemyImg.sprite = SpriteBank.ForMonster(m);
            UIKit.Feet(enemyRt, EnemyX, EnemyFeet, EnemySize, EnemySize);
            enemyName.text = m.Name;
            bossTag.gameObject.SetActive(m.IsBoss);
            eMax = m.MaxHp;
            eHpTarget = m.Hp;
            eHpDisp = m.Hp;
            enemyAlpha = 0f;
            enemyScale = 1f;
            enemyTint = 0f;
            enemyAngle = 0f;
            enemyDeform = Vector2.one;
            enemyOff = new Vector2(640f, 0f);
            chargingAura = false;
            SetEnemyVisible(true);
        }

        void SetEnemyVisible(bool on)
        {
            enemyImg.gameObject.SetActive(on);
            enemyShadow.gameObject.SetActive(on);
            enemyAura.gameObject.SetActive(on);
            for (int i = 0; i < enemyPlat.Length; i++) enemyPlat[i].gameObject.SetActive(on);
            enemyBox.gameObject.SetActive(on);
        }

        void SetPlayerBars(Player p)
        {
            pMax = p.MaxHp;
            pHpTarget = p.Hp;
            pHpDisp = p.Hp;
        }

        void RefreshStats(Player p)
        {
            statsText.text = "ATK " + p.Atk + "   DEF " + p.Def;
            expBar.Set(p.ExpToNext > 0 ? (float)p.Exp / p.ExpToNext : 0f);
        }

        void ResetHero()
        {
            heroOff = Vector2.zero;
            heroTint = 0f;
            heroAngle = 0f;
            heroAlpha = 1f;
        }

        IEnumerator EnemyEnter(Monster m)
        {
            enemyAlpha = 1f;
            AudioKit.Play(Sfx.Move);
            yield return Tween(0.55f, t => enemyOff.x = Mathf.Lerp(640f, 0f, 1f - (1f - t) * (1f - t)));
            // 着地のぷにっとした動き
            StartCoroutine(Tween(0.3f, t =>
            {
                float k = Mathf.Sin(t * Mathf.PI);
                enemyDeform = new Vector2(1f + 0.12f * k, 1f - 0.12f * k);
            }));
            if (m.IsBoss)
            {
                AudioKit.Play(Sfx.Warn);
                fx.Shake(12f, 0.4f);
                fx.Flash(new Color(1f, 0.2f, 0.1f, 1f), 0.3f, 0.5f);
                fx.Ring(EnemyX, EnemyFeet - EnemySize * 0.4f, new Color(1f, 0.4f, 0.2f, 0.9f), 560f, 0.6f);
            }
        }

        // ---- コマンド選び ----

        IEnumerator CommandPhase()
        {
            pendingList = null;
            Player pl = battle.Player;
            RefreshStats(pl);
            string[] cmdLabels = { "攻撃", "道具" };

            while (pendingList == null)
            {
                msgText.text = battle.IsCharging
                    ? battle.Monster.Name + "は力をためている…！\n" + pl.Name + "は どうする？"
                    : pl.Name + "は どうする？";
                itemMenu.Show(false);
                cmdMenu.Show(true);
                yield return RunMenu(cmdMenu, cmdLabels, null, cmdSel, false, null);
                cmdSel = menuResult;

                if (menuResult == 0)
                {
                    cmdMenu.Show(false);
                    pendingList = battle.PlayerAttack();
                    break;
                }

                // 道具
                cmdMenu.Show(false);
                itemMenu.Show(true);
                bool first = true;
                while (pendingList == null)
                {
                    int n = ItemInfo.All.Length;
                    string[] labels = new string[n + 1];
                    bool[] enabled = new bool[n + 1];
                    for (int i = 0; i < n; i++)
                    {
                        Item it = ItemInfo.All[i];
                        labels[i] = ItemInfo.Label(it) + "  ×" + pl.Count(it);
                        enabled[i] = pl.Count(it) > 0;
                    }
                    labels[n] = "もどる";
                    enabled[n] = true;
                    itemHp.text = "HP  " + pl.Hp + " / " + pl.MaxHp;

                    if (first)
                    {
                        ShowItemDescription(itemSel);
                        first = false;
                    }
                    yield return RunMenu(itemMenu, labels, enabled, itemSel, true, ShowItemDescription);
                    itemSel = menuSel;

                    if (menuResult == -1 || menuResult == n) break;   // もどる

                    Item chosen = ItemInfo.All[menuResult];
                    string why = battle.CannotUse(chosen);
                    if (why != null)
                    {
                        AudioKit.Play(Sfx.Cancel);
                        msgText.text = why;
                        continue;
                    }
                    itemMenu.Show(false);
                    pendingList = battle.UseItem(chosen);
                }
            }
            cmdMenu.Show(false);
            itemMenu.Show(false);
        }

        void ShowItemDescription(int index)
        {
            if (index >= 0 && index < ItemInfo.All.Length) msgText.text = ItemInfo.Description(ItemInfo.All[index]);
            else msgText.text = "戦いにもどる。";
        }

        IEnumerator RunMenu(Menu menu, string[] labels, bool[] enabled, int start, bool allowCancel, System.Action<int> onMove)
        {
            int n = labels.Length;
            int cols = menu.Cols;
            int sel = Mathf.Clamp(start, 0, n - 1);
            menuResult = -2;
            menu.Set(labels, enabled, sel);
            // 1行しかないメニューは、上下キーでも左右と同じように動かせる
            int vertStep = (cols > 1 && n <= cols) ? 1 : cols;
            while (true)
            {
                yield return null;
                int before = sel;
                if (InputKit.Pressed(GameKey.Up)) sel = (sel - vertStep + n) % n;
                else if (InputKit.Pressed(GameKey.Down)) sel = (sel + vertStep) % n;
                else if (cols > 1 && InputKit.Pressed(GameKey.Left)) sel = (sel - 1 + n) % n;
                else if (cols > 1 && InputKit.Pressed(GameKey.Right)) sel = (sel + 1) % n;
                if (sel != before)
                {
                    AudioKit.Play(Sfx.Move);
                    menu.Set(labels, enabled, sel);
                    if (onMove != null) onMove(sel);
                }
                if (InputKit.Pressed(GameKey.Confirm))
                {
                    AudioKit.Play(Sfx.Confirm);
                    menuResult = sel;
                    menuSel = sel;
                    yield break;
                }
                if (allowCancel && InputKit.Pressed(GameKey.Cancel))
                {
                    AudioKit.Play(Sfx.Cancel);
                    menuResult = -1;
                    menuSel = sel;
                    yield break;
                }
            }
        }

        // ---- メッセージ表示 ----

        IEnumerator PlayMessages(List<Msg> list, bool confirmLast)
        {
            for (int i = 0; i < list.Count; i++)
            {
                Msg m = list[i];
                ApplyMsg(m);
                yield return TypeText(m.Text);
                bool last = i == list.Count - 1;
                yield return WaitNext(confirmLast && last ? 0f : AutoAdvance, true);
            }
            if (list.Count > 0)
            {
                Msg end = list[list.Count - 1];
                pHpTarget = end.PHp;
                pMax = end.PMax;
                eHpTarget = end.EHp;
                eMax = end.EMax;
            }
        }

        IEnumerator TypeText(string s)
        {
            msgText.text = "";
            float c = 0f;
            int n = s.Length;
            while (c < n)
            {
                yield return null;
                if (InputKit.Pressed(GameKey.Confirm)) break;
                c += 55f * Time.deltaTime;
                msgText.text = s.Substring(0, Mathf.Min(n, (int)c));
            }
            msgText.text = s;
        }

        /// <summary>Enter待ち。auto が 0 なら押すまで待ち、0 より大きければその秒数で自動的に進む。</summary>
        IEnumerator WaitNext(float auto, bool showArrow)
        {
            float t = 0f;
            arrowOn = showArrow;
            while (true)
            {
                yield return null;
                t += Time.deltaTime;
                if (InputKit.Pressed(GameKey.Confirm)) break;
                if (auto > 0f && t >= auto) break;
            }
            arrowOn = false;
        }

        // ---- メッセージに合わせた演出 ----

        void ApplyMsg(Msg m)
        {
            playerLv.text = "Lv." + m.PLv;
            buffText.text = BuffString(m.PAtkCharges, m.PDefCharges);
            chargingAura = m.Charging;
            if (m.Effect == Fx.None)
            {
                pHpTarget = m.PHp;
                pMax = m.PMax;
                eHpTarget = m.EHp;
                eMax = m.EMax;
                if (m.Charging && m.Text.Contains("力をためている"))
                {
                    AudioKit.Play(Sfx.Warn);
                    fx.Shake(5f, 0.3f);
                    fx.Flash(new Color(1f, 0.2f, 0.1f, 1f), 0.2f, 0.4f);
                    StartCoroutine(Tween(0.4f, t =>
                    {
                        float k = Mathf.Sin(t * Mathf.PI);
                        enemyDeform = new Vector2(1f + 0.1f * k, 1f + 0.1f * k);
                    }));
                }
            }
            StartCoroutine(Anim(m));
        }

        IEnumerator Anim(Msg m)
        {
            switch (m.Effect)
            {
                case Fx.EnemyHit: yield return AnimEnemyHit(m); break;
                case Fx.PlayerHit: yield return AnimPlayerHit(m); break;
                case Fx.Heal: yield return AnimHeal(m); break;
                case Fx.BuffAtk: yield return AnimBuff(m, new Color(1f, 0.6f, 0.2f, 1f)); break;
                case Fx.BuffDef: yield return AnimBuff(m, new Color(0.4f, 0.7f, 1f, 1f)); break;
                case Fx.EnemyDown: yield return AnimEnemyDown(m); break;
                case Fx.PlayerDown: yield return AnimPlayerDown(m); break;
                case Fx.LevelUp: yield return AnimLevelUp(m); break;
            }
        }

        Vector2 HeroCenter() { return new Vector2(HeroX, HeroFeet - HeroSize * 0.45f); }
        Vector2 EnemyCenter() { return new Vector2(EnemyX, EnemyFeet - EnemySize * 0.5f); }

        /// <summary>敵の口もとの位置（ブレスや玉が出る場所）。</summary>
        Vector2 MouthPos()
        {
            Vector2 c = EnemyCenter();
            return new Vector2(c.x - EnemySize * 0.3f + enemyOff.x, c.y - EnemySize * 0.06f + enemyOff.y);
        }

        // ---- 主人公の攻撃 ----

        IEnumerator AnimEnemyHit(Msg m)
        {
            Vector2 ec = EnemyCenter();
            bool crit = m.Strong;
            AudioKit.Play(Sfx.Move);
            // 敵（右上）に向かって斜めに飛び込む
            yield return Tween(0.12f, t => heroOff = new Vector2(Mathf.Lerp(0f, 200f, t * t), Mathf.Lerp(0f, -110f, t * t)));

            eHpTarget = m.EHp;
            eMax = m.EMax;
            AudioKit.Play(crit ? Sfx.Crit : Sfx.Hit);
            fx.Slash(ec.x, ec.y, Color.white, crit ? 360f : 260f);
            fx.Burst(ec.x, ec.y, crit ? Gold : Color.white, crit ? 28 : 14, crit ? 560f : 380f);
            fx.Pop(m.Value.ToString(), ec.x, ec.y - 80f, crit ? Gold : Color.white, crit ? 80 : 58);
            fx.Shake(crit ? 16f : 7f, crit ? 0.35f : 0.2f);
            if (crit)
            {
                fx.Flash(Color.white, 0.45f, 0.25f);
                fx.Ring(ec.x, ec.y, Gold, 420f, 0.45f);
            }
            StartCoroutine(Tween(0.35f, t => enemyTint = 1f - t));
            // 敵はつぶれて、ふるえて、もとにもどる
            StartCoroutine(Tween(0.4f, t =>
            {
                float k = 1f - t;
                enemyDeform = new Vector2(1f + 0.16f * k, 1f - 0.2f * k);
                enemyOff = new Vector2(34f * k * Mathf.Cos(t * 18f), 0f);
            }));
            yield return Tween(0.24f, t => heroOff = new Vector2(Mathf.Lerp(200f, 0f, t), Mathf.Lerp(-110f, 0f, t)));
        }

        // ---- 敵の攻撃（モンスターごとに動きが変わる） ----

        IEnumerator AnimPlayerHit(Msg m)
        {
            Monster mon = battle.Monster;
            bool big = m.Strong;
            Color col = UIKit.Rgb(mon.AttackColor);
            string style = mon.AttackStyle;
            Vector2 hc = HeroCenter();

            yield return EnemyAttackMotion(mon, col, big);

            // ---- 命中 ----
            pHpTarget = m.PHp;
            pMax = m.PMax;
            AudioKit.Play(Sfx.Hurt);
            bool contact = IsContact(style);
            if (style == "claw") fx.Claws(hc.x, hc.y, Color.white, big ? 400f : 300f);
            else if (contact) fx.Slash(hc.x, hc.y, new Color(1f, 0.45f, 0.4f, 1f), big ? 380f : 260f);
            fx.Burst(hc.x, hc.y, col, big ? 30 : 16, big ? 560f : 400f);
            fx.Ring(hc.x, hc.y, col, big ? 460f : 320f, 0.45f);
            fx.Pop(m.Value.ToString(), hc.x, hc.y - 90f, new Color(1f, 0.55f, 0.5f, 1f), big ? 76 : 56);
            fx.Shake(big ? 22f : 10f, big ? 0.45f : 0.25f);
            fx.Flash(contact ? new Color(1f, 0.1f, 0.1f, 1f) : col, big ? 0.5f : 0.3f, 0.3f);
            StartCoroutine(Tween(0.4f, t => heroTint = 1f - t));
            StartCoroutine(Recoil(true, -42f));

            yield return EnemyReturn();
        }

        static bool IsContact(string style)
        {
            switch (style)
            {
                case "fire":
                case "ice":
                case "water":
                case "poison":
                case "wind":
                case "spirit":
                case "shoot":
                case "stomp":
                case "roar":
                case "swirl":
                    return false;
                default:
                    return true;
            }
        }

        /// <summary>敵の攻撃の動き。命中する瞬間まで進めたら戻る。</summary>
        IEnumerator EnemyAttackMotion(Monster mon, Color col, bool big)
        {
            switch (mon.AttackStyle)
            {
                case "fire": yield return AttackBreath(0, col, big); break;
                case "ice": yield return AttackBreath(1, col, big); break;
                case "water": yield return AttackBreath(2, col, big); break;
                case "poison":
                case "wind":
                case "spirit": yield return AttackBreath(3, col, big); break;
                case "shoot": yield return AttackShoot(col, big); break;
                case "stomp": yield return AttackStomp(col, big); break;
                case "roar": yield return AttackRoar(col, big); break;
                case "swirl": yield return AttackSwirl(col, big); break;
                case "claw": yield return AttackLunge(big ? 300f : 230f, big ? 90f : 70f); break;
                default: yield return AttackLunge(big ? 330f : 250f, big ? 90f : 70f); break;
            }
        }

        /// <summary>体当たり・ひっかき：ためてから、主人公のほうへ飛び込む。</summary>
        IEnumerator AttackLunge(float reach, float drop)
        {
            AudioKit.Play(Sfx.Move);
            yield return Tween(0.16f, t =>
            {
                enemyOff = new Vector2(Mathf.Lerp(0f, 40f, t), 0f);
                enemyDeform = new Vector2(Mathf.Lerp(1f, 1.1f, t), Mathf.Lerp(1f, 0.88f, t));
            });
            AudioKit.Play(Sfx.Whoosh);
            yield return Tween(0.12f, t =>
            {
                float e = t * t;
                enemyOff = new Vector2(Mathf.Lerp(40f, -reach, e), Mathf.Lerp(0f, drop, e));
                enemyDeform = new Vector2(Mathf.Lerp(1.1f, 0.92f, t), Mathf.Lerp(0.88f, 1.08f, t));
            });
        }

        /// <summary>ブレス：のけぞって、口から炎・氷・水などを吐く。</summary>
        IEnumerator AttackBreath(int kind, Color col, bool big)
        {
            Vector2 hc = HeroCenter();
            yield return Tween(0.3f, t =>
            {
                enemyAngle = Mathf.Lerp(0f, -9f, t);
                enemyDeform = new Vector2(Mathf.Lerp(1f, 1.08f, t), Mathf.Lerp(1f, 0.92f, t));
                enemyOff = new Vector2(Mathf.Lerp(0f, 30f, t), 0f);
            });
            Vector2 mouth = MouthPos();
            fx.Ring(mouth.x, mouth.y, col, 170f, 0.3f);
            AudioKit.Play(Sfx.Whoosh);
            float dur = big ? 0.8f : 0.55f;
            fx.Stream(mouth, hc, col, kind, dur, big ? 46 : 28, big ? 60f : 36f);
            float total = dur * 0.6f + 0.2f;
            // はいている間、体をふるわせる
            StartCoroutine(Tween(total - 0.05f, t =>
            {
                enemyDeform = new Vector2(1.08f + 0.03f * Mathf.Sin(t * total * 40f), 0.92f);
                enemyAngle = -9f + Mathf.Sin(t * total * 30f) * 1.5f;
            }));
            yield return new WaitForSeconds(total);
        }

        /// <summary>玉を投げる：ためてから、弧を描く玉を飛ばす。</summary>
        IEnumerator AttackShoot(Color col, bool big)
        {
            Vector2 hc = HeroCenter();
            yield return Tween(0.22f, t =>
            {
                enemyDeform = new Vector2(Mathf.Lerp(1f, 1.1f, t), Mathf.Lerp(1f, 0.88f, t));
                enemyAngle = Mathf.Lerp(0f, -6f, t);
            });
            Vector2 mouth = MouthPos();
            AudioKit.Play(Sfx.Whoosh);
            StartCoroutine(Tween(0.2f, t =>
            {
                enemyDeform = new Vector2(Mathf.Lerp(1.1f, 0.94f, t), Mathf.Lerp(0.88f, 1.06f, t));
                enemyAngle = Mathf.Lerp(-6f, 3f, t);
            }));
            yield return fx.Shot(mouth, hc, col, big ? 60f : 42f, 150f, 0.42f);
        }

        /// <summary>踏みつけ：ジャンプして着地し、衝撃波が地面をはう。</summary>
        IEnumerator AttackStomp(Color col, bool big)
        {
            AudioKit.Play(Sfx.Move);
            yield return Tween(0.14f, t =>
            {
                enemyDeform = new Vector2(Mathf.Lerp(1f, 1.12f, t), Mathf.Lerp(1f, 0.85f, t));
            });
            float landX = -190f;
            yield return Tween(0.4f, t =>
            {
                enemyOff = new Vector2(landX * t, -190f * Mathf.Sin(t * Mathf.PI));
                float s = Mathf.Sin(t * Mathf.PI);
                enemyDeform = new Vector2(1.12f - 0.17f * s, 0.85f + 0.3f * s);
            });
            enemyDeform = new Vector2(1.18f, 0.82f);
            AudioKit.Play(Sfx.Hit);
            Vector2 land = new Vector2(EnemyX + landX, EnemyFeet - 6f);
            fx.Burst(land.x, land.y, new Color(0.75f, 0.65f, 0.5f, 1f), big ? 30 : 18, 340f);
            fx.Shake(big ? 16f : 9f, 0.3f);
            fx.Shock(land, new Vector2(HeroX, HeroFeet - 24f), col, 4, 0.07f);
            yield return new WaitForSeconds(0.3f);
        }

        /// <summary>ほえる：体をふくらませ、衝撃波を放つ。</summary>
        IEnumerator AttackRoar(Color col, bool big)
        {
            Vector2 hc = HeroCenter();
            AudioKit.Play(Sfx.Warn);
            yield return Tween(0.3f, t =>
            {
                enemyDeform = new Vector2(Mathf.Lerp(1f, 1.2f, t), Mathf.Lerp(1f, 1.2f, t));
                enemyAngle = Mathf.Lerp(0f, -5f, t);
            });
            Vector2 mouth = MouthPos();
            fx.Shake(big ? 12f : 7f, 0.5f);
            fx.Ring(mouth.x, mouth.y, col, 420f, 0.5f);
            fx.Shock(mouth, hc, col, 5, 0.07f);
            AudioKit.Play(Sfx.Whoosh);
            yield return new WaitForSeconds(0.45f);
        }

        /// <summary>渦：ひと跳ねして、相手のまわりに葉っぱや花びらの渦を起こす。</summary>
        IEnumerator AttackSwirl(Color col, bool big)
        {
            Vector2 hc = HeroCenter();
            yield return Tween(0.25f, t => enemyOff = new Vector2(0f, -34f * Mathf.Sin(t * Mathf.PI)));
            AudioKit.Play(Sfx.Whoosh);
            fx.Swirl(hc, col, 0.7f, big ? 30 : 18);
            yield return new WaitForSeconds(0.65f);
        }

        IEnumerator EnemyReturn()
        {
            Vector2 o = enemyOff;
            Vector2 d = enemyDeform;
            float a = enemyAngle;
            yield return Tween(0.25f, t =>
            {
                enemyOff = Vector2.Lerp(o, Vector2.zero, t);
                enemyDeform = Vector2.Lerp(d, Vector2.one, t);
                enemyAngle = Mathf.Lerp(a, 0f, t);
            });
        }

        // ---- そのほかの演出 ----

        IEnumerator AnimHeal(Msg m)
        {
            Vector2 hc = HeroCenter();
            pHpTarget = m.PHp;
            pMax = m.PMax;
            Color green = new Color(0.4f, 1f, 0.55f, 1f);
            AudioKit.Play(Sfx.Heal);
            fx.Rise(hc.x, hc.y + 70f, green, 18);
            fx.Ring(hc.x, hc.y, new Color(0.4f, 1f, 0.55f, 0.8f), 340f, 0.6f);
            fx.Pop("+" + m.Value, hc.x, hc.y - 100f, green, 60);
            yield return null;
        }

        IEnumerator AnimBuff(Msg m, Color c)
        {
            Vector2 hc = HeroCenter();
            AudioKit.Play(Sfx.Buff);
            fx.Rise(hc.x, hc.y + 70f, c, 20);
            fx.Ring(hc.x, hc.y, UIKit.WithAlpha(c, 0.9f), 400f, 0.6f);
            fx.Flash(c, 0.15f, 0.35f);
            yield return Tween(0.3f, t => heroOff.y = -22f * Mathf.Sin(t * Mathf.PI));
        }

        IEnumerator AnimEnemyDown(Msg m)
        {
            Vector2 ec = EnemyCenter();
            bool boss = m.Strong;
            eHpTarget = m.EHp;
            eMax = m.EMax;
            AudioKit.Play(Sfx.Down);
            fx.Flash(Color.white, boss ? 0.7f : 0.45f, 0.5f);
            fx.Shake(boss ? 20f : 9f, boss ? 0.6f : 0.4f);
            fx.Burst(ec.x, ec.y, enemyColor, boss ? 64 : 30, boss ? 760f : 600f);
            fx.Burst(ec.x, ec.y, Gold, boss ? 30 : 10, 500f);
            fx.Ring(ec.x, ec.y, Color.white, boss ? 700f : 480f, 0.7f);
            chargingAura = false;
            yield return Tween(0.9f, t =>
            {
                enemyAlpha = 1f - t;
                enemyScale = Mathf.Lerp(1f, 0.7f, t);
                enemyOff = new Vector2(0f, t * 40f);
            });
            enemyAlpha = 0f;
        }

        IEnumerator AnimPlayerDown(Msg m)
        {
            AudioKit.Play(Sfx.Down);
            fx.Shake(12f, 0.5f);
            fx.Flash(new Color(0.3f, 0f, 0f, 1f), 0.5f, 0.6f);
            yield return Tween(0.8f, t =>
            {
                heroAngle = -88f * t;
                heroAlpha = 1f - 0.5f * t;
            });
        }

        IEnumerator AnimLevelUp(Msg m)
        {
            Vector2 hc = HeroCenter();
            AudioKit.Play(Sfx.LevelUp);
            fx.Ring(hc.x, hc.y, Gold, 460f, 0.6f);
            fx.Rise(hc.x, hc.y + 80f, Gold, 24);
            fx.Pop("LEVEL UP!", hc.x, hc.y - 150f, Gold, 60);
            fx.Flash(Gold, 0.25f, 0.4f);
            pHpTarget = m.PHp;
            pMax = m.PMax;
            RefreshStats(battle.Player);
            yield return Tween(0.4f, t => heroOff.y = -32f * Mathf.Sin(t * Mathf.PI));
        }

        IEnumerator Recoil(bool hero, float dx)
        {
            yield return Tween(0.06f, t => SetOffX(hero, dx * t));
            yield return Tween(0.25f, t => SetOffX(hero, dx * (1f - t)));
        }

        void SetOffX(bool hero, float x)
        {
            if (hero) heroOff.x = x;
            else enemyOff.x = x;
        }

        IEnumerator Tween(float dur, System.Action<float> step)
        {
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                step(Mathf.Clamp01(t / dur));
                yield return null;
            }
            step(1f);
        }

        // ============================================================
        // 各種の画面
        // ============================================================

        RectTransform NewScreen(float dimAlpha)
        {
            RectTransform root = UIKit.Obj(screens, "Screen");
            UIKit.Stretch(root);
            CanvasGroup g = root.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0f;
            Image dim = UIKit.Box(root, "Dim", new Color(0.02f, 0.03f, 0.08f, dimAlpha));
            UIKit.Stretch(dim.rectTransform);
            return root;
        }

        IEnumerator FadeScreen(RectTransform screen, float to, float dur)
        {
            CanvasGroup g = screen.GetComponent<CanvasGroup>();
            float from = g.alpha;
            yield return Tween(dur, t => g.alpha = Mathf.Lerp(from, to, t));
        }

        IEnumerator CloseScreen(RectTransform screen)
        {
            yield return FadeScreen(screen, 0f, 0.3f);
            Destroy(screen.gameObject);
        }

        Text Title(Transform parent, string s, int size, Color color, float y, float h)
        {
            Text t = UIKit.TxtAt(parent, "T", s, size, color, TextAnchor.MiddleCenter, true, 0f, y, W, h);
            Outline ol = t.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0f, 0f, 0.7f);
            ol.effectDistance = new Vector2(3f, -3f);
            return t;
        }

        // ---- タイトル ----

        IEnumerator TitleScreen()
        {
            hud.gameObject.SetActive(false);
            SetEnemyVisible(false);
            backdrop.Build(regions[0]);
            RefreshPlatforms();
            ConfigureMotes(regions[0]);
            ResetHero();
            AudioKit.PlayBgm("bgm_title");

            RectTransform s = NewScreen(0.3f);
            titleText = Title(s, "地方討伐録", 128, Gold, 100f, 160f);
            Title(s, "〜 日本八地方、制覇の旅 〜", 32, Color.white, 262f, 44f);
            Menu menu = new Menu(s, "TitleMenu", 480f, 420f, 320f, 210f, 3, 58f, 20f, 34);
            UIKit.TxtAt(s, "Hint", "↑↓：えらぶ　　Enter：決定", 22, new Color(0.85f, 0.9f, 1f, 1f),
                TextAnchor.MiddleCenter, false, 0f, 660f, W, 30f);

            yield return FadeScreen(s, 1f, 0.5f);

            string[] labels = { "はじめる", "あそびかた", "おわる" };
            int sel = 0;
            while (true)
            {
                yield return RunMenu(menu, labels, null, sel, false, null);
                sel = menuResult;
                if (sel == 0) break;
                if (sel == 1)
                {
                    yield return HowToPlay(s);
                }
                else
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                }
            }

            AudioKit.Play(Sfx.Start);
            titleText = null;
            yield return CloseScreen(s);
        }

        IEnumerator HowToPlay(RectTransform parent)
        {
            RectTransform p = UIKit.Panel(parent, "HowTo", 120f, 70f, 1040f, 580f);
            UIKit.TxtAt(p, "H", "あそびかた", 38, Gold, TextAnchor.MiddleLeft, true, 36f, 18f, 600f, 52f);
            string body =
                "・↑↓←→ で選んで Enter で決定。Esc / X で戻る。（W A S D・Space・Z でも操作できる）\n" +
                "・各地方のモンスターを倒し、最後のボスを倒すと、その地方を制覇できる。\n" +
                "・「攻撃」…ときどき会心の一撃が出る。\n" +
                "・「道具」…HPの回復や、攻撃・防御のパワーアップ。使うとターンを消費する。\n" +
                "・ボスが「力をためている」ときは、次の攻撃が強攻撃！　備えよう。\n" +
                "・負けても大丈夫。レベルは引き継いで、その地方の最初からやり直せる。\n" +
                "・8つの地方をすべて制覇すれば、ゲームクリア！";
            UIKit.TxtAt(p, "Body", body, 28, Color.white, TextAnchor.UpperLeft, false, 36f, 86f, 970f, 420f);
            UIKit.TxtAt(p, "Close", "Enter：もどる", 22, new Color(0.85f, 0.9f, 1f, 1f), TextAnchor.MiddleRight, false, 700f, 530f, 310f, 30f);
            AudioKit.Play(Sfx.Confirm);
            yield return null;
            while (!InputKit.Pressed(GameKey.Confirm) && !InputKit.Pressed(GameKey.Cancel)) yield return null;
            AudioKit.Play(Sfx.Cancel);
            Destroy(p.gameObject);
            yield return null;
        }

        // ---- 地方の紹介 ----

        IEnumerator RegionBanner(Region r)
        {
            RectTransform s = NewScreen(0.4f);
            Image band = UIKit.Box(s, "Band", new Color(0f, 0f, 0f, 0.6f));
            UIKit.TL(band.rectTransform, 0f, 210f, W, 270f);
            Image l1 = UIKit.Box(s, "L1", UIKit.WithAlpha(Gold, 0.9f));
            UIKit.TL(l1.rectTransform, 0f, 210f, W, 3f);
            Image l2 = UIKit.Box(s, "L2", UIKit.WithAlpha(Gold, 0.9f));
            UIKit.TL(l2.rectTransform, 0f, 477f, W, 3f);

            int no = session.RegionIdx + 1;
            UIKit.TxtAt(s, "No", "第 " + no + " 章  /  全 " + regions.Count + " 地方", 30, Gold,
                TextAnchor.MiddleCenter, true, 0f, 226f, W, 40f);
            Text nameT = Title(s, r.Name, 96, Color.white, 262f, 120f);
            UIKit.TxtAt(s, "Desc", r.Description, 30, new Color(0.9f, 0.95f, 1f, 1f),
                TextAnchor.MiddleCenter, false, 0f, 396f, W, 44f);

            // 進行度の丸
            int count = regions.Count;
            for (int i = 0; i < count; i++)
            {
                Color c = i < session.RegionIdx ? Gold
                        : i == session.RegionIdx ? Color.white
                        : new Color(0.4f, 0.43f, 0.5f, 1f);
                float size = i == session.RegionIdx ? 34f : 26f;
                Image dot = UIKit.Img(s, "Dot" + i, UIKit.Circle, c);
                UIKit.Center(dot.rectTransform, 640f + (i - (count - 1) * 0.5f) * 64f, 560f, size, size);
            }
            UIKit.TxtAt(s, "Go", "Enter：出発", 26, Color.white, TextAnchor.MiddleCenter, false, 0f, 616f, W, 34f);

            AudioKit.Play(Sfx.Start);
            yield return FadeScreen(s, 1f, 0.4f);
            yield return Tween(0.5f, t =>
            {
                float k = Mathf.Lerp(1.5f, 1f, 1f - (1f - t) * (1f - t));
                nameT.rectTransform.localScale = new Vector3(k, k, 1f);
            });
            yield return null;
            yield return WaitNext(0f, false);
            yield return CloseScreen(s);
        }

        // ---- 地方クリア ----

        IEnumerator ClearScreen(Region r, List<string> lines)
        {
            AudioKit.Play(Sfx.Win);
            RectTransform s = NewScreen(0.6f);
            Title(s, "地方制覇！", 100, Gold, 90f, 130f);
            UIKit.TxtAt(s, "Lines", string.Join("\n", lines.ToArray()), 32, Color.white,
                TextAnchor.UpperCenter, false, 140f, 260f, 1000f, 220f);
            if (!session.AllCleared)
            {
                UIKit.TxtAt(s, "Next", "次の地方：" + session.CurrentRegion.Name, 34, Gold,
                    TextAnchor.MiddleCenter, true, 0f, 500f, W, 48f);
            }
            UIKit.TxtAt(s, "Go", "Enter：すすむ", 26, Color.white, TextAnchor.MiddleCenter, false, 0f, 620f, W, 34f);
            yield return FadeScreen(s, 1f, 0.4f);
            fx.Ring(640f, 220f, Gold, 900f, 0.9f);
            fx.Burst(640f, 200f, Gold, 40, 800f);
            yield return null;
            yield return WaitNext(0f, false);
            yield return CloseScreen(s);
        }

        // ---- 敗北 ----

        IEnumerator GameOverScreen()
        {
            AudioKit.PlayBgm("");
            AudioKit.Play(Sfx.Lose);
            hud.gameObject.SetActive(false);
            SetEnemyVisible(false);
            RectTransform s = NewScreen(0.78f);
            Title(s, "敗北…", 110, new Color(1f, 0.45f, 0.4f, 1f), 110f, 150f);
            UIKit.TxtAt(s, "Msg", "レベルは引き継がれる。\nこの地方の最初から、もう一度挑戦できる。", 32, Color.white,
                TextAnchor.MiddleCenter, false, 0f, 290f, W, 100f);
            Menu menu = new Menu(s, "GameOverMenu", 410f, 430f, 460f, 150f, 2, 56f, 18f, 32);
            yield return FadeScreen(s, 1f, 0.5f);
            string[] labels = { "もう一度挑戦する", "タイトルへもどる" };
            yield return RunMenu(menu, labels, null, 0, false, null);
            toTitle = menuResult == 1;
            yield return CloseScreen(s);
        }

        // ---- エンディング ----

        IEnumerator EndingScreen()
        {
            hud.gameObject.SetActive(false);
            SetEnemyVisible(false);
            AudioKit.PlayBgm("");
            AudioKit.Play(Sfx.Win);
            RectTransform s = NewScreen(0.55f);
            Title(s, "日本全国、制覇！", 100, Gold, 80f, 130f);
            Title(s, "GAME CLEAR", 44, Color.white, 214f, 60f);
            string lv = session.Player.Level.ToString();
            UIKit.TxtAt(s, "Result", "到達レベル： Lv." + lv + "\n\nプレイしてくれて、ありがとう！", 34, Color.white,
                TextAnchor.UpperCenter, false, 0f, 320f, W, 200f);
            UIKit.TxtAt(s, "Team", TeamNote, 28, new Color(0.85f, 0.9f, 1f, 1f), TextAnchor.MiddleCenter, false, 0f, 560f, W, 40f);
            UIKit.TxtAt(s, "Go", "Enter：タイトルへ", 24, Color.white, TextAnchor.MiddleCenter, false, 0f, 640f, W, 32f);
            yield return FadeScreen(s, 1f, 0.6f);
            for (int i = 0; i < 4; i++)
            {
                fx.Burst(200f + i * 290f, 160f + (i % 2) * 60f, Gold, 36, 700f);
                fx.Ring(200f + i * 290f, 160f + (i % 2) * 60f, Gold, 420f, 0.7f);
                yield return new WaitForSeconds(0.3f);
            }
            yield return null;
            yield return WaitNext(0f, false);
            yield return CloseScreen(s);
        }
    }

    /// <summary>カーソル付きのメニュー。columns を 2 にすると横に並ぶ（「攻撃」「道具」など）。</summary>
    public sealed class Menu
    {
        public readonly RectTransform Root;
        public readonly int Cols;
        readonly Text[] rows;
        readonly Image cursor;
        readonly float rowH;
        readonly float colW;
        readonly float top;

        static readonly Color Gold = new Color(1f, 0.84f, 0.29f, 1f);

        public Menu(Transform parent, string name, float x, float y, float w, float h, int maxItems,
                    float rowHeight, float topPad, int fontSize)
            : this(parent, name, x, y, w, h, maxItems, rowHeight, topPad, fontSize, 1)
        {
        }

        public Menu(Transform parent, string name, float x, float y, float w, float h, int maxItems,
                    float rowHeight, float topPad, int fontSize, int columns)
        {
            Root = UIKit.Panel(parent, name, x, y, w, h);
            Cols = Mathf.Max(1, columns);
            rowH = rowHeight;
            top = topPad;
            colW = (w - 40f) / Cols;
            rows = new Text[maxItems];
            for (int i = 0; i < maxItems; i++)
            {
                int col = i % Cols;
                int row = i / Cols;
                rows[i] = UIKit.TxtAt(Root, "Row" + i, "", fontSize, Color.white, TextAnchor.MiddleLeft, true,
                    64f + col * colW, top + row * rowH, colW - 50f, rowH);
            }
            cursor = UIKit.Img(Root, "Cursor", UIKit.Triangle, Gold);
            UIKit.Center(cursor.rectTransform, 34f, top + rowH * 0.5f, 26f, 26f);
            cursor.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f);
        }

        public void Show(bool on)
        {
            Root.gameObject.SetActive(on);
        }

        public void Set(string[] labels, bool[] enabled, int sel)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                bool has = i < labels.Length;
                rows[i].gameObject.SetActive(has);
                if (!has) continue;
                rows[i].text = labels[i];
                bool en = enabled == null || enabled[i];
                rows[i].color = i == sel ? Gold : (en ? Color.white : new Color(0.5f, 0.52f, 0.6f, 1f));
            }
            int col = sel % Cols;
            int row = sel / Cols;
            UIKit.Center(cursor.rectTransform, 34f + col * colW, top + row * rowH + rowH * 0.5f, 26f, 26f);
        }
    }
}
