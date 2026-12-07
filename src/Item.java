/** 道具の種類 */
public enum Item {
    HERB("薬草", "HPを最大の半分回復する"),
    WATER("魔法の水", "MPを15回復する");

    private final String label;
    private final String description;

    Item(String label, String description) {
        this.label = label;
        this.description = description;
    }

    public String getLabel() { return label; }
    public String getDescription() { return description; }
}
