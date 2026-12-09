using UnityEngine;

namespace Chihou
{
    /// <summary>
    /// ゲーム開始の入口。シーンに何も置かなくても、再生ボタンを押すと自動でゲームが組み立てられる。
    /// </summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            // 「ドメインのリロードなし」設定でも毎回きれいに始められるよう、記憶を空にする
            UIKit.Reset();
            SpriteBank.Reset();
            AudioKit.Reset();
            Painter.Reset();

            if (Object.FindAnyObjectByType<GameManager>() != null) return;

            // カメラがないシーンでも真っ黒な背景が出るようにしておく
            if (Camera.allCamerasCount == 0)
            {
                GameObject cam = new GameObject("Main Camera");
                Camera c = cam.AddComponent<Camera>();
                c.clearFlags = CameraClearFlags.SolidColor;
                c.backgroundColor = Color.black;
                c.orthographic = true;
                cam.tag = "MainCamera";
            }

            GameObject go = new GameObject("ChihouGame");
            go.AddComponent<GameManager>();
        }
    }
}
