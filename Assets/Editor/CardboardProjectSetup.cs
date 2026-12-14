using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.SpatialTracking;
using UnityEngine.XR.Management;

public static class CardboardProjectSetup
{
    private const string MainScenePath = "Assets/Scenes/MyRoom.unity";

    private static readonly string[] ReplacementPrefabPaths =
    {
        "Assets/GoogleVR/Prefabs/Cardboard/GvrReticlePointer.prefab",
        "Assets/GoogleVR/Prefabs/Controller/GvrControllerMain.prefab",
        "Assets/GoogleVR/Prefabs/EventSystem/GvrEventSystem.prefab",
        "Assets/GoogleVR/Prefabs/GvrEditorEmulator.prefab",
        "Assets/GoogleVR/Prefabs/Headset/GvrHeadset.prefab",
        "Assets/GoogleVR/Prefabs/InstantPreview/GvrInstantPreviewMain.prefab"
    };

    [MenuItem("Cardboard/Configure Project and Repair Scenes")]
    public static void ConfigureProject()
    {
        ConfigureAndroidPlayer();
        ConfigureCardboardLoader();
        UpgradeReplacementPrefabs();
        RepairScenes();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("VR_SETUP_CONFIGURED");
    }

    public static void Validate()
    {
        Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        int missingScripts = 0;
        int missingPrefabs = 0;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                missingScripts += child.GetComponents<Component>().Count(component => component == null);
                if (PrefabUtility.IsAnyPrefabInstanceRoot(child.gameObject) &&
                    PrefabUtility.GetPrefabInstanceStatus(child.gameObject) == PrefabInstanceStatus.MissingAsset)
                {
                    missingPrefabs++;
                }
            }
        }

        Camera mainCamera = Camera.main;
        bool hasTrackedCamera = mainCamera != null && mainCamera.GetComponent<TrackedPoseDriver>() != null;
        bool hasCardboardInput = UnityEngine.Object.FindObjectsOfType<CardboardInput>(true).Length > 0;
        bool hasStartup = UnityEngine.Object.FindObjectsOfType<CardboardStartup>(true).Length > 0;
        bool hasWalkMode = UnityEngine.Object.FindObjectsOfType<Player>(true)
            .Any(player => player.activeMode == InputMode.WALK);

        if (missingScripts != 0 || missingPrefabs != 0 || !hasTrackedCamera ||
            !hasCardboardInput || !hasStartup || !hasWalkMode)
        {
            throw new Exception(
                $"VR setup validation failed: missingScripts={missingScripts}, " +
                $"missingPrefabs={missingPrefabs}, trackedCamera={hasTrackedCamera}, " +
                $"cardboardInput={hasCardboardInput}, startup={hasStartup}, walkMode={hasWalkMode}");
        }

        Debug.Log("VR_SETUP_VALIDATION_PASSED");
    }

    public static void ValidateSpawning()
    {
        Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        Player player = UnityEngine.Object.FindObjectsOfType<Player>(true).FirstOrDefault();
        if (player == null || player.floor == null || player.floor.GetComponent<Floor>() == null)
        {
            throw new Exception("MyRoom needs a Player with a Floor component on its assigned floor.");
        }

        FurnitureButton[] furnitureButtons = UnityEngine.Object.FindObjectsOfType<FurnitureButton>(true);
        FoodButton[] foodButtons = UnityEngine.Object.FindObjectsOfType<FoodButton>(true);
        if (furnitureButtons.Length == 0 || foodButtons.Length == 0)
        {
            throw new Exception("MyRoom is missing furniture or food buttons.");
        }

        if (furnitureButtons.Any(button => button.prefab == null) ||
            foodButtons.Any(button => button.prefab == null))
        {
            throw new Exception("Every furniture and food button must have a prefab assigned.");
        }

        if (player.tablePrefabObject == null)
        {
            throw new Exception("Player has no default table prefab assigned.");
        }

        Floor floor = player.floor.GetComponent<Floor>();
        Collider floorCollider = floor.GetComponent<Collider>();
        Table table = UnityEngine.Object.FindObjectsOfType<Table>(true)
            .FirstOrDefault(candidate => candidate.GetComponent<Collider>() != null);
        if (floorCollider == null || table == null)
        {
            throw new Exception("Furniture spawning needs a floor collider; food spawning needs a table collider.");
        }

        RaycastHit floorHit = RaycastDown(floorCollider);
        RaycastHit tableHit = RaycastDown(table.GetComponent<Collider>());
        Player previousInstance = Player.instance;
        InputMode previousMode = player.activeMode;
        UnityEngine.Object previousFurniturePrefab = player.activeFurniturePrefab;
        FurnitureType previousFurnitureType = player.activeFurnitureType;
        UnityEngine.Object previousFoodPrefab = player.activeFoodPrefab;
        FoodType previousFoodType = player.activeFoodType;

        try
        {
            Player.instance = player;

            foreach (FurnitureButton button in furnitureButtons)
            {
                player.activeMode = InputMode.FURNITURE;
                player.activeFurniturePrefab = button.prefab;
                player.activeFurnitureType = button.furnitureType;
                player.activeFoodType = FoodType.None;
                ValidateSingleSpawn(scene, button.prefab, () => floor.OnPress(floorHit));
            }

            foreach (FoodButton button in foodButtons)
            {
                player.activeMode = InputMode.FOOD;
                player.activeFoodPrefab = button.prefab;
                player.activeFoodType = button.foodType;
                player.activeFurnitureType = FurnitureType.None;
                ValidateSingleSpawn(scene, button.prefab, () => table.OnPress(tableHit));
            }
        }
        finally
        {
            Player.instance = previousInstance;
            player.activeMode = previousMode;
            player.activeFurniturePrefab = previousFurniturePrefab;
            player.activeFurnitureType = previousFurnitureType;
            player.activeFoodPrefab = previousFoodPrefab;
            player.activeFoodType = previousFoodType;
        }

        Debug.Log($"VR_SPAWN_VALIDATION_PASSED: {furnitureButtons.Length} furniture and {foodButtons.Length} food prefabs");
    }

    private static RaycastHit RaycastDown(Collider target)
    {
        Physics.SyncTransforms();
        Bounds bounds = target.bounds;
        Ray ray = new Ray(bounds.center + Vector3.up * (bounds.extents.y + 2.0f), Vector3.down);
        if (!target.Raycast(ray, out RaycastHit hit, bounds.extents.y * 2.0f + 4.0f))
        {
            throw new Exception($"Could not raycast onto {target.name} for the spawning test.");
        }

        return hit;
    }

    private static void ValidateSingleSpawn(Scene scene, UnityEngine.Object prefab, Action spawn)
    {
        HashSet<GameObject> existing = new HashSet<GameObject>(scene.GetRootGameObjects());

        try
        {
            spawn();
            GameObject[] created = scene.GetRootGameObjects()
                .Where(gameObject => !existing.Contains(gameObject))
                .ToArray();

            if (created.Length != 1 || !created[0].name.StartsWith(prefab.name))
            {
                throw new Exception(
                    $"Spawning {prefab.name} created {created.Length} unexpected root objects.");
            }
        }
        finally
        {
            foreach (GameObject created in scene.GetRootGameObjects()
                .Where(gameObject => !existing.Contains(gameObject)))
            {
                UnityEngine.Object.DestroyImmediate(created);
            }
        }
    }

    public static void BuildAndroid()
    {
        ConfigureProject();

        if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
        {
            throw new Exception("Could not switch the active build target to Android.");
        }

        EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
        EditorUserBuildSettings.buildAppBundle = false;

        string outputPath = Path.GetFullPath("Build/Android/MyRoom.apk");
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { MainScenePath },
            locationPathName = outputPath,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            throw new Exception(
                $"Android build failed: {report.summary.result}, " +
                $"errors={report.summary.totalErrors}, warnings={report.summary.totalWarnings}");
        }

        Debug.Log($"ANDROID_BUILD_SUCCEEDED: {outputPath}");
    }

    private static void ConfigureAndroidPlayer()
    {
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.Android.optimizedFramePacing = false;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.forceInternetPermission = true;
        PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;

        SerializedObject serializedSettings = new SerializedObject(
            Resources.FindObjectsOfTypeAll<PlayerSettings>()[0]);
        serializedSettings.FindProperty("useCustomMainGradleTemplate").boolValue = true;
        serializedSettings.FindProperty("useCustomGradlePropertiesTemplate").boolValue = true;
        SerializedProperty inputHandler = serializedSettings.FindProperty("activeInputHandler");
        if (inputHandler == null)
        {
            throw new Exception("Could not find the Active Input Handling project setting.");
        }

        // Both: the original game uses UnityEngine.Input; Cardboard uses the Input System package.
        inputHandler.intValue = 2;
        serializedSettings.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureCardboardLoader()
    {
        XRGeneralSettings settings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(
            BuildTargetGroup.Android);
        if (settings == null || settings.Manager == null)
        {
            throw new Exception("Android XR Plug-in Management settings are missing.");
        }

        const string cardboardLoaderType = "Google.XR.Cardboard.XRLoader";
        if (!XRPackageMetadataStore.AssignLoader(settings.Manager, cardboardLoaderType, BuildTargetGroup.Android))
        {
            throw new Exception("Could not enable the Cardboard XR loader for Android.");
        }

        settings.InitManagerOnStart = true;
        SerializedObject manager = new SerializedObject(settings.Manager);
        manager.FindProperty("m_AutomaticLoading").boolValue = true;
        manager.FindProperty("m_AutomaticRunning").boolValue = true;
        manager.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(settings);
        EditorUtility.SetDirty(settings.Manager);
    }

    private static void UpgradeReplacementPrefabs()
    {
        foreach (string path in ReplacementPrefabPaths)
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }
    }

    private static void RepairScenes()
    {
        string currentScene = SceneManager.GetActiveScene().path;
        string[] scenePaths = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(path => path != MainScenePath)
            .ToArray();

        foreach (string scenePath in scenePaths)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            bool changed = false;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(child.gameObject);
                    changed |= removed > 0;
                }
            }

            if (scenePath == MainScenePath)
            {
                changed |= ConfigureMainScene(scene);
            }

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        if (!string.IsNullOrEmpty(currentScene) && currentScene != MainScenePath)
        {
            EditorSceneManager.OpenScene(currentScene, OpenSceneMode.Single);
        }
        else
        {
            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        }
    }

    private static bool ConfigureMainScene(Scene scene)
    {
        bool changed = false;
        Player player = UnityEngine.Object.FindObjectsOfType<Player>(true).FirstOrDefault();
        if (player == null)
        {
            throw new Exception("MyRoom has no Player object.");
        }

        if (player.activeMode != InputMode.WALK)
        {
            player.activeMode = InputMode.WALK;
            EditorUtility.SetDirty(player);
            changed = true;
        }

        if (player.floor == null)
        {
            throw new Exception("MyRoom Player has no floor reference assigned.");
        }

        if (player.floor.GetComponent<Floor>() == null)
        {
            player.floor.AddComponent<Floor>();
            changed = true;
        }

        if (UnityEngine.Object.FindObjectsOfType<CardboardInput>(true).Length == 0)
        {
            player.gameObject.AddComponent<CardboardInput>();
            changed = true;
        }

        if (UnityEngine.Object.FindObjectsOfType<CardboardStartup>(true).Length == 0)
        {
            player.gameObject.AddComponent<CardboardStartup>();
            changed = true;
        }

        if (UnityEngine.Object.FindObjectsOfType<EditorHeadLook>(true).Length == 0)
        {
            player.gameObject.AddComponent<EditorHeadLook>();
            changed = true;
        }

        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            mainCamera = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                .FirstOrDefault(camera => camera.isActiveAndEnabled && camera.CompareTag("MainCamera"));
        }

        if (mainCamera == null)
        {
            throw new Exception("MyRoom has no active camera tagged MainCamera.");
        }

        if (mainCamera.GetComponent<TrackedPoseDriver>() == null)
        {
            mainCamera.gameObject.AddComponent<TrackedPoseDriver>();
            changed = true;
        }

        return changed;
    }
}
