using UnityEngine;

// Built-in pipeline camera effects. Expensive passes are enabled by preset.
[RequireComponent(typeof(Camera))]
public class CinematicRenderer : MonoBehaviour
{
    public enum Preset { Low, Medium, High, Ultra }
    public enum Weather { Day, GoldenHour, Night, Rain, Fog }
    public Preset Quality { get; private set; }
    public Weather Conditions { get; private set; }
    public float Wetness { get; private set; }
    public bool Automatic { get; private set; } = true;
    public Light Sun;
    public Transform Follow;
    Camera cam;
    Material effect;
    Material sky;
    RenderTexture blurA,blurB;
    Matrix4x4 previous;
    float weatherTime, wet, clock=.25f;
    float fogDensity;
    Color fogColor;
    bool weatherInitialized;
    GameObject rain;
    ParticleSystem rainParticles;
    static readonly int WetId=Shader.PropertyToID("_Wet");
    void Awake()
    {
        cam=GetComponent<Camera>();
        sky=RenderSettings.skybox;
        var reference=Resources.Load<Material>("Rendering/Cinematic");
        if(reference && reference.shader.isSupported) effect=new Material(reference);
        else
        {
            var shader=Resources.Load<Shader>("Rendering/Cinematic");
            if(shader && shader.isSupported) effect=new Material(shader);
        }
        previous=GL.GetGPUProjectionMatrix(cam.projectionMatrix,true)*cam.worldToCameraMatrix;
        SetQuality((Preset)Mathf.Clamp(PlayerPrefs.GetInt("graphics_quality",Application.isMobilePlatform?1:2),0,3));
        SetWeather(Weather.Day);
    }
    public void SetQuality(Preset p)
    {
        Quality=p;
        PlayerPrefs.SetInt("graphics_quality",(int)p); PlayerPrefs.Save();
        if(!cam) return;
        cam.allowHDR=p!=Preset.Low;
        cam.allowMSAA=true;
        cam.depthTextureMode=p>=Preset.High?DepthTextureMode.Depth|DepthTextureMode.DepthNormals:
            p==Preset.Medium?DepthTextureMode.Depth:DepthTextureMode.None;
        previous=GL.GetGPUProjectionMatrix(cam.projectionMatrix,true)*cam.worldToCameraMatrix;
        QualitySettings.antiAliasing=p==Preset.Ultra?4:2;
        QualitySettings.shadowDistance=p==Preset.Low?25:p==Preset.Medium?45:p==Preset.High?75:100;
        QualitySettings.shadowCascades=p>=Preset.High?2:0;
        QualitySettings.shadowResolution=p==Preset.Ultra?ShadowResolution.High:ShadowResolution.Medium;
        if(rainParticles)
        {
            var emission=rainParticles.emission;
            emission.rateOverTime=Conditions==Weather.Rain?(p==Preset.Low?250:850):0;
        }
        if(p>=Preset.High) ScheduleEnvironmentUpdate();
    }
    public void SetWeather(Weather w)
    {
        Conditions=w; weatherTime=0;
        wet=w==Weather.Rain?1:0;
        RenderSettings.fog=true; RenderSettings.fogMode=FogMode.ExponentialSquared;
        if(w==Weather.Fog) { fogDensity=.008f; fogColor=new Color(.69f,.74f,.72f); }
        else if(w==Weather.Rain) { fogDensity=.0035f; fogColor=new Color(.48f,.55f,.61f); }
        else if(w==Weather.Night) { fogDensity=.002f; fogColor=new Color(.065f,.09f,.16f); }
        else { fogDensity=.0016f; fogColor=new Color(.78f,.73f,.64f); }
        if(!weatherInitialized)
        {
            RenderSettings.fogDensity=fogDensity; RenderSettings.fogColor=fogColor;
            weatherInitialized=true;
        }
        if(!rain && w==Weather.Rain) CreateRain();
        if(rainParticles)
        {
            var emission=rainParticles.emission;
            emission.rateOverTime=w==Weather.Rain?Mathf.Max(100,Quality==Preset.Low?250:850):0;
        }
        if(Quality>=Preset.High) ScheduleEnvironmentUpdate();
    }
    void ScheduleEnvironmentUpdate()
    {
        CancelInvoke(nameof(UpdateEnvironment));
        Invoke(nameof(UpdateEnvironment),1);
    }
    void UpdateEnvironment()
    {
        if(Quality>=Preset.High && SystemInfo.supportsAsyncGPUReadback)
            DynamicGI.UpdateEnvironment();
    }
    public void SetAutomatic(bool automatic)
    {
        Automatic=automatic;
        if(!automatic) return;
        clock=.25f;
        SetWeather(Weather.Day);
    }
    void CreateRain()
    {
        rain=new GameObject("Local rain"); rain.transform.SetParent(transform,false);
        rainParticles=rain.AddComponent<ParticleSystem>();
        var main=rainParticles.main; main.loop=true; main.startLifetime=1.1f;
        main.startSpeed=0; main.startSize=.025f; main.startColor=new Color(.75f,.84f,.94f,.38f);
        main.simulationSpace=ParticleSystemSimulationSpace.World; main.maxParticles=2500;
        var shape=rainParticles.shape; shape.shapeType=ParticleSystemShapeType.Box;
        shape.scale=new Vector3(28,2,28);
        var velocity=rainParticles.velocityOverLifetime; velocity.enabled=true;
        velocity.y=-16; velocity.x=2;
        var renderer=rain.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode=ParticleSystemRenderMode.Stretch; renderer.velocityScale=.12f;
        renderer.sharedMaterial=MatHelper.Transparent(Color.white,1);
    }
    void Update()
    {
        weatherTime+=Time.deltaTime;
        float blend=1-Mathf.Exp(-Time.deltaTime*.7f);
        RenderSettings.fogDensity=Mathf.Lerp(RenderSettings.fogDensity,fogDensity,blend);
        RenderSettings.fogColor=Color.Lerp(RenderSettings.fogColor,fogColor,blend);
        if(Automatic)
        {
            clock=(clock+Time.deltaTime/480f)%1;
            Weather next=clock>.91f || clock<.04f || (clock>.55f && clock<.91f) ? Weather.Night :
                clock>.47f && clock<=.55f ? Weather.GoldenHour :
                clock>.34f && clock<.40f ? Weather.Rain :
                clock>.04f && clock<.09f ? Weather.Fog : Weather.Day;
            if(next!=Conditions) SetWeather(next);
        }
        var player=GameManager.Instance?GameManager.Instance.Player:null;
        if(rain && player) rain.transform.position=player.transform.position+Vector3.up*8;
        Wetness=Mathf.MoveTowards(Wetness,wet,Time.deltaTime*.18f);
        Shader.SetGlobalFloat(WetId,Wetness);
        MatHelper.SetRoadWetness(Wetness);
        if(Sun)
        {
            float pitch=Automatic?Mathf.Sin(clock*2*Mathf.PI)*48:
                Conditions==Weather.GoldenHour?12:Conditions==Weather.Night?-30:Conditions==Weather.Fog?24:48;
            Sun.transform.rotation=Quaternion.Slerp(Sun.transform.rotation,
                Quaternion.Euler(pitch,35+Mathf.Sin(weatherTime*.01f)*8,0),blend);
            float intensity=Conditions==Weather.Night?.12f:Conditions==Weather.Rain?.65f:1.2f;
            if(Automatic) intensity*=Mathf.Lerp(.3f,1,Mathf.SmoothStep(0,1,Mathf.Clamp01(pitch/30)));
            Sun.intensity=Mathf.Lerp(Sun.intensity,intensity,blend);
            Color sunColor=Conditions==Weather.GoldenHour?new Color(1,.65f,.35f):
                Conditions==Weather.Rain?new Color(.75f,.83f,1):new Color(1,.91f,.78f);
            Sun.color=Color.Lerp(Sun.color,sunColor,blend);
        }
        Color sky=Conditions==Weather.Night?new Color(.045f,.065f,.13f):
            Conditions==Weather.Rain?new Color(.40f,.47f,.56f):
            Conditions==Weather.GoldenHour?new Color(.8f,.57f,.37f):new Color(.55f,.65f,.78f);
        RenderSettings.ambientSkyColor=Color.Lerp(RenderSettings.ambientSkyColor,sky,blend);
        RenderSettings.ambientEquatorColor=Color.Lerp(RenderSettings.ambientEquatorColor,sky*.8f,blend);
        RenderSettings.ambientGroundColor=Color.Lerp(RenderSettings.ambientGroundColor,sky*.45f,blend);
        if(this.sky && this.sky.HasProperty("_Exposure"))
        {
            float exposure=Conditions==Weather.Night?.07f:Conditions==Weather.Rain?.65f:
                Conditions==Weather.Fog?.85f:Conditions==Weather.GoldenHour?1.05f:1.15f;
            this.sky.SetFloat("_Exposure",Mathf.Lerp(this.sky.GetFloat("_Exposure"),exposure,blend));
        }
    }
    void OnRenderImage(RenderTexture source,RenderTexture destination)
    {
        if(!effect || Quality==Preset.Low) { Graphics.Blit(source,destination); return; }
        Matrix4x4 vp=GL.GetGPUProjectionMatrix(cam.projectionMatrix,true)*cam.worldToCameraMatrix;
        effect.SetMatrix("_VP",vp); effect.SetMatrix("_InvVP",vp.inverse);
        effect.SetMatrix("_PrevVP",previous); previous=vp;
        effect.SetMatrix("_View",cam.worldToCameraMatrix);
        Vector3 sun=Sun?-Sun.transform.forward:Vector3.up;
        Vector3 screen=cam.WorldToViewportPoint(cam.transform.position+sun*500);
        effect.SetVector("_SunScreen",new Vector4(screen.x,screen.y,sun.y>0?screen.z:-1,0));
        effect.SetVector("_SunWorld",sun);
        Color fog=RenderSettings.fogColor;
        effect.SetVector("_Scatter",new Vector4(fog.r,fog.g,fog.b,Sun?Sun.intensity:0));
        effect.SetFloat("_Density",Conditions==Weather.Fog?.006f:Conditions==Weather.Rain?.003f:.0011f);
        effect.SetFloat("_Wetness",Wetness);
        effect.SetFloat("_Advanced",Quality>=Preset.High?1:0);
        effect.SetFloat("_Ultra",Quality==Preset.Ultra?1:0);
        var follow=CameraFollow.Instance;
        var player=GameManager.Instance?GameManager.Instance.Player:null;
        var body=player?player.GetComponent<Rigidbody>():null;
        effect.SetFloat("_Motion",body?Mathf.InverseLerp(8,25,body.linearVelocity.magnitude):0);
        effect.SetFloat("_Focus",follow && follow.Mode==CameraMode.Front?9:0);
        effect.SetFloat("_Exposure",Conditions==Weather.Night?1.35f:Conditions==Weather.GoldenHour?1.05f:1);
        effect.SetFloat("_Contrast",Conditions==Weather.Fog?.92f:1.05f);
        effect.SetFloat("_Saturation",Conditions==Weather.Rain?.83f:1.04f);
        effect.SetVector("_Balance",Conditions==Weather.GoldenHour?new Vector4(1.07f,1,.9f,0):
            Conditions==Weather.Rain?new Vector4(.94f,1,1.06f,0):Vector4.one);
        int w=Mathf.Max(1,source.width/4),h=Mathf.Max(1,source.height/4);
        blurA=RenderTexture.GetTemporary(w,h,0,source.format);
        blurB=RenderTexture.GetTemporary(w,h,0,source.format);
        try
        {
            Graphics.Blit(source,blurA,effect,0);
            Graphics.Blit(blurA,blurB,effect,1);
            Graphics.Blit(blurB,blurA,effect,2);
            effect.SetTexture("_BloomTex",blurA);
            Graphics.Blit(source,destination,effect,3);
        }
        finally { RenderTexture.ReleaseTemporary(blurA); RenderTexture.ReleaseTemporary(blurB); }
    }
    void OnDestroy()
    {
        if(effect) Destroy(effect);
        if(rain) Destroy(rain);
        Shader.SetGlobalFloat(WetId,0);
    }
}
