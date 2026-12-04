using System.Collections.Generic;
using System.Reflection;
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildRollingJumpScene
{
    const string ScenePath = "Assets/Scenes/RollingJumpScene.unity";
    const string ModelPath = "Assets/Models/UP/UP.obj";
    const string TexturePath = "Assets/Models/UP/UP.png";

    [MenuItem("RollingJump/Build Pixel Platform Scene")]
    public static void Build()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        ConfigurePixelTexture();
        if(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath)==null)
            throw new System.InvalidOperationException("UP.obj did not import as a Unity model. Check the Unity Console.");
        var randomState = UnityEngine.Random.state;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var manager = new GameObject("RollingJump | Game Manager");
        var game = manager.AddComponent<OnlyJumpGame>();
        var awake = typeof(OnlyJumpGame).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
        if (awake == null) throw new MissingMethodException("OnlyJumpGame.Awake was not found.");
        awake.Invoke(game, null);

        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene, ScenePath);

        var scenes = new List<EditorBuildSettingsScene>();
        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        foreach (var existing in EditorBuildSettings.scenes)
            if (existing.path != ScenePath) scenes.Add(existing);
        EditorBuildSettings.scenes = scenes.ToArray();
        Selection.activeGameObject = manager;
        UnityEngine.Random.state = randomState;
        Debug.Log("RollingJump pixel platform scene created and added to Build Settings.");
    }

    static void ConfigurePixelTexture()
    {
        var importer=AssetImporter.GetAtPath(TexturePath) as TextureImporter;
        if(importer==null)return;
        importer.filterMode=FilterMode.Point;
        importer.mipmapEnabled=false;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.wrapMode=TextureWrapMode.Clamp;
        importer.maxTextureSize=256;
        importer.SaveAndReimport();
    }
}
