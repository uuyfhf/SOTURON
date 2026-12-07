import javax.swing.*;
import java.awt.*;
import java.awt.event.KeyAdapter;
import java.awt.event.KeyEvent;
import java.util.ArrayDeque;
import java.util.ArrayList;
import java.util.Deque;
import java.util.List;
import java.util.Random;

/**
 * ゲームの進行役。キー入力を受け取り、状態(GameState)に応じて処理を進める。
 * 計算は Battle、演出は Effects、描画は Renderer に任せている。
 */
public class GamePanel extends JPanel {
    static final int WIDTH = 800;
    static final int HEIGHT = 600;
    static final int PLAYER_X = 210;
    static final int MONSTER_X = 560;
    static final int GROUND_Y = 365;

    static final String[] COMMANDS = {"たたかう", "わざ", "どうぐ", "ぼうぎょ"};

    private final Random random = new Random();
    private final Renderer renderer = new Renderer();
    final Effects effects = new Effects();
    final MessageWindow message = new MessageWindow();

    final String playerName;
    Region[] regions;
    int regionIndex;
    Player player;
    Monster[] monsters;
    int monsterIndex;
    Monster monster;
    Battle battle;

    GameState state = GameState.TITLE;
    int frame = 0;
    int cursor = 0;      // コマンドのカーソル位置(0〜3)
    int subCursor = 0;   // わざ・どうぐのカーソル位置
    int stateTimer = 0;  // 今の状態になってからのフレーム数
    List<String> levelUpLines = new ArrayList<>();

    // 出来事の再生用
    private final Deque<BattleEvent> eventQueue = new ArrayDeque<>();
    private int eventWait = 0;

    // HPバーをなめらかに動かすための「表示上の値」
    double shownPlayerHp, shownPlayerMp, shownMonsterHp;
    int targetPlayerHp, targetPlayerMp, targetMonsterHp;

    public GamePanel(String playerName) {
        this.playerName = playerName;
        setPreferredSize(new Dimension(WIDTH, HEIGHT));
        setFocusable(true);
        setDoubleBuffered(true);
        regions = Region.createAll(); // タイトル画面の背景用
        player = new Player(playerName);

        addKeyListener(new KeyAdapter() {
            @Override
            public void keyPressed(KeyEvent e) {
                handleKey(e.getKeyCode());
            }
        });

        // ゲームループ:約60回/秒
        Timer timer = new Timer(16, e -> {
            update();
            repaint();
        });
        timer.start();
    }

    // ================= 進行 =================

    private void newGame() {
        regions = Region.createAll();
        regionIndex = 0;
        player = new Player(playerName);
        syncBars(true);
        startRegion();
    }

    private void startRegion() {
        monsters = currentRegion().createMonsters();
        monsterIndex = 0;
        monster = null;
        battle = null;
        message.clear();
        effects.clearWeather();
        changeState(GameState.REGION_INTRO);
    }

    private void startMonster() {
        monster = monsters[monsterIndex];
        battle = new Battle(player, monster, random);
        effects.resetMonster();
        shownMonsterHp = targetMonsterHp = monster.getHp();
        if (monster.isBoss()) {
            message.show("★ ボス " + monster.getName() + " があらわれた! ★");
            effects.screenShake = 20;
        } else {
            message.show(monster.getName() + " があらわれた!");
        }
        cursor = 0;
        changeState(GameState.COMMAND);
    }

    /** 行動の結果(出来事のリスト)を受け取って再生を始める */
    private void play(List<BattleEvent> events) {
        eventQueue.clear();
        eventQueue.addAll(events);
        changeState(GameState.EVENTS);
        playNextEvent();
    }

    private void playNextEvent() {
        BattleEvent ev = eventQueue.poll();
        if (ev == null) {
            finishEvents();
            return;
        }
        message.show(ev.text);
        applyEffect(ev);
        targetPlayerHp = ev.playerHp;
        targetPlayerMp = ev.playerMp;
        targetMonsterHp = ev.monsterHp;
        eventWait = ev.type == BattleEvent.Type.MONSTER_DEFEATED ? 55 : 38;
    }

    /** 出来事の種類ごとの演出 */
    private void applyEffect(BattleEvent ev) {
        float mx = MONSTER_X;
        float my = GROUND_Y - (monster.isBoss() ? 140 : 100);
        float px = PLAYER_X;
        float py = GROUND_Y - 80;

        switch (ev.type) {
            case MONSTER_DAMAGED:
                effects.playerLunge = 18;
                effects.monsterShake = 22;
                effects.burst(mx, my, ev.critical ? new Color(255, 214, 80) : Color.WHITE, ev.critical ? 26 : 14);
                effects.popup(mx, my - 40, String.valueOf(ev.value), ev.critical ? new Color(255, 214, 80) : Color.WHITE, ev.critical);
                if (ev.critical) effects.screenShake = 12;
                break;
            case PLAYER_DAMAGED:
                effects.monsterLunge = 18;
                effects.playerShake = 22;
                effects.flash(new Color(255, 60, 60), ev.critical ? 16 : 10);
                effects.popup(px, py - 40, String.valueOf(ev.value), new Color(255, 110, 110), ev.critical);
                if (ev.critical) effects.screenShake = 18;
                break;
            case PLAYER_HEAL:
                effects.burst(px, py, new Color(120, 255, 160), 18);
                effects.popup(px, py - 40, "+" + ev.value, new Color(120, 255, 160), false);
                break;
            case PLAYER_MP:
                effects.burst(px, py, new Color(110, 180, 255), 18);
                effects.popup(px, py - 40, "MP+" + ev.value, new Color(140, 200, 255), false);
                break;
            case CHARGE:
                effects.flash(new Color(255, 120, 40), 8);
                break;
            case MONSTER_DEFEATED:
                effects.monsterFading = true;
                effects.burst(mx, my, monster.getColor().brighter(), 40);
                break;
            case PLAYER_DEFEATED:
                effects.flash(Color.BLACK, 30);
                break;
            default:
                break;
        }
    }

    /** 1ターン分の再生が終わったら次へ */
    private void finishEvents() {
        if (player.isDead()) {
            changeState(GameState.GAME_OVER);
        } else if (monster.isDead()) {
            monsterIndex++;
            if (monsterIndex < monsters.length) {
                startMonster();
            } else {
                clearRegion();
            }
        } else {
            changeState(GameState.COMMAND);
        }
    }

    private void clearRegion() {
        levelUpLines = player.levelUp();
        syncBars(false);
        monster = null;
        if (regionIndex == regions.length - 1) {
            changeState(GameState.GAME_CLEAR);
        } else {
            changeState(GameState.REGION_CLEAR);
        }
    }

    private void syncBars(boolean instant) {
        targetPlayerHp = player.getHp();
        targetPlayerMp = player.getMp();
        if (instant) {
            shownPlayerHp = targetPlayerHp;
            shownPlayerMp = targetPlayerMp;
        }
    }

    private void changeState(GameState next) {
        state = next;
        stateTimer = 0;
    }

    Region currentRegion() {
        return regions[regionIndex];
    }

    // ================= 毎フレームの更新 =================

    void update() {
        frame++;
        stateTimer++;
        effects.update();
        message.update();
        if (regions != null) {
            effects.spawnWeather(currentRegion().getWeather(), WIDTH, GROUND_Y + 60);
        }
        shownPlayerHp = approach(shownPlayerHp, targetPlayerHp);
        shownPlayerMp = approach(shownPlayerMp, targetPlayerMp);
        shownMonsterHp = approach(shownMonsterHp, targetMonsterHp);

        if (state == GameState.REGION_INTRO && stateTimer > 110) {
            startMonster();
        } else if (state == GameState.EVENTS && message.isDone()) {
            if (--eventWait <= 0) {
                playNextEvent();
            }
        }
    }

    /** 表示上の値を本当の値に少しずつ近づける */
    private double approach(double shown, int target) {
        double diff = target - shown;
        if (Math.abs(diff) < 0.5) return target;
        return shown + Math.signum(diff) * Math.max(0.5, Math.abs(diff) * 0.12);
    }

    // ================= キー入力 =================

    void handleKey(int key) {
        boolean ok = key == KeyEvent.VK_ENTER || key == KeyEvent.VK_Z || key == KeyEvent.VK_SPACE;
        boolean cancel = key == KeyEvent.VK_ESCAPE || key == KeyEvent.VK_X || key == KeyEvent.VK_BACK_SPACE;
        boolean up = key == KeyEvent.VK_UP || key == KeyEvent.VK_W;
        boolean down = key == KeyEvent.VK_DOWN || key == KeyEvent.VK_S;
        boolean left = key == KeyEvent.VK_LEFT || key == KeyEvent.VK_A;
        boolean right = key == KeyEvent.VK_RIGHT || key == KeyEvent.VK_D;

        switch (state) {
            case TITLE:
                if (ok) newGame();
                break;

            case COMMAND:
                if (effects.monsterEnter < 1f) break; // 登場演出中は受け付けない
                // 2×2のメニュー: 0 1 / 2 3
                if (left || right) cursor ^= 1;
                if (up || down) cursor ^= 2;
                if (key >= KeyEvent.VK_1 && key <= KeyEvent.VK_4) {
                    cursor = key - KeyEvent.VK_1;
                    ok = true;
                }
                if (ok) selectCommand();
                break;

            case SKILL_MENU: {
                List<Skill> skills = player.getSkills();
                subCursor = moveCursor(subCursor, skills.size(), up, down);
                if (cancel) changeState(GameState.COMMAND);
                if (ok) {
                    Skill s = skills.get(subCursor);
                    if (player.canUse(s)) {
                        play(battle.useSkill(s));
                    } else {
                        message.show("MPが足りない!");
                    }
                }
                break;
            }

            case ITEM_MENU: {
                Item[] items = Item.values();
                subCursor = moveCursor(subCursor, items.length, up, down);
                if (cancel) changeState(GameState.COMMAND);
                if (ok) {
                    Item item = items[subCursor];
                    if (player.getItemCount(item) > 0) {
                        play(battle.useItem(item));
                    } else {
                        message.show(item.getLabel() + "を持っていない!");
                    }
                }
                break;
            }

            case EVENTS:
                // 決定キーでメッセージを早送り
                if (ok) {
                    if (!message.isDone()) message.skip();
                    else eventWait = Math.min(eventWait, 6);
                }
                break;

            case REGION_INTRO:
                if (ok && stateTimer > 30) startMonster();
                break;

            case REGION_CLEAR:
                if (ok && stateTimer > 30) {
                    regionIndex++;
                    startRegion();
                }
                break;

            case GAME_OVER:
            case GAME_CLEAR:
                if (ok && stateTimer > 60) changeState(GameState.TITLE);
                break;

            default:
                break;
        }
    }

    private void selectCommand() {
        switch (cursor) {
            case 0:
                play(battle.attack());
                break;
            case 1:
                subCursor = 0;
                changeState(GameState.SKILL_MENU);
                break;
            case 2:
                subCursor = 0;
                changeState(GameState.ITEM_MENU);
                break;
            case 3:
                play(battle.defend());
                break;
            default:
                break;
        }
    }

    private int moveCursor(int pos, int size, boolean up, boolean down) {
        if (up) pos = (pos - 1 + size) % size;
        if (down) pos = (pos + 1) % size;
        return pos;
    }

    // ================= 描画 =================

    @Override
    protected void paintComponent(Graphics g) {
        super.paintComponent(g);
        renderer.draw((Graphics2D) g, this);
    }
}
