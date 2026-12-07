import javax.swing.*;

/** ゲームの入口。名前を聞いてウィンドウを開く */
public class Main {
    public static void main(String[] args) {
        // Swing の処理は専用のスレッドで行うのが決まり
        SwingUtilities.invokeLater(() -> {
            String name = JOptionPane.showInputDialog(null, "主人公の名前を入力してください(10文字まで)",
                "各地方の敵討伐ゲーム", JOptionPane.QUESTION_MESSAGE);
            if (name == null || name.isBlank()) {
                name = "勇者";
            }
            name = name.strip();
            if (name.length() > 10) {
                name = name.substring(0, 10);
            }

            JFrame frame = new JFrame("各地方の敵討伐ゲーム");
            GamePanel panel = new GamePanel(name);
            frame.add(panel);
            frame.pack();
            frame.setResizable(false);
            frame.setLocationRelativeTo(null);
            frame.setDefaultCloseOperation(JFrame.EXIT_ON_CLOSE);
            frame.setVisible(true);
            panel.requestFocusInWindow();
        });
    }
}
