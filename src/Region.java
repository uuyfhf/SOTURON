import java.awt.Color;

/** 地方(ステージ)。出てくるモンスターと、背景の色や天気を持つ */
public class Region {
    public enum Weather { NONE, SNOW, STARS, CLOUDS, LEAVES, SAND, SPIRITS, EMBERS }

    private final String name;
    private final String shortName;
    private final String[] enemyNames;
    private final String bossName;
    private final int stage; // 0〜7。大きいほど敵が強い
    private final Color skyTop, skyBottom, mountain, ground, monsterColor;
    private final Weather weather;
    private final boolean night;

    public Region(String name, String shortName, String[] enemyNames, String bossName, int stage,
                  String[] hexColors, Weather weather, boolean night) {
        this.name = name;
        this.shortName = shortName;
        this.enemyNames = enemyNames;
        this.bossName = bossName;
        this.stage = stage;
        this.skyTop = Color.decode(hexColors[0]);
        this.skyBottom = Color.decode(hexColors[1]);
        this.mountain = Color.decode(hexColors[2]);
        this.ground = Color.decode(hexColors[3]);
        this.monsterColor = Color.decode(hexColors[4]);
        this.weather = weather;
        this.night = night;
    }

    /** この地方で戦うモンスターを順番に作る(最後がボス) */
    public Monster[] createMonsters() {
        Monster.Look[] looks = Monster.Look.values();
        Monster[] list = new Monster[enemyNames.length + 1];
        for (int i = 0; i < enemyNames.length; i++) {
            Monster.Look look = looks[(stage + i) % looks.length];
            Color color = i == 0 ? monsterColor : monsterColor.darker();
            list[i] = new Monster(enemyNames[i], 26 + stage * 11, 6 + stage * 3, 1 + stage, false, look, color);
        }
        Monster.Look bossLook = looks[(stage + 2) % looks.length];
        list[enemyNames.length] = new Monster(bossName, 70 + stage * 24, 9 + stage * 4, 2 + stage * 2, true, bossLook, monsterColor);
        return list;
    }

    /** ゲームに登場する8つの地方 */
    public static Region[] createAll() {
        return new Region[]{
            new Region("北海道地方", "北海道", new String[]{"スノウウルフ", "ヒグマン"}, "氷帝クリオネス", 0,
                new String[]{"#8fc8f0", "#e6f4ff", "#a9c9e3", "#f2f8fc", "#6aa8de"}, Weather.SNOW, false),
            new Region("東北地方", "東北", new String[]{"ナマハゲン", "コケシード"}, "雪鬼オニワラシ", 1,
                new String[]{"#7f9cc2", "#d6e2ee", "#5d7c97", "#c7d5df", "#c4544f"}, Weather.SNOW, false),
            new Region("関東地方", "関東", new String[]{"カラスマル", "ビルゴーレム"}, "電脳竜トウキョウ", 2,
                new String[]{"#151a3a", "#4b4689", "#262a4a", "#1b1e33", "#38bdf8"}, Weather.STARS, true),
            new Region("中部地方", "中部", new String[]{"フジムシ", "アルプスゴート"}, "霊峰の主ヤマノカミ", 3,
                new String[]{"#5fb2ea", "#d6efff", "#5f7f99", "#6f9461", "#9a7650"}, Weather.CLOUDS, false),
            new Region("近畿地方", "近畿", new String[]{"シカノスケ", "タコヤキング"}, "古都の鬼シュテン", 4,
                new String[]{"#f19a6b", "#fde1c4", "#a85c50", "#7d5440", "#d9483b"}, Weather.LEAVES, false),
            new Region("中国地方", "中国", new String[]{"スナボウズ", "モミジバット"}, "砂丘の魔王ドゥーン", 5,
                new String[]{"#f0b852", "#fbe6b0", "#d29a48", "#e6c07a", "#a8552c"}, Weather.SAND, false),
            new Region("四国地方", "四国", new String[]{"ウドンスネーク", "タヌキング"}, "八十八の怨霊", 6,
                new String[]{"#0f2a2a", "#3d6c62", "#1f403a", "#142824", "#7ee8c0"}, Weather.SPIRITS, true),
            new Region("九州地方", "九州", new String[]{"マグマン", "シーサーゴン"}, "火山竜サクラジマ", 7,
                new String[]{"#2d1414", "#b8402a", "#4a2019", "#231210", "#ff7a3d"}, Weather.EMBERS, true),
        };
    }

    public String getName() { return name; }
    public String getShortName() { return shortName; }
    public int getStage() { return stage; }
    public Color getSkyTop() { return skyTop; }
    public Color getSkyBottom() { return skyBottom; }
    public Color getMountain() { return mountain; }
    public Color getGround() { return ground; }
    public Weather getWeather() { return weather; }
    public boolean isNight() { return night; }
}
