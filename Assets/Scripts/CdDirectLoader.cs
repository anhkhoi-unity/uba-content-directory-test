using Unity.Loading;
using UnityEngine;

// Registers the content directory that CdDirectBuild.PreExport built, loads the prefab its root
// asset references, and logs CD_DIRECT lines, so a built player shows whether it shipped and loads.
public static class CdDirectLoader
{
    public const string DirectoryName = "CdDirect";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Load()
    {
#if UNITY_EDITOR
        string root = "Builds/ContentDirectories";
#else
        string root = Application.streamingAssetsPath;
#endif
        string path = root + "/" + DirectoryName;
        if (!System.IO.Directory.Exists(path))
        {
            Debug.LogError("CD_DIRECT load failed: no content directory at " + path);
            return;
        }

        ContentDirectoryHandle handle = ContentLoadManager.RegisterContentDirectory(path);
        CdDirectRoot[] roots = ContentLoadManager.GetRootAssets<CdDirectRoot>(handle);
        if (roots == null || roots.Length == 0)
        {
            Debug.LogError("CD_DIRECT load failed: no CdDirectRoot in " + path);
            return;
        }

        CdDirectRoot rootAsset = roots[0];
        if (rootAsset.prefab.Status != LoadableStatus.Loaded)
            rootAsset.prefab.Load();
        if (rootAsset.prefab.Target == null)
        {
            Debug.LogError("CD_DIRECT load failed: prefab did not load");
            return;
        }

        Object.Instantiate(rootAsset.prefab.Target);
        Debug.Log("CD_DIRECT load succeeded: " + rootAsset.label + " / " + rootAsset.prefab.Target.name);
    }
}
