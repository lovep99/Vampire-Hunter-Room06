using UnityEngine;

public sealed partial class Room06World
{
    void BuildStations()
    {
        Marker("spawn",Spawn); Marker("checkpoint",Checkpoint); Marker("font",Font);
        Marker("altar",Altar); Marker("record",Record); Marker("training",Training);
        Marker("barrier",Barrier); Marker("bell",BellExit); Marker("throne",MainExit); Marker("return",ReturnExit);
        DoorHitBox("bell",P(-.77f,1.53f,.35f),P(.25f,3.06f,2.17f));
        DoorHitBox("throne",P(0,1.78f,1.23f),P(2.66f,3.56f,.30f));
        DoorHitBox("return",P(0,.13f,-.26f),P(2.02f,.26f,1.08f));

        var m=new Room06WorldMesh();
        // A clear standing place beside the lamp doubles as the respawn point.
        var lantern=Checkpoint+Vector3.left*1.02f;
        m.FrameAt(lantern);
        Plinth(m,.42f,1.0f);
        m.Column(P(0,1,0),.38f,.38f,.12f,8,brass);
        m.Column(P(0,1.12f,0),.19f,.13f,.48f,8,flame);
        for (int i=0;i<6;i++)
        {
            float a=i*Mathf.PI/3;
            m.Rod(P(Mathf.Cos(a)*.33f,1.12f,Mathf.Sin(a)*.33f),
                P(Mathf.Cos(a)*.33f,1.71f,Mathf.Sin(a)*.33f),.035f,iron);
        }
        m.Column(P(0,1.70f,0),.44f,.04f,.31f,8,brass);
        Solid("Checkpoint lamp",lantern+Vector3.up*.90f,P(.73f,1.8f,.73f),site:"checkpoint");
        Accent("checkpoint",lantern+Vector3.up*1.43f,new Color(1f,.61f,.28f),3.6f,6);

        m.FrameAt(Font);
        Plinth(m,.76f,.64f);
        m.Column(P(0,.64f,0),.38f,.80f,.37f,32,edge);
        m.Column(P(0,1.01f,0),.81f,.80f,.08f,32,brass);
        m.Column(P(0,1.092f,0),.69f,.69f,.012f,64,holy);
        for(int i=0;i<64;i++)
        {
            float a=i*2*Mathf.PI/64,b=(i+1)*2*Mathf.PI/64;
            m.Rod(P(Mathf.Cos(a)*.75f,1.115f,Mathf.Sin(a)*.75f),
                P(Mathf.Cos(b)*.75f,1.115f,Mathf.Sin(b)*.75f),.028f,brass,8);
        }
        Candles(m,P(-.74f,0,.31f),4);
        Accent("font",Font+P(0,1.36f,0),new Color(.40f,.74f,.75f),2.1f,4.7f);
        Solid("Baptismal basin",Font+Vector3.up*.6f,P(1.4f,1.2f,1.4f),site:"font");

        m.FrameAt(Altar);
        if(kit.altarModel)
            PlaceModel(kit.altarModel,"Carved covenant altar",Altar,1.115f,0,cathedralTrim,2.4f);
        else
        {
            m.Block(0,.11f,0,2.38f,.22f,1.26f,masonry[3]);
            m.Block(0,.25f,0,2.21f,.11f,1.12f,edge);
            foreach(int s in new[]{-1,1})
            {
                m.Column(P(s*.75f,.29f,0),.31f,.23f,.61f,8,masonry[2]);
                m.Column(P(s*.75f,.83f,0),.25f,.36f,.12f,8,edge);
            }
            m.Block(0,1.01f,0,2.40f,.21f,1.18f,edge);
        }
        m.Block(0,1.125f,0,.74f,.02f,1.22f,carpet);
        m.Block(0,.81f,-.603f,.74f,.64f,.026f,carpet);
        m.Block(0,.53f,-.621f,.74f,.04f,.02f,brass);
        Chalice(m,-.66f,holy); Chalice(m,.66f,crimson);
        Candles(m,P(-1.37f,0,.4f),5); Candles(m,P(1.35f,0,-.3f),4);
        Relic(kit.hunterBadge, Altar+P(0,1.20f,.06f),.58f,Quaternion.Euler(65,9,0),null);
        Relic(kit.sword,Altar+P(1.32f,.28f,.28f),1.17f,Quaternion.Euler(71,36,-21),kit.blade);
        Accent("altar",Altar+P(.25f,1.8f,0),new Color(1,.55f,.36f),3.0f,6);
        Solid("Split covenant altar",Altar+P(0,.6f,0),P(2.35f,1.2f,1.18f),site:"altar");

        m.FrameAt(Record,14);
        Plinth(m,.51f,.82f);
        m.Block(0,.93f,0,1.22f,.19f,.73f,oak);
        var stand=m.Frame;
        m.Frame*=Matrix4x4.TRS(P(0,1.04f,0),Quaternion.Euler(-18,0,0),Vector3.one);
        if(kit.openBook)
            Relic(kit.openBook,Record+P(0,1.16f,-.02f),1.07f,Quaternion.Euler(76,14,0),kit.bookMaterial);
        else for(int s=-1;s<=1;s+=2)
        {
            m.Block(s*.257f,.01f,0,.52f,.06f,.65f,carpet);
            m.Block(s*.247f,.056f,0,.48f,.032f,.60f,parchment);
            for(int i=0;i<7;i++)
            {
                float w=.25f+.092f*Noise(i,s+2);
                m.Block(s*.247f,.075f,-.20f+i*.058f,w,.006f,.008f,ink);
            }
        }
        if(!kit.openBook)m.Block(.09f,.080f,-.04f,.033f,.010f,.58f,carpet);
        m.Frame=stand;
        Candles(m,P(.80f,0,-.10f),3);
        Accent("record",Record+Vector3.up*1.48f,new Color(1,.68f,.35f),2.7f,4.3f);
        Solid("Mentor's lectern",Record+Vector3.up*.55f,P(1.10f,1.1f,.80f),site:"record");

        m.FrameAt(Training,-18);
        m.Block(0,.13f,0,1.24f,.26f,.66f,oak);
        m.Column(P(0,.26f,0),.12f,.10f,1.65f,8,oak);
        m.Rod(P(-.60f,1.44f,0),P(.60f,1.44f,0),.095f,oak,8);
        m.Column(P(0,1.91f,0),.22f,.21f,.28f,8,wax);
        m.Column(P(0,2.18f,0),.21f,.095f,.10f,8,iron);
        Relic(kit.shield,Training+P(0,1.29f,-.19f),.89f,Quaternion.Euler(0,-16,0),kit.shieldMaterial);
        Relic(kit.sword,Training+P(.79f,.70f,0),1.35f,Quaternion.Euler(4,0,-14),kit.blade);
        Accent("training",Training+Vector3.up*1.58f,new Color(.88f,.43f,.52f),2.5f,4.6f);
        Solid("Hunter's training stand",Training+Vector3.up*.91f,P(1.04f,1.82f,.69f),site:"training");

        // A bell and its fraying pull rope mark the side passage even before the record is read.
        m.FrameAt(BellExit+P(-.68f,0,.38f),-90);
        m.Column(P(0,2.21f,-.16f),.39f,.24f,.24f,12,brass);
        m.Column(P(0,2.45f,-.16f),.24f,.16f,.35f,12,brass);
        m.Column(P(0,2.80f,-.16f),.16f,.06f,.08f,12,brass);
        m.Rod(P(0,2.48f,-.16f),P(0,2.11f,-.16f),.042f,iron);
        m.Rod(P(.24f,2.80f,-.15f),P(.30f,.68f,-.24f),.024f,oak);
        Accent("bell",BellExit+Vector3.up*1.9f,new Color(.63f,.71f,1),2.1f,4);
        m.FrameAt(MainExit);
        Candles(m,P(-1.75f,0,.04f),5); Candles(m,P(1.75f,0,.04f),6);
        m.FrameAt(ReturnExit);
        Commit(m,"Rite furnishings • font, covenant, record and practice stand");
        BuildSeal();
    }
    void DoorHitBox(string id,Vector3 center,Vector3 size)
    {
        var click=targets[id].gameObject.AddComponent<BoxCollider>();
        click.center=center; click.size=size; click.isTrigger=true;
    }
    void Accent(string id,Vector3 p,Color c,float strength,float range)
    {
        lamps.Add(id,Lamp(id+" • reflection",p,c,strength,range));
        lampValues.Add(id,strength);
    }
    void Plinth(Room06WorldMesh m,float radius,float height)
    {
        m.Column(Vector3.zero,radius,radius,.12f,16,masonry[3]);
        m.Column(P(0,.12f,0),radius*.94f,radius*.57f,height*.28f,16,edge);
        m.Column(P(0,.12f+height*.28f,0),radius*.54f,radius*.58f,height*.44f,16,masonry[1]);
        m.Column(P(0,height*.72f+.12f,0),radius*.62f,radius*.92f,Mathf.Max(.04f,height*.28f-.12f),16,edge);
    }
    void Chalice(Room06WorldMesh m,float x,Material liquid)
    {
        m.Column(P(x,1.13f,0),.22f,.07f,.11f,10,brass);
        m.Column(P(x,1.24f,0),.065f,.07f,.12f,10,brass);
        m.Column(P(x,1.36f,0),.085f,.26f,.21f,12,brass);
        m.Column(P(x,1.573f,0),.225f,.225f,.010f,12,liquid);
    }
    void FloorRing(Room06WorldMesh m,float radius,Material material,int sides)
    {
        for(int i=0;i<sides;i++)
        {
            float a=i*2*Mathf.PI/sides,b=(i+1)*2*Mathf.PI/sides;
            m.Rod(P(Mathf.Cos(a)*radius,.035f,Mathf.Sin(a)*radius),
                P(Mathf.Cos(b)*radius,.035f,Mathf.Sin(b)*radius),.018f,material,4);
        }
    }
    void Candles(Room06WorldMesh m,Vector3 basePoint,int count)
    {
        for(int i=0;i<count;i++)
        {
            float a=i*2.4f,r=i==0 ? 0 : .15f+Noise(i,count)*.18f;
            var p=basePoint+P(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
            float h=.24f+Noise(i+count,7)*.52f;
            m.Column(p,.075f,.066f,h,8,wax);
            m.Column(p+Vector3.up*h,.048f,.004f,.13f,7,flame);
        }
    }
    void Relic(GameObject original,Vector3 point,float size,Quaternion rotation,Material surface)
    {
        if (!original) return;
        var model=Instantiate(original,scenery.transform);
        model.name=original.name;
        model.transform.localRotation=rotation;
        PrepareDecoration(model);
        var renderers=model.GetComponentsInChildren<Renderer>();
        if(renderers.Length==0) return;
        var bounds=renderers[0].bounds;
        foreach(var renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
            if(!surface) continue;
            var materials=renderer.sharedMaterials;
            for(int i=0;i<materials.Length;i++) materials[i]=surface;
            renderer.sharedMaterials=materials;
        }
        float extent=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
        if(extent<.001f) return;
        float scale=size/extent;
        var offset=bounds.center-model.transform.position;
        model.transform.localScale*=scale;
        model.transform.position=scenery.transform.TransformPoint(point)-offset*scale;
    }
    void BuildSeal()
    {
        var gate=new GameObject("Blood seal • Mist Dash only");
        gate.transform.SetParent(scenery.transform,false);
        gate.transform.localPosition=Barrier;
        Seal=gate.AddComponent<BoxCollider>();
        Seal.center=P(0,2.5f,0); Seal.size=P(4.18f,5f,.31f);
        var m=new Room06WorldMesh();
        // The red seal is an open web, keeping the far side and the landing area visible.
        var origin=P(0,1.46f,0);
        for(int i=0;i<12;i++)
        {
            float a=i*2*Mathf.PI/12,b=(i+1)*2*Mathf.PI/12;
            var u=P(Mathf.Cos(a),Mathf.Sin(a),0); var v=P(Mathf.Cos(b),Mathf.Sin(b),0);
            m.Rod(origin+u*.62f,origin+v*.62f,.041f,crimson);
            m.Rod(origin+u*.78f,origin+v*.78f,.023f,crimson);
            if(i%2==0)
            {
                var mid=origin+u*(.91f+.08f*Noise(i,3));
                var end=P(Mathf.Sign(u.x)*1.98f,Mathf.Clamp(1.46f+u.y*1.82f,.08f,3.46f),0);
                m.Rod(origin+u*.78f,mid,.026f,crimson);
                m.Rod(mid,end,.018f,crimson);
            }
        }
        var top=origin+P(0,.46f,0); var bottom=origin+P(0,-.46f,0);
        m.Rod(top,origin+Vector3.left*.27f,.053f,crimson);
        m.Rod(origin+Vector3.left*.27f,bottom,.052f,crimson);
        m.Rod(bottom,origin+Vector3.right*.27f,.052f,crimson);
        m.Rod(origin+Vector3.right*.27f,top,.053f,crimson);
        Commit(m,"Garnet blood lattice",gate.transform);
        var glow=Lamp("Blood seal • pulse",Barrier+P(0,1.2f,-.25f),new Color(1,.1f,.17f),4.0f,5.6f);
        glow.transform.SetParent(gate.transform,true);
    }
}
