// Historical expansion-only harness, retained with its original result files.
// Its removed blood-ritual boss API belongs to the pre-duel implementation.
// Run Room06ThirdPersonGate for the current independent warden and full route.
#if ROOM06_LEGACY_EXPANSION_20261205
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class Room06ExpansionGate
{
    const string Active = "Room06ExpansionGate.Active", Deadline = "Room06ExpansionGate.Deadline";
    static Room06ExpansionGate() { EditorApplication.update += Poll; }

    public static void PrepareAndRun() { Room06Build.CreateScene(); Run(); }

    public static void Run()
    {
        if (!File.Exists(Room06Build.ScenePath)) throw new FileNotFoundException("Build the expanded scene before running QA.");
        string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../.room06-update/expansion-20261207/qa-output"));
        Directory.CreateDirectory(output);
        Environment.SetEnvironmentVariable("ROOM06_SAVE_DIRECTORY", Path.Combine(output, "save-" + Guid.NewGuid().ToString("N")));
        Environment.SetEnvironmentVariable("ROOM06_EXPANSION_QA_OUTPUT", output);
        SessionState.SetBool(Active, true);
        SessionState.SetFloat(Deadline, (float)EditorApplication.timeSinceStartup + 600);
        EditorSceneManager.OpenScene(Room06Build.ScenePath);
        Room06QualityDriver.SetResolution(1600, 900);
        EditorApplication.EnterPlaymode();
    }

    static void Poll()
    {
        if (!SessionState.GetBool(Active, false)) return;
        if (Room06ExpansionDriver.Finished)
        {
            SessionState.SetBool(Active, false);
            EditorApplication.Exit(Room06ExpansionDriver.Passed ? 0 : 2);
        }
        else if (EditorApplication.timeSinceStartup > SessionState.GetFloat(Deadline, float.MaxValue))
        {
            Debug.LogError("ROOM06_EXPANSION_QA TIMEOUT");
            SessionState.SetBool(Active, false);
            EditorApplication.Exit(3);
        }
        else if (EditorApplication.isPlaying && !UnityEngine.Object.FindFirstObjectByType<Room06ExpansionDriver>())
            new GameObject("Expanded chapel verification").AddComponent<Room06ExpansionDriver>();
    }
}

#endif
