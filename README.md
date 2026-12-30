# uba-content-directory-test

Unity Build Automation (UBA) test project for Content Directory builds, epic UBA-17262
(UBA-17260, UBA-17261).

- Unity 6000.7.0a4 (`ProjectSettings/ProjectVersion.txt`)
- `com.unity.addressables` 4.1.2

The Addressables group `Default Local Group` uses the Content Directory schema and holds a
prefab, a texture and a text file from `Assets/Content`. The scene `Assets/Scenes/Main.unity`
loads the prefab through Addressables and logs `CD_TEST load succeeded` when the content
directory was packaged and can be read.

`Assets/Editor/CdTestSetup.cs` and `Assets/Editor/CdExperiments.cs` are Editor helper scripts
that created the test content and run experiments on it.

In UBA, build it with the target setting "Build Addressables" on.

## Branch `direct-api`: BuildPipeline.BuildContentDirectory without Addressables (UBA Track F1)

- `Assets/DirectContent/CdDirectRoot.asset` is a root asset (`Assets/Scripts/CdDirectRoot.cs`) whose
  `Loadable<GameObject>` points at `Assets/Content/cd-test-cube.prefab`.
- `CdDirectBuild.PreExport` (`Assets/Editor/CdDirectBuild.cs`) calls `BuildPipeline.BuildContentDirectory`
  into `Builds/ContentDirectories/CdDirect`. In UBA, set the target's pre-export method to `CdDirectBuild.PreExport`.
- `CdDirectDeployment`, a `BuildPlayerProcessor`, adds `Builds/ContentDirectories` to the player's
  StreamingAssets and passes the content build's report folder so its types are not stripped.
- At startup `CdDirectLoader` registers `StreamingAssets/CdDirect`, loads the prefab and logs
  `CD_DIRECT load succeeded`.
- `CdDirectBuild.LocalMacBuild` runs the same two steps locally (pre-export, then a macOS player build).
