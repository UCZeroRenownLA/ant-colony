using System.Linq;
using AntColony.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AntColony.EditorTools
{
    /// <summary>Editor menu to create the game's main scene, so the repository needs no hand-written scene files.</summary>
    static class SceneSetup
    {
        const string ScenePath = "Assets/_Project/Scenes/Skirmish.unity";

        [MenuItem("Backyard Colony/Create Skirmish Scene")]
        static void CreateSkirmishScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = cameraGo.AddComponent<Camera>();
            cam.orthographic = true;
            cameraGo.transform.position = new Vector3(0, 0, -10);

            new GameObject("Backyard Colony").AddComponent<ColonyGame>();

            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.All(s => s.path != ScenePath))
            {
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }

            Debug.Log($"Created {ScenePath} and added it to the build. Press Play to start a skirmish.");
        }
    }
}
