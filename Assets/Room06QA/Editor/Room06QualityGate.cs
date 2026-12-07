using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class Room06QualityGate
{
    const string Active = "Room06QualityGate.Active";
    const string Deadline = "Room06QualityGate.Deadline";
    static Room06QualityGate() { EditorApplication.update += Poll; }

    public static void PrepareAndRun()
    {
        Room06TextureBudget.Apply();
        Room06Build.CreateScene();
        Run();
    }

    public static void Run()
    {
        if (!File.Exists(Room06Build.ScenePath)) Room06Build.CreateScene();
        string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../.room06-update/qa-output"));
        Directory.CreateDirectory(output);
        string save = Path.Combine(output, "save-" + Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("ROOM06_SAVE_DIRECTORY", save);
        Environment.SetEnvironmentVariable("ROOM06_QA_OUTPUT", output);
        SessionState.SetBool(Active, true);
        SessionState.SetFloat(Deadline, (float)EditorApplication.timeSinceStartup + 240);
        EditorSceneManager.OpenScene(Room06Build.ScenePath);
        Room06QualityDriver.SetResolution(1600, 900);
        EditorApplication.EnterPlaymode();
    }

    static void Poll()
    {
        if (!SessionState.GetBool(Active, false)) return;
        if (Room06QualityDriver.Finished)
        {
            SessionState.SetBool(Active, false);
            EditorApplication.Exit(Room06QualityDriver.Passed ? 0 : 2);
            return;
        }
        if (EditorApplication.timeSinceStartup > SessionState.GetFloat(Deadline, float.MaxValue))
        {
            Debug.LogError("ROOM06_QA TIMEOUT");
            SessionState.SetBool(Active, false);
            EditorApplication.Exit(3);
            return;
        }
        if (EditorApplication.isPlaying && !UnityEngine.Object.FindFirstObjectByType<Room06QualityDriver>())
            new GameObject("Room06 verification").AddComponent<Room06QualityDriver>();
    }

    public static void Build()
    {
        PlayerSettings.companyName = "Vampire Hunter";
        PlayerSettings.productName = "Broken Faith";
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,
            new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });
        Room06Build.BuildWindows();
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ROOM06_PACKAGE_PATH")))
            Room06Build.ExportChapter();
    }
}
