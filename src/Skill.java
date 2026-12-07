/** 主人公が使える「わざ」 */
public class Skill {
    public enum Kind { ATTACK, HEAL }

    /** ゲームに登場するわざの一覧(覚えるレベル順) */
    public static final Skill[] ALL = {
        new Skill("かえん斬り", 4, 1.6, Kind.ATTACK, 1, "炎の剣で切りつける"),
        new Skill("いやしの光", 6, 0.45, Kind.HEAL, 3, "HPを大きく回復する"),
        new Skill("雷光突き", 8, 2.2, Kind.ATTACK, 5, "雷をまとった鋭い突き"),
        new Skill("天地一閃", 14, 3.0, Kind.ATTACK, 7, "全ての力をこめた一撃"),
    };

    private final String name;
    private final int mpCost;
    private final double power;   // 攻撃わざ:攻撃力の倍率 / 回復わざ:最大HPに対する割合
    private final Kind kind;
    private final int learnLevel; // 覚えるレベル
    private final String description;

    public Skill(String name, int mpCost, double power, Kind kind, int learnLevel, String description) {
        this.name = name;
        this.mpCost = mpCost;
        this.power = power;
        this.kind = kind;
        this.learnLevel = learnLevel;
        this.description = description;
    }

    public String getName() { return name; }
    public int getMpCost() { return mpCost; }
    public double getPower() { return power; }
    public Kind getKind() { return kind; }
    public int getLearnLevel() { return learnLevel; }
    public String getDescription() { return description; }
}
