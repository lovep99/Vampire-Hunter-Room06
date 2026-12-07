using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System.IO;
using System.Collections.Generic;

public static class Room06WorldAssets
{
    public static void ConfigureAssets(Room06World world)
    {
        RefreshPalette();
        var serialized=new SerializedObject(world);
        serialized.FindProperty("kit").objectReferenceValue=AssetDatabase.LoadAssetAtPath<Room06WorldPalette>(
            "Assets/Room06/Resources/Room06ChapelKit.asset");
        serialized.ApplyModifiedPropertiesWithoutUndo();
        if(world.enabled)
        {
            world.enabled=false;
            world.enabled=true;
        }
    }

    public static void RefreshPalette()
    {
        var palette=AssetDatabase.LoadAssetAtPath<Room06WorldPalette>("Assets/Room06/Resources/Room06ChapelKit.asset");
        const string library="Assets/Chapters/LibraryHall/";
        const string courtyard="Assets/Chapters/Courtyard/ThirdParty/";
        const string cathedral="Assets/Demo/CathedralTest/";
        T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
        palette.floorPaving=Load<Material>(library+"Materials/Detail_Monastery_Floor.mat");
        palette.wallAshlar=Load<Material>(library+"Materials/Hall_Wall_Ashlar.mat");
        palette.carvedStone=Load<Material>(library+"Materials/Hall_Carved_Pale.mat");
        palette.mossStone=Load<Material>(library+"Materials/Hall_Mossy_Stone.mat");
        palette.columnOneMaterial=Load<Material>(library+"Materials/Detail_Gothic_Column_1.mat");
        palette.columnTwoMaterial=Load<Material>(library+"Materials/Detail_Gothic_Column_2.mat");
        palette.columnThreeMaterial=Load<Material>(library+"Materials/Detail_Gothic_Column_3.mat");
        palette.bookMaterial=Load<Material>(library+"Materials/Detail_Open_Book.mat");
        palette.columnOne=Load<GameObject>(library+"ThirdParty/LibraryDetail20261117/columns/GothiColumn-Concrete01.fbx");
        palette.columnTwo=Load<GameObject>(library+"ThirdParty/LibraryDetail20261117/columns/GothiColumn-Concrete02.fbx");
        palette.columnThree=Load<GameObject>(library+"ThirdParty/LibraryDetail20261117/columns/GothiColumn-Concrete03.fbx");
        palette.openBook=Load<GameObject>(library+"ThirdParty/LibraryDetail20261117/book/OpenBook.obj");
        palette.statue=Load<GameObject>(courtyard+"NewAssets20261111/prefabs/hooded-figure-statue.prefab");
        palette.ivy=Load<GameObject>(courtyard+"Ivy20261111/low-poly-ivy.prefab");
        palette.archBay=Load<GameObject>(courtyard+"Stonework20261111/prefabs/gothic-arch-bay.prefab");
        palette.altarModel=Load<GameObject>(cathedral+"Source/altar_01.fbx");
        palette.chandelier=Load<GameObject>(cathedral+"Source/chandelier_01.fbx");
        palette.windowBay=Load<GameObject>(cathedral+"Source/wall_window_01.fbx");
        palette.roseWindow=Load<GameObject>(cathedral+"Source/wall_rose_window_01.fbx");
        palette.buttress=Load<GameObject>(cathedral+"Source/flying_buttress_01.fbx");
        palette.cathedralStone=Load<Material>(cathedral+"Generated/Cathedral stone.mat");
        palette.cathedralGlass=Load<Material>(cathedral+"Generated/Stained glass.mat");
        palette.chandelierIron=Load<Material>(cathedral+"Generated/Chandelier iron.mat");
        palette.carvedDoorMaterial=Load<Material>(cathedral+"Generated/DoorEntrance oak and iron.mat");
        palette.doorLeft=Load<Mesh>(cathedral+"Generated/DoorEntrance Left.asset");
        palette.doorRight=Load<Mesh>(cathedral+"Generated/DoorEntrance Right.asset");
        palette.atmosphereShader=Load<Shader>("Assets/Room06/Resources/Room06Atmosphere.shader");
        EditorUtility.SetDirty(palette);
        AssetDatabase.SaveAssetIfDirty(palette);
    }

    public static void InspectAssets()
    {
        RefreshPalette();
        var palette=AssetDatabase.LoadAssetAtPath<Room06WorldPalette>("Assets/Room06/Resources/Room06ChapelKit.asset");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var camera=new GameObject("Inspection").AddComponent<Camera>();
        camera.transform.rotation=Quaternion.Euler(19,157,0);
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color(.11f,.12f,.14f);
        camera.fieldOfView=43;
        var lamp=new GameObject("Softbox").AddComponent<Light>();
        lamp.type=LightType.Directional;
        lamp.transform.rotation=Quaternion.Euler(37,-25,0);
        lamp.intensity=1.4f;
        RenderSettings.ambientLight=new Color(.7f,.7f,.7f);
        RenderSettings.ambientMode=AmbientMode.Flat;
        var targets=new[]{palette.columnOne,palette.columnTwo,palette.columnThree,palette.statue,palette.archBay,
            palette.altarModel,palette.chandelier,palette.windowBay,palette.roseWindow,palette.buttress,palette.openBook,palette.ivy};
        var materials=new[]{palette.columnOneMaterial,palette.columnTwoMaterial,palette.columnThreeMaterial,null,null,
            palette.cathedralStone,palette.chandelierIron,palette.cathedralStone,palette.cathedralStone,palette.cathedralStone,palette.bookMaterial,null};
        var report=new List<string>();
        string output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../.room06-update/art-inspection"));
        Directory.CreateDirectory(output);
        var rt=new RenderTexture(720,720,24);
        rt.Create();
        camera.targetTexture=rt;
        for(int n=0;n<targets.Length;n++)
        {
            if(!targets[n]) continue;
            var model=Object.Instantiate(targets[n]);
            var renderers=model.GetComponentsInChildren<Renderer>();
            var bounds=renderers[0].bounds;
            foreach(var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                if(!materials[n])continue;
                var slots=renderer.sharedMaterials;
                for(int k=0;k<slots.Length;k++)
                    slots[k]=slots[k] && slots[k].name.Contains("window atlas") ? palette.cathedralGlass : materials[n];
                renderer.sharedMaterials=slots;
            }
            report.Add(targets[n].name+" center="+bounds.center+" size="+bounds.size);
            camera.transform.position=bounds.center-camera.transform.forward*bounds.size.magnitude*1.30f;
            camera.nearClipPlane=.03f;
            camera.farClipPlane=bounds.size.magnitude*8;
            camera.aspect=1;
            var request=new RenderPipeline.StandardRequest {destination=rt};
            RenderPipeline.SubmitRenderRequest(camera,request);
            RenderPipeline.SubmitRenderRequest(camera,request);
            var old=RenderTexture.active;
            RenderTexture.active=rt;
            var texture=new Texture2D(720,720,TextureFormat.RGB24,false);
            texture.ReadPixels(new Rect(0,0,720,720),0,0);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(output,n.ToString("D2")+"-"+targets[n].name+".png"),texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            RenderTexture.active=old;
            Object.DestroyImmediate(model);
        }
        camera.targetTexture=null;
        rt.Release();
        Object.DestroyImmediate(rt);
        File.WriteAllLines(Path.Combine(output,"bounds.txt"),report);
        Debug.Log("ROOM06_ASSET_INSPECTION "+output);
    }
}
