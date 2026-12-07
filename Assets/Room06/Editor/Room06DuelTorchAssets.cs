using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// BuildThroneRoom.CreateGitHubTorch / PrepareHeldTorch, finale @4393f58.
// Only isolated VikingTorch copies and newly generated materials are modified.
public static class Room06DuelTorchAssets
{
    const string Root = "Assets/Room06/ReferenceAssets/VikingTorch";
    const string Prefab = Root + "/Viking Village/Prefabs/Props/pf_torch_fire_01.prefab";
    const string Materials = Root + "/ConvertedMaterials";

    public static void Attach(GameObject hunter)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        if (!source) throw new InvalidDataException("Restore the isolated source handheld torch: " + Prefab);
        if (!AssetDatabase.IsValidFolder(Materials)) AssetDatabase.CreateFolder(Root, "ConvertedMaterials");
        var torch = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PrefabUtility.UnpackPrefabInstance(torch, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        torch.name = "Hunter Handheld Torch";
        torch.transform.SetParent(hunter.transform, false);
        torch.transform.localPosition = new Vector3(-.38f, .98f, .16f);
        torch.transform.localRotation = Quaternion.Euler(0, 0, -12);
        torch.transform.localScale = Vector3.one;

        foreach (var child in torch.GetComponentsInChildren<Transform>(true))
        {
            if (!child) continue;
            string name = child.name.ToLowerInvariant();
            if (name.Contains("smoke") || name.Contains("spark"))
            { Object.DestroyImmediate(child.gameObject); continue; }
            child.gameObject.layer = 0;
            GameObjectUtility.SetStaticEditorFlags(child.gameObject, 0);
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(child.gameObject);
            foreach (var component in child.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(component);
            foreach (var collider in child.GetComponents<Collider>()) Object.DestroyImmediate(collider);
            foreach (var rigidbody in child.GetComponents<Rigidbody>()) Object.DestroyImmediate(rigidbody);
        }
        foreach (var lod in torch.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(lod);
        foreach (var renderer in torch.GetComponentsInChildren<Renderer>(true))
        {
            bool particle = renderer is ParticleSystemRenderer;
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++) materials[i] = Convert(materials[i], particle);
            renderer.sharedMaterials = materials;
            renderer.renderingLayerMask |= 2u;
            if (particle)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
        }
        foreach (var particles in torch.GetComponentsInChildren<ParticleSystem>(true))
        {
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.prewarm = false; main.startDelay = 0; main.playOnAwake = true;
        }
        foreach (var light in torch.GetComponentsInChildren<Light>(true))
        {
            light.shadows = LightShadows.None;
            light.range = Mathf.Min(light.range, 3.8f);
        }
        var rimObject = new GameObject(hunter.name + " Torch Rim Light");
        rimObject.transform.SetParent(hunter.transform, false);
        rimObject.transform.localPosition = new Vector3(.8f, 2.3f, -1f);
        var rim = rimObject.AddComponent<Light>();
        rim.type = LightType.Point; rim.color = new Color(1f,.48f,.2f);
        rim.intensity = 2.1f; rim.range = 8f; rim.shadows = LightShadows.Soft;
    }

    static Material Convert(Material source, bool particle)
    {
        if (!source) return null;
        string sourcePath = AssetDatabase.GetAssetPath(source);
        if (!sourcePath.StartsWith(Root + "/", StringComparison.Ordinal))
            throw new InvalidDataException("Torch conversion may only read isolated source materials: " + sourcePath);
        string key = "Held_" + source.name.Replace('/', '_') + (particle ? "_Particle" : "_Surface");
        string path = Materials + "/" + key + ".mat";
        Shader shader = particle ? AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Shaders/Room06TorchAdditive.shader")
            : Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) throw new InvalidDataException("Missing isolated URP torch shader.");
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
        else material.shader = shader;
        material.name = key;
        string serialized = File.ReadAllText(sourcePath);
        var albedo = Texture(serialized, "_BaseMap") ?? Texture(serialized, "_MainTex");
        material.SetTexture("_BaseMap", albedo);
        if (particle)
        {
            material.SetColor("_BaseColor", Color.white);
            material.renderQueue = (int)RenderQueue.Transparent;
        }
        else
        {
            bool metal = source.name.Contains("sword") || source.name.Contains("steel");
            material.SetColor("_BaseColor", source.name.Contains("torch") ? new Color(.31f,.17f,.075f) :
                metal ? new Color(.24f,.25f,.27f) : Color.white);
            material.SetFloat("_Metallic", metal ? .68f : .02f);
            material.SetFloat("_Smoothness", metal ? .42f : .2f);
            var normal = Texture(serialized, "_BumpMap");
            material.SetTexture("_BumpMap", normal);
            if (normal) { material.EnableKeyword("_NORMALMAP"); material.SetFloat("_BumpScale", .5f); }
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    static Texture2D Texture(string serialized, string property)
    {
        var match = Regex.Match(serialized, @"- " + property + @":\s+m_Texture: \{fileID: [^,]+, guid: ([a-f0-9]{32})");
        return match.Success ? AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(match.Groups[1].Value)) : null;
    }
}
