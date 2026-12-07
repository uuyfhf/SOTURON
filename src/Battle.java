import java.util.ArrayList;
import java.util.List;
import java.util.Random;

/**
 * 戦闘の計算だけを担当するクラス(画面には何も描かない)。
 * プレイヤーの行動を受け取り、敵の行動まで計算して、出来事のリストを返す。
 */
public class Battle {
    private static final double CRITICAL_RATE = 0.10;  // 会心の一撃の確率
    private static final double CHARGE_RATE = 0.30;    // ボスが力をためる確率

    private final Player player;
    private final Monster monster;
    private final Random random;
    private final List<BattleEvent> events = new ArrayList<>();
    private boolean bossCharging = false;

    public Battle(Player player, Monster monster, Random random) {
        this.player = player;
        this.monster = monster;
        this.random = random;
    }

    // ===== プレイヤーの行動 =====

    public List<BattleEvent> attack() {
        begin();
        boolean critical = random.nextDouble() < CRITICAL_RATE;
        int damage = calcDamage(player.getAttack(), critical ? 1.6 : 1.0, monster.getDefense());
        monster.takeDamage(damage);
        String head = critical ? "会心の一撃! " : player.getName() + "の攻撃! ";
        add(head + monster.getName() + "に " + damage + " のダメージ!", BattleEvent.Type.MONSTER_DAMAGED, damage, critical);
        return finish();
    }

    public List<BattleEvent> useSkill(Skill skill) {
        begin();
        player.spendMp(skill.getMpCost());
        if (skill.getKind() == Skill.Kind.HEAL) {
            int healed = player.heal((int) (player.getMaxHp() * skill.getPower()));
            add(player.getName() + "は" + skill.getName() + "をとなえた! HPが " + healed + " 回復した!",
                BattleEvent.Type.PLAYER_HEAL, healed, false);
        } else {
            int damage = calcDamage(player.getAttack(), skill.getPower(), monster.getDefense());
            monster.takeDamage(damage);
            add(player.getName() + "の" + skill.getName() + "! " + monster.getName() + "に " + damage + " のダメージ!",
                BattleEvent.Type.MONSTER_DAMAGED, damage, true);
        }
        return finish();
    }

    public List<BattleEvent> useItem(Item item) {
        begin();
        player.consume(item);
        if (item == Item.HERB) {
            int healed = player.heal(player.getMaxHp() / 2);
            add(player.getName() + "は薬草を使った! HPが " + healed + " 回復した!", BattleEvent.Type.PLAYER_HEAL, healed, false);
        } else {
            int restored = player.restoreMp(15);
            add(player.getName() + "は魔法の水を飲んだ! MPが " + restored + " 回復した!", BattleEvent.Type.PLAYER_MP, restored, false);
        }
        return finish();
    }

    public List<BattleEvent> defend() {
        begin();
        player.setDefending(true);
        add(player.getName() + "は身を守っている。", BattleEvent.Type.DEFEND, 0, false);
        return finish();
    }

    // ===== 内部の処理 =====

    private void begin() {
        events.clear();
        player.setDefending(false);
    }

    /** プレイヤーの行動のあと:敵が生きていれば敵のターン */
    private List<BattleEvent> finish() {
        if (monster.isDead()) {
            add(monster.getName() + "をたおした!", BattleEvent.Type.MONSTER_DEFEATED, 0, false);
        } else {
            enemyTurn();
        }
        return new ArrayList<>(events);
    }

    private void enemyTurn() {
        double power = 1.0;
        String head = monster.getName() + "の攻撃! ";
        boolean strong = false;

        if (monster.isBoss()) {
            if (bossCharging) {
                bossCharging = false;
                power = 1.8;
                strong = true;
                head = monster.getName() + "の渾身の一撃! ";
            } else if (random.nextDouble() < CHARGE_RATE) {
                bossCharging = true;
                add(monster.getName() + "は力をためている…! (ぼうぎょのチャンス)", BattleEvent.Type.CHARGE, 0, false);
                return;
            }
        }

        int damage = calcDamage(monster.getAttack(), power, player.getDefense());
        String tail = "";
        if (player.isDefending()) {
            damage = Math.max(1, damage / 3);
            tail = "(ぼうぎょで受け止めた)";
        }
        player.takeDamage(damage);
        add(head + player.getName() + "は " + damage + " のダメージを受けた!" + tail, BattleEvent.Type.PLAYER_DAMAGED, damage, strong);

        if (player.isDead()) {
            add(player.getName() + "はたおれてしまった…", BattleEvent.Type.PLAYER_DEFEATED, 0, false);
        }
    }

    /** ダメージ計算:攻撃力×倍率に±10%のゆらぎ、防御力の半分を引く(最低1) */
    private int calcDamage(int attack, double power, int defense) {
        double swing = 0.9 + random.nextDouble() * 0.2;
        double value = attack * power * swing - defense * 0.5;
        return Math.max(1, (int) Math.round(value));
    }

    private void add(String text, BattleEvent.Type type, int value, boolean critical) {
        events.add(new BattleEvent(text, type, value, critical, player.getHp(), player.getMp(), monster.getHp()));
    }

    public boolean isBossCharging() {
        return bossCharging;
    }
}
