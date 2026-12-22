using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CdTestSetup
{
    const string ContentDir = "Assets/Content";

    // Creates the Addressables settings, three small assets, and converts the default group
    // to the Content Directory schema the same way the Groups window's Convert action does.
    public static void Setup()
    {
        var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
        Directory.CreateDirectory(ContentDir);

        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        var pixels = new Color32[64 * 64];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color32((byte)(i % 64 * 4), (byte)(i / 64 * 4), 128, 255);
        tex.SetPixels32(pixels);
        File.WriteAllBytes(ContentDir + "/cd-test-texture.png", tex.EncodeToPNG());
        File.WriteAllText(ContentDir + "/cd-test-text.txt", "content directory test\n");
        AssetDatabase.Refresh();

        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "cd-test-cube";
        PrefabUtility.SaveAsPrefabAsset(cube, ContentDir + "/cd-test-cube.prefab");
        UnityEngine.Object.DestroyImmediate(cube);

        var group = settings.DefaultGroup;
        AddEntry(settings, group, ContentDir + "/cd-test-cube.prefab", "cd-test-cube");
        AddEntry(settings, group, ContentDir + "/cd-test-texture.png", "cd-test-texture");
        AddEntry(settings, group, ContentDir + "/cd-test-text.txt", "cd-test-text");

        ConvertGroupToContentDirectory(settings, group);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var go = new GameObject("CdLoader");
        go.AddComponent<CdLoader>();
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };

        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        Debug.Log("CD_TEST setup done. Archive mode: " + settings.ContentDirectoryArchiveMode);
        foreach (var g in settings.groups)
            Debug.Log("CD_TEST group '" + g.Name + "' schemas: " + string.Join(", ",
                g.Schemas.Select(s => s.GetType().Name + "(enabled=" + SchemaEnabled(s) + ")")));
    }

    static string SchemaEnabled(AddressableAssetGroupSchema schema)
    {
        if (schema is BundledAssetGroupSchema b) return b.IsEnabled.ToString();
        if (schema is ContentDirectoryGroupSchema c) return c.IsEnabled.ToString();
        return "n/a";
    }

    static void AddEntry(AddressableAssetSettings settings, AddressableAssetGroup group, string path, string address)
    {
        var entry = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(path), group);
        entry.address = address;
    }

    static void ConvertGroupToContentDirectory(AddressableAssetSettings settings, AddressableAssetGroup group)
    {
        var bundled = group.GetSchema<BundledAssetGroupSchema>();
        var cd = group.GetSchema<ContentDirectoryGroupSchema>();
        if (cd == null)
            cd = group.AddSchema<ContentDirectoryGroupSchema>(false);
        if (bundled != null)
        {
            cd.BuildPath.SetVariableById(settings, bundled.BuildPath.Id);
            cd.LoadPath.SetVariableById(settings, bundled.LoadPath.Id);
            bundled.IsEnabled = false;
        }
        cd.IsEnabled = true;
        EditorUtility.SetDirty(group);
    }

    // Builds a macOS player after the content build, as a local end-to-end check.
    public static void BuildMacPlayer()
    {
        BuildLikeBuildpack();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = "Builds/mac/cd-test.app",
            target = BuildTarget.StandaloneOSX,
            options = BuildOptions.None
        });
        Debug.Log("CD_TEST player build result: " + report.summary.result);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(5);
    }

    // Same build with archiving off, so the content is written as loose files.
    public static void BuildLooseLikeBuildpack()
    {
        var settings = AddressableAssetSettingsDefaultObject.GetSettings(false);
        var previous = settings.ContentDirectoryArchiveMode;
        settings.ContentDirectoryArchiveMode = ContentDirectoryArchiveMode.None;
        try { BuildLikeBuildpack(); }
        finally { settings.ContentDirectoryArchiveMode = previous; }
    }

    // Calls Addressables the way the UBA buildpack does: the parameterless BuildPlayerContent,
    // with the BuildScript.buildCompleted hook reading FileRegistry.GetFilePaths() by reflection.
    public static void BuildLikeBuildpack()
    {
        object captured = null;
        BuildScript.buildCompleted = result => captured = result;
        AddressableAssetSettings.BuildPlayerContent();

        if (captured == null)
        {
            Debug.LogError("CD_TEST buildCompleted hook was never called");
            EditorApplication.Exit(2);
            return;
        }
        var error = captured.GetType().GetProperty("Error")?.GetValue(captured, null) as string;
        Debug.Log("CD_TEST result type: " + captured.GetType().FullName + " | Error: '" + error + "'");
        var registry = captured.GetType().GetProperty("FileRegistry")?.GetValue(captured, null);
        var paths = registry?.GetType().GetMethod("GetFilePaths")?.Invoke(registry, null) as IEnumerable<string>;
        if (paths == null)
        {
            Debug.LogError("CD_TEST FileRegistry.GetFilePaths returned null");
            EditorApplication.Exit(3);
            return;
        }
        var list = paths.ToList();
        Debug.Log("CD_TEST FileRegistry count: " + list.Count);
        foreach (var p in list)
            Debug.Log("CD_TEST registry file: " + p + " | exists=" + File.Exists(p));
        if (!string.IsNullOrEmpty(error))
            EditorApplication.Exit(4);
    }
}
