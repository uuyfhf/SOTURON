import java.util.ArrayList;
import java.util.EnumMap;
import java.util.List;
import java.util.Map;

/** 主人公 */
public class Player extends Fighter {
    private int level = 1;
    private int mp;
    private int maxMp;
    private boolean defending = false;
    private final Map<Item, Integer> items = new EnumMap<>(Item.class);

    public Player(String name) {
        super(name, 60, 12, 4);
        this.maxMp = 12;
        this.mp = maxMp;
        items.put(Item.HERB, 3);
        items.put(Item.WATER, 1);
    }

    /** 今のレベルで使えるわざ */
    public List<Skill> getSkills() {
        List<Skill> list = new ArrayList<>();
        for (Skill s : Skill.ALL) {
            if (s.getLearnLevel() <= level) {
                list.add(s);
            }
        }
        return list;
    }

    public boolean canUse(Skill skill) {
        return mp >= skill.getMpCost();
    }

    public void spendMp(int amount) {
        mp = Math.max(0, mp - amount);
    }

    public int restoreMp(int amount) {
        int before = mp;
        mp = Math.min(maxMp, mp + amount);
        return mp - before;
    }

    public int getItemCount(Item item) {
        return items.getOrDefault(item, 0);
    }

    /** 道具を1つ使う。持っていなければ false */
    public boolean consume(Item item) {
        int count = getItemCount(item);
        if (count <= 0) {
            return false;
        }
        items.put(item, count - 1);
        return true;
    }

    public void addItem(Item item, int amount) {
        items.put(item, getItemCount(item) + amount);
    }

    /** レベルアップして、画面に出す説明文のリストを返す */
    public List<String> levelUp() {
        int skillsBefore = getSkills().size();
        level++;
        maxHp += 18;
        maxMp += 4;
        attack += 4;
        defense += 2;
        hp = maxHp;
        mp = maxMp;
        addItem(Item.HERB, 1);
        addItem(Item.WATER, 1);

        List<String> lines = new ArrayList<>();
        lines.add("レベル " + level + " に上がった!");
        lines.add("最大HP +18   最大MP +4");
        lines.add("攻撃力 +4    防御力 +2");
        lines.add("薬草と魔法の水を1つずつ手に入れた");
        List<Skill> skills = getSkills();
        for (int i = skillsBefore; i < skills.size(); i++) {
            lines.add("新しいわざ「" + skills.get(i).getName() + "」を覚えた!");
        }
        return lines;
    }

    public int getLevel() { return level; }
    public int getMp() { return mp; }
    public int getMaxMp() { return maxMp; }
    public boolean isDefending() { return defending; }
    public void setDefending(boolean defending) { this.defending = defending; }
}
