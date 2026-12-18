using System.Linq;
using UnityEditor;

[InitializeOnLoad]
internal static class BathSceneRegistration
{
    static BathSceneRegistration()
    {
        EditorApplication.delayCall += Register;
    }

    static void Register()
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        bool changed = false;
        foreach (var name in new[] { "MainMenuScene", "LevelSelectorScene", "KitchenLevelScene", "Level2", "BathroomLevelScene" })
        {
            string path = "Assets/Scenes/" + name + ".unity";
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(path)) continue;
            int i = scenes.FindIndex(s => s.path == path);
            if (i >= 0 && scenes[i].enabled) continue;
            var item = new EditorBuildSettingsScene(path, true);
            if (i < 0) scenes.Add(item);
            else scenes[i] = item;
            changed = true;
        }
        if (changed) EditorBuildSettings.scenes = scenes.ToArray();
    }
}
