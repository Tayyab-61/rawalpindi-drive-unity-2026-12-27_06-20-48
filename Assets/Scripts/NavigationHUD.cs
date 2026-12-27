using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// North-up map drawn from the same road geometry used by the driving world.
public class NavigationHUD : MonoBehaviour
{
    RawImage map;
    Texture2D texture;
    GameObject overlay;
    RectTransform mapRect,fullRect;
    readonly List<GameObject> labels=new List<GameObject>();
    Color32[] pixels;
    int w,h;
    Vector2 center;
    float metersPerPixel,next;
    bool expanded,ready;
    Vector2 min,max;
    static readonly Color32 Background=new Color32(25,36,44,255);
    static readonly Color32 Road=new Color32(119,139,149,255);
    static readonly Color32 RouteColor=new Color32(35,217,237,255);
    static readonly Color32 TargetColor=new Color32(255,192,62,255);
    static readonly Color32 PlayerColor=new Color32(255,255,255,255);
    public static void Build(Transform root)
    {
        var go=new GameObject("GPS",typeof(RectTransform));
        go.transform.SetParent(root,false);
        go.AddComponent<NavigationHUD>().Init(root);
    }
    void Init(Transform root)
    {
        var rt=(RectTransform)transform;
        rt.anchorMin=rt.anchorMax=new Vector2(0,1);
        rt.anchoredPosition=new Vector2(185,-465); rt.sizeDelta=new Vector2(340,220);
        var bg=gameObject.AddComponent<Image>(); bg.sprite=UIStyle.Button(); bg.color=new Color(.03f,.06f,.09f,.94f);
        mapRect=MakeMap(transform,new Vector2(280,175),new Vector2(0,-20));
        map=mapRect.GetComponent<RawImage>();
        var button=HUD.MakeButton(transform,"OPEN MAP",new Vector2(.5f,1),new Vector2(0,-20),new Vector2(155,34),new Color(.08f,.3f,.4f),23);
        button.onClick.AddListener(()=>Toggle(true));
        overlay=new GameObject("City map",typeof(RectTransform));
        overlay.transform.SetParent(root,false);
        var full=(RectTransform)overlay.transform; full.anchorMin=Vector2.zero; full.anchorMax=Vector2.one;
        full.offsetMin=full.offsetMax=Vector2.zero;
        overlay.AddComponent<Image>().color=new Color(.025f,.045f,.065f,.98f);
        var title=HUD.MakeText(full,"RAWALPINDI ROAD MAP",44,new Vector2(.5f,1),new Vector2(0,-45),Color.white);
        title.alignment=TextAnchor.MiddleCenter;
        fullRect=MakeMap(full,new Vector2(1040,650),Vector2.zero);
        var legend=HUD.MakeText(full,"Cyan: route    Yellow: pickup    Green: drop-off    White: vehicle",25,new Vector2(.5f,0),new Vector2(0,72),Color.white);
        legend.alignment=TextAnchor.MiddleCenter;
        var credit=HUD.MakeText(full,"Map data © OpenStreetMap contributors | ODbL",20,new Vector2(.5f,0),new Vector2(0,24),Color.gray);
        credit.alignment=TextAnchor.MiddleCenter;
        HUD.MakeButton(full,"CLOSE MAP",new Vector2(1,1),new Vector2(-150,-55),new Vector2(250,80),new Color(.2f,.3f,.4f),30)
            .onClick.AddListener(()=>Toggle(false));
        overlay.SetActive(false);
        ready=true;
    }
    static RectTransform MakeMap(Transform parent,Vector2 size,Vector2 pos)
    {
        var go=new GameObject("Map",typeof(RectTransform),typeof(RawImage));
        go.transform.SetParent(parent,false);
        var rt=(RectTransform)go.transform; rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
        rt.sizeDelta=size; rt.anchoredPosition=pos;
        go.GetComponent<RawImage>().raycastTarget=false;
        return rt;
    }
    void Toggle(bool open)
    {
        expanded=open; overlay.SetActive(open); next=0;
        if(open) BuildLabels();
    }
    void BuildLabels()
    {
        foreach(var g in labels) Destroy(g);
        labels.Clear();
        var city=GameManager.Instance?GameManager.Instance.City:null;
        if(!city || city.Network.areas==null) return;
        Bounds(out min,out max);
        Vector2 scale=Scale(true);
        Vector2 mid=(min+max)*.5f;
        var placed=new List<Rect>();
        foreach(var a in city.Network.areas)
        {
            Vector3 p=GeoConvert.ToWorld(a.lat,a.lng,city.Network);
            Vector2 u=new Vector2((p.x-mid.x)/scale.x,(p.z-mid.y)/scale.y);
            if(Mathf.Abs(u.x)>.48f || Mathf.Abs(u.y)>.48f) continue;
            Vector2 anchor=new Vector2(.5f+u.x,.5f+u.y);
            Vector2 offset=Vector2.zero;
            for(int attempt=0;attempt<5;attempt++)
            {
                offset=new Vector2(0,attempt*32);
                var rect=new Rect(anchor.x*1040-62,anchor.y*650-15+offset.y,124,30);
                bool overlap=false;
                foreach(var existing in placed) if(existing.Overlaps(rect)) overlap=true;
                if(!overlap){placed.Add(rect);break;}
            }
            var label=HUD.MakeText(fullRect,a.name,19,anchor,offset,Color.white);
            label.alignment=TextAnchor.MiddleCenter;
            label.rectTransform.sizeDelta=new Vector2(124,30);
            labels.Add(label.gameObject);
        }
    }
    void Bounds(out Vector2 lo,out Vector2 hi)
    {
        lo=new Vector2(float.MaxValue,float.MaxValue); hi=new Vector2(float.MinValue,float.MinValue);
        var points=GameManager.Instance.City.RoadPoints;
        foreach(var p in points){var v=new Vector2(p.x,p.z);lo=Vector2.Min(lo,v);hi=Vector2.Max(hi,v);}
    }
    Vector2 Scale(bool full)
    {
        if(!full) return new Vector2(650,650*200f/320f);
        Vector2 span=max-min;
        float width=Mathf.Max(span.x,span.y*640f/400f)*1.12f;
        return new Vector2(width,width*400f/640f);
    }
    void Update()
    {
        var gm=GameManager.Instance;
        if(!ready || !gm || !gm.City || !gm.Player || Time.time<next) return;
        next=Time.time+.75f;
        int nw=expanded?640:320, nh=expanded?400:200;
        if(!texture || w!=nw || h!=nh)
        {
            if(texture) Destroy(texture);
            w=nw;h=nh;texture=new Texture2D(w,h,TextureFormat.RGBA32,false);
            texture.filterMode=FilterMode.Bilinear; pixels=new Color32[w*h];
        }
        Vector3 player=gm.Player.transform.position;
        if(expanded){Bounds(out min,out max); center=(min+max)*.5f;}
        else center=new Vector2(player.x,player.z);
        Vector2 span=Scale(expanded);
        for(int i=0;i<pixels.Length;i++) pixels[i]=Background;
        // Faizabad-sized network: skip segments fully outside the map span
        // so the minimap redraw stays cheap on mobile.
        foreach(var seg in gm.City.RoadSegments)
        {
            if(!expanded &&
               Mathf.Abs(seg[0].x-center.x)>span.x*.62f && Mathf.Abs(seg[1].x-center.x)>span.x*.62f) continue;
            if(!expanded &&
               Mathf.Abs(seg[0].z-center.y)>span.y*.62f && Mathf.Abs(seg[1].z-center.y)>span.y*.62f) continue;
            DrawWorld(seg[0],seg[1],span,Road,0);
        }
        var nav=gm.Navigation;
        if(nav!=null && nav.RouteAvailable)
            for(int i=1;i<nav.Route.Count;i++) DrawWorld(nav.Route[i-1],nav.Route[i],span,RouteColor,1);
        if(gm.Passengers && gm.Passengers.HasTarget)
        {
            Vector2 p=Pixel(gm.Passengers.TargetPoint,span);
            var color=gm.Passengers.Current==PassengerSystem.State.ToDestination?new Color32(55,240,125,255):TargetColor;
            Dot(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.y),4,color);
        }
        Vector2 pp=Pixel(player,span);
        Vector3 f=gm.Player.transform.forward;
        Vector2 dir=new Vector2(f.x,f.z).normalized;
        Vector2 side=new Vector2(dir.y,-dir.x);
        for(int i=0;i<=9;i++)
        {
            Vector2 c=pp+dir*(5-i);
            int radius=Mathf.RoundToInt(i*.5f);
            Line(c-side*radius,c+side*radius,PlayerColor,0);
        }
        texture.SetPixels32(pixels); texture.Apply(false);
        map.texture=texture;
        var full=fullRect.GetComponent<RawImage>(); full.texture=texture;
        map.enabled=!expanded;
    }
    Vector2 Pixel(Vector3 p,Vector2 span) =>
        new Vector2(((p.x-center.x)/span.x+.5f)*(w-1),((p.z-center.y)/span.y+.5f)*(h-1));
    void DrawWorld(Vector3 a,Vector3 b,Vector2 span,Color32 color,int radius)
    {
        Line(Pixel(a,span),Pixel(b,span),color,radius);
    }
    static bool Clip(float p,float q,ref float lo,ref float hi)
    {
        if(Mathf.Abs(p)<.00001f) return q>=0;
        float r=q/p;
        if(p<0){if(r>hi)return false;if(r>lo)lo=r;}
        else {if(r<lo)return false;if(r<hi)hi=r;}
        return true;
    }
    void Line(Vector2 a,Vector2 b,Color32 color,int radius)
    {
        Vector2 d=b-a; float lo=0,hi=1;
        if(!Clip(-d.x,a.x,ref lo,ref hi)||!Clip(d.x,w-1-a.x,ref lo,ref hi)||
           !Clip(-d.y,a.y,ref lo,ref hi)||!Clip(d.y,h-1-a.y,ref lo,ref hi)) return;
        a+=d*lo; b=a+d*(hi-lo);
        int x=Mathf.RoundToInt(a.x),y=Mathf.RoundToInt(a.y),ex=Mathf.RoundToInt(b.x),ey=Mathf.RoundToInt(b.y);
        int dx=Mathf.Abs(ex-x),dy=-Mathf.Abs(ey-y),sx=x<ex?1:-1,sy=y<ey?1:-1,err=dx+dy;
        while(true)
        {
            Dot(x,y,radius,color);
            if(x==ex && y==ey) break;
            int e=2*err;
            if(e>=dy){err+=dy;x+=sx;}
            if(e<=dx){err+=dx;y+=sy;}
        }
    }
    void Dot(int x,int y,int r,Color32 color)
    {
        for(int j=-r;j<=r;j++) for(int i=-r;i<=r;i++)
            if(x+i>=0 && x+i<w && y+j>=0 && y+j<h) pixels[(y+j)*w+x+i]=color;
    }
    void OnDestroy(){if(texture) Destroy(texture);}
}



