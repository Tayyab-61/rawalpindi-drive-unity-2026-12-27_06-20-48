using UnityEngine;

// Planar reflection of the scene in the flat road plane. Only active on wet High/Ultra.
[RequireComponent(typeof(Camera))]
public class PlanarRoadReflection : MonoBehaviour
{
    public CinematicRenderer Settings;
    Camera source, reflection;
    RenderTexture target;
    Material surface;
    struct Overlay { public GameObject go; public MeshRenderer road; }
    readonly System.Collections.Generic.List<Overlay> overlays=new System.Collections.Generic.List<Overlay>();
    float nextRender;
    bool rendering;
    const float PlaneY=.145f;
    void Start()
    {
        source=GetComponent<Camera>();
        var mat=Resources.Load<Material>("Rendering/WetReflection");
        if(mat && mat.shader.isSupported) surface=new Material(mat);
        else
        {
            var shader=Resources.Load<Shader>("Rendering/WetReflection");
            if(shader && shader.isSupported) surface=new Material(shader);
        }
        if(!surface) return;
        foreach(var r in FindObjectsByType<MeshRenderer>())
        {
            if(r.gameObject.name!="OSM road cell") continue;
            var f=r.GetComponent<MeshFilter>(); if(!f) continue;
            var go=new GameObject("Wet road reflection");
            go.transform.SetParent(r.transform,false);
            go.layer=2;
            go.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=surface;
            go.SetActive(false); overlays.Add(new Overlay { go=go, road=r });
        }
    }
    void EnsureCamera(int size)
    {
        if(!reflection)
        {
            var go=new GameObject("Road reflection camera");
            go.hideFlags=HideFlags.HideAndDontSave;
            reflection=go.AddComponent<Camera>(); reflection.enabled=false;
        }
        if(target && target.width==size) return;
        if(target) { target.Release(); Destroy(target); }
        target=new RenderTexture(size,size,16,RenderTextureFormat.DefaultHDR);
        target.name="Wet road reflection"; target.Create();
        reflection.targetTexture=target;
    }
    void OnPreCull()
    {
        if(rendering || !source || !surface) return;
        bool enabled=Settings && Settings.Wetness>.05f && Settings.Quality>=CinematicRenderer.Preset.High;
        foreach(var entry in overlays)
        {
            var go=entry.go;
            if(!go || !entry.road) continue;
            bool near=Vector3.Distance(entry.road.bounds.ClosestPoint(source.transform.position),source.transform.position)<90;
            if(go.activeSelf!=(enabled && near)) go.SetActive(enabled && near);
        }
        if(!enabled || Time.unscaledTime<nextRender) return;
        nextRender=Time.unscaledTime+(Settings.Quality==CinematicRenderer.Preset.Ultra?.06f:.12f);
        EnsureCamera(Settings.Quality==CinematicRenderer.Preset.Ultra?512:256);
        reflection.CopyFrom(source);
        reflection.enabled=false; reflection.targetTexture=target;
        reflection.cullingMask=source.cullingMask & ~(1<<2);
        reflection.depthTextureMode=DepthTextureMode.None;
        reflection.allowHDR=true; reflection.allowMSAA=false;
        Matrix4x4 mirror=Matrix4x4.identity;
        mirror.m11=-1; mirror.m13=2*PlaneY;
        reflection.transform.position=mirror.MultiplyPoint(source.transform.position);
        reflection.transform.rotation=Quaternion.LookRotation(
            mirror.MultiplyVector(source.transform.forward),mirror.MultiplyVector(source.transform.up));
        reflection.worldToCameraMatrix=source.worldToCameraMatrix*mirror;
        Vector3 point=reflection.worldToCameraMatrix.MultiplyPoint(new Vector3(0,PlaneY+.02f,0));
        Vector3 normal=reflection.worldToCameraMatrix.MultiplyVector(Vector3.up).normalized;
        var clip=new Vector4(normal.x,normal.y,normal.z,-Vector3.Dot(point,normal));
        reflection.projectionMatrix=source.CalculateObliqueMatrix(clip);
        var vp=GL.GetGPUProjectionMatrix(reflection.projectionMatrix,true)*reflection.worldToCameraMatrix;
        bool invert=GL.invertCulling;
        rendering=true;
        try
        {
            GL.invertCulling=!invert;
            reflection.Render();
            surface.SetTexture("_ReflectionTex",target);
            surface.SetMatrix("_ReflectionVP",vp);
            surface.SetFloat("_Wet",Settings.Wetness);
        }
        finally { GL.invertCulling=invert; rendering=false; }
    }
    void OnDestroy()
    {
        foreach(var entry in overlays) if(entry.go) Destroy(entry.go);
        if(reflection) Destroy(reflection.gameObject);
        if(target) { target.Release(); Destroy(target); }
        if(surface) Destroy(surface);
    }
}
