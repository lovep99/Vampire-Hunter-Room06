using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using VampireCombatTest;
using Room06Duel;
using Object = UnityEngine.Object;

// Assets and animator states from finale/throne-room-20261206 @ 4393f58.
// Copies live inside Room06 with separate GUIDs; shared chapter imports stay intact.
public static class Room06DuelAssets
{
    public const string Root = "Assets/Room06/ReferenceAssets";
    public const string HunterPath = "Assets/Room06/Prefabs/DuelHunter.prefab";
    public const string KeeperPath = "Assets/Room06/Prefabs/DuelKeeper.prefab";

    public static void Build()
    {
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Root + "/Demo/Characters/Hunter/Hunter_Animator.controller");
        if (!controller) throw new InvalidDataException("Restore the reference duel animation controller.");
        ConvertMaterials();
        SaveActor(false, controller, HunterPath);
        SaveActor(true, controller, KeeperPath);
        AssetDatabase.SaveAssets();
    }

    static void ConvertMaterials()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) throw new InvalidOperationException("The Room06 URP Lit shader is missing.");
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { Root }))
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (!material || material.shader == shader || material.shader.name != "Standard") continue;
            Texture albedo = material.GetTexture("_MainTex");
            Color tint = material.color;
            float smoothness = material.GetFloat("_Glossiness");
            material.shader = shader;
            material.SetTexture("_BaseMap", albedo);
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
        }
    }

    static void SaveActor(bool keeper, RuntimeAnimatorController controller, string path)
    {
        string folder = Root + "/Demo/Characters/" + (keeper ? "MentorVampire" : "LatestRogue");
        string modelPath = folder + (keeper ? "/vampire-rigged.fbx" : "/hooded-rogue-rigged.fbx");
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        var material = AssetDatabase.LoadAssetAtPath<Material>(folder + (keeper ? "/Elias Vampire.mat" : "/Hooded Rogue.mat"));
        if (!source || !material) throw new InvalidDataException("Missing reference actor: " + modelPath);
        var actor = new GameObject(keeper ? "Crimson Keeper" : "Hunter");
        actor.layer = 9;
        try
        {
            var body = actor.AddComponent<CharacterController>();
            body.height = 1.8f; body.radius = .32f; body.center = Vector3.up * .9f;
            body.skinWidth = .035f; body.stepOffset = .3f; body.slopeLimit = 50;
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(source, actor.transform);
            visual.name = keeper ? "Reference Vampire Model" : "Reference Hooded Rogue Model";
            visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var animator = visual.GetComponentInChildren<Animator>();
            if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
                throw new InvalidDataException("Reference actor requires a valid Humanoid avatar: " + modelPath);
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (keeper)
            {
                var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                var grip = new GameObject("Dagger Grip").transform;
                grip.SetParent(hand, false);
                grip.SetLocalPositionAndRotation(new Vector3(.030f, .134f, -.016f),
                    Quaternion.LookRotation(-Room06ReferenceMentorImporter.BackOfPalm, Room06ReferenceMentorImporter.PalmWidth));
            }
            foreach (var skin in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skin.sharedMaterial = material;
                skin.updateWhenOffscreen = true;
                skin.renderingLayerMask |= 2u;
            }
            if (!keeper) Room06DuelTorchAssets.Attach(actor);
            var visualAnimator = actor.AddComponent<ThroneRoomVisualAnimator>();
            visualAnimator.animator = animator;
            var presentation = actor.AddComponent<ThroneRoomPresentation>();
            presentation.mentor = keeper;
            // Proxy for existing chapter encounters and zombie contact queries.
            // The reference Animator is the sole owner of these two actor poses.
            var proxy = actor.AddComponent<CombatFighter>();
            proxy.enabled = false; proxy.hasControl = false; proxy.player = !keeper;
            proxy.body = body; proxy.label = keeper ? "Crimson Keeper" : "The Hunter";
            proxy.maxHealth = proxy.health = keeper ? 110 : 100;
            proxy.attacks = Array.Empty<AttackDefinition>();
            proxy.motion = actor.AddComponent<CombatMotion>();
            proxy.motion.enabled = false; proxy.motion.actor = animator;
            proxy.motion.library = Array.Empty<MotionEntry>();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            PrefabUtility.SaveAsPrefabAsset(actor, path);
        }
        finally { Object.DestroyImmediate(actor); }
    }
}
