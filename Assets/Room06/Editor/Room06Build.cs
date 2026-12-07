using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Room06Build
{
    public const string ScenePath = "Assets/Room06/Scenes/Room06_RuinedChapel.unity";

    [MenuItem("Vampire Hunter/Room 06/Open Ruined Chapel")]
    public static void OpenChapter()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
        else CreateScene();
    }

    [MenuItem("Vampire Hunter/Room 06/Rebuild chapter scene and assets")]
    public static void CreateScene()
    {
        Room06MotionAssets.BuildPrefabs();
        Room06DuelAssets.Build();
        var hunter = AssetDatabase.LoadAssetAtPath<GameObject>(Room06DuelAssets.HunterPath);
        var thrall = AssetDatabase.LoadAssetAtPath<GameObject>(Room06MotionAssets.WalkerPath);
        var beast = AssetDatabase.LoadAssetAtPath<GameObject>(Room06MotionAssets.BeastPath);
        if (!hunter || !thrall || !beast) throw new InvalidDataException("Restore the upstream combat scene and animation dependencies before building the chapel.");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camObject=new GameObject("Nave camera",typeof(Camera),typeof(AudioListener),typeof(Room06Camera));
        camObject.tag="MainCamera";
        var cam = camObject.GetComponent<Camera>();
        cam.orthographic=false;
        cam.fieldOfView=58;
        cam.nearClipPlane=.18f;
        cam.farClipPlane=85f;
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color(.085f,.10f,.14f);
        var follow=cam.GetComponent<Room06Camera>();
        var rotation=Quaternion.Euler(follow.pitch,follow.yaw,0);
        camObject.transform.position=Room06World.Spawn+Vector3.up*1.3f+rotation*Vector3.back*follow.distance;
        camObject.transform.rotation=rotation;
        ConfigureRendering(cam);

        var root=new GameObject("Room 06 - Broken Faith");
        var world=root.AddComponent<Room06World>();
        Room06WorldAssets.ConfigureAssets(world);
        root.AddComponent<Room06Story>();
        var combat=root.AddComponent<Room06Combat>();
        const string rulesPath="Assets/Room06/Room06SkillBalance.asset";
        combat.skills=AssetDatabase.LoadAssetAtPath<Room06CombatSkills>(rulesPath);
        if (!combat.skills)
        {
            combat.skills=ScriptableObject.CreateInstance<Room06CombatSkills>();
            AssetDatabase.CreateAsset(combat.skills,rulesPath);
        }
        combat.skills.bloodMist = new Room06CombatSkills.Cast("Blood Mist Dash", 0, 20, 8, 0, 0, 3f);
        combat.skills.bloodBurst = new Room06CombatSkills.Cast("Blood Burst", 34, 25, 12, 4.5f, 0, 7f);
        EditorUtility.SetDirty(combat.skills);
        var chapter=root.AddComponent<Room06Chapter>();
        chapter.hunterPrefab=hunter;
        chapter.thrallVisual=thrall;
        chapter.beastPrefab=beast;
        chapter.keeperPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(Room06DuelAssets.KeeperPath);
        chapter.footsteps=Enumerable.Range(1,4).Select(n => AssetDatabase.LoadAssetAtPath<AudioClip>(
            "Assets/Viking Village/Standard Assets/Characters/FirstPersonCharacter/Audio/Footstep0"+n+".wav")).ToArray();
        if (chapter.footsteps.Any(clip => !clip)) throw new InvalidDataException("Missing Viking Village footstep audio.");
        if (!AssetDatabase.IsValidFolder("Assets/Room06/Scenes")) AssetDatabase.CreateFolder("Assets/Room06","Scenes");
        if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new IOException("Could not save chapel scene.");
        var scenes=EditorBuildSettings.scenes.ToList();
        if (!scenes.Any(s=>s.path==ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath,true));
        EditorBuildSettings.scenes=scenes.ToArray();
        AssetDatabase.SaveAssets();
        if(SceneView.lastActiveSceneView)
            SceneView.lastActiveSceneView.LookAt(new Vector3(0,0,0),Quaternion.Euler(49,0,0),18f);
        Debug.Log("ROOM06_SCENE_READY "+ScenePath);
    }

    static void ConfigureRendering(Camera camera)
    {
        var data=camera.GetUniversalAdditionalCameraData();
        data.renderPostProcessing=true;
        data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality=AntialiasingQuality.High;
        camera.allowHDR=true;
        const string profilePath="Assets/Room06/Resources/ChapelLighting.asset";
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
        if(!profile){profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,profilePath);}
        T Effect<T>() where T:VolumeComponent,new()
        {
            if(profile.TryGet<T>(out var existing))return existing;
            var effect=profile.Add<T>(true);AssetDatabase.AddObjectToAsset(effect,profile);return effect;
        }
        Effect<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var bloom=Effect<Bloom>();bloom.intensity.Override(.22f);bloom.threshold.Override(1.15f);bloom.scatter.Override(.55f);
        var grade=Effect<ColorAdjustments>();grade.postExposure.Override(.18f);grade.contrast.Override(6);grade.saturation.Override(-6);
        var volume=new GameObject("Chapel light grading").AddComponent<Volume>();volume.isGlobal=true;volume.sharedProfile=profile;
        EditorUtility.SetDirty(profile);
        var pipeline=GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
        if(pipeline)
        {
            pipeline.supportsHDR=true;pipeline.msaaSampleCount=1;pipeline.shadowDistance=42;pipeline.shadowCascadeCount=2;
            pipeline.mainLightShadowmapResolution=2048;pipeline.supportsCameraDepthTexture=true;
            var settings=new SerializedObject(pipeline);
            settings.FindProperty("m_AdditionalLightsPerObjectLimit").intValue=8;
            settings.FindProperty("m_SupportsLightLayers").boolValue=true;
            settings.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(pipeline);
        }
        // The chapter uses many local candle/window lights. Forward+ avoids
        // the traditional per-object light budget cutting them off on floor tiles.
        var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/URP-Balanced-Renderer.asset");
        if(renderer){renderer.renderingMode=RenderingMode.ForwardPlus;EditorUtility.SetDirty(renderer);}
        QualitySettings.vSyncCount=1;
        PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.companyName="Vampire Hunter";PlayerSettings.productName="Broken Faith";
    }

    [MenuItem("Vampire Hunter/Room 06/Build Windows chapter")]
    public static void BuildWindows()
    {
        if(!File.Exists(ScenePath)) CreateScene();
        string output=Environment.GetEnvironmentVariable("ROOM06_BUILD_PATH");
        if(string.IsNullOrWhiteSpace(output)) output="Builds/Room06-Windows/BrokenFaith.exe";
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=new[]{ScenePath},locationPathName=output,target=BuildTarget.StandaloneWindows64,
            options=BuildOptions.CompressWithLz4HC });
        if(report.summary.result!=BuildResult.Succeeded) throw new Exception("Room 06 build failed: "+report.summary.result);
        Debug.Log("ROOM06_WINDOWS_READY "+Path.GetFullPath(output));
    }

    [MenuItem("Vampire Hunter/Room 06/Export chapter with dependencies")]
    public static void ExportChapter()
    {
        string output=Environment.GetEnvironmentVariable("ROOM06_PACKAGE_PATH");
        if(string.IsNullOrWhiteSpace(output))output="Builds/Room06-BrokenFaith.unitypackage";
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
        var roots=AssetDatabase.FindAssets("",new[]{"Assets/Room06","Assets/Demo/CombatTest_20261129"})
            .Select(AssetDatabase.GUIDToAssetPath).Concat(new[]{"Assets/Demo/Scripts/DemoCamera.cs"})
            .Where(File.Exists).ToArray();
        var dependencies=AssetDatabase.GetDependencies(roots,true)
            .Where(path=>path.StartsWith("Assets/",StringComparison.Ordinal) && File.Exists(path)).Distinct().ToArray();
        // The destination project supplies its own URP package version. Export
        // Assets only so an import cannot inject Unity 6 package source into 2022.
        AssetDatabase.ExportPackage(dependencies,output,ExportPackageOptions.Default);
        Debug.Log("ROOM06_PACKAGE_READY "+Path.GetFullPath(output));
    }
}


