import java.awt.Color;

/** モンスター */
public class Monster extends Fighter {
    /** 見た目の種類 */
    public enum Look { SLIME, BEAST, BIRD }

    private final boolean boss;
    private final Look look;
    private final Color color;

    public Monster(String name, int maxHp, int attack, int defense, boolean boss, Look look, Color color) {
        super(name, maxHp, attack, defense);
        this.boss = boss;
        this.look = look;
        this.color = color;
    }

    public boolean isBoss() { return boss; }
    public Look getLook() { return look; }
    public Color getColor() { return color; }
}
