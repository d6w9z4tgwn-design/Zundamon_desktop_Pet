#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using ZundamonDesktopPet;

namespace ZundamonDesktopPetEditor
{
    public static class ZundamonDesktopPetSetup
    {
        [MenuItem("Tools/Zundamon Desktop Pet/Setup Selected Model")]
        private static void SetupSelectedModel()
        {
            var root = Selection.activeGameObject;
            if (root == null)
            {
                EditorUtility.DisplayDialog(
                    "Zundamon Desktop Pet",
                    "Hierarchy でずんだもんモデルの Root を選択してください。",
                    "OK");
                return;
            }

            Undo.RegisterFullObjectHierarchyUndo(root, "Setup Zundamon Desktop Pet");

            EnsureMainCamera();
            GetOrAdd<ZundamonHitArea>(root);
            GetOrAdd<ZundamonDragController>(root);
            GetOrAdd<ZundamonNaturalBehavior>(root);

            var windowManager = GameObject.Find("DesktopPetWindowManager");
            if (windowManager == null)
            {
                windowManager = new GameObject("DesktopPetWindowManager");
                Undo.RegisterCreatedObjectUndo(windowManager, "Create Desktop Pet Window Manager");
            }
            GetOrAdd<DesktopPetWindow>(windowManager);

            EditorUtility.SetDirty(root);
            EditorUtility.SetDirty(windowManager);

            EditorUtility.DisplayDialog(
                "Zundamon Desktop Pet",
                "セットアップ完了です。\n\n" +
                "Unity Editor: 自然なLive2D挙動を確認\n" +
                "Windows Build: アイコンの背面へ埋め込み + 入力シールド\n\n" +
                "F8: デスクトップへ再アタッチ\n" +
                "F9: 直接操作ON/OFF\n" +
                "Esc: 終了",
                "OK");
        }

        [MenuItem("Tools/Zundamon Desktop Pet/Apply Recommended Player Settings")]
        private static void ApplyPlayerSettings()
        {
            PlayerSettings.runInBackground = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = false;
            PlayerSettings.allowFullscreenSwitch = false;

            EditorUtility.DisplayDialog(
                "Zundamon Desktop Pet",
                "推奨設定を適用しました。\n\n" +
                "Run In Background: ON\n" +
                "Fullscreen Mode: Windowed\n" +
                "Resizable Window: OFF\n" +
                "Fullscreen Switch: OFF",
                "OK");
        }

        [MenuItem("Tools/Zundamon Desktop Pet/Apply Human-Like Tuning to Selected Model")]
        private static void ApplyHumanLikeTuningToSelectedModel()
        {
            var root = Selection.activeGameObject;
            var behaviour = root != null ? root.GetComponent<ZundamonNaturalBehavior>() : null;
            if (behaviour == null)
            {
                EditorUtility.DisplayDialog(
                    "Zundamon Desktop Pet",
                    "ZundamonNaturalBehavior が付いたモデルRootを選択してください。\n" +
                    "未セットアップの場合は先に Setup Selected Model を実行してください。",
                    "OK");
                return;
            }

            Undo.RecordObject(behaviour, "Apply Human-Like Tuning");
            behaviour.ApplyHumanLikeTuning();
            EditorUtility.SetDirty(behaviour);

            EditorUtility.DisplayDialog(
                "Zundamon Desktop Pet",
                "人らしい待機動作の調整値を適用しました。\n\n" +
                "視線: 速い\n顔: やや遅れて追従\n体: さらに遅れて追従\n" +
                "自発しぐさ: 小さく・低頻度\n眠気: 約70秒から",
                "OK");
        }

        [MenuItem("Tools/Zundamon Desktop Pet/Setup Selected Model", true)]
        private static bool ValidateSetup()
        {
            return Selection.activeGameObject != null;
        }

        [MenuItem("Tools/Zundamon Desktop Pet/Apply Human-Like Tuning to Selected Model", true)]
        private static bool ValidateApplyHumanLikeTuning()
        {
            return Selection.activeGameObject != null &&
                   Selection.activeGameObject.GetComponent<ZundamonNaturalBehavior>() != null;
        }

        private static T GetOrAdd<T>(GameObject gameObject) where T : Component
        {
            var component = gameObject.GetComponent<T>();
            if (component == null) component = Undo.AddComponent<T>(gameObject);
            return component;
        }

        private static void EnsureMainCamera()
        {
            var camera = Camera.main;
            if (camera == null)
            {
                var cameraObject = new GameObject("Main Camera");
                Undo.RegisterCreatedObjectUndo(cameraObject, "Create Main Camera");
                cameraObject.tag = "MainCamera";
                camera = cameraObject.AddComponent<Camera>();
                cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            }

            camera.orthographic = true;
            if (camera.orthographicSize <= 0.01f) camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            EditorUtility.SetDirty(camera);
        }
    }
}
#endif
