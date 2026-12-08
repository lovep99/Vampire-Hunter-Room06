using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VampireCombatTest;
using Object=UnityEngine.Object;

// Builds an independent armored chapel enemy from the team's existing modular kit.
// Its mesh/avatar/controller have no dependency on the finale's Mentor Vampire.
public static class Room06WardenAssets
{
    public const string Root="Assets/Room06/Warden";
    const string Source="Assets/Room06/ReferenceAssets/Demo/Characters/Hunter/Hunter_Modular_Armored.prefab";
    const string AnimationRoot="Assets/Room06/ReferenceAssets/Demo/Characters/Hunter/";

    public static void Build()
    {
        Directory.CreateDirectory(Root);
        AssetDatabase.Refresh();
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(Source);
        if(!source) throw new InvalidDataException("Missing the team's modular armor source.");
        var actor=new GameObject("Crimson Keeper - Bell Warden");
        try
        {
            actor.layer=9;
            var body=actor.AddComponent<CharacterController>();
            body.height=2.12f;body.radius=.44f;body.center=Vector3.up*1.06f;
            body.skinWidth=.035f;body.stepOffset=.28f;body.slopeLimit=45;
            var visual=Object.Instantiate(source,actor.transform);
            visual.name="Bell Warden Armored Model";
            visual.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            visual.transform.localScale=Vector3.one*1.12f;
            // Keep only the model. Old fighter/weapon/movement scripts never run on this enemy.
            foreach(var component in visual.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(component);
            foreach(var node in visual.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(node.gameObject);
            foreach(var component in visual.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(component);
            foreach(var component in visual.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(component);
            var chosen=new HashSet<string>{"Body_Base","Body_Arms","Body_Hands","Lether_pants","Chain_Mail_Chest","Chain_Mail_Pants",
                "Steel_healm_2","Steel_cuiras_2","Steel_Collar_2","Steel_pauldron_2(left)","Steel_pauldron_2(right)",
                "Steel_bracer_1(left)","Steel_bracer_1(right)","Steel_kneecap(left)","Steel_kneecap(right)",
                "Steel_legs_protection(left)","Steel_legs_protection(right)","Steel_boot(left)","Steel_boot(right)","Lether_wide_belt","Cloth_belt_cloth"};
            foreach(var skin in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if(!chosen.Contains(skin.gameObject.name)) { Object.DestroyImmediate(skin.gameObject);continue; }
                skin.gameObject.SetActive(true);skin.updateWhenOffscreen=true;skin.renderingLayerMask|=2u;
                bool plate=skin.name.StartsWith("Steel",StringComparison.Ordinal);
                bool cloth=skin.name.Contains("cloth");
                var materials=skin.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                    materials[i]=MaterialVariant(materials[i],plate ? "AshenIron" : cloth ? "OxbloodCloth":"DarkLeather",
                        plate ? new Color(.65f,.61f,.52f) : cloth ? new Color(.30f,.055f,.045f):new Color(.21f,.18f,.16f),plate?.45f:.1f);
                skin.sharedMaterials=materials;
            }
            foreach(var renderer in visual.GetComponentsInChildren<MeshRenderer>(true)) Object.DestroyImmediate(renderer.gameObject);
            var animator=visual.GetComponentInChildren<Animator>();
            if(!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
                throw new InvalidDataException("Warden requires the modular kit's valid Humanoid avatar.");
            animator.runtimeAnimatorController=Controller();animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            var proxy=actor.AddComponent<CombatFighter>();proxy.enabled=false;proxy.player=false;proxy.hasControl=false;
            proxy.body=body;proxy.label="Crimson Keeper · Bell Warden";proxy.maxHealth=proxy.health=246;
            proxy.attacks=Array.Empty<AttackDefinition>();
            proxy.motion=actor.AddComponent<CombatMotion>();proxy.motion.enabled=false;proxy.motion.actor=animator;proxy.motion.library=Array.Empty<MotionEntry>();
            var presentation=actor.AddComponent<Room06WardenPresentation>();presentation.animator=animator;
            BuildHammer(actor.transform,presentation);
            foreach(var node in actor.GetComponentsInChildren<Transform>(true)) node.gameObject.layer=9;
            PrefabUtility.SaveAsPrefabAsset(actor,Room06DuelAssets.KeeperPath,out bool saved);
            if(!saved) throw new InvalidDataException("Could not save the independent Bell Warden prefab.");
            AssetDatabase.SaveAssets();
            Debug.Log("ROOM06_WARDEN_PREFAB_READY: separate modular armored mesh, sealed helmet, original bell weapon and animator.");
        }
        finally { Object.DestroyImmediate(actor); }
    }

    static Material MaterialVariant(Material source,string family,Color tint,float metal)
    {
        string path=Root+"/"+family+"_"+(source ? source.name.Replace("/","_"):"Plain")+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!material)
        {
            material=source ? new Material(source):new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.name=Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(material,path);
        }
        material.shader=Shader.Find("Universal Render Pipeline/Lit");
        material.SetColor("_BaseColor",tint);material.SetFloat("_Metallic",metal);material.SetFloat("_Smoothness",metal>.5f?.38f:.22f);
        if(family=="AshenIron")
        {
            material.DisableKeyword("_METALLICSPECGLOSSMAP");
            material.SetTexture("_MetallicGlossMap",null);
            material.SetFloat("_Smoothness",.34f);
        }
        EditorUtility.SetDirty(material);return material;
    }
    static AnimatorController Controller()
    {
        const string path=Root+"/BellWarden.controller";
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if(!controller) controller=AnimatorController.CreateAnimatorControllerAtPath(path);
        var stateMachine=controller.layers[0].stateMachine;
        var states=new[]{"Idle","Walk","Kneel","Death","Charge"};
        var clips=new[]{AnimationRoot+"Idle.anim",AnimationRoot+"Walk.anim",AnimationRoot+"Idle.anim","Assets/Demo/Characters/Hunter/Hunter_Death.anim",AnimationRoot+"Run.anim"};
        for(int i=0;i<states.Length;i++)
        {
            var state=stateMachine.states.Select(x=>x.state).FirstOrDefault(x=>x.name==states[i]) ?? stateMachine.AddState(states[i]);
            state.motion=AssetDatabase.LoadAssetAtPath<AnimationClip>(clips[i]);
            if(!state.motion) throw new InvalidDataException("Missing base motion "+clips[i]);
            state.writeDefaultValues=true;
            if(i==0) stateMachine.defaultState=state;
        }
        EditorUtility.SetDirty(controller);return controller;
    }
    static void BuildHammer(Transform parent,Room06WardenPresentation presentation)
    {
        var bronze=MaterialVariant(null,"BellBronze",new Color(.48f,.31f,.13f),.82f);
        var iron=MaterialVariant(null,"BellIron",new Color(.09f,.105f,.12f),.8f);
        var grip=MaterialVariant(null,"HandleLeather",new Color(.09f,.04f,.025f),.05f);
        var weapon=new GameObject("Bell Hammer").transform;weapon.SetParent(parent,false);
        weapon.localPosition=new Vector3(.4f,1.1f,.3f);
        presentation.weapon=weapon;
        Part(weapon,"Haft",PrimitiveType.Cylinder,new Vector3(0,.30f,0),new Vector3(.073f,.55f,.073f),iron);
        Part(weapon,"Leather Grip",PrimitiveType.Cylinder,new Vector3(0,.13f,0),new Vector3(.089f,.25f,.089f),grip);
        for(int i=0;i<8;i++) Part(weapon,"Grip Band "+i,PrimitiveType.Cylinder,new Vector3(0,-.09f+i*.061f,0),new Vector3(.095f,.009f,.095f),bronze);
        var bell=new GameObject("Hammer Head").transform;bell.SetParent(weapon,false);bell.localPosition=new Vector3(0,1.05f,0);
        var mesh=bell.gameObject.AddComponent<MeshFilter>();mesh.sharedMesh=BellMesh();
        bell.gameObject.AddComponent<MeshRenderer>().sharedMaterial=bronze;presentation.weaponHead=bell;
        Part(bell,"Crown",PrimitiveType.Cylinder,new Vector3(0,.36f,0),new Vector3(.31f,.065f,.31f),iron);
        Part(bell,"Clapper",PrimitiveType.Sphere,new Vector3(0,-.27f,0),Vector3.one*.17f,iron);
        for(int i=0;i<8;i++)
        {
            float angle=i*Mathf.PI/4;
            var rib=Part(bell,"Forged Rib "+i,PrimitiveType.Cube,new Vector3(Mathf.Sin(angle)*.285f,-.06f,Mathf.Cos(angle)*.285f),new Vector3(.045f,.56f,.05f),iron);
            rib.localRotation=Quaternion.Euler(0,i*45,0);
        }
        var trail=bell.gameObject.AddComponent<TrailRenderer>();
        trail.time=.16f;trail.startWidth=.16f;trail.endWidth=.008f;trail.emitting=false;
        trail.minVertexDistance=.05f;trail.numCapVertices=2;
        const string trailPath=Root+"/BellTrail.mat";
        var trailMaterial=AssetDatabase.LoadAssetAtPath<Material>(trailPath);
        if(!trailMaterial){trailMaterial=new Material(Shader.Find("Sprites/Default"));AssetDatabase.CreateAsset(trailMaterial,trailPath);}
        trail.sharedMaterial=trailMaterial;trail.startColor=new Color(1,.67f,.26f,.6f);trail.endColor=new Color(.55f,.32f,.1f,0);
    }
    static Transform Part(Transform parent,string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material)
    {
        var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);
        go.transform.localPosition=position;go.transform.localScale=scale;
        Object.DestroyImmediate(go.GetComponent<Collider>());go.GetComponent<Renderer>().sharedMaterial=material;return go.transform;
    }
    static Mesh BellMesh()
    {
        const string path=Root+"/ForgedBell.asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing)return existing;
        const int sides=24;
        float[] height={-.35f,-.30f,-.23f,.06f,.27f,.33f,.27f,.06f,-.23f,-.30f,-.35f};
        float[] radius={.40f,.41f,.35f,.25f,.18f,.12f,.13f,.20f,.30f,.35f,.35f};
        var vertices=new List<Vector3>();var triangles=new List<int>();
        for(int ring=0;ring<height.Length;ring++)for(int side=0;side<sides;side++)
        {float a=side*Mathf.PI*2/sides;vertices.Add(new Vector3(Mathf.Cos(a)*radius[ring],height[ring],Mathf.Sin(a)*radius[ring]));}
        for(int ring=0;ring<height.Length;ring++)for(int side=0;side<sides;side++)
        {
            int a=ring*sides+side,b=ring*sides+(side+1)%sides,c=((ring+1)%height.Length)*sides+side,d=((ring+1)%height.Length)*sides+(side+1)%sides;
            triangles.Add(a);triangles.Add(c);triangles.Add(b);triangles.Add(b);triangles.Add(c);triangles.Add(d);
        }
        var mesh=new Mesh{name="Original Chapel Bell"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
}
