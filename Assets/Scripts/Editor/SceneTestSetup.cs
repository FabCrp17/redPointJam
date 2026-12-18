using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SceneTestSetup
{
    [MenuItem("Tools/Setup Puppet Test")]
    public static void SetupPuppetTest()
    {
        Camera mainCam = Camera.main;
        if (mainCam.transform.parent != null)
        {
            Undo.SetTransformParent(mainCam.transform, null, "Unparent Main Camera");
        }

        DestroyIfExists("Puppet");
        DestroyIfExists("TestFloor");
        DestroyIfExists("HallwayMarkers");

        GameObject puppet = new GameObject("Puppet");
        puppet.transform.position = new Vector3(0f, 1f, 0f);
        puppet.AddComponent<PuppetRunner>();
        Undo.RegisterCreatedObjectUndo(puppet, "Create Puppet");

        GameObject visuals = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        visuals.name = "Visuals";
        visuals.transform.SetParent(puppet.transform, false);

        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "TestFloor";
        floor.transform.position = new Vector3(0f, 0f, 50f);
        floor.transform.localScale = new Vector3(1f, 1f, 12f);
        Undo.RegisterCreatedObjectUndo(floor, "Create TestFloor");

        GameObject markersRoot = new GameObject("HallwayMarkers");
        Undo.RegisterCreatedObjectUndo(markersRoot, "Create HallwayMarkers");
        for (int z = 0; z <= 100; z += 5)
        {
            CreateMarker(markersRoot.transform, new Vector3(-4f, 1.5f, z), $"Marker_L_{z}");
            CreateMarker(markersRoot.transform, new Vector3(4f, 1.5f, z), $"Marker_R_{z}");
        }

        Undo.SetTransformParent(mainCam.transform, puppet.transform, "Parent Main Camera");
        Undo.RecordObject(mainCam.transform, "Position Main Camera");
        mainCam.transform.localPosition = new Vector3(0f, 2f, -6f);
        mainCam.transform.LookAt(puppet.transform.position + Vector3.forward * 2f);

        EditorSceneManager.MarkSceneDirty(puppet.scene);
        Selection.activeGameObject = puppet;
        Debug.Log("Puppet test scene created.");
    }

    private static void DestroyIfExists(string objectName)
    {
        GameObject existing = GameObject.Find(objectName);
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
        }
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
