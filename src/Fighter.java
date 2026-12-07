/**
 * 戦うキャラクターの共通部分(親クラス)。
 * Player と Monster はこのクラスを継承(extends)する。
 */
public abstract class Fighter {
    protected final String name;
    protected int hp;
    protected int maxHp;
    protected int attack;
    protected int defense;

    protected Fighter(String name, int maxHp, int attack, int defense) {
        this.name = name;
        this.maxHp = maxHp;
        this.hp = maxHp;
        this.attack = attack;
        this.defense = defense;
    }

    public boolean isDead() {
        return hp <= 0;
    }

    /** ダメージを受ける。HPは0未満にしない */
    public void takeDamage(int damage) {
        hp = Math.max(0, hp - damage);
    }

    /** 回復する。実際に回復した量を返す */
    public int heal(int amount) {
        int before = hp;
        hp = Math.min(maxHp, hp + amount);
        return hp - before;
    }

    public String getName() { return name; }
    public int getHp() { return hp; }
    public int getMaxHp() { return maxHp; }
    public int getAttack() { return attack; }
    public int getDefense() { return defense; }
}
