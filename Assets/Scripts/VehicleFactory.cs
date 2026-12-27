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
        new VehicleProfile{id="mehran",displayName="Golf MK7 GTI Taxi",isBike=false,mass=715,engineTorque=340,topSpeedKmh=120,grip=1.15f,brakeTorque=900,steerAngle=34,gearRatios=new[]{3.4f,2.1f,1.4f,1.0f},finalDrive=3.8f,color=new Color(0.9f,0.9f,0.88f),price=0,bodySize=new Vector3(1.68f,1.35f,3.9f),wheelRadius=0.30f},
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
        GameObject imported=null;
        bool useImported=p.id=="mehran" && ImportedGolfVisual.TryLoad(out imported);
        if(useImported) ImportedGolfVisual.BuildBody(imported,p,body.transform);
        else if (p.isBike) BuildBike(p, body.transform, s);
        else BuildCar(p, body.transform, s);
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
        if(useImported)
            for(int i=0;i<positions.Length;i++) positions[i]=ImportedGolfVisual.WheelPosition(imported,p,i);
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
            visuals[i] = useImported ? ImportedGolfVisual.BuildWheel(imported,p,root.transform,i) : BuildWheelVisual(root.transform,p,i);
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
