using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace Chihou
{
    public enum GameKey
    {
        Up,
        Down,
        Left,
        Right,
        Confirm,
        Cancel
    }

    /// <summary>
    /// キー入力。Unityの入力設定が「旧Input Manager」でも「Input System」でも動くようにしている。
    /// 操作：↑↓←→（W A S D）で選ぶ ／ Enter・Space・Z で決定 ／ Esc・X・Backspace で戻る
    /// </summary>
    public static class InputKit
    {
        public static bool Pressed(GameKey k)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            switch (k)
            {
                case GameKey.Up: return Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
                case GameKey.Down: return Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
                case GameKey.Left: return Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
                case GameKey.Right: return Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
                case GameKey.Confirm:
                    return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
                        || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Z);
                case GameKey.Cancel:
                    return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.X)
                        || Input.GetKeyDown(KeyCode.Backspace);
            }
            return false;
#elif ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb == null) return false;
            switch (k)
            {
                case GameKey.Up: return kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
                case GameKey.Down: return kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame;
                case GameKey.Left: return kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame;
                case GameKey.Right: return kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame;
                case GameKey.Confirm:
                    return kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame
                        || kb.spaceKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame;
                case GameKey.Cancel:
                    return kb.escapeKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame
                        || kb.backspaceKey.wasPressedThisFrame;
            }
            return false;
#else
            return false;
#endif
        }
    }
}
