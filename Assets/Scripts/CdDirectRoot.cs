using Unity.Loading;
using UnityEngine;

// Root asset for the direct BuildPipeline.BuildContentDirectory test (UBA Track F1).
// The build includes this asset and everything it references.
[CreateAssetMenu(fileName = "CdDirectRoot", menuName = "Content/CD Direct Root")]
public class CdDirectRoot : ScriptableObject
{
    // Loaded on demand at runtime.
    public Loadable<GameObject> prefab;

    // Loaded together with the root asset.
    public string label = "cd-direct";
}
