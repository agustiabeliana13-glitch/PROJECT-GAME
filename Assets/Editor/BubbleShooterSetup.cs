#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BubbleShooter3D.EditorTools
{
    /// <summary>Menu bantu: Bubble Shooter 3D > Buat Scene Game / Buat Prefab Bubble.</summary>
    public static class BubbleShooterSetup
    {
        [MenuItem("Bubble Shooter 3D/Buat Scene Game")]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            GameBootstrap.CreateSystems();

            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");
            const string path = "Assets/Scenes/BubbleShooter3D.unity";
            EditorSceneManager.SaveScene(scene, path);

            List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == path))
            {
                list.Add(new EditorBuildSettingsScene(path, true));
                EditorBuildSettings.scenes = list.ToArray();
            }

            EditorUtility.DisplayDialog("Bubble Shooter 3D",
                "Scene dibuat di " + path + ".\nTekan Play untuk bermain.", "OK");
        }

        [MenuItem("Bubble Shooter 3D/Buat Prefab Bubble")]
        public static void CreateBubblePrefab()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Bubble";
            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;
            go.AddComponent<Bubble>();

            const string path = "Assets/Prefabs/Bubble.prefab";
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("Bubble Shooter 3D",
                "Prefab dibuat di " + path + ".\nSeret ke kolom 'Bubble Prefab' pada BubbleSpawner (opsional).", "OK");
        }
    }
}
#endif
