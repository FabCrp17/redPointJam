using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

public static class SceneTestSetup
{
    private const string PrefabsFolder = "Assets/Prefabs/Obstacles";

    [MenuItem("Tools/Setup Puppet Test")]
    public static void SetupPuppetTest()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Stop Play Mode before running SceneTestSetup.");
            return;
        }

        BuildPuppet();
        SaveActiveScene();
        Debug.Log("Puppet test scene created and saved.");
    }

    [MenuItem("Tools/Setup Limbs Test")]
    public static void SetupLimbsTest()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Stop Play Mode before running SceneTestSetup.");
            return;
        }

        GameObject puppet = BuildPuppet();
        BuildLimbs(puppet);
        SaveActiveScene();
        Debug.Log("Limbs test setup created and saved (Q/E arms, A/D legs).");
    }

    [MenuItem("Tools/Setup Spider Test")]
    public static void SetupSpiderTest()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Stop Play Mode before running SceneTestSetup.");
            return;
        }

        GameObject puppet = BuildPuppet();
        Transform[] limbs = BuildLimbs(puppet);
        BuildSpider(puppet, limbs);
        SaveActiveScene();
        Debug.Log("Full test scene created and saved (Puppet + PuppetLimbs + Spider).");
    }

    [MenuItem("Tools/Setup Obstacles Test")]
    public static void SetupObstaclesTest()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Stop Play Mode before running SceneTestSetup.");
            return;
        }

        GameObject puppet = BuildPuppet();
        Transform[] limbs = BuildLimbs(puppet);
        BuildSpider(puppet, limbs);
        BuildTestObstacles();
        SaveActiveScene();
        Debug.Log("Obstacles test scene created and saved (4 LeftArm obstacles + 1 RightLeg obstacle).");
    }

    [MenuItem("Tools/Setup Spawner Test")]
    public static void SetupSpawnerTest()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Stop Play Mode before running SceneTestSetup.");
            return;
        }

        GameObject puppet = BuildPuppet();
        Transform[] limbs = BuildLimbs(puppet);
        BuildSpider(puppet, limbs);
        GameObject[] prefabs = CreateObstaclePrefabs();
        BuildSpawner(puppet, prefabs);
        SaveActiveScene();
        Debug.Log("Spawner test scene created and saved (5 obstacle prefabs in Assets/Prefabs/Obstacles).");
    }

    private static GameObject BuildPuppet()
    {
        Camera mainCam = Camera.main;
        if (mainCam.transform.parent != null)
        {
            Undo.SetTransformParent(mainCam.transform, null, "Unparent Main Camera");
        }

        DestroyAllByName("Puppet");
        DestroyAllByName("PuppetLimbs");
        DestroyAllByName("Spider");
        DestroyAllByName("TestObstacles");
        DestroyAllByName("ObstacleSpawner");
        DestroyAllByName("TestFloor");
        DestroyAllByName("HallwayMarkers");

        GameObject puppet = new GameObject("Puppet");
        puppet.transform.position = new Vector3(0f, 1.35f, 0f);
        Rigidbody puppetBody = puppet.AddComponent<Rigidbody>();
        puppetBody.isKinematic = true;
        puppetBody.useGravity = false;
        puppetBody.interpolation = RigidbodyInterpolation.Interpolate;
        puppet.AddComponent<PuppetRunner>();
        Undo.RegisterCreatedObjectUndo(puppet, "Create Puppet");

        GameObject visuals = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        visuals.name = "Visuals";
        visuals.transform.SetParent(puppet.transform, false);
        Object.DestroyImmediate(visuals.GetComponent<Collider>());

        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "TestFloor";
        floor.transform.position = new Vector3(0f, 0f, 240f);
        floor.transform.localScale = new Vector3(1f, 1f, 50f);
        Undo.RegisterCreatedObjectUndo(floor, "Create TestFloor");

        GameObject markersRoot = new GameObject("HallwayMarkers");
        Undo.RegisterCreatedObjectUndo(markersRoot, "Create HallwayMarkers");
        for (int z = 0; z <= 450; z += 10)
        {
            CreateMarker(markersRoot.transform, new Vector3(-4f, 1.5f, z), $"Marker_L_{z}");
            CreateMarker(markersRoot.transform, new Vector3(4f, 1.5f, z), $"Marker_R_{z}");
        }

        Undo.SetTransformParent(mainCam.transform, puppet.transform, "Parent Main Camera");
        Undo.RecordObject(mainCam.transform, "Position Main Camera");
        mainCam.transform.localPosition = new Vector3(0f, 2f, -6f);
        mainCam.transform.LookAt(puppet.transform.position + Vector3.forward * 2f);

        Selection.activeGameObject = puppet;
        return puppet;
    }

    private static Transform[] BuildLimbs(GameObject puppet)
    {
        PuppetRunner runner = puppet.GetComponent<PuppetRunner>();
        GameObject targetsRoot = new GameObject("LimbTargets");
        targetsRoot.transform.SetParent(puppet.transform, false);
        Undo.RegisterCreatedObjectUndo(targetsRoot, "Create LimbTargets");

        GameObject limbsRoot = new GameObject("PuppetLimbs");
        limbsRoot.transform.position = Vector3.zero;
        Undo.RegisterCreatedObjectUndo(limbsRoot, "Create PuppetLimbs");

        Transform[] limbs =
        {
            CreateLimb(targetsRoot.transform, limbsRoot.transform, puppet.transform, runner, "LeftArm", Key.Q,
                new Vector3(-0.85f, 0.35f, 0f), new Vector3(-1.6f, 1.15f, 0f), new Vector3(0.35f, 0.35f, 0.35f)),
            CreateLimb(targetsRoot.transform, limbsRoot.transform, puppet.transform, runner, "RightArm", Key.E,
                new Vector3(0.85f, 0.35f, 0f), new Vector3(1.6f, 1.15f, 0f), new Vector3(0.35f, 0.35f, 0.35f)),
            CreateLimb(targetsRoot.transform, limbsRoot.transform, puppet.transform, runner, "LeftLeg", Key.A,
                new Vector3(-0.35f, -0.75f, 0f), new Vector3(-1.3f, -0.15f, 0f), new Vector3(0.35f, 0.5f, 0.35f)),
            CreateLimb(targetsRoot.transform, limbsRoot.transform, puppet.transform, runner, "RightLeg", Key.D,
                new Vector3(0.35f, -0.75f, 0f), new Vector3(1.3f, -0.15f, 0f), new Vector3(0.35f, 0.5f, 0.35f))
        };

        Selection.activeGameObject = limbsRoot;
        return limbs;
    }

    private static void BuildSpider(GameObject puppet, Transform[] limbs)
    {
        string[] limbNames = { "LeftArm", "RightArm", "LeftLeg", "RightLeg" };

        GameObject spider = new GameObject("Spider");
        spider.transform.position = new Vector3(puppet.transform.position.x, 4.2f, puppet.transform.position.z);
        Undo.RegisterCreatedObjectUndo(spider, "Create Spider");

        GameObject spiderVisuals = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        spiderVisuals.name = "Visuals";
        spiderVisuals.transform.SetParent(spider.transform, false);
        spiderVisuals.transform.localScale = new Vector3(1.6f, 0.7f, 2f);
        Object.DestroyImmediate(spiderVisuals.GetComponent<Collider>());

        SpiderFollower follower = spider.AddComponent<SpiderFollower>();
        SerializedObject followerSo = new SerializedObject(follower);
        followerSo.FindProperty("puppet").objectReferenceValue = puppet.transform;
        SerializedProperty limbsProp = followerSo.FindProperty("trackedLimbs");
        limbsProp.arraySize = limbs.Length;
        for (int i = 0; i < limbs.Length; i++)
        {
            limbsProp.GetArrayElementAtIndex(i).objectReferenceValue = limbs[i];
        }
        followerSo.ApplyModifiedPropertiesWithoutUndo();

        Vector3[] anchorOffsets =
        {
            new Vector3(-0.6f, -0.25f, 0.25f),
            new Vector3(0.6f, -0.25f, 0.25f),
            new Vector3(-0.35f, -0.25f, -0.35f),
            new Vector3(0.35f, -0.25f, -0.35f)
        };

        Material threadMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Line.mat");
        for (int i = 0; i < limbs.Length; i++)
        {
            GameObject anchor = new GameObject($"Anchor_{limbNames[i]}");
            anchor.transform.SetParent(spider.transform, false);
            anchor.transform.localPosition = anchorOffsets[i];

            GameObject threadObj = new GameObject($"Thread_{limbNames[i]}");
            threadObj.transform.SetParent(spider.transform, false);

            LineRenderer lr = threadObj.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.startWidth = 0.04f;
            lr.endWidth = 0.04f;
            lr.material = threadMaterial;
            lr.startColor = Color.white;
            lr.endColor = Color.white;

            WebThread thread = threadObj.AddComponent<WebThread>();
            SerializedObject threadSo = new SerializedObject(thread);
            threadSo.FindProperty("startPoint").objectReferenceValue = anchor.transform;
            threadSo.FindProperty("endPoint").objectReferenceValue = limbs[i];
            threadSo.ApplyModifiedPropertiesWithoutUndo();
        }

        Camera mainCam = Camera.main;
        Undo.RecordObject(mainCam.transform, "Frame Spider and Puppet");
        mainCam.transform.localPosition = new Vector3(0f, 1.8f, -8.5f);
        mainCam.transform.LookAt(puppet.transform.position + new Vector3(0f, 1.2f, 2f));

        Selection.activeGameObject = spider;
    }

    private static void BuildTestObstacles()
    {
        GameObject obstaclesRoot = new GameObject("TestObstacles");
        Undo.RegisterCreatedObjectUndo(obstaclesRoot, "Create TestObstacles");

        CreateObstacle(obstaclesRoot.transform, "Obstacle_LeftArm_1", new Vector3(-0.85f, 1.54f, 10f), new Vector3(0.7f, 0.55f, 0.5f));
        CreateObstacle(obstaclesRoot.transform, "Obstacle_LeftArm_2", new Vector3(-0.85f, 1.54f, 18f), new Vector3(0.7f, 0.55f, 0.5f));
        CreateObstacle(obstaclesRoot.transform, "Obstacle_LeftArm_3", new Vector3(-0.85f, 1.54f, 26f), new Vector3(0.7f, 0.55f, 0.5f));
        CreateObstacle(obstaclesRoot.transform, "Obstacle_LeftArm_4", new Vector3(-0.85f, 1.54f, 34f), new Vector3(0.7f, 0.55f, 0.5f));
        CreateObstacle(obstaclesRoot.transform, "Obstacle_RightLeg_1", new Vector3(0.35f, 0.44f, 14f), new Vector3(0.7f, 0.55f, 0.5f));
    }

    private static GameObject[] CreateObstaclePrefabs()
    {
        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets/Prefabs", "Obstacles");

        Vector3 barScale = new Vector3(0.7f, 0.55f, 0.5f);
        GameObject obsLeftArm = SaveSingleObstaclePrefab("Obs_LeftArm", new Vector3(-0.85f, 1.54f, 0f), barScale);
        GameObject obsRightArm = SaveSingleObstaclePrefab("Obs_RightArm", new Vector3(0.85f, 1.54f, 0f), barScale);
        GameObject obsLeftLeg = SaveSingleObstaclePrefab("Obs_LeftLeg", new Vector3(-0.35f, 0.44f, 0f), barScale);
        GameObject obsRightLeg = SaveSingleObstaclePrefab("Obs_RightLeg", new Vector3(0.35f, 0.44f, 0f), barScale);

        GameObject comboTemp = new GameObject("Obs_Combo_LA_RL");
        CreateObstacle(comboTemp.transform, "Hit_LeftArm", new Vector3(-0.85f, 1.54f, 0f), barScale);
        CreateObstacle(comboTemp.transform, "Hit_RightLeg", new Vector3(0.35f, 0.44f, 0f), barScale);
        GameObject obsCombo = PrefabUtility.SaveAsPrefabAsset(comboTemp, $"{PrefabsFolder}/Obs_Combo_LA_RL.prefab");
        Object.DestroyImmediate(comboTemp);

        AssetDatabase.SaveAssets();
        return new[] { obsLeftArm, obsRightArm, obsLeftLeg, obsRightLeg, obsCombo };
    }

    private static GameObject SaveSingleObstaclePrefab(string name, Vector3 position, Vector3 scale)
    {
        GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        temp.name = name;
        temp.transform.position = position;
        temp.transform.localScale = scale;
        temp.GetComponent<Collider>().isTrigger = true;
        temp.AddComponent<Obstacle>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, $"{PrefabsFolder}/{name}.prefab");
        Object.DestroyImmediate(temp);
        return prefab;
    }

    private static void BuildSpawner(GameObject puppet, GameObject[] prefabs)
    {
        GameObject spawnerObj = new GameObject("ObstacleSpawner");
        Undo.RegisterCreatedObjectUndo(spawnerObj, "Create ObstacleSpawner");

        ObstacleSpawner spawner = spawnerObj.AddComponent<ObstacleSpawner>();
        SerializedObject so = new SerializedObject(spawner);
        so.FindProperty("puppet").objectReferenceValue = puppet.transform;
        SerializedProperty prefabsProp = so.FindProperty("obstaclePrefabs");
        prefabsProp.arraySize = prefabs.Length;
        for (int i = 0; i < prefabs.Length; i++)
        {
            prefabsProp.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        Selection.activeGameObject = spawnerObj;
    }

    private static void CreateObstacle(Transform parent, string name, Vector3 position, Vector3 scale)
    {
        GameObject obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obstacle.name = name;
        obstacle.transform.SetParent(parent, false);
        obstacle.transform.position = position;
        obstacle.transform.localScale = scale;
        obstacle.GetComponent<Collider>().isTrigger = true;
        obstacle.AddComponent<Obstacle>();
    }

    private static Transform CreateLimb(Transform targetsParent, Transform limbsParent, Transform puppet, PuppetRunner runner,
        string limbName, Key key, Vector3 restPos, Vector3 targetPos, Vector3 scale)
    {
        GameObject restPoint = new GameObject($"{limbName}_Rest");
        restPoint.transform.SetParent(targetsParent, false);
        restPoint.transform.localPosition = restPos;

        GameObject targetPoint = new GameObject($"{limbName}_Target");
        targetPoint.transform.SetParent(targetsParent, false);
        targetPoint.transform.localPosition = targetPos;

        GameObject limb = GameObject.CreatePrimitive(PrimitiveType.Cube);
        limb.name = limbName;
        limb.transform.SetParent(limbsParent, false);
        limb.transform.position = puppet.TransformPoint(restPos);
        limb.transform.localScale = scale;

        Rigidbody limbBody = limb.AddComponent<Rigidbody>();
        limbBody.useGravity = true;
        limbBody.interpolation = RigidbodyInterpolation.Interpolate;
        limbBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        LimbController controller = limb.AddComponent<LimbController>();
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("activationKey").intValue = (int)key;
        so.FindProperty("puppetRunner").objectReferenceValue = runner;
        so.FindProperty("restPoint").objectReferenceValue = restPoint.transform;
        so.FindProperty("targetPoint").objectReferenceValue = targetPoint.transform;
        so.ApplyModifiedPropertiesWithoutUndo();

        limb.AddComponent<LimbHealth>();

        return limb.transform;
    }

    private static void EnsureFolder(string parent, string folderName)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{folderName}"))
        {
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }

    private static void DestroyAllByName(string objectName)
    {
        GameObject existing = GameObject.Find(objectName);
        while (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
            existing = GameObject.Find(objectName);
        }
    }

    private static void SaveActiveScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void CreateMarker(Transform parent, Vector3 position, string name)
    {
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        marker.name = name;
        marker.transform.SetParent(parent, false);
        marker.transform.position = position;
        marker.transform.localScale = new Vector3(0.4f, 3f, 0.4f);
    }
}
