/** ゲームが今どの場面にいるか */
public enum GameState {
    TITLE,          // タイトル画面
    REGION_INTRO,   // 地方の名前を表示中
    COMMAND,        // コマンド選択(たたかう/わざ/どうぐ/ぼうぎょ)
    SKILL_MENU,     // わざを選んでいる
    ITEM_MENU,      // 道具を選んでいる
    EVENTS,         // 戦闘の出来事を再生中
    REGION_CLEAR,   // 地方クリア(レベルアップ表示)
    GAME_OVER,
    GAME_CLEAR
}
