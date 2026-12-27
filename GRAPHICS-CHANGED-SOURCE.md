# Graphics upgrade source

Complete source files as exported from the project. Unity materials, textures, metadata and player settings are stored in their native asset formats.

## Assets/Editor/BuiltinShaderAssets.cs

~~~csharp
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Material references retain the Built-in shaders in Android players.
[InitializeOnLoad]
public class BuiltinShaderAssets : IPreprocessBuildWithReport
{
    static BuiltinShaderAssets() { EditorApplication.delayCall+=Ensure; }
    public int callbackOrder=>-100;
    public void OnPreprocessBuild(BuildReport report)=>Ensure();
    static void Ensure()
    {
        const string folder="Assets/Resources/BuiltinShaders";
        if(!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Resources","BuiltinShaders");
        foreach(var pair in new[]{("Standard","Standard"),("Sprites/Default","Sprite"),("Skybox/Procedural","Sky")})
        {
            var shader=Shader.Find(pair.Item1);
            if(!shader) throw new BuildFailedException("Missing Built-in shader "+pair.Item1);
            string path=folder+"/"+pair.Item2+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat) AssetDatabase.CreateAsset(new Material(shader),path);
            else if(mat.shader!=shader){mat.shader=shader;EditorUtility.SetDirty(mat);}
            if(pair.Item1=="Standard")
            {
                mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(mat && !mat.enableInstancing) { mat.enableInstancing=true; EditorUtility.SetDirty(mat); }
            }
        }
        const string rendering="Assets/Resources/Rendering";
        if(!AssetDatabase.IsValidFolder(rendering)) AssetDatabase.CreateFolder("Assets/Resources","Rendering");
        foreach(var name in new[]{"Cinematic","WetReflection"})
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(rendering+"/"+name+".shader");
            if(!shader) { Debug.LogWarning("Rendering shader not imported yet: "+name); continue; }
            string path=rendering+"/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat) AssetDatabase.CreateAsset(new Material(shader),path);
            else if(mat.shader!=shader) { mat.shader=shader; EditorUtility.SetDirty(mat); }
        }
        var standard=Shader.Find("Standard");
        if(standard)
        {
            foreach(var variant in new[]{"PbrVariant","EmissionVariant"})
            {
                string path=folder+"/"+variant+".mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat) { mat=new Material(standard); AssetDatabase.CreateAsset(mat,path); }
                mat.enableInstancing=true;
                if(variant=="PbrVariant")
                {
                    mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/PBR/asphalt_worn_normal.png"));
                    var packed=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/PBR/asphalt_worn_moc.png");
                    mat.SetTexture("_MetallicGlossMap",packed); mat.SetTexture("_OcclusionMap",packed);
                    mat.EnableKeyword("_NORMALMAP"); mat.EnableKeyword("_METALLICGLOSSMAP");
                }
                else { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor",Color.white); }
                EditorUtility.SetDirty(mat);
            }
        }
        AssetDatabase.SaveAssets();
    }
}
~~~

## Assets/Editor/GraphicsValidation.cs

~~~csharp
using UnityEditor;
using UnityEngine;

// Compile the project shaders in the current Editor graphics API.
public static class GraphicsValidation
{
    [MenuItem("RawalpindiDrive/Validate Graphics Shaders")]
    public static void Validate()
    {
        Check();
    }
    public static void Batch()
    {
        int errors=Check();
        if(Application.isBatchMode) EditorApplication.Exit(errors==0?0:1);
    }
    static int Check()
    {
        int errors=0;
        foreach(var name in new[]{"Cinematic","WetReflection","FogBeam"})
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Rendering/"+name+".shader");
            if(!shader) { Debug.LogError("Missing shader "+name); errors++; continue; }
            var mat=new Material(shader);
            for(int pass=0;pass<mat.passCount;pass++) ShaderUtil.CompilePass(mat,pass,true);
            foreach(var msg in ShaderUtil.GetShaderMessages(shader))
            {
                if(msg.severity.ToString()=="Error") { Debug.LogError(name+": "+msg.message); errors++; }
                else Debug.LogWarning(name+": "+msg.message);
            }
            if(!shader.isSupported) { Debug.LogError("Unsupported shader "+name); errors++; }
            Object.DestroyImmediate(mat);
        }
        Debug.Log("Graphics shader validation errors: "+errors);
        return errors;
    }
}
~~~

## Assets/Editor/PbrTextureImporter.cs

~~~csharp
using UnityEngine;
using UnityEditor;

// Import generated PBR data in linear space. Normal textures use Unity's normal packing.
public class PbrTextureImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/PBR/")) return;
        var importer=(TextureImporter)assetImporter;
        bool normal=assetPath.EndsWith("_normal.png");
        importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        importer.sRGBTexture=false;
        importer.mipmapEnabled=true;
        importer.wrapMode=TextureWrapMode.Repeat;
        importer.alphaSource=TextureImporterAlphaSource.FromInput;
        importer.textureCompression=TextureImporterCompression.CompressedHQ;
        importer.maxTextureSize=512;
    }
}
~~~

## Assets/Scripts/Bootstrap.cs

~~~csharp
using UnityEngine;
// Put ONLY this script on one empty GameObject in an empty scene (or use menu
// RawalpindiDrive > Setup Scene). Everything else is built at runtime in code.
public class Bootstrap : MonoBehaviour
{
    void Awake()
    {
        // Game hamesha horizontal (landscape) chalegi.
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
        // Sun + sky
        var sunGo = new GameObject("Sun"); var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.intensity = 1.25f;
        sun.color = new Color(1f, 0.82f, 0.62f); // warm late-afternoon Saddar light
        sun.shadowStrength = 0.72f;
        sunGo.transform.rotation = Quaternion.Euler(38f, -42f, 0);
        RenderSettings.sun=sun;
        var skyMaterial=Resources.Load<Material>("BuiltinShaders/Sky");
        var skyShader=skyMaterial?skyMaterial.shader:Shader.Find("Skybox/Procedural");
        if (skyShader && skyShader.isSupported)
        {
            var sky=new Material(skyShader);
            if(sky.HasProperty("_AtmosphereThickness")) sky.SetFloat("_AtmosphereThickness",1.1f);
            if(sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure",1.15f);
            RenderSettings.skybox=sky;
        }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f,0.62f,0.72f);
        RenderSettings.ambientEquatorColor = new Color(0.62f,0.55f,0.45f);
        RenderSettings.ambientGroundColor = new Color(0.35f,0.3f,0.24f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.82f,0.74f,0.62f); RenderSettings.fogDensity = 0.0016f;

        // Camera
        var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>(); cam.nearClipPlane = 0.15f; cam.farClipPlane = 900f; cam.backgroundColor = new Color(0.55f,0.75f,0.92f);
        cam.clearFlags = RenderSettings.skybox ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor; camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(0, 60, -120);
        var cinematic=camGo.AddComponent<CinematicRenderer>(); cinematic.Sun=sun;
        camGo.AddComponent<PlanarRoadReflection>().Settings=cinematic;
        // Systems
        gameObject.AddComponent<SoundManager>();
        var gm = gameObject.AddComponent<GameManager>();
        var cityGo = new GameObject("City"); var city = cityGo.AddComponent<CityGenerator>(); city.Generate();
        gm.Setup(city, cam);
        gameObject.AddComponent<RoadsideInstances>().Init(city,cam,cinematic);
        gameObject.AddComponent<StreetLightPool>().Init(cinematic);
        gameObject.AddComponent<HUD>();
        gameObject.AddComponent<VehicleSelectUI>();
    }
}
~~~

## Assets/Scripts/CinematicRenderer.cs

~~~csharp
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
~~~

## Assets/Scripts/GameManager.cs

~~~csharp
using UnityEngine;
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public GameObject Player; public PassengerSystem Passengers; public CityGenerator City; public NavigationSystem Navigation;
    CameraFollow camFollow; Vector3 spawnPos; Quaternion spawnRot;
    void Awake()
    {
        Instance = this;
        // Hamesha horizontal (landscape): portrait band, sirf left/right landscape.
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
        // Physics quality: fixed timestep + solver (also set in Project Settings, see guide)
        Time.fixedDeltaTime = 0.016f; Physics.defaultSolverIterations = 12; Physics.defaultSolverVelocityIterations = 4;
        Application.targetFrameRate = 60;
        // Full HD render target on capable phones; lower tiers in guide

        QualitySettings.antiAliasing = 2;
        QualitySettings.shadowDistance = 55f;
        QualitySettings.shadowCascades = 2;
#if UNITY_ANDROID && !UNITY_EDITOR
        Application.targetFrameRate = 30;
#endif
    }
    public void Setup(CityGenerator city, Camera cam)
    {
        City = city;
        Navigation = gameObject.AddComponent<NavigationSystem>(); Navigation.Init(city);
        Passengers = gameObject.AddComponent<PassengerSystem>(); Passengers.Init(city);
        camFollow = cam.gameObject.AddComponent<CameraFollow>();
        // Virtual road-edge barriers: player sirf road par chale ga.
        var barriers = gameObject.AddComponent<RoadBarrierSystem>(); barriers.Init(city);
        DistanceBoards.Build(city.transform, city, Navigation.Planner);
        var traffic = gameObject.AddComponent<TrafficAI>(); traffic.Init(city, 42);
        gameObject.AddComponent<TrafficInstanceRenderer>().Init(traffic,cam,cam.GetComponent<CinematicRenderer>());
    }
    // Mall Road Saddar segment (33.593,73.048)->(33.596,73.056) par saaf lane
    // spawn dhoondo. Purana fixed spawn road centre se 15.4m side par tha,
    // yani building ke andar phansa hua (Tayyab ki screenshot). Ab candidates
    // left lane (Pakistan left-hand traffic) mein check hote hain aur jis
    // jagah aas paas building/parked car/prop collider na ho wohi select hoti hai.
    void FindSpawn(out Vector3 pos, out Quaternion rot)
    {
        Vector3 anchor=GeoConvert.ToWorld(33.59784,73.05148,City.Network);
        pos=anchor+Vector3.up*1.1f; rot=Quaternion.identity;
        float best=float.MaxValue;
        foreach(var road in City.Network.roads)
        {
            if(road.points==null) continue;
            for(int i=1;i<road.points.Length;i++)
            {
                var a=GeoConvert.ToWorld(road.points[i-1].lat,road.points[i-1].lng,City.Network);
                var b=GeoConvert.ToWorld(road.points[i].lat,road.points[i].lng,City.Network);
                Vector3 d=b-a; float length=d.magnitude;
                if(length<15 || road.width<8) continue;
                Vector3 dir=d/length;
                if(road.oneway<0) dir=-dir;
                Vector3 side=new Vector3(dir.z,0,-dir.x);
                for(int k=1;k<=3;k++)
                {
                    Vector3 p=Vector3.Lerp(a,b,k/4f)-side*Mathf.Min(2.5f,road.width*.25f);
                    float score=(p-anchor).sqrMagnitude;
                    if(score>=best) continue;
                    bool blocked=false;
                    foreach(var c in Physics.OverlapSphere(p+Vector3.up*1.2f,1.8f,~(1<<RoadLayers.Barrier)))
                    {
                        if(c.name=="Ground" || c.name=="OSM road cell" || c.name.StartsWith("SpeedBreaker") || c.name.EndsWith(" Surface")) continue;
                        blocked=true; break;
                    }
                    if(blocked) continue;
                    best=score; pos=p+Vector3.up*1.1f; rot=Quaternion.LookRotation(dir);
                }
            }
        }
        if(best==float.MaxValue) Debug.LogWarning("No clear spawn found near Saddar.");
    }    public void StartDriving(VehicleProfile p)
    {
        if (Player) Destroy(Player);
        MobileControls.Reset();
        FindSpawn(out spawnPos, out spawnRot);
        Player = VehicleFactory.Build(p, spawnPos, spawnRot);
        Player.AddComponent<VehicleLighting>();
        camFollow.SetTarget(Player.transform);
        HUD.Instance?.ShowMessage(p.displayName + "  is ready. Tap GO ONLINE for a ride.");
        HUD.Instance?.RefreshStats();
    }
    // RESET CAR button + R key: gaari seedhi kar ke qareeb tareen road lane
    // centre par rakho, velocity zero, road ki direction mein munh. Active
    // ride cancel nahi hoti (PassengerSystem ko haath nahi lagta).
    public void ResetCar()
    {
        if (!Player) { HUD.Instance?.ShowMessage("Select a vehicle first."); return; }
        Vector3 pos = spawnPos; Quaternion rot = spawnRot;
        if (City && City.NearestRoad(Player.transform.position, out var centre, out var dir))
        {
            Vector3 right = new Vector3(dir.z, 0, -dir.x);
            // Direction wohi rakho jis taraf gaari ka munh tha (ulta reset na ho)
            if (Vector3.Dot(Player.transform.forward, dir) < 0) { dir = -dir; right = -right; }
            pos = centre - right * 2f + Vector3.up * 1.0f; // left lane centre
            rot = Quaternion.LookRotation(dir);
        }
        var rb = Player.GetComponent<Rigidbody>();
        if (rb) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        Player.transform.SetPositionAndRotation(pos, rot);
        if (rb) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; rb.WakeUp(); }
        MobileControls.Reset();
        camFollow?.SnapBehind();
        HUD.Instance?.ShowMessage("Vehicle reset on the nearest road.");
    }
    public void CycleCamera()
    {
        if (camFollow) HUD.Instance?.ShowMessage(camFollow.CycleMode());
    }
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R)) ResetCar(); // screen par RESET CAR button bhi hai
        if (Input.GetKeyDown(KeyCode.H)) SoundManager.Instance?.Horn();
        if (Input.GetKeyDown(KeyCode.C)) CycleCamera(); // Front/Chase/Hood/Cockpit
    }
}
~~~

## Assets/Scripts/GraphicsControls.cs

~~~csharp
using UnityEngine;
using UnityEngine.UI;

// Runtime graphics menu, built under the HUD's safe-area root.
public class GraphicsControls : MonoBehaviour
{
    CinematicRenderer rendererSettings;
    GameObject panel;
    Text qualityLabel, weatherLabel;
    static readonly Color ButtonColor=new Color(.12f,.23f,.32f,.96f);
    public static void Build(Transform root)
    {
        var go=new GameObject("Graphics controls",typeof(RectTransform));
        go.transform.SetParent(root,false);
        var rect=(RectTransform)go.transform;
        rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one;
        rect.offsetMin=rect.offsetMax=Vector2.zero;
        var controls=go.AddComponent<GraphicsControls>();
        controls.Init(root);
    }
    void Init(Transform root)
    {
        rendererSettings=Camera.main?Camera.main.GetComponent<CinematicRenderer>():null;
        var open=HUD.MakeButton(transform,"GRAPHICS",new Vector2(1,1),new Vector2(-155,-287),
            new Vector2(280,88),ButtonColor,32);
        open.onClick.AddListener(()=>panel.SetActive(!panel.activeSelf));
        panel=new GameObject("Graphics settings",typeof(RectTransform),typeof(Image));
        panel.transform.SetParent(root,false);
        var rect=(RectTransform)panel.transform;
        rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
        rect.sizeDelta=new Vector2(640,430);
        panel.GetComponent<Image>().color=new Color(.035f,.06f,.085f,.98f);
        var title=HUD.MakeText(rect,"GRAPHICS SETTINGS",38,new Vector2(.5f,.5f),new Vector2(0,158),Color.white);
        title.alignment=TextAnchor.MiddleCenter;
        var quality=HUD.MakeButton(rect,"",new Vector2(.5f,.5f),new Vector2(0,55),new Vector2(500,80),ButtonColor,32);
        qualityLabel=quality.GetComponentInChildren<Text>();
        quality.onClick.AddListener(()=>{
            if(!rendererSettings) return;
            rendererSettings.SetQuality((CinematicRenderer.Preset)(((int)rendererSettings.Quality+1)%4));
            Refresh();
        });
        var weather=HUD.MakeButton(rect,"",new Vector2(.5f,.5f),new Vector2(0,-40),new Vector2(500,80),ButtonColor,32);
        weatherLabel=weather.GetComponentInChildren<Text>();
        weather.onClick.AddListener(()=>{
            if(!rendererSettings) return;
            if(rendererSettings.Automatic)
            {
                rendererSettings.SetAutomatic(false);
                rendererSettings.SetWeather(CinematicRenderer.Weather.Day);
            }
            else if(rendererSettings.Conditions==CinematicRenderer.Weather.Fog)
                rendererSettings.SetAutomatic(true);
            else rendererSettings.SetWeather((CinematicRenderer.Weather)((int)rendererSettings.Conditions+1));
            Refresh();
        });
        HUD.MakeButton(rect,"CLOSE",new Vector2(.5f,.5f),new Vector2(0,-143),
            new Vector2(240,70),ButtonColor,30).onClick.AddListener(()=>panel.SetActive(false));
        Refresh(); panel.SetActive(false);
    }
    void Refresh()
    {
        qualityLabel.text="Quality: "+(rendererSettings?rendererSettings.Quality.ToString():"Unavailable");
        weatherLabel.text="Weather: "+(rendererSettings?(rendererSettings.Automatic?"Auto":rendererSettings.Conditions.ToString()):"Unavailable");
    }
}
~~~

## Assets/Scripts/HUD.cs

~~~csharp
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
// All UI built in code: HUD, steering wheel / buttons / tilt controls,
// camera button, control-scheme setting, ride offer panel. Landscape layout.
public class HUD : MonoBehaviour
{
    public static HUD Instance;
    Text stats, speedText, message, compass; GameObject offerPanel; Text offerText;
    GameObject steerBtnL, steerBtnR, wheelObj; Text controlLabel;
    float msgTimer; CanvasGroup areaBanner; Text areaText; float areaTimer;
    public static Canvas MakeCanvas()
    {
        if (!FindAnyObjectByType<EventSystem>()) { var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>(); }
        var go = new GameObject("Canvas"); var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = go.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f; // 16:9, 16:10 aur mobile sab par fit
        go.AddComponent<GraphicRaycaster>(); return c;
    }
    public static Text MakeText(Transform parent, string text, int size, Vector2 anchor, Vector2 pos, Color col)
    {
        var go = new GameObject("Text"); go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>(); t.text = text; t.fontSize = size; t.color = col;
        var font = MatHelper.BuiltinFont(); if (font) t.font = font;
        t.raycastTarget = false;
        var shadow = go.AddComponent<Shadow>(); shadow.effectColor = new Color(0,0,0,0.85f); shadow.effectDistance = new Vector2(2,-2);
        var rt = go.GetComponent<RectTransform>(); rt.anchorMin = anchor; rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(900, 120);
        return t;
    }
    public static Button MakeButton(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color col, int fontSize = 40)
    {
        var go = new GameObject("Btn_" + label); go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>(); img.sprite = UIStyle.Button(); img.color = col;
        var b = go.AddComponent<Button>();
        var rt = go.GetComponent<RectTransform>(); rt.anchorMin = anchor; rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
        var t = MakeText(go.transform, label, fontSize, new Vector2(0.5f,0.5f), Vector2.zero, Color.white);
        t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false; t.GetComponent<RectTransform>().sizeDelta = size;
        return b;
    }
    void Awake()
    {
        Instance = this; var canvas = MakeCanvas(); var root = UIStyle.SafeRoot(canvas);
        stats = MakeText(root, "", 40, new Vector2(0,1), new Vector2(450,-52), Color.white); stats.GetComponent<RectTransform>().sizeDelta = new Vector2(880,70);
        compass = MakeText(root, "", 30, new Vector2(0.5f,1), new Vector2(0,-75), Color.yellow); compass.alignment = TextAnchor.MiddleCenter; compass.rectTransform.sizeDelta=new Vector2(900,150);
        speedText = MakeText(root, "0 km/h", 56, new Vector2(1,0), new Vector2(-330,430), Color.white); speedText.alignment = TextAnchor.MiddleCenter; speedText.GetComponent<RectTransform>().sizeDelta = new Vector2(300,130);
        message = MakeText(root, "", 40, new Vector2(0.5f,1), new Vector2(0,-255), Color.white); message.alignment = TextAnchor.MiddleCenter;
        // Mobile controls: hold buttons
        steerBtnL = HoldButton(root, "<", new Vector2(0,0), new Vector2(130,150), v => MobileControls.Steer = v ? -1 : 0);
        steerBtnR = HoldButton(root, ">", new Vector2(0,0), new Vector2(340,150), v => MobileControls.Steer = v ? 1 : 0);
        // On-screen steering wheel (default scheme), drag kar ke ghumao
        wheelObj = SteeringWheelUI.Build(root).gameObject;
        HoldButton(root, "GAS", new Vector2(1,0), new Vector2(-125,300), v => MobileControls.Throttle = v ? 1 : 0);
        HoldButton(root, "BRAKE", new Vector2(1,0), new Vector2(-125,125), v => MobileControls.Brake = v);
        HoldButton(root, "HAND\nBRAKE", new Vector2(1,0), new Vector2(-330,125), v => MobileControls.Handbrake = v);
        var onlineBtn = MakeButton(root, "GO ONLINE", new Vector2(0,1), new Vector2(205,-145), new Vector2(340,100), new Color(0.05f,0.55f,0.2f,0.9f));
        onlineBtn.onClick.AddListener(() => { var p = GameManager.Instance.Passengers; p.ToggleOnline(); onlineBtn.GetComponentInChildren<Text>().text = p.IsOnline ? "GO OFFLINE" : "GO ONLINE"; });
        var horn = MakeButton(root, "HORN", new Vector2(0,1), new Vector2(115,-270), new Vector2(170,95), new Color(0.2f,0.2f,0.25f,0.8f));
        horn.onClick.AddListener(() => SoundManager.Instance?.Horn());
        // Camera mode button (Front / Chase / Hood / Cockpit) - C key bhi hai
        // RESET CAR: gaari phans jaye to ek tap par road par seedhi (R key bhi hai)
        var resetBtn = MakeButton(root, "RESET CAR", new Vector2(0,1), new Vector2(330,-270), new Vector2(240,95), new Color(0.75f,0.35f,0.08f,0.92f), 36);
        resetBtn.onClick.AddListener(() => GameManager.Instance?.ResetCar());
        var camBtn = MakeButton(root, "CAM", new Vector2(1,1), new Vector2(-125,-82), new Vector2(200,88), new Color(0.15f,0.3f,0.55f,0.85f));
        camBtn.onClick.AddListener(() => GameManager.Instance.CycleCamera());
        // Steering scheme setting: STEERING WHEEL / BUTTONS / TILT (saved)
        var ctrlBtn = MakeButton(root, "", new Vector2(1,1), new Vector2(-155,-185), new Vector2(280,88), new Color(0.25f,0.25f,0.3f,0.85f));
        controlLabel = ctrlBtn.GetComponentInChildren<Text>(); controlLabel.fontSize = 32;
        ctrlBtn.onClick.AddListener(() =>
        {
            var next = (ControlScheme)(((int)MobileControls.Scheme + 1) % 3);
            MobileControls.SetScheme(next);
            ApplyControlScheme();
            ShowMessage("Steering: " + MobileControls.SchemeName);
        });
        ApplyControlScheme();
        // Offer panel
        offerPanel = new GameObject("OfferPanel"); offerPanel.transform.SetParent(root, false);
        var img = offerPanel.AddComponent<Image>(); img.color = new Color(0,0,0,0.75f);
        var rt = offerPanel.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = new Vector2(0.5f,0.5f); rt.sizeDelta = new Vector2(900,420);
        offerText = MakeText(offerPanel.transform, "", 44, new Vector2(0.5f,0.5f), new Vector2(0,90), Color.white); offerText.alignment = TextAnchor.MiddleCenter;
        MakeButton(offerPanel.transform, "ACCEPT", new Vector2(0.5f,0.5f), new Vector2(-280,-110), new Vector2(240,110), new Color(0.1f,0.6f,0.2f))
            .onClick.AddListener(() => GameManager.Instance.Passengers.Accept());
        MakeButton(offerPanel.transform, "COUNTER +20%", new Vector2(0.5f,0.5f), new Vector2(0,-110), new Vector2(280,110), new Color(0.8f,0.55f,0.1f))
            .onClick.AddListener(() => GameManager.Instance.Passengers.Counter());
        MakeButton(offerPanel.transform, "DECLINE", new Vector2(0.5f,0.5f), new Vector2(290,-110), new Vector2(240,110), new Color(0.65f,0.15f,0.15f))
            .onClick.AddListener(() => GameManager.Instance.Passengers.Decline());
        offerPanel.SetActive(false); RefreshStats();
        var banner=new GameObject("Area announcement",typeof(RectTransform),typeof(CanvasGroup));
        banner.transform.SetParent(root,false);
        var br=(RectTransform)banner.transform;
        br.anchorMin=br.anchorMax=new Vector2(.5f,.5f); br.sizeDelta=new Vector2(800,120);
        areaBanner=banner.GetComponent<CanvasGroup>(); areaBanner.blocksRaycasts=false; areaBanner.alpha=0;
        areaText=MakeText(banner.transform,"",64,new Vector2(.5f,.5f),Vector2.zero,Color.white);
        areaText.alignment=TextAnchor.MiddleCenter;
        NavigationHUD.Build(root);
        GraphicsControls.Build(root);
    }
    GameObject HoldButton(Transform root, string label, Vector2 anchor, Vector2 pos, System.Action<bool> set)
    {
        var b = MakeButton(root, label, anchor, pos, new Vector2(185,145), new Color(0,0,0,0.45f), 36);
        var release = b.gameObject.AddComponent<HoldRelease>(); release.release = () => set(false);
        var trig = b.gameObject.AddComponent<EventTrigger>();
        var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown }; down.callback.AddListener(_ => set(true));
        var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp }; up.callback.AddListener(_ => set(false));
        trig.triggers.Add(down); trig.triggers.Add(up);
        return b.gameObject;
    }
    // Scheme ke hisab se wheel ya buttons dikhao; tilt par dono chhupao.
    public void ApplyControlScheme()
    {
        var scheme = MobileControls.Scheme;
        if (wheelObj) wheelObj.SetActive(scheme == ControlScheme.SteeringWheel);
        bool buttons = scheme == ControlScheme.Buttons;
        if (steerBtnL) steerBtnL.SetActive(buttons);
        if (steerBtnR) steerBtnR.SetActive(buttons);
        if (controlLabel) controlLabel.text = MobileControls.SchemeName;
    }
    public void RefreshStats() { if (stats) stats.text = "Rs " + SaveSystem.Cash.ToString("N0") + "   XP " + SaveSystem.XP + "   Rating " + SaveSystem.Rating.ToString("0.0"); }
    public void ShowArea(string name)
    {
        if(!areaBanner || !areaText) return;
        areaText.text=name.ToUpperInvariant();
        areaTimer=3f; areaBanner.alpha=1;
    }
    public void ShowMessage(string m) { if (!message) return; message.text = m; msgTimer = 5f; }
    public void ShowOffer(string from, string to, int fare) { offerPanel.SetActive(true); offerText.text = "New Ride!\n" + from + "  ->  " + to + "\nFare: Rs " + fare; }
    public void HideOffer() => offerPanel.SetActive(false);
    void Update()
    {
        if(areaTimer>0)
        {
            areaTimer-=Time.deltaTime;
            if(areaBanner) areaBanner.alpha=Mathf.Clamp01(areaTimer*2);
        }
        if (msgTimer > 0) { msgTimer -= Time.deltaTime; if (msgTimer <= 0) message.text = ""; }
        var gm = GameManager.Instance; if (!gm || !gm.Player) return;
        float kmh = 0; int gear = 1;
        var vc = gm.Player.GetComponent<VehicleController>(); var bc = gm.Player.GetComponent<BikeController>();
        if (vc) { kmh = vc.SpeedKmh; gear = vc.Gear; } if (bc) { kmh = bc.SpeedKmh; gear = bc.Gear; }
        speedText.text = Mathf.RoundToInt(kmh) + " km/h\nGear " + gear;
        var nav=gm.Navigation;
        string area=nav!=null?nav.Area:"Rawalpindi";
        if(gm.Passengers && gm.Passengers.HasTarget && nav!=null)
        {
            string phase=gm.Passengers.Current==PassengerSystem.State.ToPickup?"PICKUP":"DROP-OFF";
            string place=gm.Passengers.Current==PassengerSystem.State.ToPickup?gm.Passengers.FromArea:gm.Passengers.ToArea;
            string dist=nav.Remaining>=1000f?(nav.Remaining/1000f).ToString("0.0")+" km":Mathf.RoundToInt(nav.Remaining)+" m";
            compass.text=phase+"  |  "+(nav.RouteAvailable?dist:"Routing")+"\n"+place+"\n"+nav.Instruction;
        }
        else compass.text=area+(nav!=null && nav.CurrentRoad!=""?"  |  "+nav.CurrentRoad:"  |  Rawalpindi");
    }
}

public class HoldRelease : MonoBehaviour
{
    public System.Action release;
    void OnDisable() { release?.Invoke(); }
}
~~~

## Assets/Scripts/OsmCityBuilder.cs

~~~csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// OSM road geometry, batched by 200 m cells. Buildings are procedural scenery.
public static class OsmCityBuilder
{
    public static readonly List<Vector3> LampPositions=new List<Vector3>();
    public static Material ShopSignMaterial(Color color)
    {
        var material=MatHelper.Mat(color,.1f,.45f);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor",color*.12f);
        return material;
    }
    struct Segment
    {
        public Vector3 a,b;
        public float width; public string name;
    }
    class Batch
    {
        public readonly List<Vector3> vertices = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int> indices = new List<int>();
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector2 tile)
        {
            int k=vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            uv.Add(Vector2.zero); uv.Add(new Vector2(tile.x,0)); uv.Add(tile); uv.Add(new Vector2(0,tile.y));
            indices.Add(k); indices.Add(k+1); indices.Add(k+2);
            indices.Add(k); indices.Add(k+2); indices.Add(k+3);
        }
        public void Box(Vector3 p,Vector3 size)
        {
            Vector3 x=Vector3.right*size.x/2, y=Vector3.up*size.y, z=Vector3.forward*size.z/2;
            Vector3 a=p-x-z,b=p+x-z,c=p+x+z,d=p-x+z;
            Quad(a,a+y,b+y,b,new Vector2(size.x/7,size.y/8));
            Quad(b,b+y,c+y,c,new Vector2(size.z/7,size.y/8));
            Quad(c,c+y,d+y,d,new Vector2(size.x/7,size.y/8));
            Quad(d,d+y,a+y,a,new Vector2(size.z/7,size.y/8));
            Quad(a+y,d+y,c+y,b+y,Vector2.one);
        }
        // Box aligned to a road direction: size.x across, size.y up, size.z along.
        public void OrientedBox(Vector3 p,Vector3 dir,Vector3 size)
        {
            Vector3 side=new Vector3(dir.z,0,-dir.x);
            Vector3 x=side*size.x/2, y=Vector3.up*size.y, z=dir*size.z/2;
            Vector3 a=p-x-z,b=p+x-z,c=p+x+z,d=p-x+z;
            Quad(a,a+y,b+y,b,new Vector2(size.z/7,size.y/8));
            Quad(b,b+y,c+y,c,new Vector2(size.x/7,size.y/8));
            Quad(c,c+y,d+y,d,new Vector2(size.z/7,size.y/8));
            Quad(d,d+y,a+y,a,new Vector2(size.x/7,size.y/8));
            Quad(a+y,d+y,c+y,b+y,Vector2.one);
        }
        // Vertical quad facing -sideSign*side (toward the road), for shopfronts.
        public void FrontQuad(Vector3 centre,Vector3 dir,float width,float height,bool flip)
        {
            Vector3 half=dir*width/2, up=Vector3.up*height;
            if(flip) Quad(centre+half,centre+half+up,centre-half+up,centre-half,
                new Vector2(width/4,height/3));
            else Quad(centre-half,centre-half+up,centre+half+up,centre+half,
                new Vector2(width/4,height/3));
        }
        public void Canopy(Vector3 centre,float radius)
        {
            float[] heights={-1f,-.25f,.55f,1f};
            float[] radii={.25f,1f,.8f,.06f};
            for(int ring=0;ring<3;ring++) for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4,b=(i+1)*Mathf.PI/4;
                Vector3 Point(float angle,int r) => centre+new Vector3(Mathf.Cos(angle)*radii[r]*radius,
                    heights[r]*radius,Mathf.Sin(angle)*radii[r]*radius);
                Quad(Point(a,ring),Point(a,ring+1),Point(b,ring+1),Point(b,ring),Vector2.one);
            }
        }
        public void Footprint(List<Vector3> p,float height)
        {
            if(p.Count<3) return;
            float area=0;
            for(int i=0;i<p.Count;i++)
            {
                Vector3 a=p[i],b=p[(i+1)%p.Count];
                area+=a.x*b.z-b.x*a.z;
            }
            if(area>0) p.Reverse();
            Vector3 up=Vector3.up*height;
            for(int i=0;i<p.Count;i++)
            {
                Vector3 a=p[i],b=p[(i+1)%p.Count];
                Quad(a,b,b+up,a+up,new Vector2(Vector3.Distance(a,b)/7,height/8));
            }
            var remaining=new List<int>();
            for(int i=0;i<p.Count;i++) remaining.Add(i);
            int guard=p.Count*p.Count;
            while(remaining.Count>2 && guard-->0)
            {
                bool cut=false;
                for(int j=0;j<remaining.Count;j++)
                {
                    int ia=remaining[(j+remaining.Count-1)%remaining.Count],ib=remaining[j],ic=remaining[(j+1)%remaining.Count];
                    Vector3 a=p[ia],b=p[ib],c=p[ic];
                    if(Cross(a,b,c)>=-.001f) continue;
                    bool inside=false;
                    foreach(int k in remaining)
                        if(k!=ia && k!=ib && k!=ic && Cross(a,b,p[k])<=0 && Cross(b,c,p[k])<=0 && Cross(c,a,p[k])<=0)
                        {inside=true;break;}
                    if(inside) continue;
                    int n=vertices.Count;
                    vertices.Add(a+up);vertices.Add(b+up);vertices.Add(c+up);
                    uv.Add(new Vector2(a.x/7,a.z/7));uv.Add(new Vector2(b.x/7,b.z/7));uv.Add(new Vector2(c.x/7,c.z/7));
                    indices.Add(n);indices.Add(n+1);indices.Add(n+2);
                    remaining.RemoveAt(j);cut=true;break;
                }
                if(!cut) break;
            }
        }
        static float Cross(Vector3 a,Vector3 b,Vector3 c) =>
            (b.x-a.x)*(c.z-a.z)-(b.z-a.z)*(c.x-a.x);
        public void Finish(Transform root,Material mat,string name,bool collider)
        {
            if(vertices.Count==0) return;
            var mesh=new Mesh { name=name,indexFormat=IndexFormat.UInt32 };
            mesh.SetVertices(vertices); mesh.SetUVs(0,uv); mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go=new GameObject(name); go.transform.SetParent(root,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=mat;
            if(collider) go.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
    }
    static Vector2Int Cell(Vector3 p,float size) =>
        new Vector2Int(Mathf.FloorToInt(p.x/size),Mathf.FloorToInt(p.z/size));
    static Batch Get(Dictionary<Vector2Int,Batch> batches,Vector3 p)
    {
        var key=Cell(p,200);
        if(!batches.TryGetValue(key,out var b)) batches[key]=b=new Batch();
        return b;
    }
    static float Distance(Vector3 p,Vector3 a,Vector3 b)
    {
        Vector3 d=b-a;
        return Vector3.Distance(p,a+d*Mathf.Clamp01(Vector3.Dot(p-a,d)/Mathf.Max(.001f,d.sqrMagnitude)));
    }
    static void StreetSign(Transform root,Vector3 p,Vector3 dir,string name)
    {
        var pole=MatHelper.Detail(root,"Sign pole",p+Vector3.up*1.25f,new Vector3(.12f,2.5f,.12f),new Color(.32f,.35f,.36f));
        var board=MatHelper.Detail(root,"Street sign",p+Vector3.up*2.5f,new Vector3(5f,1.05f,.14f),new Color(.06f,.28f,.31f));
        board.transform.rotation=Quaternion.LookRotation(dir);
        // Dono taraf se parha jaye: oncoming aur opposite traffic dono ke liye.
        foreach(float face in new[]{-1f,1f})
        {
            var go=new GameObject("Street name"); go.transform.SetParent(root,false);
            go.transform.position=p+Vector3.up*2.5f+dir*face*.09f;
            go.transform.rotation=Quaternion.LookRotation(dir*face);
            var text=go.AddComponent<TextMesh>(); text.text=name; text.fontSize=48; text.characterSize=.065f;
            text.anchor=TextAnchor.MiddleCenter; text.alignment=TextAlignment.Center; text.color=Color.white;
            var font=MatHelper.BuiltinFont();
            if(font){text.font=font;WorldSign.Attach(go,font);}
        }
    }
    public static void Build(Transform root,RoadNetwork network)
    {
        LampPositions.Clear();
        var segments=new List<Segment>();
        var grid=new Dictionary<Vector2Int,List<int>>();
        var roads=new Dictionary<Vector2Int,Batch>();
        var paint=new Dictionary<Vector2Int,Batch>();
        var walls=new Dictionary<Vector2Int,Batch>();
        var roofs=new Dictionary<Vector2Int,Batch>();
        var walks=new Dictionary<Vector2Int,Batch>();
        var mapped=new Dictionary<Vector2Int,Batch>();
        var trunks=new Dictionary<Vector2Int,Batch>();
        var leaves=new Dictionary<Vector2Int,Batch>();
        var metal=new Dictionary<Vector2Int,Batch>();
        var lamps=new Dictionary<Vector2Int,Batch>();
        var windowFrames=new Dictionary<Vector2Int,Batch>();
        var windowGlass=new Dictionary<Vector2Int,Batch>();
        var wallsCream=new Dictionary<Vector2Int,Batch>();
        var wallsBrick=new Dictionary<Vector2Int,Batch>();
        var shutters=new Dictionary<Vector2Int,Batch>();
        var signRed=new Dictionary<Vector2Int,Batch>();
        var signBlue=new Dictionary<Vector2Int,Batch>();
        var signGreen=new Dictionary<Vector2Int,Batch>();
        var breakerYellow=new Dictionary<Vector2Int,Batch>();
        var breakerBlack=new Dictionary<Vector2Int,Batch>();
        var potholes=new Dictionary<Vector2Int,Batch>();
        const float gridSize=50;
        foreach(var road in network.roads)
        {
            if(road.points==null || road.points.Length<2) continue;
            var pts=new Vector3[road.points.Length];
            for(int i=0;i<pts.Length;i++) pts[i]=GeoConvert.ToWorld(road.points[i].lat,road.points[i].lng,network);
            for(int i=1;i<pts.Length;i++)
            {
                Vector3 a=pts[i-1],b=pts[i],delta=b-a;
                if(delta.sqrMagnitude<.01f) continue;
                int index=segments.Count;
                segments.Add(new Segment{a=a,b=b,width=road.width,name=road.name});
                var min=Cell(Vector3.Min(a,b)-Vector3.one*35,gridSize);
                var max=Cell(Vector3.Max(a,b)+Vector3.one*35,gridSize);
                for(int x=min.x;x<=max.x;x++) for(int z=min.y;z<=max.y;z++)
                {
                    var key=new Vector2Int(x,z);
                    if(!grid.TryGetValue(key,out var list)) grid[key]=list=new List<int>();
                    list.Add(index);
                }
                Vector3 dir=delta.normalized, side=new Vector3(dir.z,0,-dir.x);
                Vector3 prev=i>1?(a-pts[i-2]).normalized:dir;
                Vector3 next=i+1<pts.Length?(pts[i+1]-b).normalized:dir;
                Vector3 sa=(side+new Vector3(prev.z,0,-prev.x)).normalized;
                Vector3 sb=(side+new Vector3(next.z,0,-next.x)).normalized;
                if(sa.sqrMagnitude<.01f) sa=side;
                if(sb.sqrMagnitude<.01f) sb=side;
                float half=road.width*.5f;
                sa*=half/Mathf.Max(.6f,Vector3.Dot(sa,side));
                sb*=half/Mathf.Max(.6f,Vector3.Dot(sb,side));
                float height=.13f+road.width*.001f;
                Vector3 up=Vector3.up*height;
                var batch=Get(roads,(a+b)*.5f);
                // Winding faces upward, UVs follow the road.
                batch.Quad(a-sa+up,b-sb+up,b+sb+up,a+sa+up,
                    new Vector2(delta.magnitude/7,road.width/7));
                float len=delta.magnitude;
                if(road.width>=11)
                    for(float t=5;t<len-4;t+=12)
                    {
                        Vector3 c=a+dir*t+Vector3.up*(height+.025f);
                        Get(paint,c).Quad(c-dir*1.5f-side*.10f,c+dir*1.5f-side*.10f,
                            c+dir*1.5f+side*.10f,c-dir*1.5f+side*.10f,Vector2.one);
                    }
            }
        }
        bool Clear(Vector3 p,float radius,int ignore=-1)
        {
            if(!grid.TryGetValue(Cell(p,gridSize),out var list)) return true;
            foreach(int i in list)
                if(i!=ignore && Distance(p,segments[i].a,segments[i].b)<segments[i].width*.5f+radius) return false;
            return true;
        }
        var rng=new System.Random(524);
        int signCount=0;
        var signCells=new HashSet<Vector2Int>();
        var occupied=new Dictionary<Vector2Int,List<Vector3>>();
        if(network.buildings!=null)
            foreach(var building in network.buildings)
            {
                if(building.points==null || building.points.Length<3) continue;
                var points=new List<Vector3>(); Vector3 centre=Vector3.zero;
                foreach(var ll in building.points)
                {
                    Vector3 p=GeoConvert.ToWorld(ll.lat,ll.lng,network);
                    points.Add(p); centre+=p;
                }
                centre/=points.Count;
                Get(mapped,centre).Footprint(points,building.height);
                var cell=Cell(centre,20);
                if(!occupied.TryGetValue(cell,out var list)) occupied[cell]=list=new List<Vector3>();
                list.Add(centre);
            }
        Vector3 anchor=network.areas!=null && network.areas.Length>0
            ? GeoConvert.ToWorld(network.areas[0].lat,network.areas[0].lng,network)
            : Vector3.zero;
        string[] shopNames={"Chai Dhaba","Mobile Zone","Kiryana Store","Burger Point",
            "Garments House","City Pharmacy","Fresh Bakery","Auto Workshop",
            "Tea Stall","Electronics City","Pindi Chai Dhaba","Raja Mobile Plaza"};
        int shopSignCount=0, breakerCount=0, potholeCount=0;
        for(int i=0;i<segments.Count;i++)
        {
            var s=segments[i]; Vector3 dir=(s.b-s.a).normalized, side=new Vector3(dir.z,0,-dir.x);
            float len=Vector3.Distance(s.a,s.b);
            Vector3 middle=(s.a+s.b)*.5f;
            if(s.width>=8 && len>25 && middle.sqrMagnitude<2200f*2200f && signCount<240)
            {
                Vector3 p=middle+side*(s.width*.5f+2.3f);
                var cell=Cell(p,140);
                if(Clear(p,2,i) && signCells.Add(cell))
                {
                    string roadName=s.name;
                    if(roadName!="Unnamed road")
                    {
                        StreetSign(root,p,dir,roadName);
                        signCount++;
                    }
                }
            }
            if(s.width>=11 && len>28 && middle.sqrMagnitude<1400f*1400f)
            {
                Vector3 p=middle-side*(s.width*.5f+2.4f);
                if(Clear(p,1,i))
                {
                    if(rng.NextDouble()<.45)
                    {
                        Get(trunks,p).Box(p,new Vector3(.3f,3.5f,.3f));
                        Get(leaves,p).Canopy(p+Vector3.up*4.2f,1.6f);
                    }
                    else
                    {
                        Get(metal,p).Box(p,new Vector3(.15f,6.2f,.15f));
                        Get(metal,p).Box(p+Vector3.up*6.1f,new Vector3(.9f,.18f,.5f));
                        Get(lamps,p).Box(p+Vector3.up*6.075f,new Vector3(.72f,.025f,.38f));
                        LampPositions.Add(p+Vector3.up*5.95f);
                    }
                }
            }
            if(len>6)
                foreach(float sign in new[]{-1f,1f})
                {
                    Vector3 c=(s.a+s.b)*.5f+side*sign*(s.width*.5f+1);
                    if(!Clear(c,1,i)) continue;
                    Vector3 a=s.a+side*sign*(s.width*.5f+.2f)+Vector3.up*.25f;
                    Vector3 b=s.b+side*sign*(s.width*.5f+.2f)+Vector3.up*.25f;
                    Vector3 off=side*sign*1.6f;
                    if(sign>0) Get(walks,c).Quad(a,b,b+off,a+off,new Vector2(len/5,1));
                    else Get(walks,c).Quad(a+off,b+off,b,a,new Vector2(len/5,1));
                }
            // Speed breakers: minor roads par junction se pehle, realistic
            // low profile (0.12 m) yellow/black stripes + ramp colliders.
            // Main roads (Murree Road waghera, width>=15) par breaker nahi hota.
            if(s.width<=11 && len>48 && breakerCount<300 &&
               Vector3.Distance(middle,anchor)<2400f && rng.NextDouble()<.5)
            {
                Vector3 bp=s.a+dir*(len-22f);
                float bw=Mathf.Max(3f,s.width-1.2f);
                for(int stripe=0;stripe<7;stripe++)
                {
                    float off=-bw/2f+(stripe+.5f)*(bw/7f);
                    var batch=stripe%2==0?Get(breakerYellow,bp):Get(breakerBlack,bp);
                    batch.OrientedBox(bp+side*off+Vector3.up*.13f,dir,
                        new Vector3(bw/7f,.12f,1.1f));
                }
                foreach(float rampSign in new[]{-1f,1f})
                {
                    var ramp=new GameObject("SpeedBreakerRamp");
                    ramp.transform.SetParent(root,false);
                    ramp.transform.position=bp+dir*rampSign*.28f+Vector3.up*.16f;
                    ramp.transform.rotation=Quaternion.LookRotation(dir)*Quaternion.Euler(rampSign*13f,0,0);
                    ramp.AddComponent<BoxCollider>().size=new Vector3(bw,.05f,.62f);
                }
                breakerCount++;
            }
            // Potholes: visual dark patches (physics bump jaan boojh kar nahi,
            // wheel phansne ka risk hota hai).
            if(len>30 && potholeCount<500 && rng.NextDouble()<.35)
            {
                Vector3 hp=s.a+dir*(float)(rng.NextDouble()*len)
                    +side*(float)(rng.NextDouble()-.5)*s.width*.6f+Vector3.up*.16f;
                Get(potholes,hp).Quad(hp-dir*.8f-side*.6f,hp+dir*.8f-side*.6f,
                    hp+dir*.8f+side*.6f,hp-dir*.8f+side*.6f,Vector2.one);
                potholeCount++;
            }
            // Continuous building frontage dono taraf, road ki direction mein
            // aligned, footpath ke peeche. Saddar ke qareeb dense (har 16.5 m),
            // door sparse. Shopfront: shutter, coloured sign board, awning,
            // AC unit, rooftop water tank. Sab batched meshes, detail par
            // collider nahi (building body par hai).
            float anchorDist=Vector3.Distance(middle,anchor);
            bool dense=anchorDist<1900f;
            if(s.width<(dense?8:11)) continue;
            float step=dense?16.5f:34f;
            for(float t=step*.5f;t<len-4;t+=step)
                foreach(float sign in new[]{-1f,1f})
                {
                    if(rng.NextDouble()<(dense?.06:.25)) continue;
                    float depth=10f+(float)rng.NextDouble()*3f;
                    float along=step-1.2f;
                    Vector3 p=s.a+dir*t+side*sign*(s.width*.5f+2f+depth*.5f);
                    if(!Clear(p,depth*.55f,i)) continue;
                    var cell=Cell(p,20); bool overlap=false;
                    for(int x=-1;x<=1;x++) for(int z=-1;z<=1;z++)
                        if(occupied.TryGetValue(cell+new Vector2Int(x,z),out var list))
                            foreach(var q in list) if(Vector3.Distance(p,q)<13) overlap=true;
                    if(overlap) continue;
                    if(!occupied.TryGetValue(cell,out var placed)) occupied[cell]=placed=new List<Vector3>();
                    placed.Add(p);
                    float h=(anchorDist<800f?9f:dense?7f:6f)
                        +(float)rng.NextDouble()*(anchorDist<800f?15f:dense?12f:10f)
                        +(s.width>=15?4f:0f);
                    double tone=rng.NextDouble();
                    var wallBatch=tone<.45?Get(walls,p):tone<.75?Get(wallsCream,p):Get(wallsBrick,p);
                    wallBatch.OrientedBox(p,dir,new Vector3(depth,h,along));
                    Get(roofs,p).OrientedBox(p+Vector3.up*h,dir,
                        new Vector3(depth+.3f,.45f,along+.3f));
                    if(s.width>=11)
                    {
                        Vector3 front=p-side*sign*(depth*.5f+.06f);
                        bool flip=sign>0;
                        Get(shutters,front).FrontQuad(front,dir,along*.8f,3.2f,flip);
                        var signBatch=rng.Next(3)==0?Get(signRed,front)
                            :rng.Next(2)==0?Get(signBlue,front):Get(signGreen,front);
                        signBatch.FrontQuad(front+Vector3.up*3.4f,dir,along*.85f,1.1f,flip);
                        if(dense)
                        {
                            // Thin, collider-free facade details face the street.
                            Vector3 outward=-side*sign;
                            int columns=Mathf.Max(1,Mathf.FloorToInt(along/3));
                            for(float floor=5.2f;floor+1.5f<h-.6f;floor+=3)
                                for(int col=0;col<columns;col++)
                                {
                                    Vector3 centre=front+dir*((col+.5f)/columns-.5f)*along+Vector3.up*floor;
                                    Get(windowFrames,centre).FrontQuad(centre,dir,1.65f,1.55f,flip);
                                    Get(windowGlass,centre).FrontQuad(centre+outward*.025f+Vector3.up*.12f,
                                        dir,1.40f,1.30f,flip);
                                }
                        }
                        Get(metal,front).OrientedBox(
                            front-side*sign*.7f+Vector3.up*3.25f,dir,
                            new Vector3(1.4f,.08f,along*.8f)); // awning
                        if(rng.NextDouble()<.4 && h>6f)
                            Get(metal,front).OrientedBox(
                                front-side*sign*.3f+Vector3.up*(4.5f+(float)rng.NextDouble()*(h-5.5f)),
                                dir,new Vector3(.5f,.6f,.8f)); // AC unit
                        if(dense && shopSignCount<70 && rng.NextDouble()<.16)
                        {
                            var signGo=new GameObject("ShopSign");
                            signGo.transform.SetParent(root,false);
                            signGo.transform.position=front-side*sign*.16f+Vector3.up*3.95f;
                            signGo.transform.rotation=Quaternion.LookRotation(side*sign);
                            var tm=signGo.AddComponent<TextMesh>();
                            tm.text=shopNames[rng.Next(shopNames.Length)];
                            tm.fontSize=56; tm.characterSize=.075f;
                            tm.anchor=TextAnchor.MiddleCenter;
                            tm.alignment=TextAlignment.Center;
                            tm.color=Color.white;
                            var shopFont=MatHelper.BuiltinFont();
                            if(shopFont){tm.font=shopFont;WorldSign.Attach(signGo,shopFont);}
                            shopSignCount++;
                        }
                    }
                    if(rng.NextDouble()<.35)
                        Get(metal,p).OrientedBox(
                            p+Vector3.up*(h+.45f)+dir*(float)(rng.NextDouble()-.5)*along*.5f,
                            dir,new Vector3(1.6f,1.1f,1.6f)); // rooftop water tank
                }
        }
        var asphalt=MatHelper.Textured(Resources.Load<Texture2D>("Textures/asphalt_worn"),Color.white,1,1);
        var facade=MatHelper.Textured(Resources.Load<Texture2D>("Textures/building_facade"),Color.white,1,1);
        foreach(var b in roads.Values) b.Finish(root,asphalt,"OSM road cell",true);
        foreach(var b in paint.Values) b.Finish(root,MatHelper.Mat(new Color(.9f,.83f,.5f)),"Road markings",false);
        foreach(var b in walls.Values) b.Finish(root,facade,"Building cell",true);
        foreach(var b in mapped.Values) b.Finish(root,facade,"Mapped building cell",true);
        var pavement=MatHelper.Textured(Resources.Load<Texture2D>("Textures/concrete_pavement"),Color.white,1,1);
        foreach(var b in walks.Values) b.Finish(root,pavement,"Pavement",false);
        foreach(var b in trunks.Values) b.Finish(root,MatHelper.Mat(new Color(.34f,.23f,.15f)),"Tree trunks",false);
        foreach(var b in leaves.Values) b.Finish(root,MatHelper.Mat(new Color(.20f,.43f,.23f)),"Tree canopies",false);
        foreach(var b in metal.Values) b.Finish(root,MatHelper.Mat(new Color(.28f,.32f,.34f)),"Street lights",false);
        foreach(var b in lamps.Values) b.Finish(root,MatHelper.Emissive(new Color(1,.76f,.40f)),"Lamp lenses",false);
        foreach(var b in windowFrames.Values) b.Finish(root,MatHelper.Mat(new Color(.23f,.22f,.20f),.4f,.45f),"Window frames",false);
        foreach(var b in windowGlass.Values) b.Finish(root,MatHelper.Mat(new Color(.13f,.22f,.27f),.8f,.88f),"Window glass",false);
        foreach(var b in roofs.Values) b.Finish(root,MatHelper.Mat(new Color(.55f,.51f,.44f)),"Roof cell",false);
        var facadeCream=MatHelper.Textured(Resources.Load<Texture2D>("Textures/building_facade"),new Color(1f,.92f,.78f),1,1);
        var facadeBrick=MatHelper.Textured(Resources.Load<Texture2D>("Textures/building_facade"),new Color(.92f,.72f,.62f),1,1);
        foreach(var b in wallsCream.Values) b.Finish(root,facadeCream,"Building cell",true);
        foreach(var b in wallsBrick.Values) b.Finish(root,facadeBrick,"Building cell",true);
        var shutterMat=MatHelper.Textured(Resources.Load<Texture2D>("Textures/shop_shutter"),Color.white,1,1);
        foreach(var b in shutters.Values) b.Finish(root,shutterMat,"Shop shutters",false);
        foreach(var b in signRed.Values) b.Finish(root,ShopSignMaterial(new Color(.82f,.2f,.14f)),"Shop signs",false);
        foreach(var b in signBlue.Values) b.Finish(root,ShopSignMaterial(new Color(.1f,.42f,.78f)),"Shop signs",false);
        foreach(var b in signGreen.Values) b.Finish(root,ShopSignMaterial(new Color(.08f,.55f,.28f)),"Shop signs",false);
        foreach(var b in breakerYellow.Values) b.Finish(root,MatHelper.Mat(new Color(.92f,.75f,.12f),0f,.35f),"Speed breakers",false);
        foreach(var b in breakerBlack.Values) b.Finish(root,MatHelper.Mat(new Color(.1f,.1f,.1f),0f,.35f),"Speed breakers",false);
        foreach(var b in potholes.Values) b.Finish(root,MatHelper.Mat(new Color(.07f,.07f,.08f),0f,.1f),"Potholes",false);
    }
}
~~~

## Assets/Scripts/PlanarRoadReflection.cs

~~~csharp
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
~~~

## Assets/Scripts/RoadsideInstances.cs

~~~csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Spatially culled GPU-instanced roadside planting with two canopy LODs.
public class RoadsideInstances : MonoBehaviour
{
    struct Tree { public Matrix4x4 trunk,crown; }
    readonly Dictionary<Vector2Int,List<Tree>> cells=new Dictionary<Vector2Int,List<Tree>>();
    readonly Dictionary<Vector2Int,List<int>> roadCells=new Dictionary<Vector2Int,List<int>>();
    readonly Plane[] planes=new Plane[6];
    Mesh trunkMesh,nearMesh,farMesh;
    Material bark,leaf;
    Camera cam;
    CinematicRenderer settings;
    const float CellSize=80;
    static Vector2Int Cell(Vector3 p)=>new Vector2Int(Mathf.FloorToInt(p.x/CellSize),Mathf.FloorToInt(p.z/CellSize));
    static Mesh Canopy(int rings,int sides)
    {
        var v=new List<Vector3>(); var uv=new List<Vector2>(); var tri=new List<int>();
        for(int y=0;y<=rings;y++) for(int x=0;x<=sides;x++)
        {
            float t=y/(float)rings, a=x/(float)sides*Mathf.PI*2;
            float r=Mathf.Max(.025f,Mathf.Sin(t*Mathf.PI));
            v.Add(new Vector3(Mathf.Cos(a)*r,2*t-1,Mathf.Sin(a)*r)); uv.Add(new Vector2(x/(float)sides,t));
            if(y==0||x==0) continue;
            int n=y*(sides+1)+x;
            tri.Add(n-sides-2);tri.Add(n);tri.Add(n-sides-1);
            tri.Add(n-sides-2);tri.Add(n-1);tri.Add(n);
        }
        var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tri,0);m.RecalculateNormals();m.RecalculateBounds();return m;
    }
    public void Init(CityGenerator city,Camera camera,CinematicRenderer quality)
    {
        cam=camera;settings=quality;
        if(!SystemInfo.supportsInstancing) return;
        for(int i=0;i<city.RoadSegments.Count;i++)
        {
            var seg=city.RoadSegments[i];
            float pad=city.RoadSegmentWidths[i]*.5f+4;
            var lo=Cell(Vector3.Min(seg[0],seg[1])-Vector3.one*pad);
            var hi=Cell(Vector3.Max(seg[0],seg[1])+Vector3.one*pad);
            for(int x=lo.x;x<=hi.x;x++) for(int z=lo.y;z<=hi.y;z++)
            {
                var key=new Vector2Int(x,z);
                if(!roadCells.TryGetValue(key,out var list)) roadCells[key]=list=new List<int>();
                list.Add(i);
            }
        }
        var primitive=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunkMesh=primitive.GetComponent<MeshFilter>().sharedMesh; Destroy(primitive);
        nearMesh=Canopy(5,10); farMesh=Canopy(3,6);
        bark=new Material(MatHelper.Mat(new Color(.32f,.21f,.12f)));
        leaf=new Material(MatHelper.Mat(new Color(.21f,.43f,.19f)));
        bark.enableInstancing=true;leaf.enableInstancing=true;
        var rng=new System.Random(782);
        int count=0;
        for(int i=0;i<city.RoadSegments.Count && count<6000;i++)
        {
            var seg=city.RoadSegments[i]; Vector3 d=seg[1]-seg[0];
            float len=d.magnitude; if(len<12) continue;
            d/=len;Vector3 side=new Vector3(d.z,0,-d.x);
            float width=i<city.RoadSegmentWidths.Count?city.RoadSegmentWidths[i]:11;
            for(float t=8;t<len-4 && count<6000;t+=24+(float)rng.NextDouble()*18)
            {
                float sign=rng.Next(2)==0?-1:1;
                Vector3 p=seg[0]+d*t+side*sign*(width*.5f+3.5f+(float)rng.NextDouble()*1.2f);
                bool onRoad=false;
                if(roadCells.TryGetValue(Cell(p),out var nearby))
                    foreach(int index in nearby)
                    {
                        var road=city.RoadSegments[index];
                        Vector3 delta=road[1]-road[0];
                        float tRoad=Mathf.Clamp01(Vector3.Dot(p-road[0],delta)/delta.sqrMagnitude);
                        if((p-(road[0]+delta*tRoad)).sqrMagnitude <
                            Mathf.Pow(city.RoadSegmentWidths[index]*.5f+2,2)) { onRoad=true; break; }
                    }
                if(onRoad) continue;
                // Reject footprints on neighboring roads or building meshes.
                bool blocked=false;
                foreach(var hit in Physics.OverlapSphere(p+Vector3.up*1.5f,1.2f))
                    if(hit.name=="Building cell" || hit.name=="Mapped building cell") {blocked=true;break;}
                if(blocked) continue;
                float scale=.75f+(float)rng.NextDouble()*.6f;
                Quaternion rot=Quaternion.Euler(0,(float)rng.NextDouble()*360,0);
                var tree=new Tree {
                    trunk=Matrix4x4.TRS(p+Vector3.up*1.5f*scale,rot,new Vector3(.28f,1.5f,.28f)*scale),
                    crown=Matrix4x4.TRS(p+Vector3.up*4.1f*scale,rot,new Vector3(1.7f,2.0f,1.7f)*scale)
                };
                var key=Cell(p);if(!cells.TryGetValue(key,out var list)) cells[key]=list=new List<Tree>();
                list.Add(tree);count++;
            }
        }
    }
    readonly Matrix4x4[] trunks=new Matrix4x4[1023], crowns=new Matrix4x4[1023];
    void LateUpdate()
    {
        if(!cam || !settings || !leaf) return;
        GeometryUtility.CalculateFrustumPlanes(cam,planes);
        float max=settings.Quality==CinematicRenderer.Preset.Low?85:settings.Quality==CinematicRenderer.Preset.Medium?150:280;
        foreach(var pair in cells)
        {
            Vector3 centre=new Vector3((pair.Key.x+.5f)*CellSize,4,(pair.Key.y+.5f)*CellSize);
            float dist=Vector3.Distance(cam.transform.position,centre);
            if(dist>max+60 || !GeometryUtility.TestPlanesAABB(planes,new Bounds(centre,new Vector3(90,18,90)))) continue;
            int n=0;
            foreach(var tree in pair.Value)
            {
                trunks[n]=tree.trunk;crowns[n]=tree.crown;n++;
                if(n==1023){Draw(n,dist);n=0;}
            }
            if(n>0) Draw(n,dist);
        }
    }
    void Draw(int n,float distance)
    {
        Graphics.DrawMeshInstanced(trunkMesh,0,bark,trunks,n,null,ShadowCastingMode.On,true,0,null);
        Graphics.DrawMeshInstanced(distance<85?nearMesh:farMesh,0,leaf,crowns,n,null,ShadowCastingMode.On,true,0,null);
    }
    void OnDestroy()
    {
        if(nearMesh) Destroy(nearMesh);if(farMesh) Destroy(farMesh);
        if(bark) Destroy(bark);if(leaf) Destroy(leaf);
    }
}
~~~

## Assets/Scripts/StreetLightPool.cs

~~~csharp
using UnityEngine;

// Keep a small number of real lights near the player. The lamp meshes remain batched.
public class StreetLightPool : MonoBehaviour
{
    readonly Light[] lights=new Light[8];
    readonly int[] nearest=new int[8];
    readonly float[] distance=new float[8];
    CinematicRenderer settings;
    Material lenses;
    readonly Material[] signs=new Material[3];
    readonly Color[] signColors={new Color(.82f,.2f,.14f),new Color(.1f,.42f,.78f),new Color(.08f,.55f,.28f)};
    float next;
    public void Init(CinematicRenderer rendererSettings)
    {
        settings=rendererSettings;
        lenses=MatHelper.Emissive(new Color(1,.76f,.40f));
        for(int i=0;i<signs.Length;i++) signs[i]=OsmCityBuilder.ShopSignMaterial(signColors[i]);
        for(int i=0;i<lights.Length;i++)
        {
            var go=new GameObject("Streetlight pool");
            go.transform.SetParent(transform,false);
            go.transform.rotation=Quaternion.Euler(90,0,0);
            var l=go.AddComponent<Light>();
            l.type=LightType.Spot; l.range=19; l.spotAngle=105;
            l.color=new Color(1,.76f,.4f); l.intensity=3;
            l.shadows=LightShadows.None; l.enabled=false; lights[i]=l;
        }
    }
    void Update()
    {
        if(!settings || Time.time<next) return;
        next=Time.time+.75f;
        bool on=settings.Conditions!=CinematicRenderer.Weather.Day;
        if(lenses) lenses.SetColor("_EmissionColor",new Color(1,.76f,.40f)*(on?2.5f:.35f));
        for(int i=0;i<signs.Length;i++)
            if(signs[i]) signs[i].SetColor("_EmissionColor",signColors[i]*(on?3f:.12f));
        int count=!on?0:settings.Quality==CinematicRenderer.Preset.Ultra?8:
            settings.Quality==CinematicRenderer.Preset.High?4:settings.Quality==CinematicRenderer.Preset.Medium?2:0;
        for(int i=0;i<8;i++) { nearest[i]=-1; distance[i]=80*80; }
        var camera=Camera.main;
        if(count>0 && camera)
        {
            Vector3 pos=camera.transform.position;
            var points=OsmCityBuilder.LampPositions;
            for(int p=0;p<points.Count;p++)
            {
                float d=(points[p]-pos).sqrMagnitude;
                for(int i=0;i<count;i++)
                {
                    if(d>=distance[i]) continue;
                    for(int j=count-1;j>i;j--) { distance[j]=distance[j-1]; nearest[j]=nearest[j-1]; }
                    distance[i]=d; nearest[i]=p; break;
                }
            }
        }
        for(int i=0;i<lights.Length;i++)
        {
            if(!lights[i]) continue;
            lights[i].enabled=i<count && nearest[i]>=0;
            if(lights[i].enabled) lights[i].transform.position=OsmCityBuilder.LampPositions[nearest[i]];
        }
    }
}
~~~

## Assets/Scripts/TargetBeacon.cs

~~~csharp
using UnityEngine;

// Only the active ride target receives a distance-scaled world label.
public class TargetBeacon : MonoBehaviour
{
    Transform label;
    public void Init(string text,Color color)
    {
        if(label) return;
        var go=new GameObject("Target label");
        go.transform.SetParent(transform,false); go.transform.localPosition=Vector3.up*4.4f;
        var mesh=go.AddComponent<TextMesh>();
        mesh.text=text; mesh.fontSize=64; mesh.characterSize=.12f;
        mesh.anchor=TextAnchor.MiddleCenter; mesh.alignment=TextAlignment.Center; mesh.color=color;
        var font=MatHelper.BuiltinFont();
        if(font){mesh.font=font;go.GetComponent<Renderer>().sharedMaterial=font.material;}
        label=go.transform;
        var postObject=new GameObject("Beacon post");
        postObject.transform.SetParent(transform,false);
        var post=postObject.AddComponent<LineRenderer>();
        post.useWorldSpace=false;post.positionCount=2;post.startWidth=.12f;post.endWidth=.08f;
        post.SetPosition(0,Vector3.zero);post.SetPosition(1,Vector3.up*4);
        post.sharedMaterial=MatHelper.Transparent(color,1);
    }
    void LateUpdate()
    {
        var cam=Camera.main;
        if(!cam || !label) return;
        Vector3 d=label.position-cam.transform.position;
        float distance=d.magnitude;
        if(distance>.01f) label.rotation=Quaternion.LookRotation(d);
        label.localScale=Vector3.one*Mathf.Clamp(distance/35f,1,3);
    }
}
~~~

## Assets/Scripts/TrafficAI.cs

~~~csharp
using System.Collections.Generic;
using UnityEngine;

// Realistic traffic (27 Dec 2026 upgrade): cars, rickshaws and bikes follow
// the OSM road graph in the LEFT lane (Pakistan left-hand traffic), respect
// one-way roads, keep lane discipline, slow at junctions, follow the vehicle
// ahead and brake for the player. Agents are pooled and respawn around the
// player (90-280 m) so density stays high near the player while the count
// stays capped for mobile FPS. Traffic ignores virtual road barriers
// (RoadLayers) because it already follows the graph.
public class TrafficAI : MonoBehaviour
{
    class Agent
    {
        public Rigidbody rb; public GameObject go;
        public int seg; public float t; public int dir = 1;
        public float cruise; public float current;
        public int kind; // 0 car, 1 rickshaw, 2 bike
    }
    readonly List<Agent> agents = new List<Agent>();
    CityGenerator city;
    System.Random rng = new System.Random(99);
    // Junction adjacency: quantized endpoint -> segment indices touching it.
    readonly Dictionary<Vector2Int, List<int>> adjacency = new Dictionary<Vector2Int, List<int>>();
    float respawnTimer;
    public void CollectVisualRoots(List<GameObject> roots)
    {
        foreach(var agent in agents) if(agent.go) roots.Add(agent.go);
    }

    static Vector2Int NodeKey(Vector3 p) =>
        new Vector2Int(Mathf.RoundToInt(p.x * 2f), Mathf.RoundToInt(p.z * 2f));

    public void Init(CityGenerator c, int count = 42)
    {
        city = c;
        RoadLayers.Setup();
        if (city == null || city.RoadSegments.Count == 0) return;
        for (int i = 0; i < city.RoadSegments.Count; i++)
            foreach (var p in city.RoadSegments[i])
            {
                var key = NodeKey(p);
                if (!adjacency.TryGetValue(key, out var list)) adjacency[key] = list = new List<int>();
                if (!list.Contains(i)) list.Add(i);
            }
        Vector3 anchor = city.Network?.areas != null && city.Network.areas.Length > 0
            ? GeoConvert.ToWorld(city.Network.areas[0].lat, city.Network.areas[0].lng, city.Network)
            : Vector3.zero;
        for (int i = 0; i < count; i++)
        {
            int kind = i % 5 == 0 ? 1 : (i % 5 == 2 ? 2 : 0); // mix: cars, rickshaws, bikes
            var agent = BuildAgent(kind, i);
            PlaceNear(agent, anchor, 40f, 320f);
            agents.Add(agent);
        }
    }

    Agent BuildAgent(int kind, int index)
    {
        string name = kind == 1 ? "Rickshaw" : kind == 2 ? "TrafficBike" : "TrafficCar";
        var go = new GameObject(name);
        var rb = go.AddComponent<Rigidbody>();
        rb.mass = kind == 1 ? 420 : kind == 2 ? 180 : 950;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        var col = go.AddComponent<BoxCollider>();
        col.size = kind == 1 ? new Vector3(1.3f, 1.5f, 2.6f)
                 : kind == 2 ? new Vector3(0.5f, 1.2f, 2.0f)
                 : new Vector3(1.7f, 1.2f, 4.2f);
        col.center = Vector3.up * 0.4f;
        if (kind == 1)
        {
            MatHelper.Box(go.transform, "Body", new Vector3(0, 0.55f, -0.3f), new Vector3(1.3f, 1.1f, 1.7f), new Color(0.1f, 0.55f, 0.25f));
            MatHelper.Box(go.transform, "Front", new Vector3(0, 0.45f, 0.95f), new Vector3(0.9f, 0.9f, 0.8f), new Color(0.95f, 0.8f, 0.1f));
            MatHelper.Detail(go.transform, "Headlight", new Vector3(0, 0.55f, 1.36f), new Vector3(0.22f, 0.18f, 0.05f),
                new Color(1f, 0.96f, 0.78f), 0.2f, 0.8f, default(Vector3), true);
        }
        else if (kind == 2)
        {
            var cols = new[] { new Color(0.75f, 0.1f, 0.1f), new Color(0.1f, 0.1f, 0.12f), new Color(0.05f, 0.25f, 0.7f) };
            MatHelper.Box(go.transform, "Tank", new Vector3(0, 0.72f, 0.2f), new Vector3(0.42f, 0.32f, 0.8f), cols[index % cols.Length]);
            MatHelper.Box(go.transform, "Seat", new Vector3(0, 0.8f, -0.45f), new Vector3(0.36f, 0.16f, 0.85f), Color.black);
            MatHelper.Box(go.transform, "Rider", new Vector3(0, 1.2f, -0.25f), new Vector3(0.42f, 0.62f, 0.3f), new Color(0.3f, 0.3f, 0.35f));
            MatHelper.Detail(go.transform, "Headlight", new Vector3(0, 0.9f, 0.85f), new Vector3(0.2f, 0.16f, 0.05f),
                new Color(1f, 0.96f, 0.78f), 0.2f, 0.8f, default(Vector3), true);
            foreach (float wz in new[] { 0.68f, -0.68f })
                MatHelper.Cyl(go.transform, "Wheel", new Vector3(0, 0.31f, wz), new Vector3(0.62f, 0.07f, 0.62f),
                    new Color(0.05f, 0.05f, 0.06f), new Vector3(0, 0, 90f));
        }
        else
        {
            var cols = new[]
            {
                Color.white, new Color(0.7f, 0.7f, 0.72f), new Color(0.2f, 0.3f, 0.6f),
                new Color(0.6f, 0.15f, 0.15f), new Color(0.15f, 0.15f, 0.17f),
                new Color(0.75f, 0.72f, 0.65f), new Color(0.1f, 0.4f, 0.35f)
            };
            MatHelper.Box(go.transform, "Body", new Vector3(0, 0.45f, 0), new Vector3(1.7f, 0.75f, 4.2f), cols[index % cols.Length], 0.5f, 0.7f);
            MatHelper.Box(go.transform, "Cabin", new Vector3(0, 1.0f, -0.2f), new Vector3(1.55f, 0.6f, 2.1f), new Color(0.1f, 0.13f, 0.18f), 0.8f, 0.9f);
            foreach (float sx in new[] { -0.55f, 0.55f })
            {
                // Emissive headlights/taillights: dusk mein traffic nazar aata hai.
                MatHelper.Detail(go.transform, "Headlight", new Vector3(sx, 0.55f, 2.12f), new Vector3(0.34f, 0.16f, 0.05f),
                    new Color(1f, 0.96f, 0.78f), 0.2f, 0.8f, default(Vector3), true);
                MatHelper.Detail(go.transform, "TailLight", new Vector3(sx, 0.6f, -2.12f), new Vector3(0.34f, 0.14f, 0.05f),
                    new Color(0.85f, 0.06f, 0.06f), 0.2f, 0.8f, default(Vector3), true);
            }
            foreach (float sx in new[] { -0.8f, 0.8f })
                foreach (float wz in new[] { 1.35f, -1.35f })
                    MatHelper.Cyl(go.transform, "Wheel", new Vector3(sx, 0.31f, wz), new Vector3(0.62f, 0.16f, 0.62f),
                        new Color(0.05f, 0.05f, 0.06f), new Vector3(0, 0, 90f));
        }
        foreach (var cc in go.GetComponentsInChildren<Collider>())
            if (cc.gameObject != go) Destroy(cc);
        RoadLayers.SetLayerRecursive(go, RoadLayers.Traffic);
        return new Agent { rb = rb, go = go, kind = kind };
    }

    float SegWidth(int seg) => seg < city.RoadSegmentWidths.Count ? city.RoadSegmentWidths[seg] : 11f;
    int SegOneway(int seg) => seg < city.RoadSegmentOneway.Count ? city.RoadSegmentOneway[seg] : 0;

    float CruiseSpeed(Agent ag)
    {
        float w = SegWidth(ag.seg);
        float baseSpeed = w >= 15f ? 15f : w >= 11f ? 11.5f : 8.5f; // m/s, road class ke hisab se
        if (ag.kind == 1) baseSpeed *= 0.62f;       // rickshaw slow
        else if (ag.kind == 2) baseSpeed *= 0.85f;  // bike
        return baseSpeed * (0.85f + (float)rng.NextDouble() * 0.3f);
    }

    Vector3 LanePoint(Agent ag)
    {
        var seg = city.RoadSegments[ag.seg];
        Vector3 p = Vector3.Lerp(seg[0], seg[1], ag.t);
        Vector3 dirv = (seg[1] - seg[0]).normalized * ag.dir;
        Vector3 right = new Vector3(dirv.z, 0, -dirv.x);
        // Left lane centre: wide roads par kinare wali lane, narrow par centre ke qareeb.
        float offset = Mathf.Clamp(SegWidth(ag.seg) * 0.25f, 1.4f, 3.6f);
        return p - right * offset;
    }

    void PlaceNear(Agent ag, Vector3 centre, float minDist, float maxDist)
    {
        int best = -1; float bestScore = float.MaxValue;
        for (int tries = 0; tries < 120; tries++)
        {
            int i = rng.Next(city.RoadSegments.Count);
            var seg = city.RoadSegments[i];
            float len = Vector3.Distance(seg[0], seg[1]);
            if (len < 18f) continue;
            Vector3 mid = (seg[0] + seg[1]) * 0.5f;
            float d = Vector3.Distance(centre, mid);
            if (d >= minDist && d <= maxDist) { best = i; break; }
            float score = d < minDist ? minDist - d : d - maxDist;
            if (score < bestScore) { bestScore = score; best = i; }
        }
        if (best < 0) best = 0;
        ag.seg = best;
        int oneway = SegOneway(best);
        ag.dir = oneway > 0 ? 1 : oneway < 0 ? -1 : (rng.Next(2) == 0 ? 1 : -1);
        ag.t = 0.15f + (float)rng.NextDouble() * 0.7f;
        ag.cruise = CruiseSpeed(ag);
        ag.current = ag.cruise;
        var s = city.RoadSegments[best];
        ag.go.transform.position = LanePoint(ag) + Vector3.up * 0.6f;
        ag.go.transform.rotation = Quaternion.LookRotation((s[1] - s[0]) * ag.dir);
        ag.rb.linearVelocity = Vector3.zero;
        ag.rb.angularVelocity = Vector3.zero;
    }

    void FixedUpdate()
    {
        var player = GameManager.Instance ? GameManager.Instance.Player : null;
        Vector3 playerPos = player ? player.transform.position : Vector3.zero;

        // Respawn far agents around the player so traffic stays dense nearby.
        respawnTimer -= Time.fixedDeltaTime;
        if (player && respawnTimer <= 0f)
        {
            respawnTimer = 1f;
            foreach (var ag in agents)
                if (Vector3.Distance(playerPos, ag.rb.position) > 340f)
                    PlaceNear(ag, playerPos, 100f, 280f);
        }

        foreach (var ag in agents)
        {
            var seg = city.RoadSegments[ag.seg];
            float segLen = Vector3.Distance(seg[0], seg[1]);
            if (segLen < 1f) continue;
            float target = ag.cruise;
            Vector3 forward = ag.rb.transform.forward;

            // Junction ahead: slow down like real traffic.
            float remain = ag.dir > 0 ? (1f - ag.t) * segLen : ag.t * segLen;
            Vector3 junction = ag.dir > 0 ? seg[1] : seg[0];
            bool isJunction = adjacency.TryGetValue(NodeKey(junction), out var touching) && touching.Count >= 3;
            if (isJunction && remain < 18f) target = Mathf.Min(target, 5.5f);

            // Follow the vehicle ahead on the same segment/direction.
            foreach (var other in agents)
            {
                if (other == ag || other.seg != ag.seg || other.dir != ag.dir) continue;
                float gap = (other.t - ag.t) * ag.dir * segLen;
                if (gap > 0f && gap < 13f)
                    target = Mathf.Min(target, gap < 6f ? 0.5f : other.current);
            }
            // Brake for the player in front.
            if (player)
            {
                Vector3 toPlayer = playerPos - ag.rb.position;
                float dist = toPlayer.magnitude;
                if (dist < 14f && Vector3.Dot(forward, toPlayer.normalized) > 0.55f)
                    target = Mathf.Min(target, dist < 7f ? 0f : 2f);
            }
            // Smooth acceleration/braking.
            float accel = target > ag.current ? 2.2f : 5.5f;
            ag.current = Mathf.MoveTowards(ag.current, target, accel * Time.fixedDeltaTime);

            ag.t += ag.dir * ag.current * Time.fixedDeltaTime / segLen;
            if (ag.t > 1f || ag.t < 0f)
            {
                var choices = new List<(int seg, int dir)>();
                if (adjacency.TryGetValue(NodeKey(junction), out var list))
                    foreach (int i in list)
                    {
                        if (i == ag.seg) continue;
                        var s = city.RoadSegments[i];
                        int oneway = SegOneway(i);
                        if ((s[0] - junction).sqrMagnitude < 0.25f && oneway >= 0) choices.Add((i, 1));
                        else if ((s[1] - junction).sqrMagnitude < 0.25f && oneway <= 0) choices.Add((i, -1));
                    }
                if (choices.Count > 0)
                {
                    var c = choices[rng.Next(choices.Count)];
                    ag.seg = c.seg; ag.dir = c.dir; ag.t = c.dir > 0 ? 0f : 1f;
                    ag.cruise = CruiseSpeed(ag);
                }
                else if (SegOneway(ag.seg) == 0)
                {
                    ag.dir = -ag.dir; ag.t = Mathf.Clamp01(ag.t); // dead end: U-turn
                }
                else
                {
                    // One-way dead end: recycle near the player/anchor.
                    PlaceNear(ag, player ? playerPos : junction, 100f, 280f);
                    continue;
                }
            }
            Vector3 targetPos = LanePoint(ag) + Vector3.up * 0.6f;
            Vector3 to = targetPos - ag.rb.position; to.y = 0;
            if (to.sqrMagnitude > 0.01f)
            {
                Quaternion want = Quaternion.LookRotation(to.normalized);
                ag.rb.MoveRotation(Quaternion.Slerp(ag.rb.rotation, want, Time.fixedDeltaTime * 2.4f));
            }
            Vector3 vel = ag.rb.transform.forward * ag.current;
            vel.y = ag.rb.linearVelocity.y;
            ag.rb.linearVelocity = Vector3.Lerp(ag.rb.linearVelocity, vel, Time.fixedDeltaTime * 3f);
        }
    }
}
~~~

## Assets/Scripts/TrafficInstanceRenderer.cs

~~~csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Render pooled traffic by mesh/material while retaining its original physics objects.
public class TrafficInstanceRenderer : MonoBehaviour
{
    struct Part
    {
        public Transform transform;
        public Mesh mesh;
        public Material material;
        public bool silhouette;
    }
    class Vehicle
    {
        public Transform root;
        public readonly List<Part> parts=new List<Part>();
    }
    readonly List<Vehicle> vehicles=new List<Vehicle>();
    readonly Dictionary<(Mesh,Material),List<Matrix4x4>> batches=new Dictionary<(Mesh,Material),List<Matrix4x4>>();
    readonly Matrix4x4[] matrices=new Matrix4x4[1023];
    readonly Plane[] planes=new Plane[6];
    Camera cam;
    CinematicRenderer settings;
    public void Init(TrafficAI traffic,Camera camera,CinematicRenderer quality)
    {
        cam=camera;settings=quality;
        if(!SystemInfo.supportsInstancing) return;
        var roots=new List<GameObject>(); traffic.CollectVisualRoots(roots);
        foreach(var root in roots)
        {
            var vehicle=new Vehicle { root=root.transform };
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                var filter=renderer.GetComponent<MeshFilter>();
                var material=renderer.sharedMaterial;
                if(!filter || !filter.sharedMesh || filter.sharedMesh.subMeshCount!=1 ||
                   !material || material.shader.name!="Standard" || !renderer.enabled) continue;
                material.enableInstancing=true;
                string name=renderer.gameObject.name;
                vehicle.parts.Add(new Part { transform=renderer.transform,mesh=filter.sharedMesh,
                    material=material,silhouette=name=="Body" || name=="Cabin" ||
                    name=="Front" || name=="Tank" || name=="Seat" || name=="Rider" });
                renderer.enabled=false;
            }
            vehicles.Add(vehicle);
        }
    }
    void LateUpdate()
    {
        if(!cam || !settings) return;
        foreach(var list in batches.Values) list.Clear();
        GeometryUtility.CalculateFrustumPlanes(cam,planes);
        float max=settings.Quality==CinematicRenderer.Preset.Low?110:
            settings.Quality==CinematicRenderer.Preset.Medium?170:240;
        Vector3 eye=cam.transform.position;
        foreach(var vehicle in vehicles)
        {
            if(!vehicle.root) continue;
            Vector3 p=vehicle.root.position;
            float dist=(p-eye).sqrMagnitude;
            if(dist>max*max || !GeometryUtility.TestPlanesAABB(planes,new Bounds(p,Vector3.one*12))) continue;
            foreach(var part in vehicle.parts)
            {
                if(!part.transform || !part.mesh || !part.material || (dist>80*80 && !part.silhouette)) continue;
                var key=(part.mesh,part.material);
                if(!batches.TryGetValue(key,out var list)) batches[key]=list=new List<Matrix4x4>();
                list.Add(part.transform.localToWorldMatrix);
            }
        }
        foreach(var entry in batches)
        {
            var list=entry.Value;
            for(int start=0;start<list.Count;start+=matrices.Length)
            {
                int count=Mathf.Min(matrices.Length,list.Count-start);
                list.CopyTo(start,matrices,0,count);
                Graphics.DrawMeshInstanced(entry.Key.Item1,0,entry.Key.Item2,matrices,count,
                    null,settings.Quality==CinematicRenderer.Preset.Low?ShadowCastingMode.Off:ShadowCastingMode.On,true,0,null);
            }
        }
    }
}
~~~

## Assets/Scripts/VehicleFactory.cs

~~~csharp
using UnityEngine;
using UnityEngine.Rendering;

public class VehicleProfile
{
    public string id, displayName; public bool isBike;
    public float mass, engineTorque, topSpeedKmh, grip, brakeTorque, steerAngle;
    public float[] gearRatios; public float finalDrive; public Color color; public int price;
    public Vector3 bodySize; public float wheelRadius;
}

public static class VehicleCatalog
{
    // Fictional-ish names inspired by common Pakistani vehicles. Masses are
    // realistic kerb weight + rider/driver (~75 kg); top speeds are realistic
    // for each class. Physics profiles differ per vehicle.
    public static VehicleProfile[] All = new VehicleProfile[]
    {
        new VehicleProfile{id="cd70",displayName="CD-70 Style Bike",isBike=true,mass=157,engineTorque=78,topSpeedKmh=85,grip=1.1f,brakeTorque=350,steerAngle=32,gearRatios=new[]{3.2f,2.1f,1.5f,1.1f},finalDrive=3.0f,color=new Color(0.75f,0.1f,0.1f),price=0,bodySize=new Vector3(0.45f,0.65f,1.9f),wheelRadius=0.31f},
        new VehicleProfile{id="cg125",displayName="125 Style Bike",isBike=true,mass=182,engineTorque=118,topSpeedKmh=110,grip=1.25f,brakeTorque=450,steerAngle=30,gearRatios=new[]{3.0f,2.0f,1.45f,1.1f,0.9f},finalDrive=2.8f,color=new Color(0.1f,0.1f,0.12f),price=25000,bodySize=new Vector3(0.48f,0.7f,2.0f),wheelRadius=0.32f},
        new VehicleProfile{id="ybr",displayName="YBR Style Bike",isBike=true,mass=198,engineTorque=132,topSpeedKmh=115,grip=1.4f,brakeTorque=550,steerAngle=30,gearRatios=new[]{3.1f,2.05f,1.5f,1.15f,0.92f},finalDrive=2.7f,color=new Color(0.05f,0.25f,0.7f),price=45000,bodySize=new Vector3(0.5f,0.72f,2.05f),wheelRadius=0.32f},
        new VehicleProfile{id="gs150",displayName="GS-150 Style Bike",isBike=true,mass=212,engineTorque=155,topSpeedKmh=125,grip=1.35f,brakeTorque=600,steerAngle=29,gearRatios=new[]{3.0f,2.0f,1.45f,1.12f,0.9f},finalDrive=2.6f,color=new Color(0.15f,0.35f,0.2f),price=65000,bodySize=new Vector3(0.52f,0.75f,2.1f),wheelRadius=0.33f},
        new VehicleProfile{id="mehran",displayName="Mehran Style Car",isBike=false,mass=715,engineTorque=340,topSpeedKmh=120,grip=1.15f,brakeTorque=900,steerAngle=34,gearRatios=new[]{3.4f,2.1f,1.4f,1.0f},finalDrive=3.8f,color=new Color(0.9f,0.9f,0.88f),price=0,bodySize=new Vector3(1.45f,0.95f,3.3f),wheelRadius=0.30f},
        new VehicleProfile{id="alto",displayName="Alto Style Car",isBike=false,mass=795,engineTorque=405,topSpeedKmh=140,grip=1.3f,brakeTorque=1100,steerAngle=34,gearRatios=new[]{3.4f,2.0f,1.35f,1.0f,0.82f},finalDrive=3.7f,color=new Color(0.65f,0.7f,0.75f),price=80000,bodySize=new Vector3(1.5f,1.0f,3.45f),wheelRadius=0.31f},
        new VehicleProfile{id="cultus",displayName="Cultus Style Car",isBike=false,mass=895,engineTorque=505,topSpeedKmh=155,grip=1.45f,brakeTorque=1300,steerAngle=33,gearRatios=new[]{3.3f,1.95f,1.35f,1.0f,0.8f},finalDrive=3.6f,color=new Color(0.2f,0.45f,0.75f),price=140000,bodySize=new Vector3(1.6f,1.02f,3.6f),wheelRadius=0.32f},
        new VehicleProfile{id="wagonr",displayName="Wagon R Style Car",isBike=false,mass=925,engineTorque=545,topSpeedKmh=160,grip=1.45f,brakeTorque=1400,steerAngle=34,gearRatios=new[]{3.3f,1.95f,1.35f,1.0f,0.8f},finalDrive=3.7f,color=new Color(0.75f,0.2f,0.18f),price=180000,bodySize=new Vector3(1.58f,1.18f,3.65f),wheelRadius=0.31f},
    };
}

public static class MatHelper
{
    // Unity 6 mein builtin font "LegacyRuntime.ttf" hai (purana Arial.ttf hata diya gaya).
    public static Font BuiltinFont()
    {
        var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (!f) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return f;
    }
    static Shader FindSupported(params string[] names)
    {
        foreach (string name in names)
        {
            string asset=name=="Standard"?"Standard":name=="Sprites/Default"?"Sprite":null;
            var reference=asset==null?null:Resources.Load<Material>("BuiltinShaders/"+asset);
            var shader=reference?reference.shader:Shader.Find(name);
            if (shader && shader.isSupported) return shader;
        }
        Debug.LogError("No supported Built-in shader found: " + string.Join(", ",names));
        return null;
    }
    static Shader litShader, markerShader;
    static Shader LitShader()
    {
        if (!litShader) litShader = FindSupported("Standard","Mobile/Diffuse","Unlit/Texture");
        return litShader;
    }
    static Shader MarkerShader()
    {
        if (!markerShader) markerShader = FindSupported("Sprites/Default","Unlit/Transparent");
        return markerShader;
    }
    static void ApplyColor(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); // URP
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);         // Built-in / Sprites
        m.color = c;
    }
    static readonly System.Collections.Generic.List<Material> roadMaterials=new System.Collections.Generic.List<Material>();
    static readonly System.Collections.Generic.Dictionary<string, Material> matCache =
        new System.Collections.Generic.Dictionary<string, Material>();
    public static Material Mat(Color c, float metallic = 0.1f, float smooth = 0.4f)
    {
        string key = "lit" + c + metallic + smooth;
        if (matCache.TryGetValue(key, out var cached)) return cached;
        var m = new Material(LitShader());
        ApplyColor(m, c);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (metallic>=.5f && smooth>=.7f) smooth=Mathf.Min(.98f,smooth+.08f);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        matCache[key] = m; return m;
    }
    // Textured material: texture dono pipelines ki property par set hoti hai
    // (URP _BaseMap, Built-in _MainTex) warna road/shutter pink ya blank aata hai.
    public static Material Textured(Texture2D tex, Color tint, float tileX, float tileY, float smooth = 0.25f)
    {
        string key = "tex" + (tex ? tex.name : "none") + tint + tileX + ":" + tileY + ":" + smooth;
        if (matCache.TryGetValue(key, out var cached)) return cached;
        var m = new Material(LitShader());
        ApplyColor(m, tint);
        m.SetFloat("_Glossiness", smooth);
        if (tex)
        {
            var scale = new Vector2(Mathf.Max(0.01f, tileX), Mathf.Max(0.01f, tileY));
            if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", scale); }
            if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", tex); m.SetTextureScale("_MainTex", scale); }
            m.mainTexture = tex; m.mainTextureScale = scale;
            var normal=Resources.Load<Texture2D>("PBR/"+tex.name+"_normal");
            var packed=Resources.Load<Texture2D>("PBR/"+tex.name+"_moc");
            if(normal && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap",normal); m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_BumpScale",tex.name=="asphalt_worn"?.7f:.45f);
            }
            if(packed && m.HasProperty("_MetallicGlossMap"))
            {
                m.SetTexture("_MetallicGlossMap",packed);
                m.SetTexture("_OcclusionMap",packed);
                m.EnableKeyword("_METALLICGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP");
                m.SetFloat("_GlossMapScale",1); m.SetFloat("_OcclusionStrength",.65f);
            }
            if(tex.name=="asphalt_worn") roadMaterials.Add(m);
        }
        matCache[key] = m; return m;
    }
    public static void SetRoadWetness(float wet)
    {
        foreach(var m in roadMaterials)
            if(m && m.HasProperty("_GlossMapScale")) m.SetFloat("_GlossMapScale",1+wet*1.4f);
    }
    // Glowing material: Unlit shader use karo taake emission keyword variant
    // strip hone par sign board/headlight pink na ho jaye.
    public static Material Emissive(Color c, float intensity = 1.6f)
    {
        string key = "emi" + c + intensity;
        if (matCache.TryGetValue(key, out var cached)) return cached;
        var m = new Material(LitShader());
        ApplyColor(m, c);
        if (m.HasProperty("_EmissionColor")) { m.SetColor("_EmissionColor", c * Mathf.Clamp(intensity, 0.2f, 1.6f)); m.EnableKeyword("_EMISSION"); }
        matCache[key] = m; return m;
    }
    // Transparent marker material (passenger pickup/destination beam).
    public static Material Transparent(Color c, float alpha = 0.35f)
    {
        var m = new Material(MarkerShader());
        c.a = alpha; ApplyColor(m, c);

        return m;
    }
    static Texture2D softParticle;
    static Texture2D SoftParticleTexture()
    {
        if (softParticle) return softParticle;
        const int n = 64;
        softParticle = new Texture2D(n,n,TextureFormat.RGBA32,false);
        softParticle.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[n*n];
        for (int y=0;y<n;y++) for (int x=0;x<n;x++)
        {
            float d = new Vector2((x+0.5f)/n*2-1,(y+0.5f)/n*2-1).magnitude;
            pixels[y*n+x] = new Color(1,1,1,Mathf.Clamp01(1-d));
        }
        softParticle.SetPixels(pixels); softParticle.Apply();
        return softParticle;
    }
    public static Material SmokeMaterial()
    {
        const string key = "smoke";
        if (matCache.TryGetValue(key, out var cached)) return cached;
        var m = new Material(MarkerShader());
        m.mainTexture = SoftParticleTexture();
        matCache[key] = m;
        return m;
    }
    public static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Color c, float metallic = 0.1f, float smooth = 0.4f)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; go.transform.SetParent(parent, false);
        go.transform.localPosition = pos; go.transform.localScale = size;
        go.GetComponent<Renderer>().material = Mat(c, metallic, smooth); return go;
    }
    // Detail part: visual only, no collider (physics sirf main BoxCollider + WheelColliders se).
    public static GameObject Detail(Transform parent, string name, Vector3 pos, Vector3 size, Color c,
        float metallic = 0.1f, float smooth = 0.4f, Vector3 euler = default(Vector3), bool emissive = false)
    {
        var go = Box(parent, name, pos, size, c, metallic, smooth);
        Object.Destroy(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        go.transform.localRotation = Quaternion.Euler(euler);
        if (emissive) go.GetComponent<Renderer>().material = Emissive(c);
        return go;
    }
    public static GameObject Cyl(Transform parent, string name, Vector3 pos, Vector3 scale, Color c,
        Vector3 euler = default(Vector3), float metallic = 0.3f, float smooth = 0.5f)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos; go.transform.localScale = scale;
        go.transform.localRotation = Quaternion.Euler(euler);
        Object.Destroy(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().material = Mat(c, metallic, smooth);
        go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }
    // Number plate with text, front par lagti hai.
    public static void Plate(Transform parent, Vector3 pos, string text)
    {
        Detail(parent, "NumberPlate", pos, new Vector3(0.52f, 0.15f, 0.02f), Color.white, 0.1f, 0.5f);
        var go = new GameObject("PlateText"); go.transform.SetParent(parent, false);
        bool front = pos.z >= 0f;
        go.transform.localPosition = pos + new Vector3(0, 0, front ? 0.02f : -0.02f);
        // TextMesh default -Z side se readable hota hai. Front plate ko Y 180
        // ghumao warna number ulta/mirrored dikhta hai (screenshot wala masla).
        go.transform.localRotation = Quaternion.Euler(0, front ? 180f : 0f, 0);
        var tm = go.AddComponent<TextMesh>();
        tm.text = text; tm.fontSize = 48; tm.characterSize = 0.055f;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
        tm.color = new Color(0.05f, 0.15f, 0.05f);
        var font = BuiltinFont();
        if (font) { tm.font = font; go.GetComponent<MeshRenderer>().material = font.material; }
    }
}

public static class VehicleFactory
{
    // Procedural vehicle with detailed front: headlights (emissive), grille,
    // bumper, indicators, fog lamps, number plate, mirrors, windshield,
    // door lines/handles, wheels with hubcaps. Body parts "BodyVisual" pivot
    // ke andar hain taake physics body roll/pitch sway visual par lage.
    public static GameObject Build(VehicleProfile p, Vector3 pos, Quaternion rot)
    {
        var root = new GameObject(p.displayName); root.transform.position = pos; root.transform.rotation = rot;
        var rb = root.AddComponent<Rigidbody>(); rb.mass = p.mass; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        var body = new GameObject("BodyVisual"); body.transform.SetParent(root.transform, false);
        var s = p.bodySize;
        if (p.isBike) BuildBike(p, body.transform, s); else BuildCar(p, body.transform, s);
        foreach(var part in body.GetComponentsInChildren<Renderer>())
            if(part.name=="Body" || part.name=="Cabin" || part.name=="Roof" ||
               part.name=="Tank" || part.name=="Seat" || part.name=="Engine" || part.name=="RiderBody")
                part.shadowCastingMode=ShadowCastingMode.On;
        if (p.isBike) { var col = root.AddComponent<BoxCollider>(); col.center = new Vector3(0,0.7f,0); col.size = new Vector3(0.5f,1.2f,2.0f); }
        else { var col = root.AddComponent<BoxCollider>(); col.center = new Vector3(0,0.6f,0); col.size = new Vector3(s.x, 1.1f, s.z); }

        // Wheels: physics colliders + detailed visual (tire + hubcap + spokes)
        float wheelBase = p.isBike ? 1.35f : s.z * 0.62f;
        float track = p.isBike ? 0f : s.x * 0.44f;
        var positions = p.isBike
            ? new[]{ new Vector3(0,p.wheelRadius,wheelBase/2), new Vector3(0,p.wheelRadius,-wheelBase/2) }
            : new[]{ new Vector3(-track,p.wheelRadius,wheelBase/2), new Vector3(track,p.wheelRadius,wheelBase/2),
                     new Vector3(-track,p.wheelRadius,-wheelBase/2), new Vector3(track,p.wheelRadius,-wheelBase/2) };
        var colliders = new WheelCollider[positions.Length]; var visuals = new Transform[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            var wgo = new GameObject("WheelCollider" + i); wgo.transform.SetParent(root.transform, false); wgo.transform.localPosition = positions[i];
            var wc = wgo.AddComponent<WheelCollider>(); wc.radius = p.wheelRadius;
            wc.suspensionDistance = p.isBike ? 0.20f : 0.30f; // travel: breaker bounce, launch nahi
            var spring = wc.suspensionSpring;
            // Spring static load se: har wheel par mass ka hissa, rest par
            // takreeban 35% travel compress ho. Damper critical damping ka
            // ~30% (car) / ~25% (bike): bounce mehsoos ho, pogo na kare.
            float wheelLoad = p.mass * 9.81f / positions.Length;
            spring.spring = wheelLoad / (wc.suspensionDistance * 0.35f);
            float cornerMass = p.mass / positions.Length;
            spring.damper = 2f * Mathf.Sqrt(spring.spring * cornerMass) * (p.isBike ? 0.25f : 0.30f);
            spring.targetPosition = 0.5f;
            wc.suspensionSpring = spring; wc.mass = p.isBike ? 8f : 24f; wc.wheelDampingRate = 0.25f;
            wc.forceAppPointDistance = 0.08f;
            colliders[i] = wc;
            visuals[i] = BuildWheelVisual(root.transform, p, i);
        }
        if (p.isBike) { var bc = root.AddComponent<BikeController>(); bc.Init(p, colliders, visuals); }
        else { var vc = root.AddComponent<VehicleController>(); vc.Init(p, colliders, visuals); }
        // Player layer: virtual road barriers sirf player ko rokti hain.
        RoadLayers.SetLayerRecursive(root, RoadLayers.Player);
        return root;
    }

    static Transform BuildWheelVisual(Transform parent, VehicleProfile p, int i)
    {
        var vis = new GameObject("WheelVisual" + i); vis.transform.SetParent(parent, false);
        float d = p.wheelRadius * 2f, w = p.isBike ? 0.07f : 0.16f;
        // Tire (cylinder axis Y; controller rotation isay X axis par ghumata hai)
        var tire=MatHelper.Cyl(vis.transform, "Tire", Vector3.zero, new Vector3(d, w, d), new Color(0.05f,0.05f,0.06f), default(Vector3), 0f, 0.25f);
        tire.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.On;
        // Hubcap dono taraf dikhe is liye tire se halka sa chaura silver disc
        MatHelper.Cyl(vis.transform, "Hubcap", Vector3.zero, new Vector3(d*0.55f, w+0.02f, d*0.55f), new Color(0.75f,0.78f,0.82f), default(Vector3), 0.85f, 0.8f);
        MatHelper.Cyl(vis.transform, "HubCenter", Vector3.zero, new Vector3(d*0.18f, w+0.04f, d*0.18f), new Color(0.2f,0.2f,0.22f), default(Vector3), 0.7f, 0.6f);
        for (int k = 0; k < 5; k++) // spokes
            MatHelper.Detail(vis.transform, "Spoke", Vector3.zero, new Vector3(d*0.5f, w+0.025f, 0.045f),
                new Color(0.55f,0.58f,0.62f), 0.8f, 0.7f, new Vector3(0, k * 72f, 0));
        return vis.transform;
    }

    static void BuildCar(VehicleProfile p, Transform body, Vector3 s)
    {
        float front = s.z / 2f;
        Color paint = p.color, black = new Color(0.1f,0.1f,0.11f), chrome = new Color(0.8f,0.83f,0.87f);
        Color glass = new Color(0.08f,0.14f,0.22f);
        // Main body + hood (halki si slope) + cabin + roof
        MatHelper.Detail(body, "Body", new Vector3(0, 0.55f, 0), new Vector3(s.x, s.y*0.62f, s.z), paint, 0.55f, 0.75f);
        MatHelper.Detail(body, "Hood", new Vector3(0, 0.88f, front - s.z*0.20f), new Vector3(s.x*0.94f, 0.07f, s.z*0.36f), paint, 0.55f, 0.8f, new Vector3(4f,0,0));
        MatHelper.Detail(body, "Cabin", new Vector3(0, 0.55f + s.y*0.40f, -s.z*0.06f), new Vector3(s.x*0.88f, s.y*0.48f, s.z*0.50f), glass, 0.85f, 0.92f);
        MatHelper.Detail(body, "Roof", new Vector3(0, 0.55f + s.y*0.66f, -s.z*0.06f), new Vector3(s.x*0.84f, 0.06f, s.z*0.46f), paint, 0.55f, 0.8f);
        // Windshield (slanted glass, cabin ke saamne)
        MatHelper.Detail(body, "Windshield", new Vector3(0, 1.02f, s.z*0.20f), new Vector3(s.x*0.84f, 0.55f, 0.04f), glass, 0.9f, 0.95f, new Vector3(-28f,0,0));
        MatHelper.Detail(body, "RearGlass", new Vector3(0, 1.02f, -s.z*0.32f), new Vector3(s.x*0.84f, 0.5f, 0.04f), glass, 0.9f, 0.95f, new Vector3(24f,0,0));

        // ---- FRONT DETAIL (front view mein yehi sab dikhta hai) ----
        // Grille + chrome slats + logo badge
        MatHelper.Detail(body, "Grille", new Vector3(0, 0.60f, front + 0.015f), new Vector3(s.x*0.42f, 0.20f, 0.05f), black, 0.4f, 0.6f);
        for (int i = 0; i < 3; i++)
            MatHelper.Detail(body, "GrilleSlat", new Vector3(0, 0.54f + i*0.06f, front + 0.045f), new Vector3(s.x*0.40f, 0.025f, 0.02f), chrome, 0.9f, 0.85f);
        MatHelper.Cyl(body, "Badge", new Vector3(0, 0.62f, front + 0.06f), new Vector3(0.11f, 0.03f, 0.11f), chrome, new Vector3(90f,0,0), 0.9f, 0.85f);
        foreach (float sx in new[]{-1f,1f})
        {
            // Headlight housing + emissive lens + indicator
            MatHelper.Detail(body, "HeadlightHousing", new Vector3(sx*s.x*0.36f, 0.64f, front + 0.01f), new Vector3(0.40f,0.20f,0.06f), black, 0.5f, 0.7f);
            MatHelper.Detail(body, "Headlight", new Vector3(sx*s.x*0.35f, 0.64f, front + 0.045f), new Vector3(0.30f,0.15f,0.03f), new Color(1f,0.96f,0.78f), 0.2f, 0.8f, default(Vector3), true);
            MatHelper.Detail(body, "Indicator", new Vector3(sx*s.x*0.47f, 0.64f, front + 0.04f), new Vector3(0.09f,0.15f,0.03f), new Color(1f,0.55f,0.05f), 0.2f, 0.8f, default(Vector3), true);
            // Fog lamp bumper mein
            MatHelper.Cyl(body, "FogLamp", new Vector3(sx*s.x*0.36f, 0.30f, front + 0.13f), new Vector3(0.13f,0.04f,0.13f), new Color(1f,0.95f,0.8f), new Vector3(90f,0,0), 0.3f, 0.8f);
            // Tail light + indicator
            MatHelper.Detail(body, "TailLight", new Vector3(sx*s.x*0.36f, 0.66f, -front - 0.03f), new Vector3(0.36f,0.15f,0.04f), new Color(0.85f,0.06f,0.06f), 0.2f, 0.8f, default(Vector3), true);
            // Side mirror: arm + head + glass
            MatHelper.Detail(body, "MirrorArm", new Vector3(sx*(s.x/2f + 0.07f), 0.98f, s.z*0.22f), new Vector3(0.16f,0.04f,0.04f), black);
            MatHelper.Detail(body, "Mirror", new Vector3(sx*(s.x/2f + 0.17f), 1.0f, s.z*0.22f), new Vector3(0.06f,0.16f,0.22f), paint, 0.55f, 0.75f);
            MatHelper.Detail(body, "MirrorGlass", new Vector3(sx*(s.x/2f + 0.17f), 1.0f, s.z*0.22f - 0.12f), new Vector3(0.05f,0.13f,0.02f), chrome, 0.95f, 0.95f);
            // Door lines + handles + side skirt
            foreach (float dz in new[]{0.16f, -0.14f})
            {
                MatHelper.Detail(body, "DoorLine", new Vector3(sx*(s.x/2f + 0.005f), 0.58f, s.z*dz), new Vector3(0.015f, 0.55f, 0.02f), black);
                MatHelper.Detail(body, "DoorHandle", new Vector3(sx*(s.x/2f + 0.02f), 0.78f, s.z*dz - 0.22f), new Vector3(0.03f, 0.035f, 0.16f), chrome, 0.85f, 0.8f);
            }
            MatHelper.Detail(body, "SideSkirt", new Vector3(sx*(s.x/2f - 0.02f), 0.22f, 0), new Vector3(0.06f, 0.16f, s.z*0.7f), black);
            // Wheel arch trim
            foreach (float wz in new[]{s.z*0.31f, -s.z*0.31f})
                MatHelper.Cyl(body, "WheelArch", new Vector3(sx*(s.x/2f - 0.03f), p.wheelRadius + 0.02f, wz),
                    new Vector3(p.wheelRadius*2.25f, 0.05f, p.wheelRadius*2.25f), black, new Vector3(0,0,90f), 0.1f, 0.4f);
        }
        // Bumpers: body-colour upper + black lower valance + plate
        MatHelper.Detail(body, "BumperF", new Vector3(0, 0.38f, front + 0.06f), new Vector3(s.x*0.99f, 0.30f, 0.20f), paint, 0.5f, 0.7f);
        MatHelper.Detail(body, "BumperFLower", new Vector3(0, 0.20f, front + 0.07f), new Vector3(s.x*0.96f, 0.14f, 0.18f), black);
        MatHelper.Detail(body, "BumperR", new Vector3(0, 0.38f, -front - 0.06f), new Vector3(s.x*0.99f, 0.30f, 0.20f), paint, 0.5f, 0.7f);
        MatHelper.Plate(body, new Vector3(0, 0.40f, front + 0.17f), "RWP-786");
        MatHelper.Plate(body, new Vector3(0, 0.44f, -front - 0.17f), "RWP-786");
        // Exhaust
        MatHelper.Cyl(body, "Exhaust", new Vector3(s.x*0.32f, 0.18f, -front - 0.10f), new Vector3(0.09f,0.16f,0.09f), chrome, new Vector3(90f,0,0), 0.9f, 0.8f);
        foreach (float sx in new[]{-1f,1f}) // character line + indicator repeater
        {
            MatHelper.Detail(body, "CharacterLine", new Vector3(sx*(s.x/2f+0.008f), 0.82f, 0), new Vector3(0.015f,0.035f,s.z*0.72f), chrome, 0.85f, 0.8f);
            MatHelper.Detail(body, "SideIndicator", new Vector3(sx*(s.x/2f+0.015f), 0.72f, s.z*0.30f), new Vector3(0.025f,0.07f,0.14f), new Color(1f,0.55f,0.05f), 0.2f, 0.8f, default(Vector3), true);
        }
        // Dashboard + steering wheel (cockpit view ke liye)
        MatHelper.Detail(body, "Dashboard", new Vector3(0, 0.92f, s.z*0.17f), new Vector3(s.x*0.82f, 0.16f, 0.30f), new Color(0.13f,0.13f,0.15f));
        MatHelper.Cyl(body, "SteeringWheel3D", new Vector3(-0.38f, 0.95f, s.z*0.10f), new Vector3(0.42f,0.035f,0.42f), black, new Vector3(65f,0,0), 0.2f, 0.6f);
        MatHelper.Detail(body, "SeatL", new Vector3(-0.38f, 0.72f, -s.z*0.08f), new Vector3(0.52f,0.55f,0.5f), new Color(0.16f,0.16f,0.2f));
        MatHelper.Detail(body, "SeatR", new Vector3(0.38f, 0.72f, -s.z*0.08f), new Vector3(0.52f,0.55f,0.5f), new Color(0.16f,0.16f,0.2f));
    }

    static void BuildBike(VehicleProfile p, Transform body, Vector3 s)
    {
        Color paint = p.color, black = new Color(0.1f,0.1f,0.11f), chrome = new Color(0.8f,0.83f,0.87f);
        MatHelper.Detail(body, "Tank", new Vector3(0, 0.72f, 0.25f), new Vector3(s.x, 0.32f, 0.8f), paint, 0.5f, 0.7f);
        MatHelper.Detail(body, "Seat", new Vector3(0, 0.78f, -0.45f), new Vector3(s.x*0.8f, 0.16f, 0.85f), Color.black);
        MatHelper.Detail(body, "Engine", new Vector3(0, 0.38f, 0f), new Vector3(s.x*0.85f, 0.42f, 0.7f), new Color(0.25f,0.25f,0.28f), 0.7f, 0.5f);
        // ---- FRONT DETAIL ----
        // Front forks (chrome) + front mudguard
        foreach (float sx in new[]{-1f,1f})
            MatHelper.Cyl(body, "Fork", new Vector3(sx*0.09f, 0.62f, 0.70f), new Vector3(0.045f,0.55f,0.045f), chrome, new Vector3(14f,0,0), 0.9f, 0.85f);
        MatHelper.Detail(body, "FrontMudguard", new Vector3(0, p.wheelRadius*2f + 0.06f, 0.68f), new Vector3(0.20f, 0.04f, 0.62f), paint, 0.5f, 0.7f, new Vector3(-8f,0,0));
        MatHelper.Detail(body, "RearMudguard", new Vector3(0, p.wheelRadius*2f + 0.02f, -0.72f), new Vector3(0.20f, 0.04f, 0.55f), paint, 0.5f, 0.7f, new Vector3(10f,0,0));
        // Headlight: chrome bucket + emissive lens + indicators
        MatHelper.Cyl(body, "HeadlightBucket", new Vector3(0, 0.90f, 0.80f), new Vector3(0.26f,0.14f,0.26f), chrome, new Vector3(90f,0,0), 0.9f, 0.85f);
        MatHelper.Cyl(body, "HeadlightLens", new Vector3(0, 0.90f, 0.88f), new Vector3(0.22f,0.03f,0.22f), new Color(1f,0.96f,0.78f), new Vector3(90f,0,0), 0.2f, 0.8f);
        foreach (float sx in new[]{-1f,1f})
        {
            MatHelper.Detail(body, "Indicator", new Vector3(sx*0.24f, 0.88f, 0.82f), new Vector3(0.09f,0.09f,0.06f), new Color(1f,0.55f,0.05f), 0.2f, 0.8f, default(Vector3), true);
            // Handlebar grips + mirrors
            MatHelper.Cyl(body, "Grip", new Vector3(sx*0.30f, 1.04f, 0.70f), new Vector3(0.05f,0.14f,0.05f), black, new Vector3(0,0,90f));
            MatHelper.Cyl(body, "MirrorStem", new Vector3(sx*0.26f, 1.16f, 0.72f), new Vector3(0.02f,0.14f,0.02f), chrome, new Vector3(0,0,sx*-18f), 0.9f, 0.85f);
            MatHelper.Detail(body, "Mirror", new Vector3(sx*0.32f, 1.26f, 0.72f), new Vector3(0.16f,0.11f,0.03f), black, 0.4f, 0.6f);
        }
        MatHelper.Cyl(body, "Handlebar", new Vector3(0, 1.04f, 0.70f), new Vector3(0.04f,0.34f,0.04f), chrome, new Vector3(0,0,90f), 0.9f, 0.85f);
        MatHelper.Detail(body, "Meter", new Vector3(0, 1.02f, 0.78f), new Vector3(0.20f,0.10f,0.06f), black, 0.4f, 0.6f, new Vector3(-20f,0,0));
        MatHelper.Plate(body, new Vector3(0, 0.72f, 0.92f), "RWP-70");
        MatHelper.Detail(body, "TailLight", new Vector3(0, 0.82f, -0.92f), new Vector3(0.16f,0.10f,0.04f), new Color(0.85f,0.06f,0.06f), 0.2f, 0.8f, default(Vector3), true);
        MatHelper.Cyl(body, "Exhaust", new Vector3(0.20f, 0.30f, -0.45f), new Vector3(0.09f,0.45f,0.09f), chrome, new Vector3(90f,0,0), 0.9f, 0.8f);
        MatHelper.Detail(body, "TankStripe", new Vector3(0, 0.90f, 0.25f), new Vector3(s.x*0.55f,0.03f,0.7f), chrome, 0.85f, 0.8f);
        MatHelper.Detail(body, "ChainCover", new Vector3(-0.16f, 0.34f, -0.42f), new Vector3(0.07f,0.22f,0.85f), black, 0.4f, 0.55f);
        MatHelper.Detail(body, "SideCover", new Vector3(0.20f, 0.55f, -0.42f), new Vector3(0.05f,0.34f,0.6f), paint, 0.5f, 0.7f);
        // Rider (legs + shoes; Mixamo animation ke liye placeholder, dekho ASSETS-LICENSES.md)
        MatHelper.Detail(body, "RiderBody", new Vector3(0, 1.15f, -0.25f), new Vector3(0.42f, 0.62f, 0.3f), new Color(0.15f,0.3f,0.6f));
        foreach (float sx in new[]{-1f,1f})
            MatHelper.Detail(body, "RiderArm", new Vector3(sx*0.28f, 1.18f, 0.22f), new Vector3(0.11f,0.11f,0.85f), new Color(0.15f,0.3f,0.6f), 0.1f, 0.4f, new Vector3(12f,0,0));
        foreach (float sx in new[]{-1f,1f})
        {
            MatHelper.Detail(body, "RiderLeg", new Vector3(sx*0.24f, 0.72f, -0.02f), new Vector3(0.15f,0.15f,0.78f), new Color(0.18f,0.18f,0.22f), 0.1f, 0.4f, new Vector3(38f,0,0));
            MatHelper.Detail(body, "RiderShoe", new Vector3(sx*0.26f, 0.42f, 0.22f), new Vector3(0.13f,0.09f,0.3f), Color.black);
        }
        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere); head.name = "Helmet";
        head.transform.SetParent(body, false);
        head.transform.localPosition = new Vector3(0,1.62f,-0.2f); head.transform.localScale = Vector3.one*0.3f;
        Object.Destroy(head.GetComponent<Collider>());
        head.GetComponent<Renderer>().material = MatHelper.Mat(new Color(0.9f,0.1f,0.1f),0.4f,0.6f);
    }
}
~~~

## Assets/Scripts/VehicleLighting.cs

~~~csharp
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
~~~

## Assets/Resources/Rendering/Cinematic.shader

~~~hlsl
Shader "Rawalpindi/Cinematic"
{
    Properties { _MainTex ("Source", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex, _BloomTex, _CameraDepthNormalsTexture;
        UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
        float4 _MainTex_TexelSize;
        float4x4 _VP, _InvVP, _PrevVP, _View;
        float4 _SunScreen, _SunWorld, _Balance, _Scatter;
        float _Exposure, _Contrast, _Saturation, _Wetness, _Advanced, _Ultra, _Motion, _Focus, _Density;
        float3 WorldPos(float2 uv, float depth)
        {
            #if !defined(UNITY_REVERSED_Z)
                depth=lerp(UNITY_NEAR_CLIP_VALUE,1,depth);
            #endif
            float4 p=mul(_InvVP,float4(uv*2-1,depth,1));
            return p.xyz/p.w;
        }
        float3 Film(float3 x)
        {
            return saturate((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14));
        }
        half4 Extract(v2f_img i):SV_Target
        {
            float3 c=tex2D(_MainTex,i.uv).rgb;
            float l=max(c.r,max(c.g,c.b));
            return float4(c*max(0,l-1)/max(l,.001),1);
        }
        half4 BlurH(v2f_img i):SV_Target
        {
            float2 d=float2(_MainTex_TexelSize.x,0)*1.5;
            float3 c=tex2D(_MainTex,i.uv).rgb*.4;
            c+=(tex2D(_MainTex,i.uv+d).rgb+tex2D(_MainTex,i.uv-d).rgb)*.24;
            c+=(tex2D(_MainTex,i.uv+2*d).rgb+tex2D(_MainTex,i.uv-2*d).rgb)*.06;
            return float4(c,1);
        }
        half4 BlurV(v2f_img i):SV_Target
        {
            float2 d=float2(0,abs(_MainTex_TexelSize.y))*1.5;
            float3 c=tex2D(_MainTex,i.uv).rgb*.4;
            c+=(tex2D(_MainTex,i.uv+d).rgb+tex2D(_MainTex,i.uv-d).rgb)*.24;
            c+=(tex2D(_MainTex,i.uv+2*d).rgb+tex2D(_MainTex,i.uv-2*d).rgb)*.06;
            return float4(c,1);
        }
        half4 Composite(v2f_img i):SV_Target
        {
            float2 uv=i.uv;
            float raw=SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv);
            float eye=LinearEyeDepth(raw);
            float3 c=tex2D(_MainTex,uv).rgb;
            if(_Ultra>.5 && _Focus>0)
            {
                // Shallow depth of field for the exterior camera only.
                float radius=saturate(abs(eye-_Focus)/max(eye,1))*.0025;
                float2 d=abs(_MainTex_TexelSize.xy)*radius*500;
                c=(c*4+tex2D(_MainTex,uv+float2(d.x,d.y)).rgb+
                    tex2D(_MainTex,uv+float2(-d.x,d.y)).rgb+
                    tex2D(_MainTex,uv+float2(d.x,-d.y)).rgb+
                    tex2D(_MainTex,uv-d).rgb)/8;
            }
            float3 world=WorldPos(uv,raw);
            if(_Advanced>.5 && Linear01Depth(raw)<.99)
            {
                // Local depth/normal ambient occlusion, in screen space.
                float depth; float3 normal;
                DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture,uv),depth,normal);
                float occ=0;
                float2 texel=abs(_MainTex_TexelSize.xy);
                for(int k=0;k<6;k++)
                {
                    float a=k*1.04719755;
                    float2 off=float2(cos(a),sin(a))*texel*clamp(32/max(eye,1),2,7);
                    float other=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv+off,0,0)));
                    occ+=saturate((eye-other-.03)/max(.3,eye*.025));
                }
                c*=1-.32*occ/6;
                // Integrate a height-dependent scattering volume along the view ray.
                float3 viewRay=world-_WorldSpaceCameraPos;
                float rayLength=min(length(viewRay),180);
                float3 rayDir=normalize(viewRay);
                float phase=pow(saturate(dot(rayDir,_SunWorld.xyz)),8);
                float transmittance=1;
                float3 scatter=0;
                for(int v=0;v<6;v++)
                {
                    float3 samplePos=_WorldSpaceCameraPos+rayDir*rayLength*((v+.5)/6);
                    float density=_Density*exp(-max(samplePos.y,0)*.035);
                    float transmission=exp(-density*rayLength/6);
                    float3 illumination=_Scatter.rgb+phase*_Scatter.w*float3(.20,.13,.06);
                    scatter+=transmittance*(1-transmission)*illumination;
                    transmittance*=transmission;
                }
                c=c*transmittance+scatter;
                if(_Ultra>.5 && _Wetness>.15)
                {
                    float3 n=normalize(mul((float3x3)unity_CameraToWorld,normal));
                    if(n.y>.72)
                    {
                        float3 ray=reflect(normalize(world-_WorldSpaceCameraPos),n);
                        float3 start=world+n*.12;
                        for(int s=1;s<=10;s++)
                        {
                            float3 q=start+ray*(s*s*.10);
                            float4 clip=mul(_VP,float4(q,1));
                            if(clip.w<=0) break;
                            float2 u=clip.xy/clip.w*.5+.5;
                            if(any(u<0)||any(u>1)) break;
                            float scene=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(u,0,0)));
                            float rayDepth=-mul(_View,float4(q,1)).z;
                            if(rayDepth>scene && rayDepth-scene<1.2)
                            {
                                float edge=saturate(min(min(u.x,u.y),min(1-u.x,1-u.y))*12);
                                c=lerp(c,tex2Dlod(_MainTex,float4(u,0,0)).rgb,_Wetness*.22*edge); break;
                            }
                        }
                    }
                }
            }
            if(_Advanced>.5 && _SunScreen.z>0 && all(_SunScreen.xy>0) && all(_SunScreen.xy<1))
            {
                // Depth-masked radial sunlight shafts.
                float2 stepUV=(_SunScreen.xy-uv)/12;
                float shaft=0;
                for(int j=1;j<=12;j++)
                    shaft+=step(.995,Linear01Depth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv+stepUV*j,0,0))));
                float falloff=saturate(1-distance(uv,_SunScreen.xy)*1.4);
                c+=float3(1,.82,.58)*shaft/12*falloff*.055;
            }
            if(_Ultra>.5 && _Motion>0 && eye<120)
            {
                // Short camera-motion reprojection blur.
                float4 prev=mul(_PrevVP,float4(world,1));
                if(prev.w>0)
                {
                    float2 delta=clamp(uv-(prev.xy/prev.w*.5+.5),-.012,.012)*_Motion;
                    c=(c+tex2D(_MainTex,uv-delta*.5).rgb+tex2D(_MainTex,uv-delta).rgb)/3;
                }
            }
            c+=tex2D(_BloomTex,uv).rgb*.18;
            c*= _Exposure*_Balance.rgb;
            c=Film(c);
            float l=dot(c,float3(.2126,.7152,.0722));
            c=lerp(l.xxx,c,_Saturation);
            c=(c-.5)*_Contrast+.5;
            return float4(saturate(c),1);
        }
        ENDCG
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Extract
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment BlurH
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment BlurV
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Composite
            #pragma target 3.0
            ENDCG
        }
    }
    Fallback Off
}
~~~

## Assets/Resources/Rendering/FogBeam.shader

~~~hlsl
Shader "Rawalpindi/FogBeam"
{
    Properties { _Strength ("Scattering strength",Float) = .1 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
        Blend SrcAlpha One
        Cull Front
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float _Strength;
            struct v2f
            {
                float4 pos:SV_POSITION;
                float4 screen:TEXCOORD0;
                float3 normal:TEXCOORD1;
                float3 view:TEXCOORD2;
                float2 fade:TEXCOORD3;
            };
            v2f vert(appdata_full v)
            {
                v2f o;
                float3 world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.screen=ComputeScreenPos(o.pos);
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.view=_WorldSpaceCameraPos-world;
                o.fade=float2(v.texcoord.x,-UnityObjectToViewPos(v.vertex).z);
                return o;
            }
            half4 frag(v2f i):SV_Target
            {
                float depth=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture,UNITY_PROJ_COORD(i.screen)));
                float soft=saturate((depth-i.fade.y)*.6);
                float facing=abs(dot(normalize(i.normal),normalize(i.view)));
                float along=saturate(i.fade.x);
                float alpha=pow(facing,1.5)*smoothstep(0,.08,along)*(1-smoothstep(.2,1,along))*soft;
                return float4(1,.86,.60,alpha*_Strength);
            }
            ENDCG
        }
    }
    Fallback Off
}
~~~

## Assets/Resources/Rendering/WetReflection.shader

~~~hlsl
Shader "Rawalpindi/WetReflection"
{
    Properties { _ReflectionTex ("Reflection",2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off ZTest LEqual
        Offset -1,-1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _ReflectionTex;
            float4x4 _ReflectionVP;
            float _Wet;
            struct v2f { float4 pos:SV_POSITION; float4 refl:TEXCOORD0; float3 world:TEXCOORD1; };
            v2f vert(appdata_base v)
            {
                v2f o;
                float4 w=mul(unity_ObjectToWorld,v.vertex);
                o.pos=mul(UNITY_MATRIX_VP,w); o.refl=mul(_ReflectionVP,w); o.world=w.xyz;
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                float2 uv=i.refl.xy/i.refl.w*.5+.5;
                float3 view=normalize(_WorldSpaceCameraPos-i.world);
                float fresnel=pow(1-saturate(view.y),3);
                float fade=1-saturate(distance(_WorldSpaceCameraPos,i.world)/90);
                float valid=step(0,i.refl.w)*step(0,uv.x)*step(uv.x,1)*step(0,uv.y)*step(uv.y,1);
                // World-space breakup approximates wet patches.
                float patchiness=.65+.35*sin(i.world.x*1.7+sin(i.world.z*.9));
                return float4(tex2D(_ReflectionTex,uv).rgb,
                    _Wet*valid*fade*patchiness*(.08+.5*fresnel));
            }
            ENDCG
        }
    }
    Fallback Off
}
~~~

## Tools/generate-pbr.ps1

~~~powershell
# Generate linear normal and packed metallic/occlusion/smoothness maps from the existing albedo.
Add-Type -AssemblyName System.Drawing
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$out=Join-Path $root 'Assets/Resources/PBR'
New-Item -ItemType Directory -Force $out | Out-Null
$sourceOut=Join-Path $PSScriptRoot 'PBRSource'
New-Item -ItemType Directory -Force $sourceOut | Out-Null
foreach($name in @('asphalt_worn','concrete_pavement','building_facade','shop_shutter')){
 $src=[System.Drawing.Bitmap]::new((Join-Path $root "Assets/Resources/Textures/$name.jpg"))
 $w=$src.Width;$h=$src.Height
 $normal=[System.Drawing.Bitmap]::new($w,$h)
 $packed=[System.Drawing.Bitmap]::new($w,$h)
 $roughness=[System.Drawing.Bitmap]::new($w,$h)
 $height=[double[]]::new($w*$h)
 for($y=0;$y -lt $h;$y++){for($x=0;$x -lt $w;$x++){
  $c=$src.GetPixel($x,$y); $height[$y*$w+$x]=($c.R*0.2126+$c.G*0.7152+$c.B*0.0722)/255
 }}
 for($y=0;$y -lt $h;$y++){for($x=0;$x -lt $w;$x++){
  $v=$height[$y*$w+$x]
  $dx=$height[$y*$w+(($x+1)%$w)]-$height[$y*$w+(($x+$w-1)%$w)]
  $dy=$height[(($y+1)%$h)*$w+$x]-$height[(($y+$h-1)%$h)*$w+$x]
  $nx=-$dx*3.5;$ny=$dy*3.5;$len=[Math]::Sqrt($nx*$nx+$ny*$ny+1)
  $normal.SetPixel($x,$y,[System.Drawing.Color]::FromArgb(255,[int](127.5+127.5*$nx/$len),[int](127.5+127.5*$ny/$len),[int](127.5+127.5/$len)))
  $ao=[Math]::Clamp(0.78+$v*0.35,0.0,1.0)
  $smooth=if($name -eq 'asphalt_worn'){0.22+(1-$v)*0.17}elseif($name -eq 'shop_shutter'){0.52}else{0.23}
  $metal=if($name -eq 'shop_shutter'){0.65}else{0.02}
  $packed.SetPixel($x,$y,[System.Drawing.Color]::FromArgb([int](255*$smooth),[int](255*$metal),[int](255*$ao),0))
  $r=255-[int](255*$smooth)
  $roughness.SetPixel($x,$y,[System.Drawing.Color]::FromArgb($r,$r,$r))
 }}
 $normal.Save((Join-Path $out "${name}_normal.png"),[System.Drawing.Imaging.ImageFormat]::Png)
 $packed.Save((Join-Path $out "${name}_moc.png"),[System.Drawing.Imaging.ImageFormat]::Png)
 $roughness.Save((Join-Path $sourceOut "${name}_roughness.png"),[System.Drawing.Imaging.ImageFormat]::Png)
 $src.Dispose();$normal.Dispose();$packed.Dispose();$roughness.Dispose()
 Write-Output "Generated $name $w x $h"
}
~~~

## Tools/validate-d3d-shaders.ps1

~~~powershell
param(
    [string]$UnityEditor = 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor'
)
# Standalone D3D11 checks of the shader entry points. Unity still needs to
# validate its generated variants and Android backends in the Editor.
$ErrorActionPreference='Stop'
if(-not ('D3DShaderCheck' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Text;
using System.Runtime.InteropServices;
public static class D3DShaderCheck {
    [ComImport, Guid("8BA5FB08-5195-40e2-AC58-0D989C3A0102"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IBlob { [PreserveSig] IntPtr GetBufferPointer(); [PreserveSig] UIntPtr GetBufferSize(); }
    [DllImport("d3dcompiler_47.dll", CharSet=CharSet.Ansi)]
    static extern int D3DCompile(byte[] src, UIntPtr size, string name, IntPtr defines,
        IntPtr include, string entry, string target, uint flags, uint flags2,
        out IBlob code, out IBlob errors);
    public static string Compile(string source,string name,string entry,string target) {
        byte[] bytes=Encoding.UTF8.GetBytes(source);
        IBlob code=null,errors=null;
        try {
            int hr=D3DCompile(bytes,(UIntPtr)bytes.Length,name,IntPtr.Zero,new IntPtr(1),
                entry,target,4096,0,out code,out errors);
            string message=errors==null?"":Marshal.PtrToStringAnsi(errors.GetBufferPointer());
            if(hr<0) throw new Exception(entry+" "+target+": "+message+" ("+hr+")");
            return message;
        } finally {
            if(code!=null) Marshal.ReleaseComObject(code);
            if(errors!=null) Marshal.ReleaseComObject(errors);
        }
    }
}
'@
}
$root=Split-Path $PSScriptRoot -Parent
$include=(Join-Path $UnityEditor 'Data/Resources/CGIncludes/UnityCG.cginc').Replace('\','/')
$prefix="#define SHADER_API_D3D11 1`n#define SHADER_TARGET 30`n#define UNITY_VERSION 600007`n"
foreach($name in @('Cinematic','WetReflection','FogBeam')) {
    $path=Join-Path $root "Assets/Resources/Rendering/$name.shader"
    $source=Get-Content -LiteralPath $path -Raw
    $common=''
    if($source -match '(?s)CGINCLUDE(.*?)ENDCG') { $common=$Matches[1] }
    foreach($block in [regex]::Matches($source,'(?s)CGPROGRAM(.*?)ENDCG')) {
        $body=$block.Groups[1].Value
        $vertex=[regex]::Match($body,'#pragma\s+vertex\s+(\w+)').Groups[1].Value
        $fragment=[regex]::Match($body,'#pragma\s+fragment\s+(\w+)').Groups[1].Value
        $hlsl=$prefix+($common+"`n"+$body).Replace('"UnityCG.cginc"',('"'+$include+'"'))
        $hlsl=[regex]::Replace($hlsl,'(?m)^\s*#pragma[^\r\n]*','')
        foreach($stage in @(@($vertex,'vs_4_0'),@($fragment,'ps_4_0'))) {
            $compilerName=Join-Path $UnityEditor 'Data/Resources/CGIncludes/validation.hlsl'
            $warning=[D3DShaderCheck]::Compile($hlsl,$compilerName,$stage[0],$stage[1])
            Write-Output "$name $($stage[0]) $($stage[1]) OK"
            if($warning) { Write-Output $warning }
        }
    }
}
~~~

## Tools/export-graphics-source.ps1

~~~powershell
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$files=@(
    'Assets/Editor/BuiltinShaderAssets.cs',
    'Assets/Editor/GraphicsValidation.cs',
    'Assets/Editor/PbrTextureImporter.cs',
    'Assets/Scripts/Bootstrap.cs',
    'Assets/Scripts/CinematicRenderer.cs',
    'Assets/Scripts/GameManager.cs',
    'Assets/Scripts/GraphicsControls.cs',
    'Assets/Scripts/HUD.cs',
    'Assets/Scripts/OsmCityBuilder.cs',
    'Assets/Scripts/PlanarRoadReflection.cs',
    'Assets/Scripts/RoadsideInstances.cs',
    'Assets/Scripts/StreetLightPool.cs',
    'Assets/Scripts/TargetBeacon.cs',
    'Assets/Scripts/TrafficAI.cs',
    'Assets/Scripts/TrafficInstanceRenderer.cs',
    'Assets/Scripts/VehicleFactory.cs',
    'Assets/Scripts/VehicleLighting.cs',
    'Assets/Resources/Rendering/Cinematic.shader',
    'Assets/Resources/Rendering/FogBeam.shader',
    'Assets/Resources/Rendering/WetReflection.shader',
    'Tools/generate-pbr.ps1',
    'Tools/validate-d3d-shaders.ps1',
    'Tools/export-graphics-source.ps1'
)
$doc=[System.Text.StringBuilder]::new()
[void]$doc.AppendLine('# Graphics upgrade source')
[void]$doc.AppendLine()
[void]$doc.AppendLine('Complete source files as exported from the project. Unity materials, textures, metadata and player settings are stored in their native asset formats.')
foreach($file in $files){
    $language=if($file.EndsWith('.cs')){'csharp'}elseif($file.EndsWith('.shader')){'hlsl'}else{'powershell'}
    [void]$doc.AppendLine()
    [void]$doc.AppendLine("## $file")
    [void]$doc.AppendLine()
    [void]$doc.AppendLine("~~~$language")
    [void]$doc.AppendLine([System.IO.File]::ReadAllText((Join-Path $root $file)).TrimEnd())
    [void]$doc.AppendLine('~~~')
}
[System.IO.File]::WriteAllText((Join-Path $root 'GRAPHICS-CHANGED-SOURCE.md'),$doc.ToString(),[System.Text.UTF8Encoding]::new($false))
~~~
