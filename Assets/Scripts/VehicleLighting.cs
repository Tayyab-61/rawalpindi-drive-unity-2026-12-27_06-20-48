using UnityEngine;

public class VehicleLighting : MonoBehaviour
{
    Light[] beams;
    Renderer[] tails;
    MaterialPropertyBlock block;
    Rigidbody body;
    Mesh beamMesh;
    Material beamMaterial;
    Renderer[] volumes;
    static Mesh MakeBeam()
    {
        var mesh=new Mesh { name="Headlight scattering cone" };
        const int sides=16, rings=6;
        var v=new System.Collections.Generic.List<Vector3>();
        var uv=new System.Collections.Generic.List<Vector2>();
        var tri=new System.Collections.Generic.List<int>();
        for(int r=0;r<=rings;r++) for(int s=0;s<=sides;s++)
        {
            float t=r/(float)rings, a=s/(float)sides*Mathf.PI*2;
            float radius=.08f+3.2f*t;
            v.Add(new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,18*t));
            uv.Add(new Vector2(t,s/(float)sides));
            if(r==0 || s==0) continue;
            int n=r*(sides+1)+s;
            tri.Add(n-sides-2);tri.Add(n-sides-1);tri.Add(n);
            tri.Add(n-sides-2);tri.Add(n);tri.Add(n-1);
        }
        mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);
        mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
    void Start()
    {
        body=GetComponent<Rigidbody>();
        float front=1.5f;
        var controller=GetComponent<VehicleController>();
        var bike=GetComponent<BikeController>();
        if(controller && controller.Profile!=null) front=controller.Profile.bodySize.z*.5f;
        if(bike && bike.Profile!=null) front=bike.Profile.bodySize.z*.5f;
        int count=bike?1:2;
        beams=new Light[count];
        volumes=new Renderer[count];
        var shader=Resources.Load<Shader>("Rendering/FogBeam");
        if(shader && shader.isSupported) { beamMaterial=new Material(shader); beamMesh=MakeBeam(); }
        for(int i=0;i<count;i++)
        {
            var go=new GameObject("Headlight beam"); go.transform.SetParent(transform,false);
            go.transform.localPosition=new Vector3(count==1?0:(i==0?-.48f:.48f),.65f,front+.08f);
            go.transform.localRotation=Quaternion.Euler(5,0,0);
            var l=go.AddComponent<Light>(); l.type=LightType.Spot; l.range=32; l.spotAngle=58;
            l.intensity=2.2f; l.color=new Color(1,.91f,.75f); l.shadows=LightShadows.None;
            beams[i]=l;
            if(beamMaterial)
            {
                var volume=new GameObject("Headlight scattering"); volume.transform.SetParent(go.transform,false);
                volume.AddComponent<MeshFilter>().sharedMesh=beamMesh;
                var r=volume.AddComponent<MeshRenderer>(); r.sharedMaterial=beamMaterial;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows=false; r.enabled=false; volumes[i]=r;
            }
        }
        var all=GetComponentsInChildren<Renderer>();
        var list=new System.Collections.Generic.List<Renderer>();
        foreach(var r in all) if(r.name=="TailLight") list.Add(r);
        tails=list.ToArray(); block=new MaterialPropertyBlock();
    }
    void Update()
    {
        var render=Camera.main?Camera.main.GetComponent<CinematicRenderer>():null;
        bool on=!render || render.Conditions!=CinematicRenderer.Weather.Day || MobileControls.Brake;
        if(beams!=null) foreach(var l in beams) l.enabled=on;
        if(volumes!=null)
        {
            bool visible=render && render.Quality>=CinematicRenderer.Preset.Medium &&
                (render.Conditions==CinematicRenderer.Weather.Rain ||
                 render.Conditions==CinematicRenderer.Weather.Fog ||
                 render.Conditions==CinematicRenderer.Weather.Night);
            if(beamMaterial) beamMaterial.SetFloat("_Strength",
                render && render.Conditions==CinematicRenderer.Weather.Fog?.13f:.055f);
            foreach(var r in volumes) if(r) r.enabled=visible;
        }
        bool brake=MobileControls.Brake || MobileControls.GetHandbrake() ||
            Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
        if(tails!=null) foreach(var r in tails)
        {
            r.GetPropertyBlock(block);
            block.SetColor("_EmissionColor",new Color(1,.035f,.01f)*(brake?3:on?.7f:.08f));
            r.SetPropertyBlock(block);
        }
    }
    void OnDestroy()
    {
        if(beamMaterial) Destroy(beamMaterial);
        if(beamMesh) Destroy(beamMesh);
    }
}
