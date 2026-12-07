using UnityEngine;

public sealed partial class Room06World
{
    static Vector3 P(float x,float y,float z) => new Vector3(x,y,z);
    Material Stone(int seed) => masonry[(seed & int.MaxValue) % masonry.Length];
    static float Noise(int a, int b)
    {
        unchecked { int n = a*73856093 ^ b*19349663; n ^= (n>>13); return (n & 1023)/1023f; }
    }

    void BuildArchitecture()
    {
        UnderCroft();
        var floor = new Room06WorldMesh();
        floor.Block(0,-.22f,0,16.7f,.4f,32.4f,mortar);
        // The source monastery scan supplies irregular paving, mortar and surface wear at a consistent scale.
        for(int row=0;row<4;row++)
        for(int side=0;side<2;side++)
        {
            float x=-8.25f+side*8.25f,z=-16+row*8;
            var stones=new Room06WorldMesh();
            stones.Quad(P(x,.002f,z),P(x+8.25f,.002f,z),P(x+8.25f,.002f,z+8),P(x,.002f,z+8),paving,Vector3.up);
            Commit(stones,"Monastery paving "+row+"."+side);
        }
        // The worn aisle is built in individual strips. A lost section interrupts it at the blood gate.
        for (int n=0; n<21; ++n)
        {
            if (n==15 || n==16) continue;
            float z=-13+n*1.28f;
            for(int strip=0;strip<4;strip++)
            {
                float start=z-.64f+strip*.32f,end=start+.32f;
                float left=-.99f+Noise(n*4+strip,71)*.065f;
                float right=.99f-Noise(n*4+strip,29)*.065f;
                float nextLeft=-.99f+Noise(n*4+strip+1,71)*.065f;
                float nextRight=.99f-Noise(n*4+strip+1,29)*.065f;
                floor.Quad(P(left,.018f,start),P(right,.018f,start),P(nextRight,.018f,end),P(nextLeft,.018f,end),carpet,Vector3.up);
            }
        }
        Commit(floor,"Nave • slate flagstones and votive runner");
        Solid("Walkable nave",P(0,-.2f,0),P(16.4f,.4f,32.2f),true);
        // Six metre openings connect the nave to each real exploration wing.
        for(int side=-1;side<=1;side+=2)
        {
            Solid("Nave south side wall",P(side*8.20f,1.65f,-11.1f),P(.48f,3.3f,10.2f));
            Solid("Nave north side wall",P(side*8.20f,1.65f,8.1f),P(.48f,3.3f,16.2f));
            Solid("North crossing flank",P(side*5.65f,1.65f,15.98f),P(5.3f,3.3f,.55f));
            Solid("South crossing flank",P(side*5.65f,.65f,-15.98f),P(5.3f,1.3f,.55f));
        }

        var outer = new Room06WorldMesh();
        for (int side=-1; side<=1; side+=2)
        {
            outer.FrameAt(P(side*8.13f,0,0),side*90);
            // The opening z=-6..0 is absent from both the rendered wall and its collider.
            outer.FrameAt(P(side*8.13f,0,-11),side*90);
            Wall(outer,0,0,10,.68f,2,side);
            outer.FrameAt(P(side*8.13f,0,8),side*90);
            Wall(outer,0,0,16,.68f,2,side+11);
            for (int i=0;i<6;i++)
            {
                float z=-13.5f+i*5.45f;
                if(i==2)continue;
                outer.FrameAt(P(side*7.83f,0,z),side*90);
                // The hidden western door replaces the window in this bay.
                if (side==-1 && i==3) Portal(outer,1.02f,1.52f,true);
                else
                {
                    if(kit.windowBay)
                        PlaceModel(kit.windowBay,"Leaded lancet bay",P(side*8.06f,-.03f,z),5.2f,-side*90,cathedralTrim);
                    else
                    {
                        outer.FrameAt(P(side*7.86f,0,z),side*66);
                        Lancet(outer,1.06f,1.12f,1.97f,i+(side+1)*3);
                    }
                }
            }
            for (int i=0; i<7; ++i)
            {
                float z=-15.78f+i*5.22f;
                if(i==2 || i==3)continue;
                outer.FrameAt(P(side*7.62f,0,z),side*90);
                if(!kit.columnOne)Pier(outer, .53f, i==1 && side==-1 ? 2.12f : 4.18f);
                Solid("Buttress foot",P(side*7.62f,.8f,z),P(1.42f,1.60f,1.42f));
            }
        }
        // Broken parapets at the entry and choir screen stay low enough to see the hunter.
        foreach(float end in new[]{-16f,16f})
        {
            outer.FrameAt(P(0,0,end));
            Wall(outer,-5.65f,0,5.3f,.65f,2,1);
            Wall(outer,5.65f,0,5.3f,.65f,2,2);
        }
        for (int side=-1;side<=1;side+=2)
        {
            outer.FrameAt(P(side*5.02f,0,8.06f));
            Wall(outer,0,0,6.12f,.65f,3,side+23);
            outer.Block(0,1.97f,0,6.20f,.14f,.76f,edge);
            outer.FrameAt(P(side*2.02f,0,8.06f)); Pier(outer,.34f,2.12f);
            Solid("Chancel screen",P(side*5.11f,1.30f,8.08f),P(6.26f,2.60f,.70f));
        }
        outer.FrameAt(P(0,0,8.06f));
        Arch(outer,P(0,2.12f,0),2.02f,.20f,.53f,10,true);
        Commit(outer,"Chancel • rose window, broken lancets and choir screen");

        var furnishings = new Room06WorldMesh();
        for (int side=-1;side<=1;side+=2)
        {
            foreach(float z in new[]{-8.15f,-1.74f,11.15f})
            {
                float x = side*4.15f;
                furnishings.FrameAt(P(x,0,z),side==-1 && z< -7 ? -4 : 0);
                Pew(furnishings,2.70f);
                Solid("Choir stall",P(x,.45f,z),P(2.75f,.9f,.73f));
            }
        }
        Commit(furnishings,"Choir stalls and fallen masonry");
    }

    void UnderCroft()
    {
        var m=new Room06WorldMesh();
        // A single lower ward grounds the complete cross-shaped complex, including the new wings.
        m.Block(0,-2.89f,-2,86,.26f,112,shadeStone);
        m.Block(0,-1.39f,0,16.68f,2.75f,32.65f,foundation);
        m.Block(0,-1.39f,-31,20.65f,2.75f,30.6f,foundation);
        m.Block(0,-1.39f,29,24.65f,2.75f,26.6f,foundation);
        foreach(int side in new[]{-1,1})
            m.Block(side*19,-1.39f,-2,22.65f,2.75f,18.6f,foundation);
        m.Quad(P(-43,-2.71f,-58),P(43,-2.71f,-58),P(43,-2.71f,54),P(-43,-2.71f,54),cloisterPaving,Vector3.up);
        for(int i=0;i<92;i++)
        {
            float z=-48f+Noise(i,173)*94;
            float edgeX=z>-12 && z<8 ? 31 : z>15 ? 13 : 11;
            float x=(i%2==0 ? -1 : 1)*(edgeX+Noise(i,73)*6.3f);
            m.FrameAt(P(x,-2.54f,z),Noise(i,45)*75);
            float s=.13f+Noise(i,12)*.78f;
            m.Column(Vector3.zero,s,s*.63f,s*.67f,5,i%4==0 ? masonry[3] : foundation);
        }
        Commit(m,"Lower ward beneath the chapel complex");
    }

    void Wall(Room06WorldMesh m,float center,float z,float length,float depth,int rows,int seed)
    {
        float min=center-length/2,max=center+length/2;
        float coreHeight=rows*.66f-.08f;
        m.Block(center,coreHeight*.5f-.01f,z+.025f,length-.05f,coreHeight,depth*.87f,mortar);
        for (int j=0;j<rows;++j)
        {
            float x=min, course=1.42f;
            for(int k=0;x<max-.02f;++k)
            {
                float w=Mathf.Min(max-x,course*(k==0 && j%2!=0 ? .48f : .88f+.25f*Noise(seed+k,j)));
                if (w>.04f) m.Block(x+w*.5f,j*.66f+.325f,z,w-.024f,.634f,depth+.05f*Noise(j,k),Stone(k*7+j+seed));
                x+=w;
            }
        }
    }
    void Pier(Room06WorldMesh m,float r,float h)
    {
        m.Block(0,.12f,0,r*2.5f,.24f,r*2.5f,masonry[3]);
        m.Column(P(0,.24f,0),r*1.45f,r*1.10f,.20f,8,edge);
        m.Column(P(0,.44f,0),r,r*.90f,h-.68f,8,masonry[1]);
        for(int k=0;k<4;++k)
        {
            float a=(k*90+45)*Mathf.Deg2Rad;
            var p=P(Mathf.Cos(a)*r*.7f,.34f,Mathf.Sin(a)*r*.7f);
            m.Column(p,r*.30f,r*.27f,h-.52f,8,edge);
        }
        m.Column(P(0,h-.26f,0),r*.99f,r*1.43f,.26f,8,masonry[2]);
        m.Block(0,h+.05f,0,r*2.82f,.10f,r*2.82f,edge);
    }
    void Arch(Room06WorldMesh m,Vector3 basePoint,float span,float width,float depth,int steps,bool brokenCrown=false)
    {
        for (int side=-1;side<=1;side+=2)
        {
            for(int k=0;k<steps;k++)
            {
                // A fallen keystone opens the follow camera's sightline into the choir.
                if(brokenCrown && k >= (side>0 ? 4 : 7)) break;
                float a=(k+.025f)*Mathf.PI/(3*steps), b=(k+.975f)*Mathf.PI/(3*steps);
                Vector2 Point(float angle,float radius) => new Vector2(basePoint.x+side*(-span+radius*Mathf.Cos(angle)),basePoint.y+radius*Mathf.Sin(angle));
                m.CarvedBlock(Point(a,2*span),Point(a,2*span+width),Point(b,2*span+width),Point(b,2*span),
                    basePoint.z,depth,k%3==0 ? masonry[2] : edge);
            }
        }
    }
    void Lancet(Room06WorldMesh m,float span,float sill,float spring,int seed)
    {
        float apex=spring+1.73205f*span;
        m.Block(0,sill-.13f,0,span*2+.65f,.21f,.60f,edge);
        for(int s=-1;s<=1;s+=2)
            m.Block(s*(span+.10f),(sill+spring)/2,0,.2f,spring-sill,.44f,masonry[0]);
        Arch(m,P(0,spring,0),span,.2f,.44f,8);
        float Width(float y) => y<spring ? span : Mathf.Max(.012f,Mathf.Sqrt(Mathf.Max(0,4*span*span-(y-spring)*(y-spring)))-span);
        const int rows=7, cols=5;
        Vector3 Junction(int i,int j)
        {
            float v=j/(float)rows;
            if(j>0 && j<rows) v+=(Noise(i+seed,j+26)-.5f)*.05f;
            float y=Mathf.Lerp(sill,apex,v);
            float x=2*i/(float)cols-1;
            if(i>0 && i<cols) x+=(Noise(i+seed,j+11)-.5f)*.16f;
            return P(Width(y)*x,y,-.01f);
        }
        for(int j=0;j<rows;j++)
        {
            for(int i=0;i<cols;i++)
            {
                // Missing pieces retain the irregular silhouette of a shattered lancet.
                if(j>=3 && Noise(i+seed*11,j*47)>.82f) continue;
                var a=Junction(i,j); var b=Junction(i+1,j);
                var c=Junction(i+1,j+1); var d=Junction(i,j+1);
                var center=(a+b+c+d)*.25f;
                a=Vector3.Lerp(center,a,.93f); b=Vector3.Lerp(center,b,.93f);
                c=Vector3.Lerp(center,c,.93f); d=Vector3.Lerp(center,d,.93f);
                int color=(i==0 || i==4) ? 0 : 1;
                if(i==2) color=(j>=3 && j<=5) ? 4 : 3;
                else if(j==4 && (i==1 || i==3)) color=4;
                else if(j==0 || (i+j+seed)%4==0) color=2;
                var mat=panes[color];
                m.Quad(a,b,c,d,mat,Vector3.back);
                if((i+j+seed)%3==0) m.Rod(a,c,.012f,iron,4);
            }
        }
    }
    void Portal(Room06WorldMesh m,float span,float spring,bool narrow)
    {
        for(int s=-1;s<=1;s+=2)
            m.Block(s*(span+.15f),spring/2,-.02f,.30f,spring,.56f,edge);
        Arch(m,P(0,spring,-.02f),span,.27f,.56f,9);
        int planks=narrow ? 7 : 12;
        for(int k=0;k<planks;k++)
        {
            float w=span*2/planks, x=-span+(k+.5f)*w;
            float top=spring+Mathf.Sqrt(Mathf.Max(0,4*span*span-(Mathf.Abs(x)+span)*(Mathf.Abs(x)+span)));
            m.Block(x,top/2,0,w-.02f,top,.14f,oak);
        }
        for(int k=0;k<2;k++)
            m.Block(0,.52f+.68f*k,-.10f,span*1.9f,.11f,.09f,iron);
    }
    void Rose(Room06WorldMesh m,Vector3 center,float radius)
    {
        const int count=16;
        Vector3 At(float r,float a,float z) => center+P(r*Mathf.Cos(a),r*Mathf.Sin(a),z);
        for(int i=0;i<count;i++)
        {
            float a=(i+.03f)*2*Mathf.PI/count,b=(i+.97f)*2*Mathf.PI/count,mid=(a+b)/2;
            var l=At(radius*.48f,a,-.02f);var r=At(radius*.48f,b,-.02f);
            var tip=At(radius*.97f,mid,-.02f);var inner=At(radius*.22f,mid,-.02f);
            m.Quad(inner,l,tip,r,panes[i%3],Vector3.back);
            if(i!=4 && i!=5) m.Tri(At(radius*.99f,a,0),tip,l,panes[i%4+1],Vector3.back);
            m.Tri(At(radius*.99f,b,0),tip,r,panes[1],Vector3.back);
            m.Rod(l,tip,.025f,iron); m.Rod(r,tip,.025f,iron);
            m.Rod(At(radius*1.04f,a,-.02f),At(radius*1.04f,b,-.02f),.11f,edge,8);
            m.Rod(At(radius*.19f,a,-.05f),At(radius*.19f,b,-.05f),.032f,brass);
            m.Tri(center,At(radius*.18f,a,0),At(radius*.18f,b,0),panes[i%2==0?3:4],Vector3.back);
        }
    }
    void Pew(Room06WorldMesh m,float width)
    {
        m.Block(0,.42f,0,width,.12f,.58f,oak);
        m.Block(0,.70f,-.26f,width,.42f,.10f,oak);
        m.Block(0,.95f,-.26f,width,.075f,.14f,brass);
        foreach(int s in new[]{-1,1})
        {
            m.Block(s*(width/2-.12f),.28f,0,.17f,.56f,.61f,oak);
            m.Column(P(s*(width/2-.11f),.95f,-.25f),.10f,.012f,.26f,6,brass);
        }
    }
}
