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
