using UnityEngine;
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public GameObject Player; public PassengerSystem Passengers; public CityGenerator City; public NavigationSystem Navigation;
    public PlayerOnFoot OnFootSystem; public PedestrianSystem Pedestrians;
    CameraFollow camFollow; Vector3 spawnPos; Quaternion spawnRot;
    // True while the character is out of the vehicle (or getting out).
    public bool OnFoot => OnFootSystem && OnFootSystem.IsOnFoot;
    // Streaming/traffic/NPCs follow the character on foot, vehicle otherwise.
    public Vector3 FocusPosition => OnFoot && OnFootSystem.Character
        ? OnFootSystem.Character.position
        : Player ? Player.transform.position
        : City ? GeoConvert.ToWorld(33.59784, 73.05148, City.Network) : Vector3.zero;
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
        // 50 Hz physics on Android (was ~62 Hz): same feel, fewer solver
        // steps per frame on mobile. Editor/desktop keeps 60 Hz.
        Time.fixedDeltaTime = Application.isMobilePlatform && !Application.isEditor ? 0.02f : 0.0167f;
        Physics.defaultSolverIterations = 10; Physics.defaultSolverVelocityIterations = 4;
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
        // Stage 1: Murree Road corridor (metro, stations, boards, stalls).
        MurreeCorridor.Build(city.transform, city);
        // Stages 2-4: Saddar bazaar, Chakri Road, Old Airport/Chaklala detail.
        DistrictDetail.Build(city.transform, city);
        // Distant city cells/signs stream in only near the player (mobile).
        gameObject.AddComponent<CityStreaming>().Init(city.transform);
        var traffic = gameObject.AddComponent<TrafficAI>(); traffic.Init(city, 42);
        gameObject.AddComponent<TrafficInstanceRenderer>().Init(traffic,cam,cam.GetComponent<CinematicRenderer>());
        OnFootSystem = gameObject.AddComponent<PlayerOnFoot>();
        Pedestrians = gameObject.AddComponent<PedestrianSystem>();
        Pedestrians.Init(city, cam, cam.GetComponent<CinematicRenderer>(), traffic);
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
        OnFootSystem?.AttachVehicle(Player, p);
        camFollow.SetTarget(Player.transform);
        HUD.Instance?.RefreshMode();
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
        OnFootSystem?.OnVehicleReset();
        camFollow?.SnapBehind();
        HUD.Instance?.ShowMessage("Vehicle reset on the nearest road.");
    }
    public void CycleCamera()
    {
        if (OnFoot) { HUD.Instance?.ShowMessage("On-foot camera. Enter the vehicle for driving views."); return; }
        if (camFollow) HUD.Instance?.ShowMessage(camFollow.CycleMode());
    }
    public void ToggleEnterExit() => OnFootSystem?.Toggle();
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R)) ResetCar(); // screen par RESET CAR button bhi hai
        if (Input.GetKeyDown(KeyCode.H)) SoundManager.Instance?.Horn();
        if (Input.GetKeyDown(KeyCode.C)) CycleCamera(); // Front/Chase/Hood/Cockpit
    }
}
