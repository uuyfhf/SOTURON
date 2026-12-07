import java.util.ArrayList;
import java.util.List;

/** メッセージを1文字ずつ表示する(タイプライター風) */
public class MessageWindow {
    private static final int KEEP_LINES = 2; // 今の行の上に残す過去の行数

    private final List<String> history = new ArrayList<>();
    private String current = "";
    private int shown = 0;

    public void show(String text) {
        if (!current.isEmpty()) {
            history.add(current);
            while (history.size() > KEEP_LINES) {
                history.remove(0);
            }
        }
        current = text;
        shown = 0;
    }

    public void clear() {
        history.clear();
        current = "";
        shown = 0;
    }

    /** 毎フレーム呼ぶ:1文字ずつ進める */
    public void update() {
        if (shown < current.length()) {
            shown++;
        }
    }

    public boolean isDone() {
        return shown >= current.length();
    }

    public void skip() {
        shown = current.length();
    }

    /** 画面に出す行(過去の行+今表示中の行) */
    public List<String> getLines() {
        List<String> lines = new ArrayList<>(history);
        if (!current.isEmpty()) {
            lines.add(current.substring(0, shown));
        }
        return lines;
    }
}
