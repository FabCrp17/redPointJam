using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

[InitializeOnLoad]
public static class SpiderRunnerUiBaker
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string FontFolder = "Assets/Resources/UI/Fonts";

    static SpiderRunnerUiBaker()
    {
        EditorApplication.delayCall += TryBakeActiveScene;
        EditorSceneManager.sceneOpened += OnSceneOpened;
    }

    [MenuItem("Tools/Spider Runner/Bake UI Into Scene")]
    private static void BakeFromMenu()
    {
        if (!EnsureFontAssets())
        {
            return;
        }

        BakeActiveScene();
    }

    private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        if (scene.path == ScenePath)
        {
            EditorApplication.delayCall += TryBakeActiveScene;
        }
    }

    private static void TryBakeActiveScene()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || activeScene.path != ScenePath)
        {
            return;
        }

        var manager = Object.FindFirstObjectByType<GameManager>();
        if (manager == null)
        {
            return;
        }

        if (!NeedsBaking())
        {
            return;
        }

        if (!EnsureFontAssets())
        {
            return;
        }

        BakeActiveScene();
    }

    private static bool NeedsBaking()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        Transform runtimeUi = canvas != null ? canvas.transform.Find("RuntimeGameUI") : null;
        if (runtimeUi == null || runtimeUi.GetComponent<GameUIController>() == null)
        {
            return true;
        }

        Sprite buttonSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/Boton_Seleccionado.png");
        if (buttonSprite == null)
        {
            return true;
        }

        foreach (Image image in runtimeUi.GetComponentsInChildren<Image>(true))
        {
            if (image.GetComponent<Button>() != null && image.sprite != buttonSprite)
            {
                return true;
            }
        }

        return false;
    }

    private static bool EnsureFontAssets()
    {
        Directory.CreateDirectory(FontFolder);
        bool created = CreateFontAsset("Assets/Resources/UI/Fonts/Foul Fiend.ttf",
            "Assets/Resources/UI/Fonts/Foul Fiend SDF.asset");
        created &= CreateFontAsset("Assets/Resources/UI/Fonts/Forum-Regular.otf",
            "Assets/Resources/UI/Fonts/Forum-Regular SDF.asset");
        created &= EnsureButtonSpriteImportSettings();
        if (created)
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        return created;
    }

    private static bool EnsureButtonSpriteImportSettings()
    {
        const string spritePath = "Assets/Resources/UI/Boton_Seleccionado.png";
        TextureImporter importer = AssetImporter.GetAtPath(spritePath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"Cannot configure selected-button art as a sprite: {spritePath}");
            return false;
        }

        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }

        return true;
    }

    private static bool CreateFontAsset(string sourcePath, string assetPath)
    {
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) != null)
        {
            return true;
        }

        Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
        if (sourceFont == null)
        {
            Debug.LogError($"Cannot bake UI: font file not imported or missing: {sourcePath}");
            return false;
        }

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(sourceFont, 120, 9,
            GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        if (fontAsset == null)
        {
            Debug.LogError($"Could not create TMP font asset from {sourcePath}.");
            return false;
        }

        AssetDatabase.CreateAsset(fontAsset, assetPath);
        if (fontAsset.material != null && !AssetDatabase.Contains(fontAsset.material))
        {
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        }
        if (fontAsset.atlasTexture != null && !AssetDatabase.Contains(fontAsset.atlasTexture))
        {
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
        }
        EditorUtility.SetDirty(fontAsset);
        return true;
    }

    private static void BakeActiveScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().path != ScenePath)
        {
            return;
        }

        GameManager manager = Object.FindFirstObjectByType<GameManager>();
        if (manager == null)
        {
            Debug.LogError("Open SampleScene and ensure it contains a GameManager before baking the UI.");
            return;
        }

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        Transform runtimeUi = canvas != null ? canvas.transform.Find("RuntimeGameUI") : null;
        if (runtimeUi == null)
        {
            Debug.LogError("The scene Canvas must contain RuntimeGameUI before the UI can be baked.");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(runtimeUi.gameObject, "Bake Spider Runner UI");
        GameUIController uiController = runtimeUi.GetComponent<GameUIController>();
        if (uiController == null)
        {
            uiController = Undo.AddComponent<GameUIController>(runtimeUi.gameObject);
        }

        uiController.BakeInterfaceForEditor(manager.gameOverPanel);
        EditorUtility.SetDirty(uiController);
        EditorSceneManager.MarkSceneDirty(runtimeUi.gameObject.scene);
        if (!EditorSceneManager.SaveScene(runtimeUi.gameObject.scene))
        {
            Debug.LogError("Could not save the scene after baking the UI.");
            return;
        }

        Selection.activeGameObject = canvas.gameObject;
        Debug.Log("Spider Runner UI is now saved in SampleScene under Canvas/RuntimeGameUI.");
    }
}
