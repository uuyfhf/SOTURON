import java.awt.*;
import java.awt.geom.AffineTransform;
import java.awt.geom.Ellipse2D;
import java.awt.geom.Path2D;
import java.awt.geom.Point2D;
import java.awt.geom.RoundRectangle2D;
import java.util.List;

/** 画面の描画だけを担当する。ゲームの数値は変更しない */
public class Renderer {
    private static final Font F_TITLE = new Font(Font.DIALOG, Font.BOLD, 54);
    private static final Font F_BIG = new Font(Font.DIALOG, Font.BOLD, 40);
    private static final Font F_NAME = new Font(Font.DIALOG, Font.BOLD, 18);
    private static final Font F_TEXT = new Font(Font.DIALOG, Font.PLAIN, 17);
    private static final Font F_SMALL = new Font(Font.DIALOG, Font.PLAIN, 14);
    private static final Font F_TINY = new Font(Font.DIALOG, Font.BOLD, 12);
    private static final Font F_POPUP = new Font(Font.DIALOG, Font.BOLD, 30);
    private static final Font F_POPUP_BIG = new Font(Font.DIALOG, Font.BOLD, 44);

    private static final Color UI_BG = new Color(16, 18, 26, 225);
    private static final Color UI_LINE = new Color(255, 255, 255, 210);
    private static final Color ACCENT = new Color(230, 57, 70);
    private static final Color GOLD = new Color(255, 214, 80);
    private static final Color HP_GREEN = new Color(74, 222, 128);
    private static final Color HP_YELLOW = new Color(250, 204, 21);
    private static final Color MP_BLUE = new Color(96, 165, 250);

    private static final int W = GamePanel.WIDTH;
    private static final int H = GamePanel.HEIGHT;
    private static final int SCENE_H = 430;

    public void draw(Graphics2D g, GamePanel gp) {
        g.setRenderingHint(RenderingHints.KEY_ANTIALIASING, RenderingHints.VALUE_ANTIALIAS_ON);
        g.setRenderingHint(RenderingHints.KEY_TEXT_ANTIALIASING, RenderingHints.VALUE_TEXT_ANTIALIAS_ON);
        g.setRenderingHint(RenderingHints.KEY_RENDERING, RenderingHints.VALUE_RENDER_QUALITY);

        Effects fx = gp.effects;
        AffineTransform base = g.getTransform();
        if (fx.screenShake > 0) { // 画面全体を揺らす
            int s = Math.min(8, fx.screenShake);
            g.translate((Math.random() - 0.5) * s * 2, (Math.random() - 0.5) * s * 2);
        }

        Region region = gp.currentRegion();
        drawBackground(g, region, gp.frame);
        drawWeather(g, fx);

        if (gp.state != GameState.TITLE) {
            if (gp.monster != null) drawMonster(g, gp);
            drawPlayer(g, gp);
            drawSparks(g, fx);
            drawPopups(g, fx);
        }
        g.setTransform(base);

        switch (gp.state) {
            case TITLE:
                drawTitle(g, gp);
                break;
            case REGION_INTRO:
                drawHud(g, gp);
                drawRegionIntro(g, gp);
                break;
            case REGION_CLEAR:
                drawHud(g, gp);
                drawResultPanel(g, gp, gp.currentRegion().getName() + " 解放!", gp.levelUpLines, "Enter:次の地方へ");
                break;
            case GAME_CLEAR:
                drawHud(g, gp);
                drawResultPanel(g, gp, "GAME CLEAR!", List.of("八つの地方をすべて解放した!", "日本に平和が戻った。",
                    "最終レベル " + gp.player.getLevel()), "Enter:タイトルへ");
                break;
            case GAME_OVER:
                drawHud(g, gp);
                drawGameOver(g, gp);
                break;
            default:
                drawHud(g, gp);
                break;
        }

        if (fx.flash > 0) {
            Color c = fx.flashColor;
            int alpha = Math.min(180, fx.flash * 14);
            g.setColor(new Color(c.getRed(), c.getGreen(), c.getBlue(), alpha));
            g.fillRect(0, 0, W, H);
        }
    }

    // ================= 背景 =================

    private void drawBackground(Graphics2D g, Region r, int frame) {
        g.setPaint(new GradientPaint(0, 0, r.getSkyTop(), 0, SCENE_H, r.getSkyBottom()));
        g.fillRect(-20, -20, W + 40, SCENE_H + 40);

        // 太陽 or 月(光のにじみつき)
        int sx = 650, sy = 95;
        Color glow = r.isNight() ? new Color(255, 255, 230) : new Color(255, 250, 210);
        g.setPaint(new RadialGradientPaint(new Point2D.Float(sx, sy), 90, new float[]{0f, 1f},
            new Color[]{withAlpha(glow, 110), withAlpha(glow, 0)}));
        g.fillOval(sx - 90, sy - 90, 180, 180);
        g.setColor(r.isNight() ? new Color(245, 243, 220) : new Color(255, 248, 215));
        g.fillOval(sx - 28, sy - 28, 56, 56);

        if (r.getWeather() == Region.Weather.STARS || r.isNight()) {
            for (int i = 0; i < 60; i++) { // 星(位置は i から決めるので毎回同じ)
                int x = (i * 137) % W;
                int y = (i * 71) % 220;
                int a = (int) (120 + 120 * Math.sin(frame * 0.05 + i));
                g.setColor(new Color(255, 255, 255, Math.max(0, Math.min(255, a))));
                int s = i % 7 == 0 ? 3 : 2;
                g.fillOval(x, y, s, s);
            }
        }
        if (r.getWeather() == Region.Weather.CLOUDS || r.getWeather() == Region.Weather.SNOW) {
            for (int i = 0; i < 3; i++) {
                int x = (int) ((i * 300 + frame * (0.25 + i * 0.1)) % (W + 300)) - 200;
                drawCloud(g, x, 60 + i * 45, 1.0 - i * 0.2);
            }
        }

        // 山:地方ごとに形が変わるよう stage を使う
        Color far = blend(r.getMountain(), r.getSkyBottom(), 0.45);
        g.setColor(far);
        g.fill(mountains(r.getStage() * 3 + 1, 250, 70, 5));
        g.setColor(r.getMountain());
        g.fill(mountains(r.getStage() * 7 + 2, 300, 55, 4));

        // 地面
        g.setPaint(new GradientPaint(0, 320, r.getGround(), 0, SCENE_H, r.getGround().darker()));
        Path2D ground = new Path2D.Double();
        ground.moveTo(0, 345);
        ground.curveTo(W * 0.3, 315, W * 0.7, 335, W, 320);
        ground.lineTo(W, SCENE_H);
        ground.lineTo(0, SCENE_H);
        ground.closePath();
        g.fill(ground);
    }

    private Shape mountains(int seed, int baseY, int height, int peaks) {
        Path2D p = new Path2D.Double();
        p.moveTo(0, SCENE_H);
        p.lineTo(0, baseY);
        double step = (double) W / peaks;
        for (int i = 0; i < peaks; i++) {
            double x0 = i * step;
            double peakH = height * (0.6 + ((seed * (i + 3)) % 7) / 10.0);
            p.lineTo(x0 + step * 0.5, baseY - peakH);
            p.lineTo(x0 + step, baseY - peakH * 0.15);
        }
        p.lineTo(W, SCENE_H);
        p.closePath();
        return p;
    }

    private void drawCloud(Graphics2D g, int x, int y, double scale) {
        g.setColor(new Color(255, 255, 255, 170));
        int s = (int) (40 * scale);
        g.fillOval(x, y, s * 3, s);
        g.fillOval(x + s / 2, y - s / 2, s * 2, s);
        g.fillOval(x + s * 2, y - s / 4, s * 2, s);
    }

    private void drawWeather(Graphics2D g, Effects fx) {
        for (Effects.Particle p : fx.weather) {
            g.setColor(p.color);
            if (p.color.getRed() > 200 && p.color.getGreen() < 100) { // 紅葉:回転する葉
                AffineTransform t = g.getTransform();
                g.translate(p.x, p.y);
                g.rotate(p.life * 0.08);
                g.fill(new Ellipse2D.Float(-p.size / 2, -p.size / 4, p.size, p.size / 2));
                g.setTransform(t);
            } else {
                g.fill(new Ellipse2D.Float(p.x, p.y, p.size, p.size));
            }
        }
    }

    // ================= キャラクター =================

    private void drawPlayer(Graphics2D g, GamePanel gp) {
        Effects fx = gp.effects;
        int f = gp.frame;
        double bob = Math.sin(f * 0.09) * 3;
        double lunge = fx.playerLunge > 0 ? Math.sin(fx.playerLunge / 18.0 * Math.PI) * 70 : 0;
        double shake = fx.playerShake > 0 ? Math.sin(fx.playerShake * 1.6) * 8 : 0;
        boolean down = gp.player.isDead();

        AffineTransform t = g.getTransform();
        g.translate(GamePanel.PLAYER_X + lunge + shake, GamePanel.GROUND_Y);

        g.setColor(new Color(0, 0, 0, 60)); // 影
        g.fillOval(-38, -8, 76, 16);

        if (down) {
            g.rotate(-Math.PI / 2, 0, -10);
        }
        g.translate(0, bob);

        // マント(なびく)
        double wave = Math.sin(f * 0.15) * 6;
        Path2D cape = new Path2D.Double();
        cape.moveTo(-14, -78);
        cape.curveTo(-40, -50, -36 + wave, -20, -44 + wave, -4);
        cape.lineTo(-6, -10);
        cape.closePath();
        g.setColor(ACCENT.darker());
        g.fill(cape);

        // 足
        g.setColor(new Color(50, 40, 40));
        g.fillRoundRect(-16, -22, 12, 22, 6, 6);
        g.fillRoundRect(4, -22, 12, 22, 6, 6);
        // 体
        g.setPaint(new GradientPaint(0, -80, new Color(64, 104, 190), 0, -20, new Color(34, 60, 128)));
        g.fill(new RoundRectangle2D.Double(-22, -82, 44, 64, 18, 18));
        g.setColor(new Color(250, 214, 120)); // ベルト
        g.fillRect(-22, -42, 44, 6);
        // マフラー
        g.setColor(ACCENT);
        g.fillRoundRect(-22, -84, 44, 10, 8, 8);
        // 頭
        g.setColor(new Color(255, 222, 190));
        g.fillOval(-20, -122, 40, 42);
        g.setColor(new Color(64, 42, 32)); // 髪
        g.fillArc(-22, -126, 44, 34, 0, 180);
        g.fillPolygon(new int[]{-22, -10, -18}, new int[]{-108, -108, -96}, 3);
        // 目
        boolean blink = f % 200 < 6;
        g.setColor(new Color(30, 30, 40));
        if (blink) {
            g.fillRect(2, -103, 8, 2);
            g.fillRect(12, -103, 6, 2);
        } else {
            g.fillOval(3, -107, 6, 8);
            g.fillOval(13, -107, 5, 8);
        }

        // 剣
        double swing = fx.playerLunge > 0 ? Math.sin(fx.playerLunge / 18.0 * Math.PI) * 1.4 : 0;
        AffineTransform beforeSword = g.getTransform();
        g.translate(20, -52);
        g.rotate(-0.7 + swing);
        g.setColor(new Color(120, 80, 40));
        g.fillRect(-3, -4, 6, 14);
        g.setColor(GOLD);
        g.fillRect(-10, -8, 20, 5);
        g.setPaint(new GradientPaint(0, -60, Color.WHITE, 4, -8, new Color(170, 180, 200)));
        g.fillPolygon(new int[]{-4, 4, 0}, new int[]{-8, -8, -62}, 3);
        g.setTransform(beforeSword);

        // ぼうぎょ中は盾を表示
        if (gp.player.isDefending()) {
            float pulse = (float) (0.5 + 0.3 * Math.sin(f * 0.2));
            g.setColor(new Color(120, 200, 255, (int) (120 * pulse)));
            g.fillOval(10, -110, 50, 100);
            g.setColor(new Color(200, 235, 255, 200));
            g.setStroke(new BasicStroke(3));
            g.drawOval(10, -110, 50, 100);
        }
        g.setTransform(t);
    }

    private void drawMonster(Graphics2D g, GamePanel gp) {
        Effects fx = gp.effects;
        Monster m = gp.monster;
        if (fx.monsterAlpha <= 0) return;

        int f = gp.frame;
        double size = m.isBoss() ? 185 : 150;
        double bob = Math.sin(f * 0.08) * 6;
        double shake = fx.monsterShake > 0 ? Math.sin(fx.monsterShake * 1.6) * 12 : 0;
        double lunge = fx.monsterLunge > 0 ? Math.sin(fx.monsterLunge / 18.0 * Math.PI) * 60 : 0;
        double enter = 1 - Math.pow(1 - fx.monsterEnter, 3); // 登場時に右からすべり込む
        boolean charging = gp.battle != null && gp.battle.isBossCharging();
        if (charging) shake += Math.sin(f * 0.9) * 3;

        Composite oldComp = g.getComposite();
        g.setComposite(AlphaComposite.getInstance(AlphaComposite.SRC_OVER, fx.monsterAlpha));
        AffineTransform t = g.getTransform();
        g.translate(GamePanel.MONSTER_X + shake - lunge + (1 - enter) * 300, GamePanel.GROUND_Y);

        g.setColor(new Color(0, 0, 0, 60));
        g.fill(new Ellipse2D.Double(-size * 0.45, -10, size * 0.9, 20));

        // ボスのオーラ
        if (m.isBoss()) {
            double pulse = 0.6 + 0.4 * Math.sin(f * 0.07);
            Color auraColor = charging ? new Color(255, 90, 40) : new Color(180, 120, 255);
            float r = (float) (size * (charging ? 0.95 : 0.8));
            g.setPaint(new RadialGradientPaint(new Point2D.Double(0, -size * 0.5), r, new float[]{0f, 1f},
                new Color[]{withAlpha(auraColor, (int) (110 * pulse)), withAlpha(auraColor, 0)}));
            g.fill(new Ellipse2D.Double(-r, -size * 0.5 - r, r * 2, r * 2));
        }

        g.translate(0, (m.getLook() == Monster.Look.BIRD ? (m.isBoss() ? -20 : -40) : 0) + bob);

        // 体:SLIME はぷよぷよ伸び縮み
        Color body = m.getColor();
        Color edge = body.darker().darker();
        double squash = m.getLook() == Monster.Look.SLIME ? Math.sin(f * 0.1) * 0.06 : 0;
        AffineTransform beforeBody = g.getTransform();
        g.scale(1 + squash, 1 - squash);

        if (m.getLook() == Monster.Look.BIRD) {
            drawWings(g, size, body, edge, f);
        }
        if (m.isBoss()) {
            drawHorns(g, size);
        }
        if (m.getLook() == Monster.Look.BEAST) {
            g.setColor(body);
            g.fillPolygon(new int[]{(int) (-size * 0.38), (int) (-size * 0.30), (int) (-size * 0.12)},
                          new int[]{(int) (-size * 0.62), (int) (-size * 0.98), (int) (-size * 0.78)}, 3);
            g.fillPolygon(new int[]{(int) (size * 0.38), (int) (size * 0.30), (int) (size * 0.12)},
                          new int[]{(int) (-size * 0.62), (int) (-size * 0.98), (int) (-size * 0.78)}, 3);
        }

        Shape shape = m.getLook() == Monster.Look.SLIME ? slimeShape(size) : new Ellipse2D.Double(-size * 0.48, -size * 0.92, size * 0.96, size * 0.9);
        g.setPaint(new GradientPaint(0, (float) -size, body.brighter(), 0, 0, body.darker()));
        g.fill(shape);
        g.setColor(edge);
        g.setStroke(new BasicStroke(4));
        g.draw(shape);
        g.setColor(new Color(255, 255, 255, 80)); // ツヤ
        g.fill(new Ellipse2D.Double(-size * 0.3, -size * 0.76, size * 0.24, size * 0.12));

        if (m.getLook() == Monster.Look.BEAST) { // 足
            g.setColor(body.darker());
            g.fill(new Ellipse2D.Double(-size * 0.38, -size * 0.1, size * 0.24, size * 0.12));
            g.fill(new Ellipse2D.Double(size * 0.14, -size * 0.1, size * 0.24, size * 0.12));
        }
        if (m.getLook() == Monster.Look.BIRD) { // くちばし
            g.setColor(GOLD);
            g.fillPolygon(new int[]{-10, 10, 0}, new int[]{(int) (-size * 0.38), (int) (-size * 0.38), (int) (-size * 0.25)}, 3);
        }

        drawFace(g, m, size, f, charging);
        if (m.isBoss()) drawCrown(g, size);

        g.setTransform(beforeBody);
        g.setTransform(t);
        g.setComposite(oldComp);
    }

    private Shape slimeShape(double s) {
        Path2D p = new Path2D.Double();
        p.moveTo(-s * 0.5, 0);
        p.curveTo(-s * 0.56, -s * 0.5, -s * 0.2, -s * 0.95, 0, -s * 0.92);
        p.curveTo(s * 0.2, -s * 0.95, s * 0.56, -s * 0.5, s * 0.5, 0);
        p.closePath();
        return p;
    }

    private void drawWings(Graphics2D g, double s, Color body, Color edge, int f) {
        double flap = Math.sin(f * 0.25) * 0.5;
        for (int side = -1; side <= 1; side += 2) {
            AffineTransform t = g.getTransform();
            g.translate(side * s * 0.35, -s * 0.55);
            g.rotate(side * (0.3 + flap));
            Path2D wing = new Path2D.Double();
            wing.moveTo(0, 0);
            wing.curveTo(side * s * 0.4, -s * 0.4, side * s * 0.7, -s * 0.2, side * s * 0.65, s * 0.15);
            wing.curveTo(side * s * 0.45, s * 0.05, side * s * 0.3, s * 0.2, 0, s * 0.1);
            wing.closePath();
            g.setColor(body.darker());
            g.fill(wing);
            g.setColor(edge);
            g.setStroke(new BasicStroke(3));
            g.draw(wing);
            g.setTransform(t);
        }
    }

    private void drawHorns(Graphics2D g, double s) {
        g.setColor(new Color(245, 236, 214));
        for (int side = -1; side <= 1; side += 2) {
            Path2D horn = new Path2D.Double();
            horn.moveTo(side * s * 0.18, -s * 0.8);
            horn.curveTo(side * s * 0.3, -s * 1.05, side * s * 0.45, -s * 1.1, side * s * 0.5, -s * 1.15);
            horn.curveTo(side * s * 0.42, -s * 0.95, side * s * 0.38, -s * 0.85, side * s * 0.36, -s * 0.7);
            horn.closePath();
            g.fill(horn);
        }
    }

    private void drawCrown(Graphics2D g, double s) {
        int y = (int) (-s * 0.98);
        int w = (int) (s * 0.32);
        Polygon crown = new Polygon(
            new int[]{-w / 2, -w / 2, -w / 4, 0, w / 4, w / 2, w / 2},
            new int[]{y + 18, y - 4, y + 8, y - 12, y + 8, y - 4, y + 18}, 7);
        g.setColor(GOLD);
        g.fill(crown);
        g.setColor(new Color(150, 100, 0));
        g.setStroke(new BasicStroke(2));
        g.draw(crown);
        g.setColor(ACCENT);
        g.fillOval(-4, y + 4, 8, 8);
    }

    private void drawFace(Graphics2D g, Monster m, double s, int f, boolean charging) {
        double eyeY = -s * 0.52;
        double eyeR = s * 0.075;
        boolean blink = f % 170 < 6;
        for (int side = -1; side <= 1; side += 2) {
            double ex = side * s * 0.17;
            if (blink) {
                g.setColor(Color.BLACK);
                g.fillRect((int) (ex - eyeR), (int) eyeY, (int) (eyeR * 2), 3);
                continue;
            }
            g.setColor(Color.WHITE);
            g.fill(new Ellipse2D.Double(ex - eyeR, eyeY - eyeR, eyeR * 2, eyeR * 2));
            g.setColor(charging ? new Color(200, 0, 0) : Color.BLACK);
            double look = -eyeR * 0.3; // 主人公(左)の方を見る
            g.fill(new Ellipse2D.Double(ex - eyeR * 0.45 + look, eyeY - eyeR * 0.45, eyeR * 0.9, eyeR * 0.9));
            if (m.isBoss()) { // 怒り眉
                g.setColor(Color.BLACK);
                g.setStroke(new BasicStroke(5, BasicStroke.CAP_ROUND, BasicStroke.JOIN_ROUND));
                g.drawLine((int) (ex - side * eyeR * 1.2), (int) (eyeY - eyeR * 1.6), (int) (ex + side * eyeR * 1.1), (int) (eyeY - eyeR * 1.0));
            }
        }
        g.setColor(Color.BLACK);
        g.setStroke(new BasicStroke(4, BasicStroke.CAP_ROUND, BasicStroke.JOIN_ROUND));
        int mw = (int) (s * 0.24);
        int my = (int) (-s * 0.34);
        if (m.isBoss()) {
            g.fillArc(-mw / 2, my - 6, mw, mw / 2, 180, 180);
            g.setColor(Color.WHITE);
            g.fillPolygon(new int[]{-mw / 3, -mw / 6, -mw / 4}, new int[]{my + 2, my + 2, my + 12}, 3);
            g.fillPolygon(new int[]{mw / 3, mw / 6, mw / 4}, new int[]{my + 2, my + 2, my + 12}, 3);
        } else {
            g.drawArc(-mw / 2, my - mw / 4, mw, mw / 2, 200, 140);
        }
    }

    private void drawSparks(Graphics2D g, Effects fx) {
        for (Effects.Particle p : fx.sparks) {
            int a = (int) (255.0 * p.life / p.maxLife);
            g.setColor(withAlpha(p.color, a));
            g.fill(new Ellipse2D.Float(p.x - p.size / 2, p.y - p.size / 2, p.size, p.size));
        }
    }

    private void drawPopups(Graphics2D g, Effects fx) {
        for (Effects.Popup p : fx.popups) {
            g.setFont(p.big ? F_POPUP_BIG : F_POPUP);
            int a = Math.min(255, p.life * 8);
            int w = g.getFontMetrics().stringWidth(p.text);
            drawOutlined(g, p.text, (int) p.x - w / 2, (int) p.y, withAlpha(p.color, a), new Color(0, 0, 0, a));
        }
    }

    // ================= UI =================

    private void drawHud(Graphics2D g, GamePanel gp) {
        Player pl = gp.player;
        int top = 36;
        // 主人公のステータス
        panel(g, 16, top, 300, 88);
        g.setFont(F_NAME);
        g.setColor(Color.WHITE);
        g.drawString(pl.getName(), 32, top + 26);
        g.setFont(F_TINY);
        g.setColor(GOLD);
        g.drawString("Lv " + pl.getLevel(), 250, top + 25);
        bar(g, 32, top + 36, 180, 12, gp.shownPlayerHp / pl.getMaxHp(), null);
        bar(g, 32, top + 60, 180, 8, gp.shownPlayerMp / pl.getMaxMp(), MP_BLUE);
        g.setFont(F_SMALL);
        g.setColor(Color.WHITE);
        g.drawString("HP " + (int) Math.round(gp.shownPlayerHp) + "/" + pl.getMaxHp(), 222, top + 47);
        g.drawString("MP " + (int) Math.round(gp.shownPlayerMp) + "/" + pl.getMaxMp(), 222, top + 69);

        // 敵のステータス
        Monster m = gp.monster;
        if (m != null && gp.effects.monsterAlpha > 0) {
            panel(g, W - 316, top, 300, 62);
            g.setFont(F_NAME);
            g.setColor(m.isBoss() ? GOLD : Color.WHITE);
            g.drawString((m.isBoss() ? "ボス " : "") + m.getName(), W - 300, top + 26);
            bar(g, W - 300, top + 38, 268, 12, gp.shownMonsterHp / m.getMaxHp(), null);
        }

        drawTrack(g, gp);
        drawBottom(g, gp);
    }

    /** 8地方の進み具合 */
    private void drawTrack(Graphics2D g, GamePanel gp) {
        g.setColor(new Color(0, 0, 0, 90));
        g.fillRect(0, 0, W, 30);
        int w = 86, gap = 6;
        int total = gp.regions.length * w + (gp.regions.length - 1) * gap;
        int x0 = (W - total) / 2;
        int y = 4;
        g.setFont(F_TINY);
        for (int i = 0; i < gp.regions.length; i++) {
            int x = x0 + i * (w + gap);
            boolean done = i < gp.regionIndex || gp.state == GameState.GAME_CLEAR
                || (i == gp.regionIndex && gp.state == GameState.REGION_CLEAR);
            boolean now = i == gp.regionIndex && !done;
            g.setColor(done ? new Color(255, 255, 255, 70) : now ? ACCENT : new Color(0, 0, 0, 110));
            g.fillRoundRect(x, y, w, 22, 11, 11);
            g.setColor(done ? new Color(255, 255, 255, 170) : Color.WHITE);
            String name = (done ? "✔" : "") + gp.regions[i].getShortName();
            int tw = g.getFontMetrics().stringWidth(name);
            g.drawString(name, x + (w - tw) / 2, y + 16);
        }
    }

    private void drawBottom(Graphics2D g, GamePanel gp) {
        g.setColor(new Color(14, 15, 21));
        g.fillRect(0, SCENE_H, W, H - SCENE_H);

        boolean menu = gp.state == GameState.COMMAND || gp.state == GameState.SKILL_MENU || gp.state == GameState.ITEM_MENU;
        int msgW = menu ? 470 : W - 32;
        panel(g, 16, SCENE_H + 14, msgW, H - SCENE_H - 28);

        g.setFont(F_TEXT);
        List<String> lines = gp.message.getLines();
        List<String> rows = new java.util.ArrayList<>();
        List<Boolean> isLast = new java.util.ArrayList<>();
        for (int i = 0; i < lines.size(); i++) {
            for (String row : wrap(g, lines.get(i), msgW - 40)) {
                rows.add(row);
                isLast.add(i == lines.size() - 1);
            }
        }
        int start = Math.max(0, rows.size() - 4); // 枠に入る4行だけ(新しい方から)
        int y = SCENE_H + 50;
        for (int i = start; i < rows.size(); i++) {
            g.setColor(isLast.get(i) ? Color.WHITE : new Color(255, 255, 255, 130));
            g.drawString(rows.get(i), 36, y);
            y += 26;
        }
        if (gp.state == GameState.EVENTS && gp.message.isDone() && gp.frame / 15 % 2 == 0) {
            g.setColor(Color.WHITE);
            g.fillPolygon(new int[]{msgW - 10, msgW + 2, msgW - 4}, new int[]{H - 34, H - 34, H - 26}, 3);
        }

        if (gp.state == GameState.COMMAND) drawCommandMenu(g, gp);
        if (gp.state == GameState.SKILL_MENU) drawSkillMenu(g, gp);
        if (gp.state == GameState.ITEM_MENU) drawItemMenu(g, gp);
    }

    private void drawCommandMenu(Graphics2D g, GamePanel gp) {
        int x = 500, y = SCENE_H + 14, w = W - 516, h = H - SCENE_H - 28;
        panel(g, x, y, w, h);
        g.setFont(F_NAME);
        for (int i = 0; i < 4; i++) {
            int cx = x + 28 + (i % 2) * 135;
            int cy = y + 52 + (i / 2) * 58;
            boolean sel = i == gp.cursor;
            if (sel) {
                g.setColor(new Color(255, 255, 255, 30));
                g.fillRoundRect(cx - 18, cy - 26, 128, 38, 10, 10);
                g.setColor(GOLD);
                int nudge = (int) (Math.sin(gp.frame * 0.25) * 2);
                g.fillPolygon(new int[]{cx - 12 + nudge, cx - 12 + nudge, cx - 2 + nudge}, new int[]{cy - 14, cy - 2, cy - 8}, 3);
            }
            g.setColor(sel ? GOLD : Color.WHITE);
            g.drawString(GamePanel.COMMANDS[i], cx + 4, cy);
        }
        g.setFont(F_TINY);
        g.setColor(new Color(255, 255, 255, 120));
        g.drawString("矢印:選択  Enter/Z:決定", x + 20, y + h - 12);
    }

    private void drawSkillMenu(Graphics2D g, GamePanel gp) {
        List<Skill> skills = gp.player.getSkills();
        int x = 500, y = SCENE_H + 14, w = W - 516, h = H - SCENE_H - 28;
        panel(g, x, y, w, h);
        for (int i = 0; i < skills.size(); i++) {
            Skill s = skills.get(i);
            boolean usable = gp.player.canUse(s);
            boolean sel = i == gp.subCursor;
            int cy = y + 32 + i * 28;
            if (sel) {
                g.setColor(new Color(255, 255, 255, 30));
                g.fillRoundRect(x + 10, cy - 20, w - 20, 27, 8, 8);
            }
            g.setFont(F_TEXT);
            g.setColor(!usable ? new Color(255, 255, 255, 90) : sel ? GOLD : Color.WHITE);
            g.drawString((sel ? "▶ " : "   ") + s.getName(), x + 16, cy);
            g.setFont(F_SMALL);
            g.setColor(usable ? MP_BLUE : new Color(150, 150, 160));
            g.drawString("MP" + s.getMpCost(), x + w - 60, cy);
        }
        Skill cur = skills.get(gp.subCursor);
        g.setFont(F_TINY);
        g.setColor(new Color(255, 255, 255, 150));
        g.drawString(cur.getDescription() + "  (X:もどる)", x + 16, y + h - 12);
    }

    private void drawItemMenu(Graphics2D g, GamePanel gp) {
        Item[] items = Item.values();
        int x = 500, y = SCENE_H + 14, w = W - 516, h = H - SCENE_H - 28;
        panel(g, x, y, w, h);
        for (int i = 0; i < items.length; i++) {
            int count = gp.player.getItemCount(items[i]);
            boolean sel = i == gp.subCursor;
            int cy = y + 38 + i * 34;
            if (sel) {
                g.setColor(new Color(255, 255, 255, 30));
                g.fillRoundRect(x + 10, cy - 22, w - 20, 30, 8, 8);
            }
            g.setFont(F_TEXT);
            g.setColor(count == 0 ? new Color(255, 255, 255, 90) : sel ? GOLD : Color.WHITE);
            g.drawString((sel ? "▶ " : "   ") + items[i].getLabel(), x + 16, cy);
            g.drawString("×" + count, x + w - 56, cy);
        }
        g.setFont(F_TINY);
        g.setColor(new Color(255, 255, 255, 150));
        g.drawString(items[gp.subCursor].getDescription() + "  (X:もどる)", x + 16, y + h - 12);
    }

    // ================= 画面全体のオーバーレイ =================

    private void drawTitle(Graphics2D g, GamePanel gp) {
        g.setColor(new Color(0, 0, 0, 90));
        g.fillRect(0, 0, W, H);
        g.setFont(F_TITLE);
        String title = "各地方の敵討伐ゲーム";
        int tw = g.getFontMetrics().stringWidth(title);
        int ty = 230 + (int) (Math.sin(gp.frame * 0.04) * 4);
        drawOutlined(g, title, (W - tw) / 2, ty, Color.WHITE, new Color(30, 30, 50));
        g.setFont(F_TEXT);
        String sub = "日本の八つの地方を巡り、各地のボスを討伐せよ";
        int sw = g.getFontMetrics().stringWidth(sub);
        drawOutlined(g, sub, (W - sw) / 2, ty + 46, new Color(255, 245, 220), new Color(0, 0, 0, 160));

        if (gp.frame / 30 % 2 == 0) {
            g.setFont(F_NAME);
            String press = "Enter で冒険を始める";
            int pw = g.getFontMetrics().stringWidth(press);
            drawOutlined(g, press, (W - pw) / 2, 420, GOLD, Color.BLACK);
        }
        g.setFont(F_SMALL);
        String help = "操作:矢印キーで選択 / Enter・Z で決定 / X でもどる / 1〜4 でコマンド直接選択";
        int hw = g.getFontMetrics().stringWidth(help);
        drawOutlined(g, help, (W - hw) / 2, 540, Color.WHITE, Color.BLACK);
    }

    private void drawRegionIntro(Graphics2D g, GamePanel gp) {
        double tIn = Math.min(1, gp.stateTimer / 25.0);
        double tOut = gp.stateTimer > 85 ? Math.max(0, 1 - (gp.stateTimer - 85) / 25.0) : 1;
        float a = (float) Math.min(tIn, tOut);
        int bandH = (int) (110 * a);
        g.setColor(new Color(0, 0, 0, (int) (170 * a)));
        g.fillRect(0, 200 - bandH / 2, W, bandH);

        g.setFont(F_BIG);
        String name = gp.currentRegion().getName();
        int nw = g.getFontMetrics().stringWidth(name);
        int slide = (int) ((1 - tIn) * 60);
        drawOutlined(g, name, (W - nw) / 2 + slide, 208, withAlpha(Color.WHITE, (int) (255 * a)), new Color(0, 0, 0, (int) (200 * a)));
        g.setFont(F_SMALL);
        String sub = "第" + (gp.regionIndex + 1) + "の地方  —  ボス:" + gp.monsters[gp.monsters.length - 1].getName();
        int sw = g.getFontMetrics().stringWidth(sub);
        g.setColor(withAlpha(GOLD, (int) (255 * a)));
        g.drawString(sub, (W - sw) / 2, 238);
    }

    private void drawResultPanel(Graphics2D g, GamePanel gp, String title, List<String> lines, String footer) {
        double t = Math.min(1, gp.stateTimer / 20.0);
        int h = 70 + lines.size() * 30 + 40;
        int y = (int) (230 - h / 2 + (1 - t) * 40);
        g.setColor(new Color(0, 0, 0, (int) (100 * t)));
        g.fillRect(0, 0, W, SCENE_H);
        panel(g, 170, y, 460, h);
        g.setFont(F_BIG);
        int tw = g.getFontMetrics().stringWidth(title);
        drawOutlined(g, title, (W - tw) / 2, y + 52, GOLD, Color.BLACK);
        g.setFont(F_TEXT);
        for (int i = 0; i < lines.size(); i++) {
            String line = lines.get(i);
            g.setColor(line.contains("わざ") ? new Color(140, 220, 255) : Color.WHITE);
            int lw = g.getFontMetrics().stringWidth(line);
            g.drawString(line, (W - lw) / 2, y + 92 + i * 30);
        }
        if (gp.stateTimer > 30 && gp.frame / 30 % 2 == 0) {
            g.setFont(F_SMALL);
            g.setColor(new Color(255, 255, 255, 180));
            int fw = g.getFontMetrics().stringWidth(footer);
            g.drawString(footer, (W - fw) / 2, y + h - 14);
        }
    }

    private void drawGameOver(Graphics2D g, GamePanel gp) {
        double t = Math.min(1, gp.stateTimer / 60.0);
        g.setColor(new Color(20, 0, 0, (int) (160 * t)));
        g.fillRect(0, 0, W, SCENE_H);
        g.setFont(F_TITLE);
        String s = "GAME OVER";
        int w = g.getFontMetrics().stringWidth(s);
        drawOutlined(g, s, (W - w) / 2, 220, withAlpha(new Color(255, 90, 90), (int) (255 * t)), withAlpha(Color.BLACK, (int) (255 * t)));
        g.setFont(F_TEXT);
        String sub = gp.currentRegion().getName() + "で力尽きた…   Enter:タイトルへ";
        int sw = g.getFontMetrics().stringWidth(sub);
        g.setColor(withAlpha(Color.WHITE, (int) (230 * t)));
        g.drawString(sub, (W - sw) / 2, 264);
    }

    // ================= 小さな部品 =================

    private void panel(Graphics2D g, int x, int y, int w, int h) {
        g.setColor(new Color(0, 0, 0, 80));
        g.fillRoundRect(x + 3, y + 4, w, h, 16, 16);
        g.setColor(UI_BG);
        g.fillRoundRect(x, y, w, h, 16, 16);
        g.setColor(UI_LINE);
        g.setStroke(new BasicStroke(2.5f));
        g.drawRoundRect(x + 3, y + 3, w - 6, h - 6, 12, 12);
    }

    /** バー。color が null なら残量で緑→黄→赤に変わる */
    private void bar(Graphics2D g, int x, int y, int w, int h, double rate, Color color) {
        rate = Math.max(0, Math.min(1, rate));
        g.setColor(new Color(255, 255, 255, 40));
        g.fillRoundRect(x, y, w, h, h, h);
        Color c = color != null ? color : rate > 0.5 ? HP_GREEN : rate > 0.25 ? HP_YELLOW : ACCENT;
        int fill = (int) (w * rate);
        if (fill > 0) {
            g.setPaint(new GradientPaint(0, y, c.brighter(), 0, y + h, c.darker()));
            g.fillRoundRect(x, y, Math.max(h, fill), h, h, h);
        }
    }

    private void drawOutlined(Graphics2D g, String text, int x, int y, Color fill, Color outline) {
        g.setColor(outline);
        for (int dx = -2; dx <= 2; dx += 2) {
            for (int dy = -2; dy <= 2; dy += 2) {
                if (dx != 0 || dy != 0) g.drawString(text, x + dx, y + dy);
            }
        }
        g.setColor(fill);
        g.drawString(text, x, y);
    }

    /** 枠からはみ出す長い文を、幅に収まる行に分ける */
    private List<String> wrap(Graphics2D g, String text, int maxW) {
        FontMetrics fm = g.getFontMetrics();
        List<String> rows = new java.util.ArrayList<>();
        StringBuilder line = new StringBuilder();
        for (char ch : text.toCharArray()) {
            boolean closing = "!?、。)」』…".indexOf(ch) >= 0; // 行の先頭に来ないようにする文字
            if (fm.stringWidth(line.toString() + ch) > maxW && !closing && line.length() > 0) {
                rows.add(line.toString());
                line.setLength(0);
            }
            line.append(ch);
        }
        rows.add(line.toString());
        return rows;
    }

    private static Color withAlpha(Color c, int a) {
        return new Color(c.getRed(), c.getGreen(), c.getBlue(), Math.max(0, Math.min(255, a)));
    }

    private static Color blend(Color a, Color b, double t) {
        return new Color(
            (int) (a.getRed() * (1 - t) + b.getRed() * t),
            (int) (a.getGreen() * (1 - t) + b.getGreen() * t),
            (int) (a.getBlue() * (1 - t) + b.getBlue() * t));
    }
}
