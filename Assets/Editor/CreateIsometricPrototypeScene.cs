#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Создаёт отдельную тестовую сцену изометрического прототипа.
/// Исходную сцену Starter Assets не изменяет.
/// </summary>
public static class CreateIsometricPrototypeScene
{
    private const string RootFolder = "Assets/Game";
    private const string SceneFolder = RootFolder + "/Scenes";
    private const string MaterialsFolder = RootFolder + "/Materials";
    private const string ScenePath = SceneFolder + "/IsometricPrototype.unity";

    [MenuItem("My Project/Create Isometric Prototype Scene")]
    public static void CreateScene()
    {
        EnsureFolder("Assets", "Game");
        EnsureFolder(RootFolder, "Scenes");
        EnsureFolder(RootFolder, "Materials");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Collider ground = CreateGround();
        GameObject player = CreatePlayer(ground);
        CreateObstacles();
        CreateLighting();
        CreateCamera(player.transform);

        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);

        Selection.activeGameObject = player;
        Debug.Log("Изометрическая тестовая сцена создана: " + ScenePath);
        EditorUtility.DisplayDialog(
            "Изометрический прототип",
            "Тестовая сцена создана. Исходная сцена Starter Assets не изменена.\n\n" +
            "Управление: щёлкните левой кнопкой мыши по земле, чтобы персонаж пошёл к точке.",
            "OK");
    }

    private static Collider CreateGround()
    {
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(2f, 1f, 2f);
        ground.GetComponent<Renderer>().sharedMaterial =
            CreateMaterial("Ground Prototype Material", new Color(0.28f, 0.38f, 0.30f));
        return ground.GetComponent<Collider>();
    }

    private static GameObject CreatePlayer(Collider ground)
    {
        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.tag = "Player";
        player.transform.position = new Vector3(0f, 1f, 0f);
        Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());

        CharacterController characterController = player.AddComponent<CharacterController>();
        characterController.height = 2f;
        characterController.radius = 0.45f;
        characterController.center = Vector3.zero;
        characterController.stepOffset = 0.3f;

        IsometricPlayerController movement = player.AddComponent<IsometricPlayerController>();
        SerializedObject serializedMovement = new SerializedObject(movement);
        serializedMovement.FindProperty("groundCollider").objectReferenceValue = ground;
        serializedMovement.ApplyModifiedPropertiesWithoutUndo();

        player.GetComponent<Renderer>().sharedMaterial =
            CreateMaterial("Player Prototype Material", new Color(0.22f, 0.48f, 0.85f));
        return player;
    }

    private static void CreateObstacles()
    {
        CreateBlock("Obstacle_A", new Vector3(3f, 0.75f, 2f), new Vector3(2f, 1.5f, 1f));
        CreateBlock("Obstacle_B", new Vector3(-3f, 1f, 3f), new Vector3(1f, 2f, 2f));
        CreateBlock("Obstacle_C", new Vector3(2f, 0.5f, -4f), new Vector3(3f, 1f, 1f));
        CreateBlock("Obstacle_D", new Vector3(-4f, 0.5f, -3f), new Vector3(1f, 1f, 3f));
    }

    private static void CreateBlock(string objectName, Vector3 position, Vector3 scale)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = objectName;
        block.transform.position = position;
        block.transform.localScale = scale;
        block.GetComponent<Renderer>().sharedMaterial =
            CreateMaterial(objectName + " Material", new Color(0.48f, 0.43f, 0.36f));
    }

    private static void CreateLighting()
    {
        GameObject lightObject = new GameObject("Directional Light");
        Light directionalLight = lightObject.AddComponent<Light>();
        directionalLight.type = LightType.Directional;
        directionalLight.intensity = 1.2f;
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    private static void CreateCamera(Transform target)
    {
        GameObject cameraObject = new GameObject("Isometric Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 8f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 100f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.16f, 0.19f, 0.23f);
        cameraObject.AddComponent<AudioListener>();

        IsometricCameraFollow follow = cameraObject.AddComponent<IsometricCameraFollow>();
        SerializedObject serializedFollow = new SerializedObject(follow);
        serializedFollow.FindProperty("target").objectReferenceValue = target;
        serializedFollow.ApplyModifiedPropertiesWithoutUndo();

        cameraObject.transform.position = target.position + new Vector3(10f, 10f, -10f);
        cameraObject.transform.LookAt(target.position + Vector3.up);
    }

    private static Material CreateMaterial(string materialName, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        Material material = new Material(shader) { name = materialName };
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);
        else if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);

        string assetPath = AssetDatabase.GenerateUniqueAssetPath(
            MaterialsFolder + "/" + materialName.Replace(" ", "_") + ".mat");
        AssetDatabase.CreateAsset(material, assetPath);
        return material;
    }

    private static void EnsureFolder(string parent, string folderName)
    {
        string path = parent + "/" + folderName;
        if (!AssetDatabase.IsValidFolder(path))
            AssetDatabase.CreateFolder(parent, folderName);
    }

    private static void AddSceneToBuildSettings(string scenePath)
    {
        foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            if (existing.path == scenePath)
                return;

        var scenes = new EditorBuildSettingsScene[EditorBuildSettings.scenes.Length + 1];
        EditorBuildSettings.scenes.CopyTo(scenes, 0);
        scenes[scenes.Length - 1] = new EditorBuildSettingsScene(scenePath, true);
        EditorBuildSettings.scenes = scenes;
    }
}
#endif
