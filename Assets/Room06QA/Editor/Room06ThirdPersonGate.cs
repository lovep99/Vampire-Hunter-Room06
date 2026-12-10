#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class Room06ThirdPersonGate
{
    const string Active="Room06ThirdPersonGate.Active",Deadline="Room06ThirdPersonGate.Deadline",Failed="Room06ThirdPersonGate.Failed";
    static Room06ThirdPersonGate()
    {
        EditorApplication.update+=Poll;
        Application.logMessageReceived+=(message,trace,type)=>
        {
            if(SessionState.GetBool(Active,false) && (type==LogType.Exception || type==LogType.Error || type==LogType.Assert))
                SessionState.SetBool(Failed,true);
        };
    }
    public static void PrepareAndRun(){Room06Build.CreateScene();Run();}
    public static void Run()
    {
        ConfigureEditorIndexing(false);
        if(!File.Exists(Room06Build.ScenePath))throw new FileNotFoundException("Build the native third-person chapel scene first.");
        ConfigureAsyncShaderCompilation(false);
        string output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../.room06-update/presentation-20261210/legacy-regression"));
        Directory.CreateDirectory(output);
        Room06QaResult.ClearPrevious(output);
        Environment.SetEnvironmentVariable("ROOM06_SAVE_DIRECTORY",Path.Combine(output,"save-"+Guid.NewGuid().ToString("N")));
        Environment.SetEnvironmentVariable("ROOM06_THIRDPERSON_QA_OUTPUT",output);
        SessionState.SetBool(Active,true);SessionState.SetBool(Failed,false);
        SessionState.SetFloat(Deadline,(float)EditorApplication.timeSinceStartup+600);
        Room06ThirdPersonDriver.Finished=Room06ThirdPersonDriver.Passed=false;
        EditorSceneManager.OpenScene(Room06Build.ScenePath);
        Room06QualityDriver.SetResolution(1600,900);
        EditorApplication.EnterPlaymode();
    }
    static void Poll()
    {
        if(!SessionState.GetBool(Active,false))return;
        if(Room06ThirdPersonDriver.Finished)
        {
            bool ok=Room06ThirdPersonDriver.Passed && !SessionState.GetBool(Failed,false);
            WriteResult(ok ? 0 : 2,ok ? "completed" : "driver-failure-or-runtime-error");
            SessionState.SetBool(Active,false);
            ConfigureEditorIndexing(true);
            ConfigureAsyncShaderCompilation(true);
            EditorApplication.Exit(ok ? 0 : 2);
        }
        else if(EditorApplication.timeSinceStartup>SessionState.GetFloat(Deadline,float.MaxValue))
        {
            Debug.LogError("ROOM06_THIRDPERSON_QA TIMEOUT");SessionState.SetBool(Active,false);
            WriteResult(3,"timeout");
            ConfigureEditorIndexing(true);ConfigureAsyncShaderCompilation(true);EditorApplication.Exit(3);
        }
        else if(EditorApplication.isPlaying && !UnityEngine.Object.FindFirstObjectByType<Room06ThirdPersonDriver>())
            new GameObject("Native third-person chapter verification").AddComponent<Room06ThirdPersonDriver>();
    }
    static void WriteResult(int exitCode,string reason)=>Room06QaResult.Write(
        Environment.GetEnvironmentVariable("ROOM06_THIRDPERSON_QA_OUTPUT"),nameof(Room06ThirdPersonGate),exitCode,
        Room06ThirdPersonDriver.Finished,Room06ThirdPersonDriver.Passed,SessionState.GetBool(Failed,false),
        reason,"ThirdPerson-PlayMode.txt");
    // A freshly spawned model can otherwise render the editor's cyan shader
    // compilation placeholder in screenshots. Keep the prior editor preference.
    static void ConfigureAsyncShaderCompilation(bool restore)
    {
        const string key = "Room06ThirdPersonGate.PreviousAsyncShaderCompilation";
        if (restore)
        {
            if (SessionState.GetBool(key + ".Saved", false))
                ShaderUtil.allowAsyncCompilation = SessionState.GetBool(key, false);
            SessionState.SetBool(key + ".Saved", false);
        }
        else
        {
            if (!SessionState.GetBool(key + ".Saved", false))
                SessionState.SetBool(key, ShaderUtil.allowAsyncCompilation);
            SessionState.SetBool(key + ".Saved", true);
            ShaderUtil.allowAsyncCompilation = false;
        }
    }
    // Unity 6000.6's delayed editor search index can throw before gameplay starts.
    // Temporarily disable only startup indexing, restoring its prior preference;
    // all actual engine/game errors still fail the gate.
    internal static void ConfigureEditorIndexing(bool restore)
    {
        var type = Type.GetType("UnityEditor.Search.SearchSettings, UnityEditor.QuickSearchModule");
        var property = type?.GetProperty("indexOnEditorStartup", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (property == null || !property.CanWrite) return;
        const string key = "Room06ThirdPersonGate.PreviousStartupIndexing";
        if (restore)
        {
            if (SessionState.GetBool(key + ".Saved", false))
                property.SetValue(null, SessionState.GetBool(key, false));
            SessionState.SetBool(key + ".Saved", false);
        }
        else
        {
            SessionState.SetBool(key, (bool)property.GetValue(null));
            SessionState.SetBool(key + ".Saved", true);
            property.SetValue(null, false);
        }
        type.GetMethod("Save", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, null);
    }
}
#endif
