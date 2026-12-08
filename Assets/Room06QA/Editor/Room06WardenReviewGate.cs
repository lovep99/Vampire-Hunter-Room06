#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class Room06WardenReviewGate
{
    const string Key="Room06WardenReviewGate.Active";
    static Room06WardenReviewGate(){EditorApplication.update+=Poll;}
    public static void Run()
    {
        Room06ThirdPersonGate.ConfigureEditorIndexing(false);
        string output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../.room06-update/warden-20261208/visual-review"));
        Directory.CreateDirectory(output);
        Environment.SetEnvironmentVariable("ROOM06_SAVE_DIRECTORY",Path.Combine(output,"save-"+Guid.NewGuid().ToString("N")));
        Environment.SetEnvironmentVariable("ROOM06_WARDEN_REVIEW_OUTPUT",output);
        SessionState.SetBool(Key,true);
        Room06WardenReviewDriver.Finished=false;
        SessionState.SetFloat(Key+".Deadline",(float)EditorApplication.timeSinceStartup+140);
        EditorSceneManager.OpenScene(Room06Build.ScenePath);
        Room06QualityDriver.SetResolution(1600,900);
        EditorApplication.EnterPlaymode();
    }
    static void Poll()
    {
        if(!SessionState.GetBool(Key,false))return;
        if(EditorApplication.timeSinceStartup>SessionState.GetFloat(Key+".Deadline",0))
        { SessionState.SetBool(Key,false);Room06ThirdPersonGate.ConfigureEditorIndexing(true);EditorApplication.Exit(3);return; }
        if(Room06WardenReviewDriver.Finished){Finish();return;}
        if(EditorApplication.isPlaying && !UnityEngine.Object.FindFirstObjectByType<Room06WardenReviewDriver>())
            new GameObject("Warden visual review").AddComponent<Room06WardenReviewDriver>();
    }
    public static void Finish(){SessionState.SetBool(Key,false);Room06ThirdPersonGate.ConfigureEditorIndexing(true);EditorApplication.Exit(0);}
}
#endif
