import java.awt.Color;
import java.util.ArrayList;
import java.util.Iterator;
import java.util.List;
import java.util.Random;

/** 揺れ・ダメージ数字・パーティクルなど、見た目の演出だけを管理する */
public class Effects {

    /** 飛び出して消えるダメージ数字 */
    public static class Popup {
        float x, y, vy;
        String text;
        Color color;
        int life;
        boolean big;
    }

    /** 小さな粒(ヒット時の火花、雪、火の粉など) */
    public static class Particle {
        float x, y, vx, vy, size;
        Color color;
        int life, maxLife;
    }

    private final Random random = new Random();
    final List<Popup> popups = new ArrayList<>();
    final List<Particle> sparks = new ArrayList<>();
    final List<Particle> weather = new ArrayList<>();

    int playerLunge, monsterLunge;   // 踏み込みの残りフレーム
    int playerShake, monsterShake;   // 揺れの残りフレーム
    int screenShake;                 // 画面全体の揺れ
    int flash;                       // 画面が光る残りフレーム
    Color flashColor = Color.WHITE;
    float monsterAlpha = 1f;         // モンスターの不透明度
    boolean monsterFading = false;
    float monsterEnter = 0f;         // 登場演出(0→1)

    public void resetMonster() {
        monsterAlpha = 1f;
        monsterFading = false;
        monsterEnter = 0f;
        monsterShake = 0;
        monsterLunge = 0;
    }

    public void update() {
        if (playerLunge > 0) playerLunge--;
        if (monsterLunge > 0) monsterLunge--;
        if (playerShake > 0) playerShake--;
        if (monsterShake > 0) monsterShake--;
        if (screenShake > 0) screenShake--;
        if (flash > 0) flash--;
        if (monsterFading) monsterAlpha = Math.max(0f, monsterAlpha - 0.035f);
        if (monsterEnter < 1f) monsterEnter = Math.min(1f, monsterEnter + 0.05f);

        for (Iterator<Popup> it = popups.iterator(); it.hasNext(); ) {
            Popup p = it.next();
            p.y += p.vy;
            p.vy += 0.15f; // 重力で少し戻る
            if (--p.life <= 0) it.remove();
        }
        updateParticles(sparks, 0.12f);
        updateParticles(weather, 0f);
    }

    private void updateParticles(List<Particle> list, float gravity) {
        for (Iterator<Particle> it = list.iterator(); it.hasNext(); ) {
            Particle p = it.next();
            p.x += p.vx;
            p.y += p.vy;
            p.vy += gravity;
            if (--p.life <= 0) it.remove();
        }
    }

    public void popup(float x, float y, String text, Color color, boolean big) {
        Popup p = new Popup();
        p.x = x;
        p.y = y;
        p.vy = -3.2f;
        p.text = text;
        p.color = color;
        p.life = 55;
        p.big = big;
        popups.add(p);
    }

    /** 1点から粒を飛び散らせる */
    public void burst(float x, float y, Color color, int count) {
        for (int i = 0; i < count; i++) {
            double angle = random.nextDouble() * Math.PI * 2;
            double speed = 2 + random.nextDouble() * 5;
            Particle p = new Particle();
            p.x = x;
            p.y = y;
            p.vx = (float) (Math.cos(angle) * speed);
            p.vy = (float) (Math.sin(angle) * speed) - 2;
            p.size = 3 + random.nextFloat() * 5;
            p.color = color;
            p.maxLife = p.life = 25 + random.nextInt(20);
            sparks.add(p);
        }
    }

    public void flash(Color color, int frames) {
        flashColor = color;
        flash = frames;
    }

    /** 天気の粒を少しずつ増やす */
    public void spawnWeather(Region.Weather type, int width, int height) {
        if (type == Region.Weather.NONE || type == Region.Weather.STARS || type == Region.Weather.CLOUDS) {
            return; // 星と雲は Renderer が直接描く
        }
        if (weather.size() > 70 || random.nextInt(3) != 0) {
            return;
        }
        Particle p = new Particle();
        p.maxLife = p.life = 400;
        switch (type) {
            case SNOW:
                p.x = random.nextInt(width); p.y = -10;
                p.vx = random.nextFloat() - 0.5f; p.vy = 0.6f + random.nextFloat();
                p.size = 2 + random.nextFloat() * 4; p.color = new Color(255, 255, 255, 220);
                break;
            case LEAVES:
                p.x = width + 10; p.y = random.nextInt(height / 2);
                p.vx = -1.5f - random.nextFloat(); p.vy = 0.6f + random.nextFloat() * 0.6f;
                p.size = 6 + random.nextFloat() * 4; p.color = new Color(214, 72, 50, 230);
                break;
            case SAND:
                p.x = -10; p.y = 150 + random.nextInt(height - 150);
                p.vx = 3 + random.nextFloat() * 3; p.vy = random.nextFloat() - 0.5f;
                p.size = 2 + random.nextFloat() * 2; p.color = new Color(255, 236, 190, 170);
                break;
            case SPIRITS:
                p.x = random.nextInt(width); p.y = height;
                p.vx = random.nextFloat() - 0.5f; p.vy = -0.4f - random.nextFloat() * 0.6f;
                p.size = 4 + random.nextFloat() * 5; p.color = new Color(150, 255, 210, 160);
                break;
            case EMBERS:
                p.x = random.nextInt(width); p.y = height;
                p.vx = random.nextFloat() - 0.5f; p.vy = -1 - random.nextFloat() * 1.5f;
                p.size = 2 + random.nextFloat() * 3; p.color = new Color(255, 140, 60, 220);
                break;
            default:
                return;
        }
        weather.add(p);
    }

    public void clearWeather() {
        weather.clear();
    }
}
