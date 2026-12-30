using System.IO;
using Unity.Loading;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// UBA Track F1: build a content directory with BuildPipeline.BuildContentDirectory, without Addressables.
// In UBA, set the target's pre-export method to CdDirectBuild.PreExport. It follows the Unity manual
// pages "Create content directories" and "Load content directories" (Unity 6000.7).
public static class CdDirectBuild
{
    public const string BuildsPath = "Builds/ContentDirectories";
    const string RootAssetPath = "Assets/DirectContent/CdDirectRoot.asset";
    const string PrefabPath = "Assets/Content/cd-test-cube.prefab";

    // UBA calls this in the Editor before it builds Addressables and the player.
    public static void PreExport()
    {
        string outputPath = BuildsPath + "/" + CdDirectLoader.DirectoryName;
        var parameters = new BuildContentDirectoryParameters
        {
            outputPath = outputPath,
            rootAssetPaths = new[] { RootAssetPath },
            options = BuildContentOptions.None,
        };

        BuildReport report = BuildPipeline.BuildContentDirectory(parameters);
        Debug.Log("CD_DIRECT build result: " + report.summary.result + " target=" + report.summary.platform + " output=" + outputPath);
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("CD_DIRECT BuildContentDirectory failed: " + report.summary.result);

        foreach (string file in Directory.GetFiles(outputPath, "*", SearchOption.AllDirectories))
            Debug.Log("CD_DIRECT built file " + file + " | " + new FileInfo(file).Length + " bytes");
    }

    // Local check: what UBA does with the pre-export method set (pre-export, then the player build).
    public static void LocalMacBuild()
    {
        PreExport();
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = "Build/cd-direct-mac/cd-direct.app",
            target = BuildTarget.StandaloneOSX,
            options = BuildOptions.None,
        });
        Debug.Log("CD_DIRECT player build result: " + report.summary.result);
    }

    // One-time setup that created Assets/DirectContent/CdDirectRoot.asset.
    public static void CreateRootAsset()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var root = ScriptableObject.CreateInstance<CdDirectRoot>();
        root.prefab = new Loadable<GameObject>(LoadableObjectIdEditorUtility.CreateLoadableObjectId(prefab));
        AssetDatabase.CreateAsset(root, RootAssetPath);
        AssetDatabase.SaveAssets();
        Debug.Log("CD_DIRECT created " + RootAssetPath + " -> " + PrefabPath);
    }
}

// Adds the built content directories to the player's StreamingAssets, as in the Unity manual.
class CdDirectDeployment : BuildPlayerProcessor
{
    public override void PrepareForBuild(BuildPlayerContext buildPlayerContext)
    {
        string buildsPath = CdDirectBuild.BuildsPath;
        if (!Directory.Exists(buildsPath) || Directory.GetDirectories(buildsPath).Length == 0)
        {
            Debug.Log("CD_DIRECT no content directories to add");
            return;
        }

        buildPlayerContext.AddAdditionalPathToStreamingAssets(buildsPath);
        Debug.Log("CD_DIRECT added " + buildsPath + " to StreamingAssets");

        // Keep the types the content uses from being stripped.
        foreach (string directory in Directory.GetDirectories(buildsPath))
        {
            if (BuildHistory.TryGetBuildSummaryForOutputPath(directory, out BuildReportSummary summary) &&
                BuildHistory.TryGetBuildReportDirectory(summary.BuildSessionGUID, out string reportDirectory))
            {
                buildPlayerContext.AddPreviousBuildReportDirectory(reportDirectory);
                Debug.Log("CD_DIRECT kept types from " + reportDirectory);
            }
        }
    }
}
