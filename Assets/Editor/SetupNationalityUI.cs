using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using NationalityMarks.UI;
using MHCockpit.ModuleUI;
using MHCockpit.ModuleUI.Editor;

[InitializeOnLoad]
public static class SetupNationalityUI
{
    static SetupNationalityUI()
    {
        EditorApplication.delayCall += AutoRunIfMissing;
        EditorSceneManager.sceneOpened += (s, mode) => AutoRunIfMissing();
    }

    private static void AutoRunIfMissing()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        var activeScene = SceneManager.GetActiveScene();
        if (activeScene.name != "AIRCRAFT NATIONALITY AND REGISTRATION MARKS") return;

        var existingCanvas = GameObject.Find("ModuleUI Canvas");
        if (existingCanvas != null) return;

        Debug.Log("[SetupNationalityUI] ModuleUI Canvas not found in active scene. Auto-running setup...");
        Run();
    }

    [MenuItem("Tools/Nationality Marks/Setup UI", false, 100)]
    public static void Run()
    {
        Debug.Log("[SetupNationalityUI] Starting Nationality Marks UI Setup...");

        string scenePath = "Assets/Scenes/AIRCRAFT NATIONALITY AND REGISTRATION MARKS.unity";
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "AIRCRAFT NATIONALITY AND REGISTRATION MARKS")
        {
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        }

        if (!scene.IsValid())
        {
            Debug.LogError("[SetupNationalityUI] Failed to open scene: " + scenePath);
            return;
        }

        // 1. Deactivate legacy BottomPanel
        int bottomPanelsDeactivated = 0;
        var allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var t in allTransforms)
        {
            if (t != null && t.gameObject.name == "BottomPanel" && t.gameObject.scene == scene)
            {
                t.gameObject.SetActive(false);
                EditorUtility.SetDirty(t.gameObject);
                bottomPanelsDeactivated++;
            }
        }
        Debug.Log($"[SetupNationalityUI] Deactivated {bottomPanelsDeactivated} legacy BottomPanel instance(s).");

        // 2. Locate PageNavigationController GameObject
        var navCtrl = Object.FindFirstObjectByType<PageNavigationController>(FindObjectsInactive.Include);
        if (navCtrl == null)
        {
            Debug.LogError("[SetupNationalityUI] PageNavigationController not found in scene!");
            return;
        }

        // 3. Attach Nationality_ModuleNavigationAdapter if missing
        var adapter = navCtrl.GetComponent<Nationality_ModuleNavigationAdapter>();
        if (adapter == null)
        {
            adapter = navCtrl.gameObject.AddComponent<Nationality_ModuleNavigationAdapter>();
            EditorUtility.SetDirty(navCtrl.gameObject);
            Debug.Log("[SetupNationalityUI] Attached Nationality_ModuleNavigationAdapter.");
        }

        // 4. Attach Nationality_NextButtonPulseController if missing
        var pulse = navCtrl.GetComponent<Nationality_NextButtonPulseController>();
        if (pulse == null)
        {
            pulse = navCtrl.gameObject.AddComponent<Nationality_NextButtonPulseController>();
            EditorUtility.SetDirty(navCtrl.gameObject);
            Debug.Log("[SetupNationalityUI] Attached Nationality_NextButtonPulseController.");
        }

        // 5. Load settings
        var settings = AssetDatabase.LoadAssetAtPath<ModuleUISettings>("Assets/ModuleUISettings.asset");
        if (settings == null)
        {
            Debug.LogWarning("[SetupNationalityUI] ModuleUISettings.asset not found at Assets/ModuleUISettings.asset.");
        }

        // 6. Build ModuleUI hierarchy
        var ui = ModuleUISetup.SetUp(null, settings, adapter, 8, 8, false);
        if (ui != null)
        {
            Debug.Log("[SetupNationalityUI] Successfully built ModuleUI: " + ui.name);
        }
        else
        {
            Debug.LogError("[SetupNationalityUI] ModuleUISetup.SetUp returned null!");
            return;
        }

        // 7. Mark scene dirty & save
        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);
        Debug.Log($"[SetupNationalityUI] Scene saved: {saved}");
    }
}
