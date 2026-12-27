using UnityEngine;
using UnityEngine.UI;

// Shared runtime UI sprites and safe-area layout for landscape phones.
public static class UIStyle
{
    static Sprite wheel, button;
    static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b-a;
        return (p-(a+ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab.sqrMagnitude))).magnitude;
    }
    static Sprite Make(int n, System.Func<Vector2,Color> sample)
    {
        var tex = new Texture2D(n,n,TextureFormat.RGBA32,false);
        tex.name = "Runtime UI"; tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[n*n];
        for (int y=0;y<n;y++) for (int x=0;x<n;x++)
            pixels[y*n+x] = sample(new Vector2((x+0.5f)/n*2-1,(y+0.5f)/n*2-1));
        tex.SetPixels(pixels); tex.Apply();
        return Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(0.5f,0.5f),100);
    }
    public static Sprite Wheel()
    {
        if (wheel) return wheel;
        wheel = Make(256,p =>
        {
            float r = p.magnitude;
            float rim = Mathf.Clamp01((0.94f-r)*100)*Mathf.Clamp01((r-0.75f)*100);
            float spoke = Mathf.Min(SegmentDistance(p,Vector2.zero,new Vector2(-0.78f,0.19f)),
                Mathf.Min(SegmentDistance(p,Vector2.zero,new Vector2(0.78f,0.19f)),
                SegmentDistance(p,Vector2.zero,new Vector2(0,-0.78f))));
            float a = Mathf.Max(rim,Mathf.Clamp01((0.085f-spoke)*100));
            a = Mathf.Max(a,Mathf.Clamp01((0.27f-r)*100));
            float light = 0.14f + 0.10f*(1-p.y)*0.5f;
            if (r > 0.89f && r < 0.905f) light = 0.42f;
            if (r < 0.17f) light = 0.30f;
            if (Mathf.Abs(p.x)<0.025f && p.y>0.77f && p.y<0.93f)
                return new Color(0.95f,0.65f,0.18f,a*0.95f);
            return new Color(light,light*1.05f,light*1.12f,a*0.95f);
        });
        return wheel;
    }
    public static Sprite Button()
    {
        if (button) return button;
        button = Make(64,p =>
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x),Mathf.Abs(p.y))-Vector2.one*0.78f;
            float d = new Vector2(Mathf.Max(q.x,0),Mathf.Max(q.y,0)).magnitude
                + Mathf.Min(Mathf.Max(q.x,q.y),0)-0.18f;
            float a = Mathf.Clamp01(-d*32);
            float v = d > -0.05f ? 0.72f : 1f;
            return new Color(v,v,v,a);
        });
        return button;
    }
    public static Transform SafeRoot(Canvas canvas)
    {
        var go = new GameObject("SafeArea",typeof(RectTransform));
        go.transform.SetParent(canvas.transform,false);
        go.AddComponent<SafeAreaLayout>();
        return go.transform;
    }
}
public class SafeAreaLayout : MonoBehaviour
{
    Rect last; int width, height;
    void OnEnable() { Apply(); }
    void Update()
    {
        if (last != Screen.safeArea || width != Screen.width || height != Screen.height) Apply();
    }
    void Apply()
    {
        width = Screen.width; height = Screen.height;
        if (width <= 0 || height <= 0) return;
        last = Screen.safeArea;
        var rt = (RectTransform)transform;
        rt.anchorMin = new Vector2(last.xMin/width,last.yMin/height);
        rt.anchorMax = new Vector2(last.xMax/width,last.yMax/height);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
