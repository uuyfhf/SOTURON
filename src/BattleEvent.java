/**
 * 戦闘で起きた出来事1つ分。
 * Battle が計算して作り、GamePanel が順番にメッセージと演出として再生する。
 * HPなどは「この出来事が起きた直後の値」を持っておき、表示をそれに合わせる。
 */
public class BattleEvent {
    public enum Type {
        MONSTER_DAMAGED, PLAYER_DAMAGED, PLAYER_HEAL, PLAYER_MP,
        DEFEND, CHARGE, MONSTER_DEFEATED, PLAYER_DEFEATED
    }

    public final String text;
    public final Type type;
    public final int value;        // ダメージ量や回復量
    public final boolean critical; // 会心の一撃・強攻撃か
    public final int playerHp;
    public final int playerMp;
    public final int monsterHp;

    public BattleEvent(String text, Type type, int value, boolean critical, int playerHp, int playerMp, int monsterHp) {
        this.text = text;
        this.type = type;
        this.value = value;
        this.critical = critical;
        this.playerHp = playerHp;
        this.playerMp = playerMp;
        this.monsterHp = monsterHp;
    }
}
