using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

// Loads one addressable prefab at startup and logs the result, so a built player shows
// whether the content directory was packaged and can be read.
public class CdLoader : MonoBehaviour
{
    public string address = "cd-test-cube";

    void Start()
    {
        Addressables.LoadAssetAsync<GameObject>(address).Completed += handle =>
        {
            if (handle.Status == AsyncOperationStatus.Succeeded)
            {
                Instantiate(handle.Result);
                Debug.Log("CD_TEST load succeeded: " + handle.Result.name);
            }
            else
            {
                Debug.LogError("CD_TEST load failed: " + handle.OperationException);
            }
        };
    }
}
