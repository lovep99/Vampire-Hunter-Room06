using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class Room06World
{
    void Update()
    {
        if(Application.isPlaying && holy)
            holy.SetTextureOffset("_BumpMap",new Vector2(Time.time*.013f,Time.time*.007f));
    }

    void BuildAtmosphere()
    {
        if(!kit.atmosphereShader) return;
        mistSurface=new Material(kit.atmosphereShader) {name="Thin chapel air"};
        mistSurface.SetColor("_BaseColor",new Color(.47f,.57f,.61f,.07f));
        mistSurface.SetFloat("_Speed",.023f);
        mistSurface.hideFlags=HideFlags.DontSave;
        generated.Add(mistSurface);
        dustSurface=new Material(kit.atmosphereShader) {name="Dust in moonlight"};
        dustSurface.SetColor("_BaseColor",new Color(.94f,.85f,.64f,.32f));
        dustSurface.SetFloat("_Mode",1);
        dustSurface.hideFlags=HideFlags.DontSave;
        generated.Add(dustSurface);
        BuildSurfaceWear();
        var haze=new GameObject("Drifting air beneath the vault");
        haze.transform.SetParent(scenery.transform,false);
        var system=haze.AddComponent<ParticleSystem>();
        var main=system.main;
        main.loop=true;
        main.prewarm=true;
        main.startLifetime=18f;
        main.startSpeed=.06f;
        main.startSize=new ParticleSystem.MinMaxCurve(4.5f,8f);
        main.startColor=Color.white;
        main.maxParticles=96;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        var emission=system.emission;emission.rateOverTime=3f;
        var shape=system.shape;
        shape.shapeType=ParticleSystemShapeType.Box;
        shape.scale=new Vector3(56,.35f,84);
        shape.position=new Vector3(0,.30f,-2);
        var velocity=system.velocityOverLifetime;
        velocity.enabled=true;velocity.x=.06f;velocity.y=0;velocity.z=.035f;
        var color=system.colorOverLifetime;
        color.enabled=true;
        color.color=new Gradient {colorKeys=new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            alphaKeys=new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.65f,.23f),new GradientAlphaKey(.65f,.72f),new GradientAlphaKey(0,1)}};
        var renderer=haze.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=mistSurface;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.sortingFudge=-2;
        if(!Application.isPlaying) system.Simulate(18f,true,true);

        var dust=new GameObject("Slow dust motes");
        dust.transform.SetParent(scenery.transform,false);
        var motes=dust.AddComponent<ParticleSystem>();
        main=motes.main;main.loop=true;main.prewarm=true;
        main.startLifetime=22;main.startSpeed=.035f;
        main.startSize=new ParticleSystem.MinMaxCurve(.009f,.022f);
        main.maxParticles=360;main.startColor=Color.white;
        emission=motes.emission;emission.rateOverTime=12;
        shape=motes.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(56,3.1f,84);shape.position=new Vector3(0,1.6f,-2);
        var noise=motes.noise;noise.enabled=true;noise.strength=.14f;noise.frequency=.16f;noise.scrollSpeed=.08f;
        color=motes.colorOverLifetime;color.enabled=true;
        color.color=new Gradient {colorKeys=new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            alphaKeys=new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.9f,.23f),new GradientAlphaKey(.9f,.72f),new GradientAlphaKey(0,1)}};
        renderer=dust.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=dustSurface;renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        if(!Application.isPlaying)motes.Simulate(22f,true,true);
    }

    void BuildSurfaceWear()
    {
        var dirt=new Material(kit.atmosphereShader) {name="Dust and damp at the wall feet"};
        dirt.SetColor("_BaseColor",new Color(.095f,.102f,.068f,.39f));
        dirt.SetFloat("_Speed",0);
        dirt.hideFlags=HideFlags.DontSave;
        generated.Add(dirt);
        for(int i=0;i<32;i++)
        {
            int side=i%2==0 ? -1 : 1;
            var patch=GameObject.CreatePrimitive(PrimitiveType.Quad);
            patch.name="Settled dust and damp";
            patch.transform.SetParent(scenery.transform,false);
            patch.transform.localPosition=P(side*(6.45f+Noise(i,8)*1.1f),.013f,-14.9f+Noise(i,51)*29.4f);
            patch.transform.localRotation=Quaternion.Euler(90,Noise(i,27)*180,0);
            patch.transform.localScale=P(1.6f+Noise(i,82)*1.2f,2.2f+Noise(i,28)*2.0f,1);
            var collider=patch.GetComponent<Collider>();collider.enabled=false;Release(collider);
            var renderer=patch.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=dirt;renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }
    }
}
