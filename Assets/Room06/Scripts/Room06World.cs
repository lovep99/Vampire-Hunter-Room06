using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[ExecuteAlways, DefaultExecutionOrder(-1500), DisallowMultipleComponent]
public sealed partial class Room06World : MonoBehaviour
{
    public static readonly Vector3 Spawn = new Vector3(0, 0, -43);
    public static readonly Vector3 Checkpoint = new Vector3(-4, 0, -40);
    public static readonly Vector3 Font = new Vector3(-4.8f, 0, -5);
    public static readonly Vector3 Altar = new Vector3(4.8f, 0, -4);
    public static readonly Vector3 Record = new Vector3(-4.5f, 0, 1);
    public static readonly Vector3 Training = new Vector3(3.7f, 0, 4);
    public static readonly Vector3 Barrier = new Vector3(0, 0, 8);
    public static readonly Vector3 BellExit = new Vector3(-7, 0, 2.5f);
    public static readonly Vector3 MainExit = new Vector3(0, 0, 39);
    public static readonly Vector3 ReturnExit = new Vector3(0, 0, -45);
    public static readonly Vector3 Archive = new Vector3(-24, 0, -3);
    public static readonly Vector3 Vestry = new Vector3(24, 0, -3);
    public static readonly Vector3 CacheWest = new Vector3(-26, 0, 4);
    public static readonly Vector3 CacheSouth = new Vector3(6, 0, -40);
    public static readonly Vector3 SanctumEntrance = new Vector3(0, 0, 16.15f);
    public BoxCollider Seal { get; private set; }
    [SerializeField] Room06WorldPalette kit;

    readonly List<Object> generated = new List<Object>();
    readonly List<NavMeshBuildSource> navigation = new List<NavMeshBuildSource>();
    readonly Dictionary<string, Transform> targets = new Dictionary<string, Transform>();
    readonly Dictionary<string, Light> lamps = new Dictionary<string, Light>();
    readonly Dictionary<string, float> lampValues = new Dictionary<string, float>();
    GameObject scenery;
    NavMeshDataInstance navInstance;
    Material[] masonry, panes;
    Material mortar, edge, iron, brass, oak, wax, flame, ink, parchment, crimson, carpet, holy, foundation, shadeStone;
    Material paving, cloisterPaving, cathedralTrim, cathedralGlazing, moss, ivySurface, dustSurface, mistSurface;

    public Transform Target(string id)
    {
        return id != null && targets.TryGetValue(id, out var point) ? point : null;
    }
    public void SetSealOpen(bool open)
    {
        if (Seal) Seal.gameObject.SetActive(!open);
    }
    public void SetUsed(string id, bool used)
    {
        if (id != null && lamps.TryGetValue(id, out var light))
            light.intensity = lampValues[id] * (used ? .34f : 1f);
    }

    void OnEnable()
    {
        if (!gameObject.scene.IsValid() || scenery) return;
        if (!kit) kit = Resources.Load<Room06WorldPalette>("Room06ChapelKit");
        if (!kit) return;
        scenery = new GameObject("Ruined Chapel · Architecture");
        scenery.transform.SetParent(transform, false);
        // Scene previews rebuild from the same geometry as a build. Do not serialize preview copies.
        scenery.hideFlags = HideFlags.DontSaveInBuild | HideFlags.DontSaveInEditor;
        CreateMaterials();
        BuildArchitecture();
        BuildStations();
        BuildHeritageDetails();
        BuildExpansion();
        ConfigureLighting();
        BuildAtmosphere();
        foreach (var item in scenery.GetComponentsInChildren<Transform>(true))
            item.gameObject.hideFlags = scenery.hideFlags;
        if (Application.isPlaying) BakeNavigation();
    }

    void OnDisable()
    {
        if (navInstance.valid) navInstance.Remove();
        if (scenery) { scenery.SetActive(false); Release(scenery); }
        foreach (var obj in generated) if (obj) Release(obj);
        generated.Clear(); navigation.Clear(); targets.Clear(); lamps.Clear(); lampValues.Clear();
        occluders.Clear();
        Seal = null; EncounterGate = null; scenery = null;
    }
    void Release(Object obj)
    {
        if (Application.isPlaying) Destroy(obj); else DestroyImmediate(obj);
    }
    Material Shade(Material source, string label, string rgb, float glow = 0)
    {
        var m = source ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.name = label;
        ColorUtility.TryParseHtmlString("#"+rgb, out var color);
        m.color = color;
        if (glow > 0)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color.linear * glow);
        }
        m.hideFlags = HideFlags.DontSave;
        generated.Add(m);
        return m;
    }
    void CreateMaterials()
    {
        var blockSurface=kit.wallAshlar ? kit.wallAshlar : kit.stone;
        masonry = new[] {
            Shade(blockSurface,"Weathered warm limestone","ABA799"), Shade(blockSurface,"Aged ashlar","B0AC9F"),
            Shade(blockSurface,"Old dressed stone","A7A395"), Shade(blockSurface,"Damp ashlar","9F9D91") };
        edge = Shade(kit.carvedStone ? kit.carvedStone : kit.stone,"Worn carved stone","B8B4A5");
        mortar = Shade(kit.plain,"Deep mortar","282C2B");
        paving=Shade(kit.floorPaving ? kit.floorPaving : kit.stone,"Monastery paving","AEADA5");
        paving.SetTextureScale("_BaseMap",Vector2.one*.235f);
        paving.SetTextureScale("_BumpMap",Vector2.one*.235f);
        paving.SetTextureScale("_OcclusionMap",Vector2.one*.235f);
        paving.SetFloat("_BumpScale",.88f);
        paving.SetFloat("_Smoothness",.17f);
        cloisterPaving=Shade(paving,"Damp paving of the lower cloister","6B7266");
        cathedralTrim=Shade(kit.cathedralStone ? kit.cathedralStone : kit.stone,"Carved cathedral limestone","BAB3A2");
        cathedralGlazing=Shade(kit.cathedralGlass ? kit.cathedralGlass : kit.plain,"Ancient leaded glass","C7B9A4");
        cathedralGlazing.EnableKeyword("_EMISSION");
        cathedralGlazing.SetColor("_EmissionColor",new Color(.26f,.34f,.42f));
        moss=Shade(kit.mossStone ? kit.mossStone : kit.stone,"Moss at the masonry joints","777C56");
        oak = Shade(kit.timber,"Black oak","968370");
        brass = Shade(kit.bronze,"Liturgical bronze","B78B4F");
        iron = Shade(kit.silver,"Blackened iron","414553");
        ink = Shade(kit.plain,"Faded ink","4E3430");
        parchment = Shade(kit.plain,"Vellum","DACCAA");
        wax = Shade(kit.plain,"Beeswax","E0BB81");
        flame = Shade(kit.plain,"Candlelight","FFCA77",3.8f);
        crimson = Shade(kit.plain,"Blood seal","D24261",.93f);
        holy = Shade(kit.plain,"Consecrated water","285354",.09f);
        holy.SetFloat("_Smoothness",.72f);
        holy.SetFloat("_Metallic",.38f);
        if(kit.floorPaving && kit.floorPaving.HasProperty("_BumpMap"))
        {
            holy.SetTexture("_BumpMap",kit.floorPaving.GetTexture("_BumpMap"));
            holy.SetTextureScale("_BumpMap",Vector2.one*1.7f);
            holy.SetFloat("_BumpScale",.08f);
            holy.EnableKeyword("_NORMALMAP");
        }
        carpet = Shade(kit.plain,"Threadbare wine damask","FFFFFF");
        carpet.SetFloat("_Smoothness",.16f);
        carpet.SetTexture("_BaseMap",Damask());
        carpet.SetTextureScale("_BaseMap",new Vector2(.5f,.42f));
        carpet.SetTextureOffset("_BaseMap",new Vector2(.5f,0));
        foundation=Shade(blockSurface,"Keep foundations","77766C");
        shadeStone=Shade(blockSurface,"Unlit undercroft","434841");
        panes = new[] { Shade(kit.plain,"Nocturne glass","4776A2",.75f),
            Shade(kit.plain,"Glacial glass","8FD8E1",1.1f), Shade(kit.plain,"Amethyst glass","9B8FBA",.8f),
            Shade(kit.plain,"Garnet glass","CA7180",.8f), Shade(kit.plain,"Amber glass","DDB576",.95f) };
    }
    Texture2D Damask()
    {
        const int width=128, height=192;
        var tex=new Texture2D(width,height,TextureFormat.RGB24,true) {
            name="Chapel damask • thread and worn embroidery",wrapMode=TextureWrapMode.Repeat };
        var pixels=new Color32[width*height];
        for(int j=0;j<height;j++) for(int i=0;i<width;i++)
        {
            float x=Mathf.Abs((i+.5f)*2/width-1), y=Mathf.Abs((j+.5f)*2/height-1);
            float lozenge=x*1.28f+y*.83f;
            bool thread=Mathf.Abs(lozenge-.65f)<.019f || Mathf.Abs(lozenge-.71f)<.012f ||
                Mathf.Abs(lozenge-.19f)<.021f || Mathf.Abs(x-.73f)<.012f ||
                (x>.79f && x<.90f && Mathf.Abs(Mathf.Repeat(y*4f+x*3f,1f)-.5f)<.12f) ||
                Mathf.Abs((x-.17f)*(x-.17f)*12+(y-.17f)*(y-.17f)*36-1f)<.17f;
            float variation=Mathf.PerlinNoise(i*.075f,j*.075f)*12f + (i%2==0 ? 3f : 0f) + Noise(i,j)*9f;
            if(thread && Noise(j,i)>.12f)
                pixels[j*width+i]=new Color32((byte)(118+variation),(byte)(85+variation),(byte)(57+variation),255);
            else pixels[j*width+i]=new Color32((byte)(75+variation),(byte)(27+variation*.55f),(byte)(37+variation*.61f),255);
        }
        tex.SetPixels32(pixels); tex.Apply(true,true); tex.hideFlags=HideFlags.DontSave;
        generated.Add(tex);
        return tex;
    }
    void Commit(Room06WorldMesh mesh, string name, Transform parent = null)
    {
        var result = mesh.Finish(parent ? parent : scenery.transform, name);
        result.hideFlags = HideFlags.DontSave;
        generated.Add(result);
    }
    Transform Marker(string id, Vector3 point)
    {
        var item = new GameObject(id);
        item.transform.SetParent(scenery.transform, false);
        item.transform.localPosition = point;
        targets.Add(id,item.transform);
        return item.transform;
    }
    void Solid(string label, Vector3 center, Vector3 size, bool walkable = false, string site = null)
    {
        var item = new GameObject(label);
        item.transform.SetParent(scenery.transform, false);
        item.transform.localPosition = center;
        if (site != null) item.transform.SetParent(targets[site],true);
        var coll = item.AddComponent<BoxCollider>();
        coll.size = size;
        navigation.Add(new NavMeshBuildSource {
            shape = NavMeshBuildSourceShape.Box, transform = item.transform.localToWorldMatrix,
            size = size, area = walkable ? 0 : 1, component = coll });
    }
    void BakeNavigation()
    {
        if (NavMesh.GetSettingsCount() == 0) return;
        var data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0), navigation,
            new Bounds(transform.position + new Vector3(0, 1, -2), new Vector3(66, 12, 96)), Vector3.zero, Quaternion.identity);
        if (!data) return;
        navInstance = NavMesh.AddNavMeshData(data);
        generated.Add(data);
    }
    Light Lamp(string label, Vector3 position, Color color, float power, float range)
    {
        var go = new GameObject(label);
        go.transform.SetParent(scenery.transform, false);
        go.transform.localPosition = position;
        var lamp = go.AddComponent<Light>();
        lamp.type = LightType.Point; lamp.color = color; lamp.intensity = power; lamp.range = range;
        lamp.shadows = LightShadows.None;
        return lamp;
    }
    void ConfigureLighting()
    {
        var fill = Lamp("Moon through the broken vault",new Vector3(-1,9,2),
            new Color(.69f,.79f,.94f),1.10f,32);
        fill.type = LightType.Directional;
        fill.transform.rotation = Quaternion.Euler(53,-37,8);
        fill.shadows = LightShadows.Soft;
        fill.shadowStrength = .87f;
        fill.shadowBias=.045f;
        fill.shadowNormalBias=.28f;
        RenderSettings.sun=fill;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.32f,.36f,.43f);
        RenderSettings.ambientEquatorColor = new Color(.245f,.255f,.27f);
        RenderSettings.ambientGroundColor = new Color(.15f,.15f,.14f);
        // All renderers in the imported hunter, walker and beast prefabs use layer 9.
        // These soft lights reveal their silhouettes while the chapel keeps its local light pools.
        var characterFill=Lamp("Soft character key",Vector3.zero,new Color(.70f,.81f,1),2.0f,30);
        characterFill.type=LightType.Directional;
        characterFill.cullingMask=1<<9;
        characterFill.GetUniversalAdditionalLightData().renderingLayers=2u;
        characterFill.transform.rotation=Quaternion.Euler(38,-20,0);
        var characterEdge=Lamp("Warm character edge",Vector3.zero,new Color(1,.80f,.57f),.75f,30);
        characterEdge.type=LightType.Directional;
        characterEdge.cullingMask=1<<9;
        characterEdge.GetUniversalAdditionalLightData().renderingLayers=2u;
        characterEdge.transform.rotation=Quaternion.Euler(24,151,0);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(.105f,.129f,.144f);
        RenderSettings.fogDensity = .011f;
        Lamp("Rose window • lunar reflection",new Vector3(0,4.6f,13.3f),new Color(.42f,.70f,1),4,10);
        Lamp("West lancet • refracted blue",new Vector3(-6,2,-7),new Color(.37f,.68f,1),2.7f,8);
        var cookie=GlassCookie();
        foreach(var z in new[]{-9f,-2f,5f,12f})
        {
            var p=new Vector3(-7.35f,3.9f,z);
            var window=Lamp("Broken glass • moonlight",p,new Color(.62f,.76f,.92f),32,13);
            window.type=LightType.Spot;
            window.spotAngle=42;
            window.innerSpotAngle=29;
            window.transform.localRotation=Quaternion.LookRotation(new Vector3(3.9f,-3.85f,1.80f));
            window.cookie=cookie;
        }
    }
    Texture2D GlassCookie()
    {
        const int size=96;
        var cookie=new Texture2D(size,size,TextureFormat.RGBA32,true);
        cookie.name="Moonlight through the chapel lancets";
        cookie.wrapMode=TextureWrapMode.Clamp;
        var pixels=new Color[size*size];
        for(int j=0;j<size;j++) for(int i=0;i<size;i++)
        {
            float x=(i+.5f)*2/size-1, y=(j+.5f)*2/size-1;
            float mask=Mathf.Clamp01((1-Mathf.Pow(Mathf.Abs(x)*1.20f,2)-Mathf.Pow(Mathf.Abs(y),1.9f))*3);
            float nx=(x+1)*3+.13f*Mathf.Sin(y*7),ny=(y+1)*4+.18f*Mathf.Sin(x*8);
            float lead=Mathf.SmoothStep(.10f,1,Mathf.Clamp01(Mathf.Min(Mathf.Abs(Mathf.Sin(nx*Mathf.PI)),
                Mathf.Abs(Mathf.Sin(ny*Mathf.PI)))*2.9f));
            float n=Noise(Mathf.FloorToInt(nx)+7,Mathf.FloorToInt(ny)+31);
            Color c=n<.17f ? new Color(.70f,.39f,.22f) : n<.47f ? new Color(.31f,.42f,.69f) : new Color(.32f,.66f,.76f);
            pixels[j*size+i]=c*(lead*mask);
            pixels[j*size+i].a=1f;
        }
        cookie.SetPixels(pixels); cookie.Apply(true,true); cookie.hideFlags=HideFlags.DontSave;
        generated.Add(cookie);
        return cookie;
    }
}
