using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

public sealed partial class Room06World
{
    public BoxCollider EncounterGate { get; private set; }

    public void SetEncounterGate(bool closed)
    {
        if(EncounterGate)EncounterGate.gameObject.SetActive(closed);
    }

    void BuildExpansion()
    {
        Marker("archive",Archive); Marker("vestry",Vestry);
        Marker("cacheWest",CacheWest); Marker("cacheSouth",CacheSouth);
        ExpansionFloor("Forecourt",-10,10,-46,-16,cloisterPaving);
        ExpansionFloor("West archive",-30,-8,-11,7,paving);
        ExpansionFloor("East vestry",8,30,-11,7,paving);
        ExpansionFloor("Warden sanctum",-12,12,16,42,paving);
        BuildForecourt();
        BuildArchiveWing();
        BuildVestryWing();
        BuildSanctum();
        BuildEncounterGate();
    }

    void ExpansionFloor(string label,float x0,float x1,float z0,float z1,Material surface)
    {
        var m=new Room06WorldMesh();
        m.Block((x0+x1)/2,-.23f,(z0+z1)/2,x1-x0,.44f,z1-z0,mortar);
        // Tiles share world UVs, so scan scale and joints remain continuous at each doorway.
        for(float z=z0;z<z1-.01f;z+=6)
        for(float x=x0;x<x1-.01f;x+=6)
            m.Quad(P(x,.002f,z),P(Mathf.Min(x+6,x1),.002f,z),
                P(Mathf.Min(x+6,x1),.002f,Mathf.Min(z+6,z1)),P(x,.002f,Mathf.Min(z+6,z1)),surface,Vector3.up);
        Commit(m,label+" paving");
        Solid(label+" walkable floor",P((x0+x1)/2,-.20f,(z0+z1)/2),P(x1-x0+.08f,.4f,z1-z0+.08f),true);
    }

    void Boundary(string name,Vector3 center,float length,float heading,int rows,int seed)
    {
        var m=new Room06WorldMesh();m.FrameAt(center,heading);
        Wall(m,0,0,length,.66f,rows,seed);
        float h=rows*.66f;
        m.Block(0,h+.025f,0,length+.06f,.11f,.78f,edge);
        CommitCutaway(m,name);
        bool alongZ=Mathf.Abs(Mathf.Sin(heading*Mathf.Deg2Rad))>.5f;
        Solid(name+" collision",center+Vector3.up*1.65f,alongZ ? P(.72f,3.3f,length) : P(length,3.3f,.72f));
    }

    void OpenCrossing(Vector3 center,float halfWidth,float heading,string label)
    {
        var m=new Room06WorldMesh();m.FrameAt(center,heading);
        foreach(int side in new[]{-1,1})
        {
            m.Block(side*(halfWidth+.20f),1.45f,0,.38f,2.9f,.68f,edge);
            m.Block(side*(halfWidth+.20f),.12f,0,.66f,.24f,.88f,masonry[1]);
        }
        Arch(m,P(0,2.9f,0),halfWidth,.22f,.64f,12,true);
        CommitCutaway(m,label);
        // Jambs sit outside the six metre route; no beam or trigger is baked as a wall.
    }

    void BuildForecourt()
    {
        foreach(int side in new[]{-1,1})
        {
            Boundary("Forecourt retaining wall",P(side*10,0,-31),30,90,2,100+side);
            Boundary("Forecourt chapel shoulder",P(side*9.1f,0,-16),1.8f,0,2,102+side);
            Boundary("Ritual hall return wall",P(side*6.55f,0,-46),6.9f,0,2,104+side);
            foreach(float z in new[]{-43f,-34f,-24f,-18f})
            {
                float height=z==-34 && side>0 ? 1.85f : 3.55f;
                ExpansionPillar(P(side*9.25f,0,z),height,side>0);
                if(z!=-34)PlaceIvy(P(side*9.65f,.32f,z+.8f),1.45f,-side*90,1);
            }
            // Collapsed arcade fragments leave the middle ten metres free for the approach fights.
            foreach(float z in new[]{-35f,-23f})
            {
                var m=new Room06WorldMesh();m.FrameAt(P(side*7.65f,0,z));
                m.Block(0,.24f,0,2.1f,.48f,1.45f,masonry[3]);
                m.Block(side*.30f,.60f,.08f,1.3f,.28f,1.2f,edge);
                Commit(m,"Fallen forecourt arcade footing");
                Solid("Forecourt rubble footing",P(side*7.65f,.45f,z),P(2.1f,.9f,1.45f));
                RubbleCluster(P(side*7.65f,0,z+1.3f),12,.9f);
            }
        }
        OpenCrossing(P(0,0,-16),3,0,"Broken entrance arch");
        OpenCrossing(P(0,0,-46),3,0,"Return passage arch");
        // The old entrance steps now sit outside the playable return threshold.
        var stair=new Room06WorldMesh();
        for(int i=0;i<10;i++)
            stair.Block(0,-.12f-i*.22f,-46.5f-i*.48f,5.9f,.24f,.5f,foundation);
        Commit(stair,"Stair descending toward the blood ritual hall");
        Solid("Return boundary",P(0,1.5f,-46.15f),P(6.2f,3,.42f));

        // A ruined memorial and a shallow burial court split the courtyard into readable pockets.
        Memorial(P(-6.3f,0,-28.6f),2.8f,150);
        var grave=new Room06WorldMesh();
        foreach(float z in new[]{-29.5f,-27.0f,-24.5f})
        {
            grave.FrameAt(P(6.4f,0,z),8);
            grave.Block(0,.10f,0,1.35f,.20f,1.95f,edge);
            grave.Block(0,.57f,.82f,.75f,.94f,.24f,masonry[3]);
            grave.Block(0,.85f,.68f,.44f,.06f,.09f,brass);
            grave.Block(0,.85f,.68f,.06f,.42f,.09f,brass);
            Solid("Forecourt grave",P(6.4f,.50f,z),P(1.45f,1,2.05f));
        }
        Commit(grave,"Hunter graves in the broken court");
        ExpansionBrazier(P(-3.8f,0,-19.2f),new Color(1,.57f,.28f));
        ExpansionBrazier(P(3.8f,0,-19.2f),new Color(1,.57f,.28f));
        ExpansionBrazier(P(-7.8f,0,-38.5f),new Color(1,.61f,.36f));
        ExpansionBrazier(P(8.1f,0,-32.2f),new Color(.53f,.68f,1));
        Cache(CacheSouth,"cacheSouth",-15);
        Lamp("Forecourt moon bounce",P(0,6,-32),new Color(.42f,.57f,.76f),4.5f,17);
        Lamp("Entry paving moon bounce",P(0,4.5f,-41),new Color(.46f,.59f,.78f),2.6f,12.4f);
    }

    void WingShell(int side,string label)
    {
        Boundary(label+" south cutaway",P(side*19,0,-11),22,0,2,130+side);
        Boundary(label+" north wall",P(side*19,0,7),22,0,5,135+side);
        Boundary(label+" outer wall",P(side*30,0,-2),18,90,4,140+side);
        OpenCrossing(P(side*8.13f,0,-3),3,90,label+" open arcade");
        // The inherited nave side wall supplies x=+/-8, except its real z=-6..0 doorway.
        foreach(float z in new[]{-9.3f,5.3f})
            ExpansionPillar(P(side*28.8f,0,z),3.7f,side>0);
        foreach(float x in new[]{13.3f,21.4f,27.2f})
        {
            if(kit.windowBay)
                PlaceModel(kit.windowBay,label+" leaded window",P(side*x,.05f,6.77f),4.35f,180,cathedralTrim);
            PlaceIvy(P(side*x,.22f,6.51f),1.4f,180,(int)x);
        }
        ExpansionPillar(P(side*17.8f,0,5.6f),3.3f,side<0);
        Lamp(label+" window reflection",P(side*20,3.4f,4.6f),
            side<0 ? new Color(.48f,.64f,.82f) : new Color(.67f,.62f,.46f),4.0f,12);
    }

    void BuildArchiveWing()
    {
        WingShell(-1,"West archive");
        // Bookcases form optional loops. The door axis z=-3 stays open all the way to the archive desk.
        Bookshelf(P(-17,0,3.75f),0,4.2f);
        Bookshelf(P(-23,0,6.15f),0,4.6f);
        Bookshelf(P(-28.8f,0,-4.1f),-90,4.0f);
        Bookshelf(P(-19.5f,0,-8.4f),0,5.2f);
        Bookshelf(P(-12,0,-8.5f),0,3.2f);
        ArchiveDesk(Archive,"archive");
        ArchiveDesk(P(-14.7f,0,.9f),null);
        Cache(CacheWest,"cacheWest",14);
        Memorial(P(-28,0,1.0f),2.4f,125);
        ExpansionBrazier(P(-10.1f,0,-.3f),new Color(1,.64f,.34f));
        ExpansionBrazier(P(-22.8f,0,-8.5f),new Color(1,.59f,.29f));
        RubbleCluster(P(-28.2f,0,-9.1f),14,1.0f);
        Runner(P(-16.0f,.02f,-3),P(10.7f,.02f,1.35f),carpet);
    }

    void BuildVestryWing()
    {
        WingShell(1,"East vestry");
        // A side chapel with low tombs and relic cabinets, visually distinct from the book-lined archive.
        foreach(float x in new[]{15f,21f,27f})
        {
            Sarcophagus(P(x,0,4.05f));
            if(x!=21)Memorial(P(x,0,5.85f),2.6f,180);
        }
        foreach(float x in new[]{15.0f,23.0f})
        {
            var m=new Room06WorldMesh();m.FrameAt(P(x,0,-8.8f));
            m.Block(0,.72f,0,3.6f,1.44f,.86f,oak);
            for(int k=-1;k<=1;k++)
            {
                m.Block(k*1.1f,.76f,-.46f,.96f,1.23f,.08f,carpet);
                m.Rod(P(k*1.1f-.38f,.18f,-.52f),P(k*1.1f-.38f,1.32f,-.52f),.025f,brass);
                m.Rod(P(k*1.1f+.38f,.18f,-.52f),P(k*1.1f+.38f,1.32f,-.52f),.025f,brass);
            }
            Commit(m,"Vestment cabinet");Solid("Vestment cabinet",P(x,.75f,-8.8f),P(3.6f,1.5f,1));
        }
        var shrine=new Room06WorldMesh();shrine.FrameAt(Vestry);
        if(kit.altarModel)PlaceModel(kit.altarModel,"Silver reliquary",Vestry,1.15f,0,cathedralTrim,2.5f);
        else shrine.Block(0,.57f,0,2.5f,1.14f,1.4f,edge);
        shrine.Block(0,1.17f,0,1.6f,.035f,1.1f,carpet);
        Candles(shrine,P(-1.55f,0,.38f),4);Candles(shrine,P(1.55f,0,.38f),4);
        Commit(shrine,"Silver relic cloth and offerings");
        Relic(kit.hunterBadge,Vestry+P(0,1.25f,0),.62f,Quaternion.Euler(64,10,0),null);
        Relic(kit.sword,Vestry+P(.53f,1.23f,0),1.25f,Quaternion.Euler(90,28,0),kit.blade);
        Solid("Silver reliquary",Vestry+P(0,.6f,0),P(2.5f,1.2f,1.4f),site:"vestry");
        Accent("vestry",Vestry+P(0,2.2f,0),new Color(.66f,.78f,1),4.5f,6.4f);
        ExpansionBrazier(P(10.3f,0,-.4f),new Color(1,.62f,.34f));
        ExpansionBrazier(P(28.1f,0,-7.7f),new Color(1,.61f,.30f));
        RubbleCluster(P(28.4f,0,4.3f),12,.8f);
        Runner(P(16.0f,.02f,-3),P(10.7f,.02f,1.35f),carpet);
    }

    void BuildSanctum()
    {
        foreach(int side in new[]{-1,1})
        {
            Boundary("Sanctum south shoulder",P(side*7.5f,0,16),9,0,2,170+side);
            Boundary("Sanctum flank",P(side*12,0,29),26,90,3,175+side);
            foreach(float z in new[]{20f,28f,36f})
            {
                ExpansionPillar(P(side*10.8f,0,z),4.5f,side>0);
                if(kit.windowBay)PlaceModel(kit.windowBay,"Sanctum lancet",P(side*11.8f,.15f,z+2),4.8f,-side*90,cathedralTrim);
            }
            Memorial(P(side*8.7f,0,37.8f),3.4f,180);
            ExpansionBrazier(P(side*7.6f,0,21),new Color(.75f,.39f,.29f));
            ExpansionBrazier(P(side*7.8f,0,34.7f),new Color(1,.55f,.28f));
            Sarcophagus(P(side*9.3f,0,31.6f));
            PlaceIvy(P(side*11.6f,.4f,18.6f),2f,-side*90,0);
        }
        OpenCrossing(P(0,0,16.12f),3,0,"Warden sanctum portal");
        Boundary("Sanctum apse",P(0,0,42),24,0,9,188);
        var facade=new Room06WorldMesh();facade.FrameAt(P(0,0,40.22f));
        foreach(int side in new[]{-1,1})
        {
            Wall(facade,side*7.2f,0,9.4f,.7f,6,190+side);
            if(kit.windowBay)PlaceModel(kit.windowBay,"Final apse lancet",P(side*6.2f,0,40.17f),6.4f,180,cathedralTrim);
            ExpansionPillar(P(side*2.85f,0,40),5.5f,side>0);
        }
        Arch(facade,P(0,4.30f,0),2.5f,.28f,.75f,16);
        if(kit.roseWindow)PlaceModel(kit.roseWindow,"Final apse rose",P(0,4.1f,40.35f),5.9f,180,cathedralTrim);
        CommitCutaway(facade,"Warden apse facade");
        // A flush floor inlay marks the duelling space, without a raised collider or navigation seam.
        var arenaFloor=new Room06WorldMesh();arenaFloor.FrameAt(P(0,.016f,28));
        for(int i=0;i<64;i++)
        {
            float a=i*Mathf.PI/32,b=(i+1)*Mathf.PI/32;
            arenaFloor.Quad(P(Mathf.Cos(a)*6.3f,0,Mathf.Sin(a)*6.3f),P(Mathf.Cos(b)*6.3f,0,Mathf.Sin(b)*6.3f),
                P(Mathf.Cos(b)*6.45f,0,Mathf.Sin(b)*6.45f),P(Mathf.Cos(a)*6.45f,0,Mathf.Sin(a)*6.45f),edge,Vector3.up);
        }
        Commit(arenaFloor,"Worn warden duelling circle");
        Runner(P(0,.019f,38),P(2.2f,.02f,4),carpet);
        Lamp("Sanctum moonlit arena",P(0,6,27),new Color(.48f,.61f,.80f),5.5f,17);
        Lamp("Final rose reflection",P(0,4.8f,38),new Color(.42f,.66f,.92f),4.2f,10);
    }

    void BuildEncounterGate()
    {
        var gate=new GameObject("Warden encounter portcullis");
        gate.transform.SetParent(scenery.transform,false);gate.transform.localPosition=SanctumEntrance;
        EncounterGate=gate.AddComponent<BoxCollider>();
        EncounterGate.center=P(0,1.7f,0);EncounterGate.size=P(6.15f,3.4f,.48f);
        var obstacle=gate.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;
        obstacle.center=EncounterGate.center;obstacle.size=EncounterGate.size;
        obstacle.carving=true;obstacle.carveOnlyStationary=false;
        var m=new Room06WorldMesh();
        for(int i=-7;i<=7;i++)m.Rod(P(i*.42f,.05f,0),P(i*.42f,3.35f,0),.045f,iron,8);
        foreach(float y in new[]{.32f,1.55f,3.15f})m.Block(0,y,0,6.15f,.13f,.15f,iron);
        Commit(m,"Fallen iron portcullis",gate.transform);
        gate.SetActive(false);
    }

    void ExpansionPillar(Vector3 point,float height,bool variant)
    {
        var model=variant ? kit.columnTwo : kit.columnOne;
        if(model)PlaceModel(model,"Cloister clustered pier",point,height,0,variant ? kit.columnTwoMaterial : kit.columnOneMaterial);
        else {var m=new Room06WorldMesh();m.FrameAt(point);Pier(m,.45f,height);CommitCutaway(m,"Cloister pier");}
        Solid("Cloister pier foot",point+Vector3.up*.9f,P(1.25f,1.8f,1.25f));
    }

    void Memorial(Vector3 point,float height,float heading)
    {
        var m=new Room06WorldMesh();m.FrameAt(point);
        m.Block(0,.15f,0,1.4f,.3f,1.4f,edge);
        Candles(m,P(-.6f,0,-.65f),3);Candles(m,P(.6f,0,-.65f),3);
        Commit(m,"Memorial offerings");
        PlaceModel(kit.statue,"Hunter memorial",point+Vector3.up*.3f,height,heading);
        Solid("Memorial footing",point+Vector3.up*.7f,P(1.4f,1.4f,1.4f));
        Lamp("Memorial votive glow",point+P(0,.85f,-.7f),new Color(1,.61f,.33f),2.5f,4.6f);
    }

    void ExpansionBrazier(Vector3 point,Color light)
    {
        var m=new Room06WorldMesh();m.FrameAt(point);
        m.Column(Vector3.zero,.35f,.22f,.25f,24,edge);
        m.Column(P(0,.25f,0),.18f,.13f,.62f,20,iron);
        m.Column(P(0,.87f,0),.16f,.46f,.27f,24,iron);
        m.Column(P(0,1.13f,0),.39f,.32f,.055f,24,brass);
        Candles(m,P(0,1.18f,0),5);
        Commit(m,"Lit cloister brazier");
        Solid("Brazier foot",point+Vector3.up*.55f,P(.65f,1.1f,.65f));
        Lamp("Cloister fire",point+Vector3.up*1.55f,light,3.3f,7);
    }

    void RubbleCluster(Vector3 point,int count,float radius)
    {
        var m=new Room06WorldMesh();
        for(int i=0;i<count;i++)
        {
            float a=i*2.4f,r=(.15f+Noise(i,91)*.85f)*radius;
            m.Frame=Matrix4x4.TRS(point+P(Mathf.Cos(a)*r,.03f,Mathf.Sin(a)*r),Quaternion.Euler(Noise(i,55)*13,Noise(i,15)*180,Noise(i,44)*9),Vector3.one);
            float w=.15f+Noise(i,32)*.40f;m.Block(0,w*.22f,0,w,w*.44f,w*.8f,i%4==0 ? moss : edge);
        }
        Commit(m,"Loose ruin stones");
    }

    void Runner(Vector3 center,Vector3 size,Material surface)
    {
        var m=new Room06WorldMesh();
        m.Quad(center+P(-size.x/2,0,-size.z/2),center+P(size.x/2,0,-size.z/2),
            center+P(size.x/2,0,size.z/2),center+P(-size.x/2,0,size.z/2),surface,Vector3.up);
        Commit(m,"Worn approach runner");
    }

    void Bookshelf(Vector3 point,float heading,float width)
    {
        var m=new Room06WorldMesh();m.FrameAt(point,heading);
        m.Block(0,1.34f,.35f,width,2.68f,.12f,oak);
        foreach(int side in new[]{-1,1})m.Block(side*(width/2-.08f),1.35f,0,.16f,2.7f,.90f,oak);
        for(int row=0;row<4;row++)
        {
            float y=.12f+row*.80f;m.Block(0,y,0,width,.11f,.88f,oak);
            if(row==3)continue;
            for(float x=-width/2+.22f;x<width/2-.2f;x+=.24f)
            {
                int seed=Mathf.RoundToInt(x*100)+row*17;
                if(Noise(seed,71)>.89f)continue;
                float h=.42f+Noise(seed,14)*.26f;
                Material binding=Noise(seed,24)>.6f ? carpet : Noise(seed,29)>.5f ? iron : oak;
                m.Block(x,y+.06f+h/2,-.10f,.16f,h,.45f,binding);
                foreach(float band in new[]{.13f,.31f})m.Block(x,y+.10f+band,-.334f,.14f,.018f,.012f,brass);
            }
        }
        CommitCutaway(m,"Archive bookcase");
        bool alongZ=Mathf.Abs(Mathf.Sin(heading*Mathf.Deg2Rad))>.5f;
        Solid("Archive bookcase",point+Vector3.up*1.35f,alongZ ? P(.94f,2.7f,width) : P(width,2.7f,.94f));
    }

    void ArchiveDesk(Vector3 point,string site)
    {
        var m=new Room06WorldMesh();m.FrameAt(point);
        m.Block(0,1.08f,0,2.15f,.18f,1.15f,oak);
        foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
            m.Block(x*.84f,.51f,z*.40f,.16f,1.02f,.16f,oak);
        m.Block(.62f,1.20f,.12f,.45f,.05f,.61f,parchment);
        Candles(m,P(-.88f,1.18f,.25f),2);
        Commit(m,"Archive writing desk");
        Relic(kit.openBook,point+P(-.20f,1.23f,-.05f),.9f,Quaternion.Euler(79,8,0),kit.bookMaterial);
        Solid("Archive writing desk",point+Vector3.up*.6f,P(2.15f,1.2f,1.15f),site:site);
        if(site!=null)Accent(site,point+P(0,1.7f,0),new Color(1,.71f,.40f),3.0f,5);
        else Lamp("Desk candle",point+P(-.8f,1.6f,.2f),new Color(1,.65f,.35f),1.6f,3.4f);
    }

    void Cache(Vector3 point,string id,float heading)
    {
        var m=new Room06WorldMesh();m.FrameAt(point,heading);
        m.Block(0,.34f,0,1.35f,.68f,.76f,oak);
        m.Block(0,.70f,0,1.42f,.10f,.82f,oak);
        foreach(float x in new[]{-.47f,.47f})
        {
            m.Block(x,.38f,-.40f,.10f,.68f,.045f,iron);
            m.Block(x,.77f,0,.10f,.04f,.82f,iron);
        }
        m.Block(0,.51f,-.43f,.15f,.22f,.07f,brass);
        Candles(m,P(.95f,0,.25f),2);
        Commit(m,"Sealed hunter supply chest");
        Solid("Hunter supply cache",point+Vector3.up*.42f,P(1.6f,.84f,1.1f),site:id);
        Accent(id,point+P(0,1.1f,-.3f),new Color(.81f,.69f,.39f),2.3f,4.2f);
    }

    void Sarcophagus(Vector3 point)
    {
        var m=new Room06WorldMesh();m.FrameAt(point);
        m.Block(0,.22f,0,2.5f,.44f,1.25f,masonry[3]);
        m.Block(0,.58f,0,2.31f,.30f,1.1f,edge);
        m.Block(0,.78f,0,2.6f,.14f,1.35f,edge);
        m.Block(0,.86f,0,.08f,.035f,.75f,brass);
        m.Block(0,.86f,.17f,.51f,.035f,.07f,brass);
        Commit(m,"Stone hunter tomb");Solid("Stone tomb",point+Vector3.up*.45f,P(2.6f,.9f,1.35f));
    }

    sealed class CutawayItem
    {
        public Renderer renderer;
        public ShadowCastingMode shadows;
    }
    readonly System.Collections.Generic.List<CutawayItem> occluders=new System.Collections.Generic.List<CutawayItem>();

    void RegisterCutaway(GameObject item)
    {
        foreach(var renderer in item.GetComponentsInChildren<Renderer>(true))
            if(renderer.bounds.size.y>1.4f)
                occluders.Add(new CutawayItem {renderer=renderer,shadows=renderer.shadowCastingMode});
    }

    void CommitCutaway(Room06WorldMesh mesh,string label)
    {
        var group=new GameObject(label);group.transform.SetParent(scenery.transform,false);
        Commit(mesh,label,group.transform);RegisterCutaway(group);
    }

    public void UpdateCameraCutaway(Vector3 cameraPosition,Vector3 actorPosition)
    {
        var direction=actorPosition+Vector3.up*1.05f-cameraPosition;
        float distance=direction.magnitude;if(distance<.01f)return;
        var ray=new Ray(cameraPosition,direction/distance);
        foreach(var item in occluders)
        {
            if(!item.renderer)continue;
            var bounds=item.renderer.bounds;bounds.Expand(.35f);
            bool hide=bounds.IntersectRay(ray,out var hit) && hit<distance-.45f;
            item.renderer.shadowCastingMode=hide ? ShadowCastingMode.ShadowsOnly : item.shadows;
        }
    }
}
