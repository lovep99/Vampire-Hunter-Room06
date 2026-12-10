using System;
using System.Collections.Generic;
using UnityEngine;

// Adapted from ChapterHudRenderer, StoryUi and FieldNotesJournal.TomeVisuals
// in JeremiahTaorong/Vampire-Hunter 72f8ddbc94a56de29afcca459f2499a2733851c2.
// This presentation owns no input, resources, story progress or save data.
public sealed class Room06UiStyle : IDisposable
{
    public static readonly Color Ivory = new Color(.87f,.86f,.81f);
    public static readonly Color Gold = new Color(.66f,.58f,.39f);
    public static readonly Color BrightGold = new Color(.88f,.74f,.42f);
    public static readonly Color Muted = new Color(.64f,.63f,.58f);
    public static readonly Color StoryGold = new Color(.73f,.58f,.32f);
    public static readonly Color Paper = new Color(.90f,.88f,.81f);
    public static readonly Color InkDark = new Color(.14f,.09f,.06f,.96f);
    public static readonly Color InkSepia = new Color(.32f,.22f,.14f,.90f);
    public static readonly Color InkFaded = new Color(.44f,.34f,.24f,.82f);
    public static readonly Color InkCrimson = new Color(.52f,.10f,.09f,.94f);
    public static readonly Color InkGold = new Color(.58f,.40f,.13f,.95f);
    public static readonly Rect BookOuter = new Rect(112,86,1376,842);
    public static readonly Rect LeftPage = new Rect(148,114,636,782);
    public static readonly Rect RightPage = new Rect(816,114,636,782);
    readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();
    readonly Dictionary<string, Texture2D> skins = new Dictionary<string, Texture2D>();
    readonly Queue<string> skinOrder = new Queue<string>();
    readonly List<Texture2D> owned = new List<Texture2D>();
    Font serif, chinese, chapterTitle;
    bool ownsChinese;
    Texture2D topShade, goldLine, leather, parchmentLeft, parchmentRight, vignette;

    public Room06UiStyle()
    {
        serif = Font.CreateDynamicFontFromOSFont(new[] {"Georgia","Baskerville","Times New Roman","Liberation Serif"},30);
        chinese = Resources.Load<Font>("Fonts/NotoSansSC-Regular");
        if (!chinese) { chinese = Font.CreateDynamicFontFromOSFont(new[] {"PingFang SC","Microsoft YaHei","Noto Sans CJK SC"},28); ownsChinese = true; }
        chapterTitle = Resources.Load<Font>("ChapterReveal/BebasNeue-Regular") ?? Resources.Load<Font>("Presentation/BebasNeue-Regular");
        topShade = Texture(1,128,"Chapter HUD soft top shade");
        for(int y=0;y<128;y++)topShade.SetPixel(0,y,new Color(0,0,0,.52f*Mathf.Pow(y/127f,1.7f)));
        topShade.Apply(false,true);
        goldLine=Texture(256,16,"Story gold rule");
        for(int y=0;y<16;y++)for(int x=0;x<256;x++)
        {
            float u=x/255f,dy=(y-7.5f)*1.5f;
            float a=Mathf.Pow(Mathf.Sin(u*Mathf.PI),1.4f)*(Mathf.Exp(-dy*dy/1.2f)+Mathf.Exp(-dy*dy/17f)*.32f)*(.45f+.55f*Mathf.Exp(-Mathf.Pow((u-.25f)*9,2)));
            goldLine.SetPixel(x,y,new Color(.76f,.57f,.28f,a));
        }
        goldLine.Apply(false,true);
        vignette=Texture(64,64,"Damage edge shade");
        for(int y=0;y<64;y++)for(int x=0;x<64;x++)
        {
            float u=Mathf.Abs(x/63f*2-1),v=Mathf.Abs(y/63f*2-1);
            vignette.SetPixel(x,y,new Color(1,1,1,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.6f,1.16f,Mathf.Sqrt(.6f*u*u+v*v)))));
        }
        vignette.Apply(false,true);
    }
    Texture2D Texture(int w,int h,string name)
    {
        var t=new Texture2D(w,h,TextureFormat.RGBA32,false){name=name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        owned.Add(t);return t;
    }
    public GUIStyle Text(int size,Color color,TextAnchor anchor=TextAnchor.UpperLeft,bool wrap=true,bool bold=false,bool title=false)
    {
        Font font=Room06Localization.Chinese?chinese:(title&&chapterTitle?chapterTitle:serif);
        string key=size+":"+(int)anchor+":"+wrap+":"+bold+":"+title+":"+Room06Localization.Language+":"+ColorUtility.ToHtmlStringRGBA(color);
        if(!styles.TryGetValue(key,out var style))
        {
            style=new GUIStyle(GUI.skin.label){font=font,fontSize=size,alignment=anchor,wordWrap=wrap,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,padding=new RectOffset(),normal={textColor=color}};
            styles.Add(key,style);
        }
        return style;
    }
    public static void Fill(Rect r,Color color)
    {
        var c=GUI.color;GUI.color*=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=c;
    }
    public static void Line(Vector2 a,Vector2 b,Color color,float width=1)
    {
        var m=GUI.matrix;var d=b-a;
        GUI.matrix=m*Matrix4x4.TRS(new Vector3(a.x,a.y,0),Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),Vector3.one);
        Fill(new Rect(0,0,d.magnitude,width),color);GUI.matrix=m;
    }
    public static void Frame(Rect r,Color color,float width=1)
    {
        Fill(new Rect(r.x,r.y,r.width,width),color);Fill(new Rect(r.x,r.yMax-width,r.width,width),color);
        Fill(new Rect(r.x,r.y,width,r.height),color);Fill(new Rect(r.xMax-width,r.y,width,r.height),color);
    }
    public void Label(Rect r,string text,GUIStyle style,bool shadow=false)
    {
        Font previousFont=style.font;
        // The language switch must remain legible in English mode as well.
        if(!string.IsNullOrEmpty(text))foreach(char ch in text)if(ch>=0x2e80&&ch<=0x9fff){style.font=chinese;break;}
        if(shadow)
        {
            Color old=style.normal.textColor;style.normal.textColor=new Color(0,0,0,.85f);
            GUI.Label(new Rect(r.x+1.5f,r.y+1.5f,r.width,r.height),text,style);style.normal.textColor=old;
        }
        GUI.Label(r,text,style);
        style.font=previousFont;
    }
    public void TopShade()=>GUI.DrawTexture(new Rect(0,0,2048,190),topShade);
    public void DamageShade(Rect r,float alpha)
    {
        var c=GUI.color;GUI.color*=new Color(.83f,.06f,.10f,alpha);GUI.DrawTexture(r,vignette);GUI.color=c;
    }
    public void GoldRule(Rect r)=>GUI.DrawTexture(r,goldLine);
    static float RoundedDistance(float x,float y,float w,float h,float radius)
    {
        var q=new Vector2(Mathf.Abs(x-w*.5f)-(w*.5f-radius),Mathf.Abs(y-h*.5f)-(h*.5f-radius));
        return new Vector2(Mathf.Max(q.x,0),Mathf.Max(q.y,0)).magnitude+Mathf.Min(Mathf.Max(q.x,q.y),0)-radius;
    }
    Texture2D Skin(int w,int h,int kind)
    {
        string key=w+":"+h+":"+kind;if(skins.TryGetValue(key,out var texture))return texture;
        const int pad=22;texture=new Texture2D(w+pad*2,h+pad*2,TextureFormat.RGBAHalf,false,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,name="Chapter story panel"};
        var pixels=new Color[texture.width*texture.height];
        for(int py=0;py<texture.height;py++)for(int px=0;px<texture.width;px++)
        {
            float x=px-pad+.5f,y=py-pad+.5f,d=RoundedDistance(x,y,w,h,kind==0?9:4),coverage=Mathf.Clamp01(.5f-d),nx=x/w,ny=y/h;
            Color c=new Color(0,0,0,Mathf.Exp(-Mathf.Max(0,d)*Mathf.Max(0,d)/110f)*.48f);
            if(coverage>0)
            {
                float warmth=Mathf.Exp(-Mathf.Pow((nx-.27f)*2.5f,2)-Mathf.Pow((ny-.45f)*1.4f,2));
                bool selected=kind==1;float edge=Mathf.Clamp01(1.6f+d),shine=.55f+.45f*Mathf.Exp(-Mathf.Pow((nx-.22f)*5,2));
                Color fill=selected?new Color(.018f+warmth*.017f,.013f+warmth*.012f,.006f+warmth*.005f,.94f):new Color(.005f+warmth*.008f,.0045f+warmth*.006f,.004f+warmth*.004f,kind==0?.985f:.86f);
                Color border=selected?new Color(.58f*shine,.37f*shine,.12f*shine,.98f):new Color(.065f,.057f,.043f,.78f);
                c=Color.Lerp(fill,border,kind==2?0:edge);c.a*=coverage;
            }
            Color corrected=Color.Lerp(c.linear,c,.15f);corrected.a=c.a;pixels[(texture.height-1-py)*texture.width+px]=corrected;
        }
        texture.SetPixels(pixels);texture.Apply(false,true);skins.Add(key,texture);skinOrder.Enqueue(key);
        // Unlike the reference's unbounded cache, resized / long dialogue pages
        // cannot accumulate a new high-resolution panel texture indefinitely.
        while(skinOrder.Count>14){string old=skinOrder.Dequeue();UnityEngine.Object.Destroy(skins[old]);skins.Remove(old);}
        return texture;
    }
    public void Panel(Rect r,int kind=0)=>GUI.DrawTexture(new Rect(r.x-22,r.y-22,r.width+44,r.height+44),Skin(Mathf.Max(4,Mathf.RoundToInt(r.width)),Mathf.Max(4,Mathf.RoundToInt(r.height)),kind));
    public bool Choice(Rect r,string label,int size=24,bool primary=false,bool parchment=false)
    {
        bool hover=GUI.enabled&&r.Contains(Event.current.mousePosition);
        if(parchment){Fill(r,hover?new Color(.52f,.10f,.09f,.14f):new Color(.25f,.17f,.10f,.07f));Frame(r,hover?InkCrimson:new Color(.35f,.24f,.14f,.45f));}
        else Panel(r,hover||primary?1:2);
        var style=Text(size,parchment?(hover?InkCrimson:InkDark):Paper,TextAnchor.MiddleLeft,true);
        Label(new Rect(r.x+22,r.y+7,r.width-44,r.height-14),label,style);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    public bool CompactChoice(Rect r,string label,int size=16,bool primary=false)
    {
        bool hover=GUI.enabled&&r.Contains(Event.current.mousePosition);
        Panel(r,hover||primary?1:2);
        // Language names stay on one line at the minimum 100-pixel button width.
        Label(new Rect(r.x+8,r.y+2,r.width-16,r.height-4),label,Text(size,Paper,TextAnchor.MiddleCenter,false));
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    public void BookIcon(float x,float y)
    {
        Vector2[] p={new Vector2(0,2),new Vector2(11,0),new Vector2(13,3),new Vector2(24,0),new Vector2(24,18),new Vector2(13,21),new Vector2(0,19),new Vector2(0,2)};
        for(int i=1;i<p.Length;i++)Line(new Vector2(x,y)+p[i-1],new Vector2(x,y)+p[i],Ivory,1.5f);
        Line(new Vector2(x+13,y+3),new Vector2(x+13,y+21),Ivory,1.5f);
    }
    public void Book()
    {
        if(!leather){leather=BuildLeatherTexture(256,256);parchmentLeft=BuildParchmentTexture(384,512,true);parchmentRight=BuildParchmentTexture(384,512,false);owned.Add(leather);owned.Add(parchmentLeft);owned.Add(parchmentRight);}
        Fill(new Rect(BookOuter.x+12,BookOuter.y+16,BookOuter.width,BookOuter.height),new Color(0,0,0,.62f));
        GUI.DrawTexture(BookOuter,leather);
        for(int i=3;i>=1;i--)
        {
            var c=new Color(.70f-i*.06f,.62f-i*.06f,.49f-i*.05f,.95f);
            Fill(new Rect(LeftPage.x-i*4,LeftPage.y+i*2,4,LeftPage.height-i*2),c);
            Fill(new Rect(RightPage.xMax+(i-1)*4,RightPage.y+i*2,4,RightPage.height-i*2),c);
        }
        GUI.DrawTexture(LeftPage,parchmentLeft);GUI.DrawTexture(RightPage,parchmentRight);
        Fill(new Rect(782,108,36,794),new Color(.08f,.05f,.035f,.85f));Fill(new Rect(797,108,6,794),new Color(.02f,.01f,.01f,.92f));
        foreach(float ratio in new[]{.18f,.38f,.62f,.82f})
        {
            float sy=108+794*ratio;Fill(new Rect(788,sy-2,24,4),new Color(.72f,.64f,.48f,.88f));
            Fill(new Rect(787,sy-3,3,6),InkDark);Fill(new Rect(810,sy-3,3,6),InkDark);
        }
        Fill(new Rect(788,108,9,816),new Color(.36f,.045f,.045f,.90f));
        Line(new Vector2(788,924),new Vector2(792.5f,916),InkCrimson,4);Line(new Vector2(797,924),new Vector2(792.5f,916),InkCrimson,4);
    }
    public void Dispose()
    {
        foreach(var t in owned)if(t)UnityEngine.Object.Destroy(t);
        foreach(var t in skins.Values)if(t)UnityEngine.Object.Destroy(t);
        if(serif)UnityEngine.Object.Destroy(serif);
        if(ownsChinese&&chinese)UnityEngine.Object.Destroy(chinese);
        skins.Clear();styles.Clear();owned.Clear();
    }

    static Texture2D BuildLeatherTexture(int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float nx = x / (float)(w - 1), ny = y / (float)(h - 1);
            float grain = Mathf.PerlinNoise(nx * 24f + 3.1f, ny * 24f + 7.4f) * .06f
                        + Mathf.PerlinNoise(nx * 58f, ny * 58f) * .03f;
            float edgeDist = Mathf.Min(Mathf.Min(nx, 1f - nx), Mathf.Min(ny, 1f - ny));
            float vignette = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .14f, edgeDist));
            float bevel = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .025f, edgeDist));
            Color c = new Color(
                (.11f + grain * .65f) * (.55f + .45f * vignette),
                (.07f + grain * .45f) * (.55f + .45f * vignette),
                (.055f + grain * .35f) * (.55f + .45f * vignette),
                bevel);
            // Dark blind-tooled perimeter crease (no yellow outer ring)
            float borderDist = Mathf.Abs(edgeDist - .042f);
            if (borderDist < .004f)
            {
                float creaseMask = 1f - borderDist / .004f;
                c = Color.Lerp(c, new Color(.04f, .025f, .02f, 1f), creaseMask * .72f);
            }
            tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return tex;
    }

    static Texture2D BuildParchmentTexture(int w, int h, bool leftSide)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        float seed = leftSide ? 11.3f : 43.7f;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float nx = x / (float)(w - 1), ny = y / (float)(h - 1);
            float n1 = Mathf.PerlinNoise(nx * 6f + seed, ny * 8f + seed);
            float n2 = Mathf.PerlinNoise(nx * 22f + seed, ny * 26f + seed);
            float fiber = (n1 - .5f) * .08f + (n2 - .5f) * .045f;

            // Foxing spots
            float spot = Mathf.Pow(Mathf.Max(0f, Mathf.PerlinNoise(nx * 9f + seed * 2f, ny * 9f) - .68f) / .32f, 2f);

            // Spine gutter curve: right edge on left page, left edge on right page
            float spineU = leftSide ? (1f - nx) : nx;
            float spineShadow = Mathf.Lerp(.48f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .16f, spineU)));
            // Outer convex page arch highlight
            float arch = 1f + Mathf.Sin(Mathf.Clamp01(spineU) * Mathf.PI) * .06f;

            // Deckled edge wear
            float outerU = leftSide ? nx : (1f - nx);
            float vDist = Mathf.Min(ny, 1f - ny);
            float edgeWear = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .05f, Mathf.Min(outerU, vDist)));
            float deckle = Mathf.PerlinNoise(ny * 40f + seed, nx * 40f) * .012f;
            float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .016f, Mathf.Min(outerU + deckle, vDist + deckle)));

            Color baseVellum = new Color(.87f, .80f, .65f);
            Color stainVellum = new Color(.70f, .59f, .41f);
            Color c = Color.Lerp(baseVellum, stainVellum, spot * .55f + (1f - edgeWear) * .45f);
            c.r = Mathf.Clamp01((c.r + fiber) * spineShadow * arch);
            c.g = Mathf.Clamp01((c.g + fiber * .9f) * spineShadow * arch);
            c.b = Mathf.Clamp01((c.b + fiber * .75f) * spineShadow * arch);
            c.a = alpha;

            // Faint ruled ink line & margin line
            if (spineU > .08f && outerU > .06f)
            {
                float marginDist = Mathf.Abs(ny - .88f);
                if (marginDist < .002f) c = Color.Lerp(c, new Color(.48f, .33f, .20f, alpha), .25f);
            }
            tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return tex;
    }
}
