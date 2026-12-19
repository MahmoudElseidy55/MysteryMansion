using UnityEditor;
using UnityEngine;

namespace CrystalQuest.Editor
{
    /// <summary>
    /// One-click builder for Shadow Case (Mystery Mansion art, Arabic cases).
    /// Run via command line:
    ///   Unity.exe -batchmode -projectPath D:\UnityProjects\MysteryMansion
    ///             -executeMethod CrystalQuest.Editor.ProjectBuilder.BuildAll -quit
    /// or from the editor menu: Crystal Quest > Build Whole Project.
    /// </summary>
    public static class ProjectBuilder
    {
        [MenuItem("Crystal Quest/Build Whole Project")]
        public static void BuildAll()
        {
            Debug.Log("[ShadowCase] ===== BUILD START =====");

            if (AssetDatabase.LoadAssetAtPath<Object>("Assets/Scenes/SampleScene.unity") != null)
                AssetDatabase.DeleteAsset("Assets/Scenes/SampleScene.unity");

            AssetFinder.ConfigureImporters();
            AssetFinder.SetupTagsAndLayers();
            AssetFinder.BuildSpriteLookup();

            PrefabFactory.BuildAll();
            SceneFactory.BuildMainMenu();
            SceneFactory.BuildCase1();
            SceneFactory.BuildCase2();
            SceneFactory.BuildCase3();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/_Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/_Scenes/Crime1.unity", true),
                new EditorBuildSettingsScene("Assets/_Scenes/Crime2.unity", true),
                new EditorBuildSettingsScene("Assets/_Scenes/Crime3.unity", true),
            };

            PlayerSettings.companyName = "Midnight Manor Team";
            PlayerSettings.productName = "Midnight Manor";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = false;
            PlayerSettings.runInBackground = false;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ShadowCase] ===== BUILD DONE: open Assets/_Scenes/MainMenu and press Play =====");
        }
    }
}
