#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Scenes;

/// <summary>
/// Creates the isolated benchmark scene described in the experiment plan.
/// Existing gameplay scenes are left untouched; the generated scene reuses
/// only the boid prefab, grid settings, and flow-field infrastructure assets.
/// </summary>
public static class BoidsSensitivitySceneBuilder
{
    private const string Root = "Assets/Experiments/BoidsSensitivity";
    private const string ScenePath = Root + "/Scenes/BoidsSensitivityTest.unity";
    private const string SubScenePath = Root + "/Scenes/BoidsSensitivityTest_SubScene.unity";
    private const string ConfigPath = Root + "/Configs/BoidsSensitivityConfig.asset";

    [MenuItem("Experiments/Boids Sensitivity/Create Test Scene")]
    public static void CreateTestScene()
    {
        EnsureFolder(Root);
        EnsureFolder(Root + "/Scenes");
        EnsureFolder(Root + "/Configs");
        EnsureFolder(Root + "/Results");

        if (File.Exists(ScenePath) || File.Exists(SubScenePath))
        {
            if (!EditorUtility.DisplayDialog(
                    "Boids sensitivity scene exists",
                    "The generated scene or SubScene already exists. Delete or move it before rebuilding to avoid replacing user edits.",
                    "OK"))
                return;
            return;
        }

        BoidsExperimentConfig config = AssetDatabase.LoadAssetAtPath<BoidsExperimentConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<BoidsExperimentConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
        }

        Scene simulationScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        BoidSettings boidSettings = AssetDatabase.LoadAssetAtPath<BoidSettings>(
            "Assets/_settings/New Boid Settings.asset");
        BoidSpawnerSettings spawnerSettings = AssetDatabase.LoadAssetAtPath<BoidSpawnerSettings>(
            "Assets/_settings/multi.asset");
        GameObject boidPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/enemy.prefab");
        GameObject gridPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/GridDataSingleton.prefab");
        GameObject flowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/FlowFieldGenerator.prefab");

        if (boidSettings == null || spawnerSettings == null || boidPrefab == null ||
            gridPrefab == null || flowPrefab == null)
        {
            EditorUtility.DisplayDialog(
                "Boids sensitivity setup incomplete",
                "One or more expected project assets were not found. Check the paths in BoidsSensitivitySceneBuilder.cs.",
                "OK");
            return;
        }

        GameObject grid = InstantiatePrefabIntoScene(gridPrefab, simulationScene, "GridDataSingleton");
        GameObject flow = InstantiatePrefabIntoScene(flowPrefab, simulationScene, "FlowFieldGenerator");
        _ = grid;
        _ = flow;

        GameObject frameDataObject = new GameObject("FrameData");
        MoveToScene(frameDataObject, simulationScene);
        frameDataObject.AddComponent<FrameDataAuthoring>();

        GameObject configObject = new GameObject("BoidConfig");
        MoveToScene(configObject, simulationScene);
        configObject.AddComponent<BoidConfigAuthoring>().settings = boidSettings;

        GameObject spawnerObject = new GameObject("BoidSpawner");
        MoveToScene(spawnerObject, simulationScene);
        BoidSpawnerAuthoring spawner = spawnerObject.AddComponent<BoidSpawnerAuthoring>();
        spawner.boidPrefab = boidPrefab;
        spawner.settings = spawnerSettings;

        GameObject experimentObject = new GameObject("BoidsSensitivityExperiment");
        MoveToScene(experimentObject, simulationScene);
        BoidsExperimentAuthoring experiment = experimentObject.AddComponent<BoidsExperimentAuthoring>();
        experiment.config = config;
        experiment.autoStart = true;
        experiment.stopWhenAllAgentsReachGoal = true;

        GameObject goalObject = new GameObject("Goal");
        MoveToScene(goalObject, simulationScene);
        goalObject.transform.position = config.goalPosition;
        BoidsExperimentGoalAuthoring goal = goalObject.AddComponent<BoidsExperimentGoalAuthoring>();
        goal.config = config;
        goal.goalPosition = config.goalPosition;
        goal.goalRadius = config.goalRadius;

        CreateObstacle(simulationScene, "PassageWall_A", new Vector3(-25f, 1f, -28f), new Vector3(28f, 2f, 2f));
        CreateObstacle(simulationScene, "PassageWall_B", new Vector3(25f, 1f, -4f), new Vector3(28f, 2f, 2f));
        CreateObstacle(simulationScene, "TurningWall_A", new Vector3(-15f, 1f, 20f), new Vector3(2f, 2f, 28f));
        CreateObstacle(simulationScene, "TurningWall_B", new Vector3(22f, 1f, 42f), new Vector3(34f, 2f, 2f));

        EditorSceneManager.SaveScene(simulationScene, SubScenePath);
        AssetDatabase.Refresh();

        Scene mainScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera(mainScene);
        CreateLight(mainScene);
        CreateGround(mainScene);

        SceneAsset subSceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(SubScenePath);
        GameObject subSceneObject = new GameObject("BoidsSensitivityTest_SubScene");
        MoveToScene(subSceneObject, mainScene);
        SubScene subScene = subSceneObject.AddComponent<SubScene>();
        subScene.SceneAsset = subSceneAsset;
        subScene.AutoLoadScene = true;

        EditorSceneManager.SaveScene(mainScene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        BoidsSensitivityConfigurationCsv.Write(config, Root + "/Configs/experiment_configurations.csv");
        AssetDatabase.Refresh();
        Debug.Log("[BoidsSensitivity] Created " + ScenePath + ". Press Play to run the prototype/full matrix configured in the asset.");
    }

    private static GameObject InstantiatePrefabIntoScene(GameObject prefab, Scene scene, string name)
    {
        GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        instance.name = name;
        MoveToScene(instance, scene);
        return instance;
    }

    private static void MoveToScene(GameObject go, Scene scene)
    {
        if (go.scene != scene)
            SceneManager.MoveGameObjectToScene(go, scene);
    }

    private static void CreateObstacle(Scene scene, string name, Vector3 position, Vector3 size)
    {
        GameObject obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obstacle.name = name;
        obstacle.transform.position = position;
        obstacle.transform.localScale = size;
        obstacle.layer = LayerMask.NameToLayer("Obstacle");
        MoveToScene(obstacle, scene);
        ObstacleAuthoring authoring = obstacle.AddComponent<ObstacleAuthoring>();
        authoring.col = obstacle.GetComponent<Collider>();
    }

    private static void CreateCamera(Scene scene)
    {
        GameObject cameraObject = new GameObject("Experiment Camera");
        MoveToScene(cameraObject, scene);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 95f;
        camera.transform.position = new Vector3(0f, 105f, 0f);
        camera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.035f, 0.05f, 0.07f);
        cameraObject.tag = "MainCamera";
    }

    private static void CreateLight(Scene scene)
    {
        GameObject lightObject = new GameObject("Experiment Light");
        MoveToScene(lightObject, scene);
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    private static void CreateGround(Scene scene)
    {
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Experiment Ground";
        ground.transform.localScale = new Vector3(16f, 1f, 16f);
        MoveToScene(ground, scene);
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
#endif
