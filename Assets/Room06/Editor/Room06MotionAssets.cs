using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VampireCombatTest;
using Object = UnityEngine.Object;

public static class Room06MotionAssets
{
    public const string HunterPath = "Assets/Room06/Prefabs/HoodedHunter.prefab";
    public const string WalkerPath = "Assets/Room06/Prefabs/ChapelWalker.prefab";
    public const string BeastPath = "Assets/Room06/Prefabs/ChapelBeast.prefab";
    const string Source = "Assets/Demo/CombatTest_20261129/CombatTest_20261129.unity";

    public static void BuildPrefabs()
    {
        Directory.CreateDirectory("Assets/Room06/Prefabs");
        var prior = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var scene = EditorSceneManager.OpenScene(Source, OpenSceneMode.Additive);
        try
        {
            var fighters = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<CombatFighter>(true)).ToArray();
            Save(fighters.Single(x => x.player), HunterPath);
            Save(fighters.First(x => !x.player && !x.beast && x.kind == 0), WalkerPath);
            Save(fighters.Single(x => x.beast), BeastPath);
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
            if (prior.IsValid()) UnityEngine.SceneManagement.SceneManager.SetActiveScene(prior);
        }
        AssetDatabase.SaveAssets();
    }

    static void Save(CombatFighter source, string path)
    {
        if (!source.motion || source.motion.library.Any(x => !x.clip))
            throw new InvalidOperationException("Missing upstream combat animations for " + source.name);
        var copy = Object.Instantiate(source.gameObject);
        try
        {
            copy.name = Path.GetFileNameWithoutExtension(path);
            copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var fighter = copy.GetComponent<CombatFighter>();
            fighter.arena = null;
            fighter.target = null;
            fighter.intro = "";
            fighter.health = fighter.maxHealth;
            fighter.hasControl = true;
            foreach (var renderer in copy.GetComponentsInChildren<Renderer>(true))
                renderer.renderingLayerMask |= 2u;
            if (fighter.weapon) fighter.weapon.equipped = true;
            PrefabUtility.SaveAsPrefabAsset(copy, path);
        }
        finally { Object.DestroyImmediate(copy); }
    }
}
