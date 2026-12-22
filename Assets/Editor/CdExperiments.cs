using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

// Experiments for UBA-16988. Each method runs in its own batch-mode Editor and logs lines that start with CD_EXP.
public static class CdExperiments
{
    const string AaLibrary = "Library/com.unity.addressables";

    static AddressableAssetSettings Settings => AddressableAssetSettingsDefaultObject.GetSettings(false);

    static void Report(string label, AddressablesPlayerBuildResult result)
    {
        if (result == null)
        {
            Debug.Log("CD_EXP " + label + ": result is null");
            return;
        }

        Debug.Log("CD_EXP " + label + ": error='" + result.Error + "' duration=" + result.Duration);
        var paths = result.FileRegistry.GetFilePaths().ToList();
        Debug.Log("CD_EXP " + label + ": FileRegistry count=" + paths.Count);
        foreach (var p in paths.OrderBy(p => p))
            Debug.Log("CD_EXP " + label + ": registry " + p + " | exists=" + File.Exists(p));

        Debug.Log("CD_EXP " + label + ": ContentDirectoryBuildResults count=" + result.ContentDirectoryBuildResults.Count);
        foreach (var cd in result.ContentDirectoryBuildResults)
        {
            Debug.Log("CD_EXP " + label + ": cd path='" + cd.ContentDirectoryPath + "' reportDir='" + cd.BuildReportDirectory + "' hash=" + cd.Hash + " catalog=" + cd.CatalogName);
            if (Directory.Exists(cd.ContentDirectoryPath))
            {
                foreach (var f in Directory.GetFiles(cd.ContentDirectoryPath, "*", SearchOption.AllDirectories).OrderBy(f => f))
                    Debug.Log("CD_EXP " + label + ": cd file " + f + " | inRegistry=" + paths.Any(p => Path.GetFullPath(p) == Path.GetFullPath(f)));
            }
        }
    }

    static void ListDir(string label, string dir)
    {
        if (!Directory.Exists(dir))
        {
            Debug.Log("CD_EXP " + label + ": dir missing " + dir);
            return;
        }

        foreach (var f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories).OrderBy(f => f))
            Debug.Log("CD_EXP " + label + ": on disk " + f + " | " + new FileInfo(f).Length + " bytes");
    }

    static void SetProjectConfig(string property, object value)
    {
        var type = typeof(AddressableAssetSettings).Assembly.GetType("UnityEditor.AddressableAssets.Settings.ProjectConfigData");
        var prop = type.GetProperty(property);
        if (value is string s)
            value = Enum.Parse(prop.PropertyType, s);
        prop.SetValue(null, value, null);
        Debug.Log("CD_EXP config " + property + "=" + prop.GetValue(null, null));
    }

    // Build with the build layout report on, as the buildpack does when generateBuildLayout is set.
    public static void BuildWithLayout()
    {
        SetProjectConfig("GenerateBuildLayout", true);
        SetProjectConfig("BuildLayoutReportFileFormat", "TXT");
        AddressableAssetSettings.BuildPlayerContent(out var result);
        Report("layout", result);
        ListDir("layout", AaLibrary);
        SetProjectConfig("GenerateBuildLayout", false);
    }

    // Archive mode None, to see whether ContentDirectoryBuildResults points at the loose files.
    public static void BuildLoose()
    {
        var settings = Settings;
        var previous = settings.ContentDirectoryArchiveMode;
        settings.ContentDirectoryArchiveMode = ContentDirectoryArchiveMode.None;
        try
        {
            AddressableAssetSettings.BuildPlayerContent(out var result);
            Report("loose", result);
        }
        finally
        {
            settings.ContentDirectoryArchiveMode = previous;
        }
    }

    // Content update on a project with only Content Directory groups, with the path the buildpack
    // computes for a linked target: <linkedTargetId>/addressables_content_state.bin.
    public static void ContentUpdateCdOnly()
    {
        Debug.Log("CD_EXP update-cd-only: default content state path='" + ContentUpdateScript.GetContentStateDataPath(false) + "'");
        var path = Path.Combine("linked-target", "addressables_content_state.bin");
        try
        {
            var result = ContentUpdateScript.BuildContentUpdate(Settings, path);
            Report("update-cd-only", result);
        }
        catch (Exception e)
        {
            Debug.Log("CD_EXP update-cd-only: threw " + e.GetType().Name + ": " + e.Message);
        }
    }

    // Adds a remote AssetBundle group next to the Content Directory group: the hybrid the docs describe.
    public static void AddRemoteBundledGroup()
    {
        var settings = Settings;
        settings.profileSettings.SetValue(settings.activeProfileId, AddressableAssetSettings.kRemoteLoadPath, "http://localhost/[BuildTarget]");
        settings.BuildRemoteCatalog = true;
        settings.RemoteCatalogBuildPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteBuildPath);
        settings.RemoteCatalogLoadPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteLoadPath);

        const string assetPath = "Assets/Content/bundled-text.txt";
        File.WriteAllText(assetPath, "bundled v1");
        AssetDatabase.ImportAsset(assetPath);

        var group = settings.FindGroup("Remote Bundled Group");
        if (group == null)
            group = settings.CreateGroup("Remote Bundled Group", false, false, true, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
        var schema = group.GetSchema<BundledAssetGroupSchema>();
        schema.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteBuildPath);
        schema.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteLoadPath);
        var entry = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(assetPath), group);
        entry.address = "bundled-text";

        EditorUtility.SetDirty(group);
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        Debug.Log("CD_EXP add-group: done. Groups: " + string.Join(", ", settings.groups.Select(g => g.Name + "[" + string.Join("+", g.Schemas.Select(s => s.GetType().Name)) + "]")));
    }

    public static void BuildMixed()
    {
        AddressableAssetSettings.BuildPlayerContent(out var result);
        Report("mixed", result);
        var statePath = ContentUpdateScript.GetContentStateDataPath(false);
        Debug.Log("CD_EXP mixed: content state path='" + statePath + "' exists=" + File.Exists(statePath));
        ListDir("mixed", "ServerData");
    }

    // Changes one asset in each group, then runs a content update the way the buildpack calls it.
    public static void ContentUpdateMixed()
    {
        var statePath = ContentUpdateScript.GetContentStateDataPath(false);
        Debug.Log("CD_EXP update-mixed: content state path='" + statePath + "' exists=" + File.Exists(statePath));
        File.WriteAllText("Assets/Content/bundled-text.txt", "bundled v2");
        File.WriteAllText("Assets/Content/cd-test-text.txt", "content directory text v2");
        AssetDatabase.Refresh();
        try
        {
            var result = ContentUpdateScript.BuildContentUpdate(Settings, statePath);
            Report("update-mixed", result);
        }
        catch (Exception e)
        {
            Debug.Log("CD_EXP update-mixed: threw " + e.GetType().Name + ": " + e.Message);
        }

        ListDir("update-mixed", "ServerData");
    }
}
