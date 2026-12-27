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
