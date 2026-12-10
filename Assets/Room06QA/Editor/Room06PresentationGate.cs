#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class Room06PresentationGate
{
    const string Key = "Room06PresentationGate";
    static Room06PresentationGate()
    {
        EditorApplication.update += Poll;
        EditorApplication.quitting += RestorePreferences;
        Application.logMessageReceived += (_, __, kind) =>
        {
            if (SessionState.GetBool(Key + ".Active", false) &&
                (kind == LogType.Error || kind == LogType.Exception || kind == LogType.Assert))
                SessionState.SetBool(Key + ".Error", true);
        };
    }
    public static void PrepareAndRun() { Room06Build.CreateScene(); Run(); }
    public static void Run()
    {
        if (!File.Exists(Room06Build.ScenePath)) throw new FileNotFoundException(Room06Build.ScenePath);
        string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../.room06-update/presentation-20261210/qa-output"));
        Directory.CreateDirectory(output);
        Room06QaResult.ClearPrevious(output);
        Environment.SetEnvironmentVariable("ROOM06_PRESENTATION_QA_OUTPUT", output);
        Environment.SetEnvironmentVariable("ROOM06_SAVE_DIRECTORY", Path.Combine(output, "save-" + Guid.NewGuid().ToString("N")));
        Room06ThirdPersonGate.ConfigureEditorIndexing(false);
        SessionState.SetBool(Key + ".AsyncShader", ShaderUtil.allowAsyncCompilation);
        SessionState.SetBool(Key + ".PreferencesSaved", true);
        ShaderUtil.allowAsyncCompilation = false;
        SessionState.SetBool(Key + ".Active", true); SessionState.SetBool(Key + ".Error", false);
        SessionState.SetFloat(Key + ".Deadline", (float)EditorApplication.timeSinceStartup + 600);
        Room06PresentationDriver.Finished = Room06PresentationDriver.Passed = false;
        EditorSceneManager.OpenScene(Room06Build.ScenePath);
        Room06QualityDriver.SetResolution(1600, 900);
        EditorApplication.EnterPlaymode();
    }
    static void Poll()
    {
        if (!SessionState.GetBool(Key + ".Active", false)) return;
        if (Room06PresentationDriver.Finished)
        {
            bool ok = Room06PresentationDriver.Passed && !SessionState.GetBool(Key + ".Error", false);
            WriteResult(ok ? 0 : 2, ok ? "completed" : "driver-failure-or-runtime-error");
            SessionState.SetBool(Key + ".Active", false); RestorePreferences(); EditorApplication.Exit(ok ? 0 : 2);
        }
        else if (EditorApplication.timeSinceStartup > SessionState.GetFloat(Key + ".Deadline", float.MaxValue))
        {
            Debug.LogError("ROOM06_PRESENTATION_QA TIMEOUT");
            WriteResult(3, "timeout");
            SessionState.SetBool(Key + ".Active", false); RestorePreferences(); EditorApplication.Exit(3);
        }
        else if (EditorApplication.isPlaying && !UnityEngine.Object.FindFirstObjectByType<Room06PresentationDriver>())
            new GameObject("Room 06 presentation verification").AddComponent<Room06PresentationDriver>();
    }
    static void WriteResult(int exitCode, string reason) => Room06QaResult.Write(
        Environment.GetEnvironmentVariable("ROOM06_PRESENTATION_QA_OUTPUT"), nameof(Room06PresentationGate), exitCode,
        Room06PresentationDriver.Finished, Room06PresentationDriver.Passed, SessionState.GetBool(Key + ".Error", false),
        reason, "Presentation-PlayMode.txt");
    static void RestorePreferences()
    {
        if (!SessionState.GetBool(Key + ".PreferencesSaved", false)) return;
        ShaderUtil.allowAsyncCompilation = SessionState.GetBool(Key + ".AsyncShader", false);
        Room06ThirdPersonGate.ConfigureEditorIndexing(true);
        SessionState.SetBool(Key + ".PreferencesSaved", false);
    }
}
#endif
