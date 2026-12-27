using System.Collections.Generic;
using UnityEngine;

// Saddar high-graphics slice (pehla detailed area). Mall Road Saddar ke real
// lat/lng waypoints par detailed overlay: worn asphalt texture, patches,
// potholes, faded paint, footpaths, green/white kerb segments, shopfront
// buildings (shutter + fictional sign boards + awnings + AC units), hanging
// wires, street lights, rickshaw/cart props, parked cars, zebra crossing,
// traffic signal. Textures Assets/Resources/Textures mein locally generated
// procedural JPGs hain (license-safe, dekho ASSETS-LICENSES.md); ambientCG /
// Poly Haven CC0 textures se same naam par replace kar sakte ho.
// Mobile performance: shared materials, simple/no colliders on detail props.
public static class SaddarSlice
{
    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
    static System.Random rng = new System.Random(786);
    static readonly string[] shops = { "Pindi Chai Dhaba", "Raja Mobile Plaza", "Saddar Kiryana", "Burger Point", "City Pharmacy", "Fresh Bakery", "Auto Workshop", "Garments House", "Electronics City", "Tea Stall" };
    static readonly Color[] signCols = { new Color(0.85f,0.2f,0.15f), new Color(0.1f,0.45f,0.75f), new Color(0.1f,0.6f,0.3f), new Color(0.9f,0.55f,0.1f), new Color(0.55f,0.2f,0.65f) };
    static readonly Color[] wallCols = { Color.white, new Color(0.95f,0.88f,0.75f), new Color(0.85f,0.88f,0.9f), new Color(0.92f,0.8f,0.7f), new Color(0.8f,0.85f,0.78f) };

    static Material Tex(string name, Color tint, float tileX, float tileY, float smooth = 0.25f)
    {
        string key = name + tint + tileX + "x" + tileY;
        if (cache.TryGetValue(key, out var m)) return m;
        var tex = Resources.Load<Texture2D>("Textures/" + name);
        m = MatHelper.Textured(tex, tint, tileX, tileY, smooth);
        cache[key] = m; return m;
    }
    static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, Quaternion rot, bool collider = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
        go.transform.SetParent(parent, false); go.transform.position = pos;
        go.transform.rotation = rot; go.transform.localScale = size;
        go.GetComponent<Renderer>().material = mat;
        if (!collider) Object.Destroy(go.GetComponent<Collider>());
        return go;
    }
    static GameObject BoxC(Transform parent, string name, Vector3 pos, Vector3 size, Color c, Quaternion rot)
        => Box(parent, name, pos, size, MatHelper.Mat(c, 0.1f, 0.45f), rot);

    public static void Build(Transform parent, RoadNetwork net)
    {
        var root = new GameObject("SaddarSlice"); root.transform.SetParent(parent, false);
        // Mall Road Saddar waypoints (rawalpindi_roads.json walay hi)
        double[,] ll = { {33.590,73.038},{33.593,73.048},{33.596,73.056},{33.600,73.066},{33.604,73.076} };
        var pts = new List<Vector3>();
        for (int i = 0; i < ll.GetLength(0); i++) pts.Add(GeoConvert.ToWorld(ll[i,0], ll[i,1], net));
        const float W = 18f;
        for (int i = 0; i < pts.Count - 1; i++) Segment(root.transform, pts[i], pts[i+1], W);
        // Zebra crossing + traffic signal darmiyan walay junction par
        Zebra(root.transform, pts[2], (pts[3]-pts[2]).normalized, W);
        Signal(root.transform, pts[2] + new Vector3(6f,0,10f));

    }

    static void Segment(Transform root, Vector3 a, Vector3 b, float w)
    {
        Vector3 dir = (b-a).normalized, side = new Vector3(dir.z,0,-dir.x);
        float len = Vector3.Distance(a,b); Vector3 mid = (a+b)/2f;
        Quaternion rot = Quaternion.LookRotation(dir);
        // Dusty edges
        foreach (float sgn in new[]{-1f,1f})
            Box(root, "DustEdge", mid + side*sgn*(w/2f-0.7f) + Vector3.up*0.14f, new Vector3(1.4f,0.02f,len),
                MatHelper.Mat(new Color(0.55f,0.47f,0.35f),0f,0.1f), rot);
        // Faded centre + lane paint
        int dashes = Mathf.FloorToInt(len/7f);
        for (int d = 0; d < dashes; d++)
        {
            Vector3 dp = Vector3.Lerp(a,b,(d+0.5f)/Mathf.Max(1,dashes));
            Box(root, "FadedDash", dp + Vector3.up*0.15f, new Vector3(0.22f,0.02f,2.6f),
                MatHelper.Mat(new Color(0.9f,0.82f,0.45f),0f,0.2f), rot);
            foreach (float lx in new[]{-w/4f, w/4f})
                Box(root, "LanePaint", dp + side*lx + Vector3.up*0.14f, new Vector3(0.14f,0.02f,2.2f),
                    MatHelper.Mat(new Color(0.85f,0.85f,0.82f),0f,0.2f), rot);
        }
        // Patches + potholes
        for (int i = 0; i < len/22f; i++)
        {
            Vector3 p = Vector3.Lerp(a,b,(float)rng.NextDouble()) + side*(float)(rng.NextDouble()-0.5)*w*0.7f;
            Box(root, "RoadPatch", p + Vector3.up*0.135f, new Vector3(2.5f+(float)rng.NextDouble()*3f,0.02f,3f+(float)rng.NextDouble()*4f),
                MatHelper.Mat(new Color(0.13f,0.13f,0.14f),0f,0.15f), rot);
            if (rng.NextDouble() < 0.6)
            {
                var hole = GameObject.CreatePrimitive(PrimitiveType.Cylinder); hole.name = "Pothole";
                hole.transform.SetParent(root,false); hole.transform.position = p + side*2f + Vector3.up*0.13f;
                hole.transform.localScale = new Vector3(1.1f,0.03f,1.1f);
                hole.GetComponent<Renderer>().material = MatHelper.Mat(new Color(0.07f,0.07f,0.08f),0f,0.1f);
                Object.Destroy(hole.GetComponent<Collider>());
            }
        }
        // Footpaths + alternating green/white kerb segments
        foreach (float sgn in new[]{-1f,1f})
        {
            int paths = Mathf.Max(1,Mathf.CeilToInt(len/7f));
            var cityPath = root.GetComponentInParent<CityGenerator>();
            for (int j=0;j<paths;j++)
            {
                Vector3 p = Vector3.Lerp(a,b,(j+0.5f)/paths)+side*sgn*(w/2f+2.3f);
                if (cityPath && !cityPath.RoadClearExcept(p,1.8f,a,b)) continue;
                Box(root,"SaddarFootpath",p+Vector3.up*0.16f,new Vector3(3.6f,0.32f,len/paths),
                    Tex("concrete_pavement",Color.white,1,len/paths/7f),rot);
            }
            int segs = Mathf.Max(1, Mathf.CeilToInt(len/8f));
            for (int sIdx = 0; sIdx < segs; sIdx++)
            {
                Vector3 kp = Vector3.Lerp(a,b,(sIdx+0.5f)/Mathf.Max(1,segs)) + side*sgn*(w/2f+0.35f);
                var city = root.GetComponentInParent<CityGenerator>();
                if (city && !city.RoadClearExcept(kp,0.4f,a,b)) continue;
                Box(root, "KerbSeg", kp + Vector3.up*0.22f, new Vector3(0.7f,0.44f,len/segs),
                    MatHelper.Mat(sIdx%2==0 ? new Color(0.08f,0.5f,0.22f) : Color.white,0f,0.3f), rot, false);
            }
        }
        // Speed breaker (yellow/black stripes) har segment mein ek
        SpeedBreaker(root, mid, dir, w);
        // Shopfront buildings, props, lights, wires
        int shopsCount = Mathf.FloorToInt(len/20f);
        for (int i = 0; i < shopsCount; i++)
            foreach (float sgn in new[]{-1f,1f})
            {
                Vector3 basePos = Vector3.Lerp(a,b,(i+0.5f)/Mathf.Max(1,shopsCount)) + side*sgn*(w/2f+12.5f);
                var city = root.GetComponentInParent<CityGenerator>();
                if (city && !city.RoadClear(basePos, 12f)) continue;
                ShopBuilding(root, basePos, -side*sgn, dir);
                if (rng.NextDouble() < 0.4) Tree(root, basePos - side*sgn*7.5f + dir*7f);
                if (rng.NextDouble() < 0.35) ParkedCar(root, basePos - side*sgn*6.8f - dir*6f, rot);
                if (rng.NextDouble() < 0.22) Rickshaw(root, basePos - side*sgn*6.5f + dir*3f, rot);
                if (rng.NextDouble() < 0.25) Cart(root, basePos - side*sgn*5.2f, rot);
            }
        int lights = Mathf.FloorToInt(len/38f);
        Vector3 prevPole = Vector3.zero; bool havePrev = false;
        for (int i = 0; i < lights; i++)
        {
            float sgn = i%2==0 ? 1f : -1f;
            Vector3 pos = Vector3.Lerp(a,b,(i+0.5f)/Mathf.Max(1,lights)) + side*sgn*(w/2f+1.2f);
            StreetLight(root, pos, -side*sgn);
            if (havePrev) Wire(root, prevPole + Vector3.up*7.6f, pos + Vector3.up*7.6f);
            prevPole = pos; havePrev = true;
        }
    }

    static void ShopBuilding(Transform root, Vector3 pos, Vector3 facing, Vector3 dir)
    {
        float h = 10f + (float)rng.NextDouble()*16f;
        Quaternion rot = Quaternion.LookRotation(facing);
        var wall = Tex("building_facade", wallCols[rng.Next(wallCols.Length)], 1.6f, h/9f, 0.35f);
        Box(root, "SaddarBuilding", pos + Vector3.up*h/2f, new Vector3(17f,h,14f), wall, rot, false);
        // Parapet + water tank (Pakistani rooftop feel)
        BoxC(root, "Parapet", pos + Vector3.up*(h+0.35f), new Vector3(17.4f,0.7f,14.4f), new Color(0.6f,0.57f,0.52f), rot);
        var tank = GameObject.CreatePrimitive(PrimitiveType.Cylinder); tank.name = "WaterTank";
        tank.transform.SetParent(root,false); tank.transform.position = pos + dir*4f + Vector3.up*(h+1.1f);
        tank.transform.localScale = new Vector3(1.6f,1.1f,1.6f);
        tank.GetComponent<Renderer>().material = MatHelper.Mat(Color.black,0.1f,0.5f);
        Object.Destroy(tank.GetComponent<Collider>());
        // Ground-floor shop: shutter, sign board, awning
        Vector3 front = pos + facing*7.1f;
        Box(root, "ShopShutter", front + Vector3.up*1.7f, new Vector3(7f,3.4f,0.15f),
            Tex("shop_shutter", Color.white, 2f, 1.4f, 0.5f), rot);
        Color sc = signCols[rng.Next(signCols.Length)];
        Box(root, "SignBoard", front + facing*0.25f + Vector3.up*4.3f, new Vector3(9f,1.3f,0.25f),
            MatHelper.Emissive(sc, 0.55f), rot);
        var sign = new GameObject("ShopName"); sign.transform.SetParent(root,false);
        sign.transform.position = front + facing*0.45f + Vector3.up*4.3f;
        sign.transform.rotation = Quaternion.LookRotation(-facing); // TextMesh -Z se readable; road ki taraf munh
        var tm = sign.AddComponent<TextMesh>();
        tm.text = shops[rng.Next(shops.Length)]; tm.fontSize = 64; tm.characterSize = 0.085f;
        tm.anchor = TextAnchor.MiddleCenter; tm.color = Color.white;
        var font = MatHelper.BuiltinFont();
        if (font) { tm.font = font; WorldSign.Attach(sign, font); }
        var awn = BoxC(root, "Awning", front + facing*1.1f + Vector3.up*3.65f, new Vector3(8f,0.08f,2.4f), sc, rot);
        awn.transform.rotation = rot * Quaternion.Euler(18f,0,0);
        // AC outdoor units + hanging sign
        for (int i = 0; i < 2; i++)
            BoxC(root, "ACUnit", front + dir*(i==0?-5f:5f) + Vector3.up*(5.5f+i*2.6f), new Vector3(1.1f,0.8f,0.45f),
                new Color(0.82f,0.84f,0.86f), rot);
    }

    static void StreetLight(Transform root, Vector3 pos, Vector3 facing)
    {
        Quaternion rot = Quaternion.LookRotation(facing);
        BoxC(root, "LightPole", pos + Vector3.up*3.8f, new Vector3(0.18f,7.6f,0.18f), new Color(0.3f,0.3f,0.32f), rot);
        BoxC(root, "LightArm", pos + facing*1.1f + Vector3.up*7.55f, new Vector3(0.14f,0.14f,2.4f), new Color(0.3f,0.3f,0.32f), rot);
        Box(root, "LightHead", pos + facing*2.2f + Vector3.up*7.45f, new Vector3(0.45f,0.18f,0.9f),
            MatHelper.Emissive(new Color(1f,0.9f,0.6f), 1.1f), rot);
    }
    static void Wire(Transform root, Vector3 a, Vector3 b)
    {
        var go = new GameObject("HangingWire"); go.transform.SetParent(root,false);
        var lr = go.AddComponent<LineRenderer>();
        lr.material = MatHelper.Mat(new Color(0.08f,0.08f,0.09f),0f,0.3f);
        lr.startWidth = lr.endWidth = 0.035f; lr.positionCount = 9; lr.useWorldSpace = true;
        for (int i = 0; i < 9; i++)
        {
            float t = i/8f;
            Vector3 p = Vector3.Lerp(a,b,t); p.y -= Mathf.Sin(t*Mathf.PI)*1.1f; // sag
            lr.SetPosition(i,p);
        }
    }
    static void SpeedBreaker(Transform root, Vector3 pos, Vector3 dir, float w)
    {
        Quaternion rot = Quaternion.LookRotation(dir);
        int stripes = 9;
        for (int i = 0; i < stripes; i++)
        {
            float off = -w/2f + (i+0.5f)*(w/stripes);
            Vector3 side = new Vector3(dir.z,0,-dir.x);
            var sb = GameObject.CreatePrimitive(PrimitiveType.Cylinder); sb.name = "SaddarSpeedBreaker";
            sb.transform.SetParent(root,false);
            sb.transform.position = pos + side*off + Vector3.up*0.10f;
            sb.transform.rotation = rot * Quaternion.Euler(0,0,90);
            sb.transform.localScale = new Vector3(0.6f, w/stripes/2f, 0.6f);
            Object.Destroy(sb.GetComponent<Collider>());
            sb.GetComponent<Renderer>().material = MatHelper.Mat(i%2==0 ? new Color(0.92f,0.75f,0.12f) : new Color(0.1f,0.1f,0.1f),0f,0.35f);
        }
    }
    static void Zebra(Transform root, Vector3 pos, Vector3 dir, float w)
    {
        Quaternion rot = Quaternion.LookRotation(dir);
        Vector3 side = new Vector3(dir.z,0,-dir.x);
        for (int i = 0; i < 7; i++)
            Box(root, "ZebraStripe", pos + side*(-w/2f+1.6f+i*(w-3.2f)/6f) + Vector3.up*0.15f,
                new Vector3(1.1f,0.02f,3.6f), MatHelper.Mat(new Color(0.88f,0.88f,0.85f),0f,0.25f), rot);
    }
    static void Signal(Transform root, Vector3 pos)
    {
        BoxC(root, "SignalPole", pos + Vector3.up*2.6f, new Vector3(0.16f,5.2f,0.16f), new Color(0.25f,0.25f,0.27f), Quaternion.identity);
        BoxC(root, "SignalBox", pos + Vector3.up*5.1f, new Vector3(0.45f,1.25f,0.35f), Color.black, Quaternion.identity);
        Color[] cols = { new Color(0.9f,0.1f,0.1f), new Color(0.95f,0.7f,0.1f), new Color(0.1f,0.85f,0.25f) };
        for (int i = 0; i < 3; i++)
            Box(root, "SignalLamp", pos + new Vector3(0, 5.5f-i*0.4f, -0.2f), new Vector3(0.26f,0.26f,0.06f),
                MatHelper.Emissive(cols[i], i==2 ? 1.8f : 0.35f), Quaternion.identity);
    }
    static void Tree(Transform root, Vector3 pos)
    {
        BoxC(root, "Trunk", pos + Vector3.up*1.4f, new Vector3(0.4f,2.8f,0.4f), new Color(0.38f,0.27f,0.17f), Quaternion.identity);
        for (int i = 0; i < 3; i++)
        {
            var top = GameObject.CreatePrimitive(PrimitiveType.Sphere); top.name = "TreeCanopy";
            top.transform.SetParent(root,false);
            top.transform.position = pos + new Vector3((i-1)*0.9f, 3.6f + (i==1?0.7f:0f), (i%2)*0.7f-0.35f);
            top.transform.localScale = Vector3.one*(2.4f - i*0.35f);
            top.GetComponent<Renderer>().material = MatHelper.Mat(new Color(0.16f,0.42f,0.18f),0f,0.25f);
            Object.Destroy(top.GetComponent<Collider>());
        }
    }
    static void ParkedCar(Transform root, Vector3 pos, Quaternion rot)
    {
        var car = new GameObject("ParkedCar"); car.transform.SetParent(root,false);
        car.transform.position = pos; car.transform.rotation = rot;
        Color paint = new Color((float)rng.NextDouble()*0.7f+0.2f,(float)rng.NextDouble()*0.7f+0.2f,(float)rng.NextDouble()*0.7f+0.2f);
        MatHelper.Detail(car.transform, "Body", new Vector3(0,0.55f,0), new Vector3(1.5f,0.62f,3.45f), paint, 0.55f, 0.75f);
        MatHelper.Detail(car.transform, "Cabin", new Vector3(0,1.02f,-0.15f), new Vector3(1.32f,0.48f,1.7f), new Color(0.08f,0.14f,0.22f), 0.85f, 0.92f);
        MatHelper.Detail(car.transform, "Roof", new Vector3(0,1.29f,-0.15f), new Vector3(1.26f,0.06f,1.6f), paint, 0.55f, 0.8f);
        foreach (float sx in new[]{-0.66f,0.66f}) foreach (float sz in new[]{1.05f,-1.05f})
            MatHelper.Cyl(car.transform, "Wheel", new Vector3(sx,0.31f,sz), new Vector3(0.62f,0.16f,0.62f),
                new Color(0.05f,0.05f,0.06f), new Vector3(0,0,90f), 0f, 0.25f);
        foreach (float sx in new[]{-0.5f,0.5f})
        {
            MatHelper.Detail(car.transform, "Headlight", new Vector3(sx,0.64f,1.74f), new Vector3(0.34f,0.16f,0.04f),
                new Color(1f,0.96f,0.78f), 0.2f, 0.8f, default(Vector3), true);
            MatHelper.Detail(car.transform, "TailLight", new Vector3(sx,0.66f,-1.74f), new Vector3(0.34f,0.15f,0.04f),
                new Color(0.85f,0.06f,0.06f), 0.2f, 0.8f, default(Vector3), true);
        }
        var col = car.AddComponent<BoxCollider>(); col.center = new Vector3(0,0.6f,0); col.size = new Vector3(1.5f,1.2f,3.45f);
    }
    static void Rickshaw(Transform root, Vector3 pos, Quaternion rot)
    {
        var r = new GameObject("RickshawProp"); r.transform.SetParent(root,false);
        r.transform.position = pos; r.transform.rotation = rot;
        Color green = new Color(0.08f,0.55f,0.28f);
        MatHelper.Detail(r.transform, "Cabin", new Vector3(0,0.95f,-0.25f), new Vector3(1.25f,1.15f,1.5f), green, 0.3f, 0.6f);
        MatHelper.Detail(r.transform, "Canopy", new Vector3(0,1.62f,-0.25f), new Vector3(1.35f,0.1f,1.7f), new Color(0.12f,0.12f,0.13f));
        MatHelper.Detail(r.transform, "Front", new Vector3(0,0.75f,0.85f), new Vector3(0.85f,0.95f,0.55f), green, 0.3f, 0.6f);
        MatHelper.Detail(r.transform, "Windscreen", new Vector3(0,1.18f,1.05f), new Vector3(0.75f,0.5f,0.04f),
            new Color(0.1f,0.18f,0.26f), 0.85f, 0.92f, new Vector3(-14f,0,0));
        MatHelper.Cyl(r.transform, "Headlight", new Vector3(0,0.78f,1.16f), new Vector3(0.24f,0.05f,0.24f),
            new Color(1f,0.96f,0.78f), new Vector3(90f,0,0), 0.2f, 0.8f);
        MatHelper.Cyl(r.transform, "WheelF", new Vector3(0,0.28f,1.0f), new Vector3(0.56f,0.09f,0.56f),
            new Color(0.05f,0.05f,0.06f), new Vector3(0,0,90f), 0f, 0.25f);
        foreach (float sx in new[]{-0.58f,0.58f})
            MatHelper.Cyl(r.transform, "WheelR", new Vector3(sx,0.28f,-0.75f), new Vector3(0.56f,0.09f,0.56f),
                new Color(0.05f,0.05f,0.06f), new Vector3(0,0,90f), 0f, 0.25f);
        var col = r.AddComponent<BoxCollider>(); col.center = new Vector3(0,0.8f,0); col.size = new Vector3(1.3f,1.6f,2.3f);
    }
    static void Cart(Transform root, Vector3 pos, Quaternion rot)
    {
        var c = new GameObject("FruitCartProp"); c.transform.SetParent(root,false);
        c.transform.position = pos; c.transform.rotation = rot;
        MatHelper.Detail(c.transform, "Deck", new Vector3(0,0.85f,0), new Vector3(2.2f,0.18f,1.3f), new Color(0.5f,0.34f,0.18f));
        for (int i = 0; i < 12; i++)
        {
            var f = GameObject.CreatePrimitive(PrimitiveType.Sphere); f.name = "Fruit";
            f.transform.SetParent(c.transform,false);
            f.transform.localPosition = new Vector3(-0.85f+(i%6)*0.34f, 1.08f+(i/6)*0.16f, (i%2)*0.5f-0.25f);
            f.transform.localScale = Vector3.one*0.3f;
            f.GetComponent<Renderer>().material = MatHelper.Mat(i%3==0 ? new Color(0.85f,0.15f,0.12f) : new Color(0.95f,0.55f,0.08f),0f,0.45f);
            Object.Destroy(f.GetComponent<Collider>());
        }
        foreach (float sx in new[]{-0.85f,0.85f})
            MatHelper.Cyl(c.transform, "CartWheel", new Vector3(sx,0.42f,0), new Vector3(0.84f,0.07f,0.84f),
                new Color(0.25f,0.2f,0.15f), new Vector3(0,0,90f));
        MatHelper.Detail(c.transform, "UmbrellaPole", new Vector3(0,1.9f,0), new Vector3(0.06f,2.2f,0.06f), new Color(0.35f,0.3f,0.25f));
        var umb = GameObject.CreatePrimitive(PrimitiveType.Cylinder); umb.name = "Umbrella";
        umb.transform.SetParent(c.transform,false); umb.transform.localPosition = new Vector3(0,3.05f,0);
        umb.transform.localScale = new Vector3(2.6f,0.12f,2.6f);
        umb.GetComponent<Renderer>().material = MatHelper.Mat(new Color(0.85f,0.25f,0.2f),0f,0.5f);
        Object.Destroy(umb.GetComponent<Collider>());
    }
}
