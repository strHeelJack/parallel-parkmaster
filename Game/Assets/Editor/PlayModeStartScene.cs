using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ExpertParkmaster.EditorTools
{
    /// <summary>
    /// Pressing Play always starts at TitleScreen — not whichever scene is open.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayModeStartScene
    {
        static PlayModeStartScene()
        {
            Apply();
        }

        public static void Apply()
        {
            SceneAsset title = AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleSceneBuilder.ScenePath);
            if (title != null)
            {
                EditorSceneManager.playModeStartScene = title;
            }
        }
    }
}