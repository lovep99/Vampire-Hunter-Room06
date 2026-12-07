using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class Room06World
{
    GameObject PlaceModel(GameObject source,string label,Vector3 feet,float height,float yaw,Material surface=null,float fitWidth=0)
    {
        if(!source)return null;
        var wrapper=new GameObject(label);
        wrapper.transform.SetParent(scenery.transform,false);
        var model=Instantiate(source,wrapper.transform);
        PrepareDecoration(model);
        var renderers=model.GetComponentsInChildren<Renderer>();
        if(renderers.Length==0)return wrapper;
        var bounds=renderers[0].bounds;
        foreach(var renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
            if(!surface)continue;
            var slots=renderer.sharedMaterials;
            for(int n=0;n<slots.Length;n++)
                slots[n]=slots[n] && slots[n].name.Contains("window atlas") ? cathedralGlazing : surface;
            renderer.sharedMaterials=slots;
        }
        float scale=height/Mathf.Max(.01f,bounds.size.y);
        var scaling=Vector3.one*scale;
        if(fitWidth>0)scaling.x=fitWidth/Mathf.Max(.01f,bounds.size.x);
        model.transform.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        wrapper.transform.localScale=scaling;
        wrapper.transform.localPosition=feet;
        wrapper.transform.localRotation=Quaternion.Euler(0,yaw,0);
        if(height>2.3f)RegisterCutaway(wrapper);
        return wrapper;
    }

    void PrepareDecoration(GameObject model)
    {
        foreach(var collider in model.GetComponentsInChildren<Collider>(true))collider.enabled=false;
        foreach(var behaviour in model.GetComponentsInChildren<Behaviour>(true))behaviour.enabled=false;
        foreach(var lod in model.GetComponentsInChildren<LODGroup>(true))lod.enabled=false;
        foreach(var body in model.GetComponentsInChildren<Rigidbody>(true))
        {
            body.isKinematic=true;
            body.useGravity=false;
        }
        foreach(var particles in model.GetComponentsInChildren<ParticleSystem>(true))
            particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    void BuildHeritageDetails()
    {
        if(kit.columnOne)
        {
            PlaceModel(kit.columnOne,"Covenant shrine left column",P(3.12f,0,-2.9f),2.75f,0,kit.columnOneMaterial);
            PlaceModel(kit.columnTwo,"Covenant shrine right column",P(6.48f,0,-2.9f),2.75f,0,kit.columnTwoMaterial);
            var canopy=new Room06WorldMesh();
            canopy.FrameAt(P(4.8f,0,-2.9f));
            Arch(canopy,P(0,2.64f,0),1.68f,.15f,.40f,11);
            Commit(canopy,"Weathered pointed canopy of the covenant");
            Solid("Shrine left pier",P(3.12f,.9f,-2.9f),P(.50f,1.8f,.50f));
            Solid("Shrine right pier",P(6.48f,.9f,-2.9f),P(.50f,1.8f,.50f));
        }
        for(int side=-1;side<=1;side+=2)
        {
            for(int i=0;i<7;i++)
            {
                float z=-15.78f+i*5.22f;
                if(i==2 || i==3)continue;
                float height=i==1 && side<0 ? 2.24f : 4.55f;
                var source=i%3==0 ? kit.columnTwo : kit.columnOne;
                var material=i%3==0 ? kit.columnTwoMaterial : kit.columnOneMaterial;
                PlaceModel(source,"Carved clustered pier",P(side*7.62f,0,z),height,-side*90,material);
            }
            foreach(float z in new[]{-10.2f,11.90f})
            {
                var p=P(side*6.40f,0,z);
                var plinth=new Room06WorldMesh();
                plinth.FrameAt(p);
                plinth.Block(0,.10f,0,1.3f,.20f,1.3f,edge);
                plinth.Block(0,.25f,0,1.13f,.1f,1.13f,edge);
                Commit(plinth,"Old hunter's memorial footing");
                PlaceModel(kit.statue,"Hooded guardian memorial",p+Vector3.up*.30f,2.78f,side>0 ? 210 : 145);
                Solid("Memorial plinth",p+Vector3.up*.75f,P(1.20f,1.5f,1.20f));
                var candles=new Room06WorldMesh();candles.FrameAt(p);
                Candles(candles,P(-.62f,0,-.50f),5);Candles(candles,P(.56f,0,-.61f),3);
                Commit(candles,"Votive candles at the memorial");
                Lamp("Wax offerings",p+P(0,.68f,-.75f),new Color(1,.55f,.25f),2.8f,3.7f);
            }
            for(int n=0;n<5;n++)
            {
                float z=-13.2f+n*6.8f;
                PlaceIvy(P(side*7.86f,1.08f,z),1.2f+Noise(n,side+3)*1.05f,side<0 ? 90 : -90,n);
            }
            PlaceModel(kit.buttress,"Flying buttress beyond the nave",P(side*9.0f,-2.2f,9.7f),7.4f,-side*90,cathedralTrim);
        }
        // Two fallen elements make the loss of the vault readable from the approach.
        var fallen=PlaceModel(kit.columnThree,"Fallen carved column",P(-6.75f,.06f,6.05f),2.72f,18,kit.columnThreeMaterial);
        if(fallen)
        {
            fallen.transform.localRotation=Quaternion.Euler(78,11,0);
            fallen.transform.localPosition=P(-6.48f,.35f,4.70f);
            Solid("Fallen column",P(-6.48f,.38f,5.8f),P(1.15f,.76f,2.7f));
        }
        BuildCandleStands();
        BuildBrokenStones();
        BuildDoorLeaves();
        foreach(var p in new[]{P(-4.15f,3.12f,4.8f),P(4.8f,3.48f,12.1f)})
        {
            var fixture=PlaceModel(kit.chandelier,"Suspended iron votive wheel",p,1.24f,0,kit.chandelierIron);
            if(!fixture)continue;
            var chains=new Room06WorldMesh();
            chains.FrameAt(p);
            chains.Rod(P(0,1.20f,0),P(0,4.8f,0),.019f,iron,8);
            Commit(chains,"Votive suspension");
            Lamp("Suspended candles",p+P(0,.10f,0),new Color(1,.57f,.29f),3.3f,5.4f);
        }
    }

    void PlaceIvy(Vector3 anchor,float height,float yaw,int variant)
    {
        if(!kit.ivy)return;
        var part=kit.ivy.transform.Find(variant%2==0 ? "small ivy" : "ivy 2 lod 0");
        if(!part)return;
        if(!ivySurface)
        {
            var original=part.GetComponentInChildren<Renderer>();
            if(original)ivySurface=Shade(original.sharedMaterial,"Chapel ivy","82906A");
        }
        var vine=PlaceModel(part.gameObject,"Ivy rooted in mortar",anchor,height,yaw,ivySurface);
        if(vine)vine.transform.localScale*=.85f;
    }

    void BuildCandleStands()
    {
        var m=new Room06WorldMesh();
        foreach(var p in new[]{P(-1.64f,0,-10.2f),P(1.64f,0,-10.2f),P(-6.20f,0,-4.85f),
            P(6.2f,0,-3.8f),P(-2.45f,0,12.9f),P(2.45f,0,12.9f)})
        {
            m.FrameAt(p);
            m.Column(Vector3.zero,.28f,.19f,.10f,12,iron);
            m.Column(P(0,.10f,0),.19f,.042f,.24f,12,brass);
            m.Column(P(0,.34f,0),.044f,.035f,.76f,12,iron);
            m.Column(P(0,.99f,0),.09f,.12f,.13f,12,brass);
            for(int side=-1;side<=1;side++)
            {
                float x=side*.23f,y=side==0 ? 1.34f : 1.15f;
                m.Rod(P(0,.85f,0),P(x,.98f,0),.025f,brass,8);
                m.Column(P(x,.98f,0),.026f,.026f,y-.98f,10,brass);
                m.Column(P(x,y,0),.103f,.085f,.035f,14,brass);
                m.Column(P(x,y+.035f,0),.055f,.05f,.28f,12,wax);
                m.Column(P(x,y+.315f,0),.031f,.001f,.10f,10,flame);
            }
            Lamp("Triptych candle stand",p+P(0,1.49f,0),new Color(1,.62f,.33f),1.5f,3.9f);
            Solid("Candle stand foot",p+Vector3.up*.38f,P(.43f,.76f,.43f));
        }
        Commit(m,"Forged candle stands");
    }

    void BuildBrokenStones()
    {
        var m=new Room06WorldMesh();
        foreach(var center in new[]{P(-6.90f,0,6.6f),P(6.85f,0,-12.2f),P(-6.92f,0,-2.2f),P(6.85f,0,13.7f)})
        {
            for(int i=0;i<18;i++)
            {
                float a=i*2.4f, radius=.12f+Noise(i,32)*.90f;
                var p=center+P(Mathf.Cos(a)*radius,.035f,Mathf.Sin(a)*radius*1.70f);
                m.Frame=Matrix4x4.TRS(p,Quaternion.Euler(Noise(i,76)*19,Noise(i,12)*180,Noise(i,75)*17),Vector3.one);
                float w=.15f+Noise(i,18)*.40f;
                m.Block(0,w*.22f,0,w,w*.44f,w*(.7f+Noise(i,14)),i%4==0 ? moss : edge);
            }
        }
        Commit(m,"Mortar chips and displaced voussoirs");
    }

    void BuildDoorLeaves()
    {
        if(!kit.doorLeft || !kit.doorRight)return;
        var source=new GameObject("Carved oak double door");
        foreach(var mesh in new[]{kit.doorLeft,kit.doorRight})
        {
            var leaf=new GameObject(mesh.name);
            leaf.transform.SetParent(source.transform,false);
            leaf.AddComponent<MeshFilter>().sharedMesh=mesh;
            leaf.AddComponent<MeshRenderer>().sharedMaterial=kit.carvedDoorMaterial;
            leaf.transform.localPosition=Vector3.right*(mesh==kit.doorLeft ? -1.30f : 1.30f);
        }
        PlaceModel(source,"Ironbound throne passage",MainExit+P(0,0,1.03f),4.38f,0,null,2.58f);
        Release(source);
    }
}
