# Complete changed source

## Assets/Scripts/CityGenerator.cs

~~~csharp
using System.Collections.Generic;
using UnityEngine;

// Builds Rawalpindi-inspired city from REAL road layout data:
// Assets/Resources/rawalpindi_roads.json holds named roads as lat/lng polylines
// (approximate real coordinates). Replace/extend that JSON with exact OpenStreetMap
// geometry (Overpass Turbo GeoJSON export) for every-street accuracy. See guide.
// OSM data is (c) OpenStreetMap contributors, ODbL - keep attribution in credits.
public class CityGenerator : MonoBehaviour
{
    public RoadNetwork Network; public List<Vector3> RoadPoints = new List<Vector3>();
    public List<Vector3[]> RoadSegments = new List<Vector3[]>();
    System.Random rng = new System.Random(61);
    string[] shopNames = { "Chai Dhaba", "Mobile Zone", "Kiryana Store", "Burger Point", "Garments", "Pharmacy", "Bakery", "Auto Workshop", "Tea Stall", "Electronics" };
    Color[] buildingColors = { new Color(0.85f,0.78f,0.66f), new Color(0.75f,0.72f,0.68f), new Color(0.88f,0.82f,0.74f), new Color(0.7f,0.62f,0.55f), new Color(0.8f,0.75f,0.7f) };

    public void Generate()
    {
        var txt = Resources.Load<TextAsset>("rawalpindi_osm") ?? Resources.Load<TextAsset>("rawalpindi_roads");
        Network = txt ? JsonUtility.FromJson<RoadNetwork>(txt.text) : Fallback();
        if (Network == null) Network = Fallback();
        if (Network.roads == null) Network.roads = new RoadDef[0];
        if (Network.areas == null) Network.areas = new AreaDef[0];
        // Ground
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.name = "Ground";
        ground.transform.localScale = new Vector3(1600, 1, 1600);
        ground.GetComponent<Renderer>().material = MatHelper.Mat(new Color(0.45f,0.5f,0.38f));
        RoadPoints.Clear(); RoadSegments.Clear();
        foreach (var road in Network.roads)
        {
            if (road?.points == null) continue;
            for (int i = 0; i < road.points.Length; i++)
            {
                var p = road.points[i];
                Vector3 a = GeoConvert.ToWorld(p.lat,p.lng,Network);
                RoadPoints.Add(a);
                if (i == 0) continue;
                var q = road.points[i-1];
                Vector3 b = GeoConvert.ToWorld(q.lat,q.lng,Network);
                if ((a-b).sqrMagnitude > 1f) RoadSegments.Add(new[]{b,a});
            }
        }
        if (Network.isOsm)
        {
            OsmCityBuilder.Build(transform,Network);
            return;
        }
        foreach (var road in Network.roads)
            if (road?.points != null) BuildRoad(road);
        SaddarSlice.Build(transform, Network); // high-graphics Saddar slice overlay
        // Area names remain available to navigation. Floating world labels are omitted.
        RemoveRoadsideIntrusions();
        CityBatcher.Combine(transform);
    }
    [ContextMenu("Audit road lanes (Play Mode)")]
    public void AuditRoadLanes()
    {
        if (!Application.isPlaying || Network == null)
        {
            Debug.LogWarning("Run this audit in Play Mode after city generation.");
            return;
        }
        Physics.SyncTransforms();
        int samples = 0, blocked = 0;
        foreach (var road in Network.roads)
        {
            if (road?.points == null) continue;
            for (int i=1;i<road.points.Length;i++)
            {
                var p = road.points[i-1]; var q = road.points[i];
                Vector3 a = GeoConvert.ToWorld(p.lat,p.lng,Network);
                Vector3 b = GeoConvert.ToWorld(q.lat,q.lng,Network);
                Vector3 d = b-a;
                if (d.sqrMagnitude < 1f) continue;
                Quaternion rot = Quaternion.LookRotation(d);
                int n = Mathf.CeilToInt(d.magnitude/5f);
                for (int j=0;j<n;j++)
                {
                    Vector3 c = Vector3.Lerp(a,b,(j+0.5f)/n)+Vector3.up*0.85f;
                    samples++;
                    foreach (var col in Physics.OverlapBox(c,new Vector3(Mathf.Max(0.1f,road.width*0.5f-0.3f),0.6f,0.4f),rot,~0,QueryTriggerInteraction.Ignore))
                    {
                        if (col.name=="OSM road cell" || col.name.EndsWith(" Surface") || col.attachedRigidbody || col.gameObject.name == "Ground") continue;
                        blocked++;
                        Debug.LogWarning("Road obstruction on " + road.name + " at " + c + ": " + col.name,col);
                        break;
                    }
                }
            }
        }
        Debug.Log("Road lane audit: " + samples + " samples, " + blocked + " obstructed.");
    }

    RoadNetwork Fallback() => new RoadNetwork { originLat = 33.595, originLng = 73.055, worldScale = 0.35f, roads = new RoadDef[0], areas = new AreaDef[0] };

    void RemoveRoadsideIntrusions()
    {
        Physics.SyncTransforms();
        foreach (var col in GetComponentsInChildren<Collider>(true))
        {
            if (!col || col is MeshCollider) continue;
            Bounds b = col.bounds;
            Vector3 p = b.center; p.y = 0;
            float radius = new Vector2(b.extents.x,b.extents.z).magnitude;
            if (col is BoxCollider box)
            {
                Vector3 size = Vector3.Scale(box.size,box.transform.lossyScale);
                radius = new Vector2(size.x,size.z).magnitude*0.5f;
            }
            if (radius <= 0 || RoadClear(p,radius)) continue;
            col.enabled = false;
            Destroy(col);
        }
    }
    public bool RoadClear(Vector3 point, float radius)
    {
        foreach (var road in Network.roads)
        {
            if (road?.points == null) continue;
            for (int i = 1; i < road.points.Length; i++)
            {
                var p = road.points[i-1]; var q = road.points[i];
                Vector3 a = GeoConvert.ToWorld(p.lat,p.lng,Network);
                Vector3 b = GeoConvert.ToWorld(q.lat,q.lng,Network);
                Vector3 ab = b-a;
                float t = Mathf.Clamp01(Vector3.Dot(point-a,ab)/Mathf.Max(0.001f,ab.sqrMagnitude));
                if ((point-(a+ab*t)).sqrMagnitude < Mathf.Pow(road.width*0.5f+radius,2)) return false;
            }
        }
        return true;
    }
    public bool RoadClearExcept(Vector3 point, float radius, Vector3 start, Vector3 end)
    {
        foreach (var road in Network.roads)
        {
            if (road?.points == null) continue;
            for (int i=1; i<road.points.Length; i++)
            {
                var p = road.points[i-1]; var q = road.points[i];
                Vector3 a = GeoConvert.ToWorld(p.lat,p.lng,Network);
                Vector3 b = GeoConvert.ToWorld(q.lat,q.lng,Network);
                if ((a-start).sqrMagnitude < 0.01f && (b-end).sqrMagnitude < 0.01f) continue;
                Vector3 ab = b-a;
                float t = Mathf.Clamp01(Vector3.Dot(point-a,ab)/Mathf.Max(0.001f,ab.sqrMagnitude));
                if ((point-(a+ab*t)).sqrMagnitude < Mathf.Pow(road.width*0.5f+radius,2)) return false;
            }
        }
        return true;
    }
    void RoadSurface(List<Vector3> points, float width, string roadName)
    {
        if (points.Count < 2) return;
        var vertices = new List<Vector3>(); var uv = new List<Vector2>(); var triangles = new List<int>();
        float distance = 0;
        for (int i=0; i<points.Count; i++)
        {
            Vector3 before = i > 0 ? (points[i]-points[i-1]).normalized : (points[1]-points[0]).normalized;
            Vector3 after = i+1 < points.Count ? (points[i+1]-points[i]).normalized : before;
            Vector3 sideA = new Vector3(before.z,0,-before.x);
            Vector3 sideB = new Vector3(after.z,0,-after.x);
            Vector3 side = (sideA+sideB).normalized;
            if (side.sqrMagnitude < 0.01f) side = sideB;
            float miter = Mathf.Min(width, width*0.5f / Mathf.Max(0.5f, Vector3.Dot(side,sideB)));
            if (i > 0) distance += Vector3.Distance(points[i-1],points[i]);
            Vector3 c = points[i]+Vector3.up*0.13f;
            vertices.Add(c-side*miter); vertices.Add(c+side*miter);
            uv.Add(new Vector2(0,distance/7f)); uv.Add(new Vector2(width/7f,distance/7f));
            if (i == 0) continue;
            int k = i*2;
            triangles.Add(k-2); triangles.Add(k); triangles.Add(k-1);
            triangles.Add(k-1); triangles.Add(k); triangles.Add(k+1);
        }
        var mesh = new Mesh { name = roadName+" Surface" };
        mesh.SetVertices(vertices); mesh.SetUVs(0,uv); mesh.SetTriangles(triangles,0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var go = new GameObject(roadName+" Surface"); go.transform.SetParent(transform,false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var tex = Resources.Load<Texture2D>("Textures/asphalt_worn");
        go.AddComponent<MeshRenderer>().sharedMaterial = MatHelper.Textured(tex,new Color(0.85f,0.85f,0.88f),1,1);
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
    }
    void BuildRoad(RoadDef road)
    {
        var pts = new List<Vector3>();
        foreach (var p in road.points) { var w = GeoConvert.ToWorld(p.lat, p.lng, Network); pts.Add(w); }
        RoadSurface(pts, road.width, road.name);
        for (int i = 0; i < pts.Count - 1; i++)
        {
            Vector3 a = pts[i], b = pts[i + 1]; Vector3 mid = (a + b) / 2f; float len = Vector3.Distance(a, b);

            if (len < 1f) continue;
            if (road.name == "Mall Road Saddar") continue;
            // Centre dashes
            int dashes = Mathf.FloorToInt(len / 12f);
            for (int d = 0; d < dashes; d++)
            {
                Vector3 dp = Vector3.Lerp(a, b, (d + 0.5f) / Mathf.Max(1, dashes));
                var dash = MatHelper.Box(transform, "Dash", dp + Vector3.up * 0.15f, new Vector3(0.25f, 0.02f, 3f), new Color(0.95f,0.85f,0.3f));
                dash.transform.rotation = Quaternion.LookRotation(b - a); Destroy(dash.GetComponent<Collider>());
            }
            RoadFurniture(a, b, road.width);
            BuildingsAlong(a, b, road.width);
            StreetLights(a, b, road.width);
            // Pakistani speed breaker every ~180m on smaller roads
            if (road.width <= 14f && len > 60f && rng.NextDouble() < 0.6) SpeedBreaker(mid, b - a, road.width);
            if (road.name.Contains("Murree")) MetroPillars(a, b, road.width);
        }
    }

    void RoadFurniture(Vector3 a, Vector3 b, float w)
    {
        Vector3 dir = (b - a).normalized; Vector3 side = new Vector3(dir.z, 0, -dir.x);
        float len = Vector3.Distance(a, b); Vector3 mid = (a + b) / 2f;
        int count = Mathf.Max(1,Mathf.CeilToInt(len/7f));
        foreach (float sign in new[]{-1f,1f})
            for (int i=0; i<count; i++)
            {
                Vector3 c = Vector3.Lerp(a,b,(i+0.5f)/count);
                Vector3 k = c+side*sign*(w/2f+0.35f);
                if (!RoadClearExcept(k,0.4f,a,b)) continue;
                var kerb = MatHelper.Box(transform,"Kerb",k+Vector3.up*0.18f,
                    new Vector3(0.7f,0.36f,len/count),i%2==0 ? new Color(0.1f,0.55f,0.25f) : Color.white);
                kerb.transform.rotation = Quaternion.LookRotation(dir);
                Destroy(kerb.GetComponent<Collider>());
                var path = MatHelper.Box(transform,"Footpath",c+side*sign*(w/2f+2.2f)+Vector3.up*0.1f,
                    new Vector3(3f,0.2f,len/count),new Color(0.62f,0.6f,0.56f));
                path.transform.rotation = Quaternion.LookRotation(dir);
                Destroy(path.GetComponent<Collider>());
            }
        // Occasional traffic cones and a simple fruit cart near the kerb.
        if (rng.NextDouble() < 0.45)
        {
            Vector3 p = Vector3.Lerp(a, b, 0.3f) + side * (w / 2f + 1.2f);
            for (int i = 0; i < 3; i++)
            {
                var cone = GameObject.CreatePrimitive(PrimitiveType.Cylinder); cone.name = "TrafficCone";
                cone.transform.SetParent(transform, false); cone.transform.position = p + dir * i * 2f + Vector3.up * 0.45f;
                cone.transform.localScale = new Vector3(0.55f, 0.45f, 0.55f);
                Destroy(cone.GetComponent<Collider>());
                cone.GetComponent<Renderer>().material = MatHelper.Mat(new Color(0.95f,0.4f,0.05f));
            }
        }
        if (rng.NextDouble() < 0.35)
        {
            Vector3 p = Vector3.Lerp(a, b, 0.7f) + side * (w / 2f + 2.4f);
            var cart = MatHelper.Box(transform, "FruitCart", p + Vector3.up * 0.8f, new Vector3(2.2f, 0.25f, 1.3f), new Color(0.55f,0.35f,0.18f));
            cart.transform.rotation = Quaternion.LookRotation(dir); Destroy(cart.GetComponent<Collider>());
            var fruit = MatHelper.Box(transform, "Fruit", p + Vector3.up * 1.15f, new Vector3(2f, 0.45f, 1.1f), new Color(0.95f,0.55f,0.1f));
            fruit.transform.rotation = Quaternion.LookRotation(dir); Destroy(fruit.GetComponent<Collider>());
        }
    }
    void BuildingsAlong(Vector3 a, Vector3 b, float roadWidth)
    {
        Vector3 dir = (b - a).normalized; Vector3 side = new Vector3(dir.z, 0, -dir.x);
        float len = Vector3.Distance(a, b); int count = Mathf.FloorToInt(len / 34f);
        for (int i = 0; i < count; i++)
        {
            foreach (float sgn in new[]{-1f, 1f})
            {
                if (rng.NextDouble() < 0.25) continue;
                float h = 8f + (float)rng.NextDouble() * 26f;
                Vector3 pos = Vector3.Lerp(a, b, (i + 0.5f) / Mathf.Max(1, count)) + side * sgn * (roadWidth / 2f + 13f);
                if (!RoadClear(pos, 12f)) continue;
                var col = buildingColors[rng.Next(buildingColors.Length)];
                MatHelper.Box(transform, "Building", pos + Vector3.up * h / 2f, new Vector3(16f, h, 16f), col);
                // shop sign board (fictional names) facing road
                Vector3 signPos = pos - side * sgn * 8.2f + Vector3.up * 4.2f;
                var sign = new GameObject("ShopSign"); sign.transform.SetParent(transform, false); sign.transform.position = signPos;
                sign.transform.rotation = Quaternion.LookRotation(side * sgn); // TextMesh readable side road ki taraf
                var tm = sign.AddComponent<TextMesh>(); tm.text = shopNames[rng.Next(shopNames.Length)];
                tm.fontSize = 64; tm.characterSize = 0.09f; tm.anchor = TextAnchor.MiddleCenter;
                tm.color = new Color(0.9f, 0.25f, 0.15f);
                var sfont = MatHelper.BuiltinFont();
                if (sfont) { tm.font = sfont; WorldSign.Attach(sign, sfont); }
                if (rng.NextDouble() < 0.5) Tree(pos + side * sgn * -6f + dir * 8f);
            }
        }
    }
    void Tree(Vector3 pos)
    {
        MatHelper.Box(transform, "Trunk", pos + Vector3.up * 1.2f, new Vector3(0.35f, 2.4f, 0.35f), new Color(0.4f,0.28f,0.18f));
        var top = GameObject.CreatePrimitive(PrimitiveType.Sphere); top.transform.SetParent(transform, false);
        top.transform.position = pos + Vector3.up * 3.6f; top.transform.localScale = Vector3.one * 2.6f;
        top.GetComponent<Renderer>().material = MatHelper.Mat(new Color(0.2f,0.45f,0.2f)); Destroy(top.GetComponent<Collider>());
    }
    void StreetLights(Vector3 a, Vector3 b, float w)
    {
        Vector3 dir = (b - a).normalized; Vector3 side = new Vector3(dir.z, 0, -dir.x);
        int n = Mathf.FloorToInt(Vector3.Distance(a, b) / 45f);
        for (int i = 0; i < n; i++)
        {
            Vector3 pos = Vector3.Lerp(a, b, (i + 0.5f) / Mathf.Max(1, n)) + side * (w / 2f + 1f) * (i % 2 == 0 ? 1 : -1);
            MatHelper.Box(transform, "LightPole", pos + Vector3.up * 3.5f, new Vector3(0.18f, 7f, 0.18f), new Color(0.3f,0.3f,0.32f), 0.6f, 0.5f);
            var bulb = MatHelper.Box(transform, "Bulb", pos + Vector3.up * 7.1f, new Vector3(0.5f,0.25f,0.5f), new Color(1f,0.92f,0.65f));
            Destroy(bulb.GetComponent<Collider>());
        }
    }
    void SpeedBreaker(Vector3 pos, Vector3 dir, float w)
    {
        var sb = GameObject.CreatePrimitive(PrimitiveType.Cylinder); sb.name = "SpeedBreaker";
        sb.transform.SetParent(transform, false); sb.transform.position = pos + Vector3.up * 0.02f;
        sb.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0, 0, 90);
        sb.transform.localScale = new Vector3(0.55f, w / 2f, 0.55f); // half-buried = jump/bump, suspension reacts
        Destroy(sb.GetComponent<Collider>());
        sb.GetComponent<Renderer>().material = MatHelper.Mat(new Color(0.9f,0.75f,0.15f));
    }
    void MetroPillars(Vector3 a, Vector3 b, float width)
    {
        Vector3 dir = (b-a).normalized;
        Vector3 side = new Vector3(dir.z,0,-dir.x);
        int n = Mathf.FloorToInt(Vector3.Distance(a,b)/40f);
        for (int i=0; i<n; i++)
        {
            Vector3 p = Vector3.Lerp(a,b,(i+0.5f)/n) + side*(width*0.5f+4f);
            if (!RoadClear(p,1.5f)) continue;
            var pillar = MatHelper.Box(transform,"MetroPillar",p+Vector3.up*6f,
                new Vector3(1.6f,12f,1.6f),new Color(0.72f,0.72f,0.7f));
            pillar.transform.rotation = Quaternion.LookRotation(dir);
            var deck = MatHelper.Box(transform,"MetroDeck",p+Vector3.up*12.4f,
                new Vector3(7f,0.8f,40f),new Color(0.65f,0.65f,0.63f));
            deck.transform.rotation = Quaternion.LookRotation(dir);
            Destroy(deck.GetComponent<Collider>());
        }
    }
    void AreaSign(AreaDef area)
    {
        Vector3 pos = GeoConvert.ToWorld(area.lat, area.lng, Network);
        var go = new GameObject("Area_" + area.name); go.transform.SetParent(transform, false);
        go.transform.position = pos + Vector3.up * 9f;
        var tm = go.AddComponent<TextMesh>(); tm.text = area.name; tm.fontSize = 96; tm.characterSize = 0.14f;
        tm.anchor = TextAnchor.MiddleCenter; tm.color = Color.white;
        var afont = MatHelper.BuiltinFont();
        if (afont) { tm.font = afont; go.GetComponent<MeshRenderer>().material = afont.material; }
        go.AddComponent<Billboard>();
    }
    public Vector3 RandomRoadPoint() => RoadPoints.Count > 0 ? RoadPoints[rng.Next(RoadPoints.Count)] : Vector3.zero;
    // Road segment par interpolated point, center se min/max distance ke andar.
    // Passenger pickup/destination ke liye: waypoint-only points boht door padte thay.
    public Vector3 RandomRoadPointNear(Vector3 center, float minDist, float maxDist)
    {
        if (RoadSegments.Count == 0) return RandomRoadPoint();
        Vector3 best = RandomRoadPoint(); float bestScore = 1e9f;
        for (int i = 0; i < 240; i++)
        {
            var seg = RoadSegments[rng.Next(RoadSegments.Count)];
            Vector3 p = Vector3.Lerp(seg[0], seg[1], (float)rng.NextDouble());
            float d = Vector3.Distance(center, p);
            if (d >= minDist && d <= maxDist) return p;
            float score = d < minDist ? minDist - d : d - maxDist;
            if (score < bestScore) { bestScore = score; best = p; }
        }
        return best;
    }
    // Kisi point ke sab se qareeb road centre + direction (RESET CAR ke liye).
    public bool NearestRoad(Vector3 point, out Vector3 centre, out Vector3 dir)
    {
        centre = point; dir = Vector3.forward; float bd = 1e9f;
        foreach (var seg in RoadSegments)
        {
            Vector3 ab = seg[1] - seg[0]; float len2 = ab.sqrMagnitude;
            if (len2 < 0.01f) continue;
            float t = Mathf.Clamp01(Vector3.Dot(point - seg[0], ab) / len2);
            Vector3 p = seg[0] + ab * t; float d = Vector3.Distance(point, p);
            if (d < bd) { bd = d; centre = p; dir = ab.normalized; }
        }
        return RoadSegments.Count > 0;
    }
}
public class Billboard : MonoBehaviour { void LateUpdate() { if (Camera.main) transform.rotation = Quaternion.LookRotation(Camera.main.transform.position - transform.position); } }
~~~

## Assets/Scripts/SaddarSlice.cs

~~~csharp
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
~~~

## Assets/Scripts/CityBatcher.cs

~~~csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Combine static scenery in small spatial cells to retain frustum culling.
public static class CityBatcher
{
    public static void Combine(Transform root)
    {
        var groups = new Dictionary<(Material,int,int,ShadowCastingMode,bool),List<MeshRenderer>>();
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
        {
            var f = r.GetComponent<MeshFilter>();
            if (!r.enabled || !f || !f.sharedMesh || !f.sharedMesh.isReadable ||
                !r.sharedMaterial || r.GetComponent<TextMesh>() || r.GetComponent<WorldSign>()) continue;
            if (r.GetComponent<MeshCollider>()) continue;
            Vector3 p = r.transform.position;
            var key = (r.sharedMaterial,Mathf.FloorToInt(p.x/180f),Mathf.FloorToInt(p.z/180f),
                r.shadowCastingMode,r.receiveShadows);
            if (!groups.TryGetValue(key,out var list)) groups[key] = list = new List<MeshRenderer>();
            list.Add(r);
        }
        foreach (var entry in groups)
        {
            var renderers = entry.Value;
            if (renderers.Count < 3) continue;
            var parts = new CombineInstance[renderers.Count];
            for (int i=0;i<renderers.Count;i++)
            {
                var r = renderers[i];
                parts[i].mesh = r.GetComponent<MeshFilter>().sharedMesh;
                parts[i].transform = root.worldToLocalMatrix*r.transform.localToWorldMatrix;
            }
            var mesh = new Mesh { name = "City cell", indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(parts,true,true);
            mesh.RecalculateBounds();
            var go = new GameObject("City batch"); go.transform.SetParent(root,false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var batch = go.AddComponent<MeshRenderer>();
            batch.sharedMaterial = entry.Key.Item1;
            batch.shadowCastingMode = entry.Key.Item4;
            batch.receiveShadows = entry.Key.Item5;
            foreach (var r in renderers) r.enabled = false;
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
    // Fictional-ish names inspired by common Pakistani vehicles. Physics profiles differ per vehicle.
    public static VehicleProfile[] All = new VehicleProfile[]
    {
        new VehicleProfile{id="cd70",displayName="CD-70 Style Bike",isBike=true,mass=95,engineTorque=55,topSpeedKmh=85,grip=1.1f,brakeTorque=350,steerAngle=32,gearRatios=new[]{3.2f,2.1f,1.5f,1.1f},finalDrive=3.0f,color=new Color(0.75f,0.1f,0.1f),price=0,bodySize=new Vector3(0.45f,0.65f,1.9f),wheelRadius=0.31f},
        new VehicleProfile{id="cg125",displayName="125 Style Bike",isBike=true,mass=110,engineTorque=85,topSpeedKmh=110,grip=1.25f,brakeTorque=450,steerAngle=30,gearRatios=new[]{3.0f,2.0f,1.45f,1.1f,0.9f},finalDrive=2.8f,color=new Color(0.1f,0.1f,0.12f),price=25000,bodySize=new Vector3(0.48f,0.7f,2.0f),wheelRadius=0.32f},
        new VehicleProfile{id="ybr",displayName="YBR Style Bike",isBike=true,mass=125,engineTorque=95,topSpeedKmh=115,grip=1.4f,brakeTorque=550,steerAngle=30,gearRatios=new[]{3.1f,2.05f,1.5f,1.15f,0.92f},finalDrive=2.7f,color=new Color(0.05f,0.25f,0.7f),price=45000,bodySize=new Vector3(0.5f,0.72f,2.05f),wheelRadius=0.32f},
        new VehicleProfile{id="gs150",displayName="GS-150 Style Bike",isBike=true,mass=135,engineTorque=115,topSpeedKmh=125,grip=1.35f,brakeTorque=600,steerAngle=29,gearRatios=new[]{3.0f,2.0f,1.45f,1.12f,0.9f},finalDrive=2.6f,color=new Color(0.15f,0.35f,0.2f),price=65000,bodySize=new Vector3(0.52f,0.75f,2.1f),wheelRadius=0.33f},
        new VehicleProfile{id="mehran",displayName="Mehran Style Car",isBike=false,mass=650,engineTorque=320,topSpeedKmh=120,grip=1.15f,brakeTorque=900,steerAngle=34,gearRatios=new[]{3.4f,2.1f,1.4f,1.0f},finalDrive=3.8f,color=new Color(0.9f,0.9f,0.88f),price=0,bodySize=new Vector3(1.45f,0.95f,3.3f),wheelRadius=0.30f},
        new VehicleProfile{id="alto",displayName="Alto Style Car",isBike=false,mass=720,engineTorque=380,topSpeedKmh=140,grip=1.3f,brakeTorque=1100,steerAngle=34,gearRatios=new[]{3.4f,2.0f,1.35f,1.0f,0.82f},finalDrive=3.7f,color=new Color(0.65f,0.7f,0.75f),price=80000,bodySize=new Vector3(1.5f,1.0f,3.45f),wheelRadius=0.31f},
        new VehicleProfile{id="cultus",displayName="Cultus Style Car",isBike=false,mass=820,engineTorque=480,topSpeedKmh=155,grip=1.45f,brakeTorque=1300,steerAngle=33,gearRatios=new[]{3.3f,1.95f,1.35f,1.0f,0.8f},finalDrive=3.6f,color=new Color(0.2f,0.45f,0.75f),price=140000,bodySize=new Vector3(1.6f,1.02f,3.6f),wheelRadius=0.32f},
        new VehicleProfile{id="wagonr",displayName="Wagon R Style Car",isBike=false,mass=850,engineTorque=520,topSpeedKmh=160,grip=1.45f,brakeTorque=1400,steerAngle=34,gearRatios=new[]{3.3f,1.95f,1.35f,1.0f,0.8f},finalDrive=3.7f,color=new Color(0.75f,0.2f,0.18f),price=180000,bodySize=new Vector3(1.58f,1.18f,3.65f),wheelRadius=0.31f},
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
    static readonly System.Collections.Generic.Dictionary<string, Material> matCache =
        new System.Collections.Generic.Dictionary<string, Material>();
    public static Material Mat(Color c, float metallic = 0.1f, float smooth = 0.4f)
    {
        string key = "lit" + c + metallic + smooth;
        if (matCache.TryGetValue(key, out var cached)) return cached;
        var m = new Material(LitShader());
        ApplyColor(m, c);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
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
        }
        matCache[key] = m; return m;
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
            wc.suspensionDistance = p.isBike ? 0.20f : 0.32f; // lambi travel = speed breaker bounce (BSI feel)
            var spring = wc.suspensionSpring;
            spring.spring = p.mass * (p.isBike ? 48f : 22f);  // naram suspension, heavy body feel
            spring.damper = spring.spring * 0.07f;             // kam damping = halka bounce/sway
            spring.targetPosition = 0.5f;
            wc.suspensionSpring = spring; wc.mass = p.isBike ? 8f : 24f; wc.wheelDampingRate = 0.4f;
            colliders[i] = wc;
            visuals[i] = BuildWheelVisual(root.transform, p, i);
        }
        if (p.isBike) { var bc = root.AddComponent<BikeController>(); bc.Init(p, colliders, visuals); }
        else { var vc = root.AddComponent<VehicleController>(); vc.Init(p, colliders, visuals); }
        return root;
    }

    static Transform BuildWheelVisual(Transform parent, VehicleProfile p, int i)
    {
        var vis = new GameObject("WheelVisual" + i); vis.transform.SetParent(parent, false);
        float d = p.wheelRadius * 2f, w = p.isBike ? 0.07f : 0.16f;
        // Tire (cylinder axis Y; controller rotation isay X axis par ghumata hai)
        MatHelper.Cyl(vis.transform, "Tire", Vector3.zero, new Vector3(d, w, d), new Color(0.05f,0.05f,0.06f), default(Vector3), 0f, 0.25f);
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

## Assets/Scripts/VehicleController.cs

~~~csharp
using UnityEngine;
// BSI-STYLE PHYSICS car (Bus Simulator Indonesia jaisi heavy feel): tuned Unity
// PhysX Rigidbody + WheelColliders - naram suspension, body roll/pitch sway,
// weighty steering (steer speed + return speed), gradual throttle/brake,
// tire grip/drift limits, speed-breaker bounce, collision camera shake.
// NOTE: ye tuned PhysX hai jo BSI ki feel se inspired hai, unka engine/code nahi.
[RequireComponent(typeof(Rigidbody))]
public class VehicleController : MonoBehaviour
{
    public VehicleProfile Profile; WheelCollider[] wheels; Transform[] visuals;
    Rigidbody rb; public float SpeedKmh { get; private set; } public int Gear { get; private set; } = 1;
    public float Rpm01 { get; private set; } public float Damage { get; private set; } // 0..100
    float steerSmooth, throttleSmooth, brakeSmooth, gearCooldown; ParticleSystem smoke;
    Transform bodyVisual; Vector3 prevVel; float swayRoll, swayPitch;

    public void Init(VehicleProfile p, WheelCollider[] w, Transform[] v)
    {
        Profile = p; wheels = w; visuals = v; rb = GetComponent<Rigidbody>();
        rb.centerOfMass = new Vector3(0, -0.28f, 0.1f); // thora uncha CoM = BSI jaisa body roll, flip nahi hoga
        bodyVisual = transform.Find("BodyVisual"); prevVel = Vector3.zero;
        rb.angularDamping = 0.4f; rb.linearDamping = 0.02f;
        foreach (var wc in wheels) SetFriction(wc, p.grip, p.grip * 1.15f);
        var sgo = new GameObject("DamageSmoke"); sgo.transform.SetParent(transform, false); sgo.transform.localPosition = new Vector3(0, 0.8f, Profile.bodySize.z/2);
        smoke = sgo.AddComponent<ParticleSystem>();
        smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial = MatHelper.SmokeMaterial(); var main = smoke.main; main.startColor = new Color(0.2f,0.2f,0.2f,0.5f); main.startSize = 0.8f; main.startLifetime = 1.2f;
        var em = smoke.emission; em.rateOverTime = 0;
    }
    void SetFriction(WheelCollider wc, float fwd, float side)
    {
        var f = wc.forwardFriction; f.extremumSlip = 0.4f; f.extremumValue = 1f; f.asymptoteSlip = 0.8f; f.asymptoteValue = 0.7f; f.stiffness = fwd; wc.forwardFriction = f;
        var s = wc.sidewaysFriction; s.extremumSlip = 0.25f; s.extremumValue = 1f; s.asymptoteSlip = 0.6f; s.asymptoteValue = 0.65f; s.stiffness = side; wc.sidewaysFriction = s;
    }
    // Engine torque curve: weak at idle, peak mid-range, falls near redline.
    float TorqueCurve(float rpm01) => Mathf.Clamp01(0.35f + 1.3f * rpm01 - 0.85f * rpm01 * rpm01);

    void FixedUpdate()
    {
        if (wheels == null) return;
        // Gradual throttle/brake: pedal aahista dabta hai, heavy vehicle feel.
        float throttleTarget = MobileControls.GetThrottle();
        float rate = Mathf.Abs(throttleTarget) > Mathf.Abs(throttleSmooth) ? 1.7f : 3.2f;
        throttleSmooth = Mathf.MoveTowards(throttleSmooth, throttleTarget, rate * Time.fixedDeltaTime);
        float throttle = throttleSmooth;
        float steerInput = MobileControls.GetSteer();
        bool handbrake = MobileControls.GetHandbrake();
        SpeedKmh = rb.linearVelocity.magnitude * 3.6f;
        float fwdSpeed = Vector3.Dot(rb.linearVelocity, transform.forward);

        // Weighty steering: angle speed par kam, ghumne ki speed mehdood,
        // centre par wapas aane ki speed alag (return speed) - BSI style.
        float speed01 = Mathf.Clamp01(SpeedKmh / Profile.topSpeedKmh);
        float maxSteer = Profile.steerAngle * Mathf.Lerp(1f, 0.32f, speed01);
        float targetSteer = steerInput * maxSteer;
        bool returning = Mathf.Abs(targetSteer) < Mathf.Abs(steerSmooth) || Mathf.Sign(targetSteer) != Mathf.Sign(steerSmooth);
        float steerRate = returning ? 95f : Mathf.Lerp(62f, 34f, speed01); // deg/sec
        steerSmooth = Mathf.MoveTowards(steerSmooth, targetSteer, steerRate * Time.fixedDeltaTime);

        // Auto gearbox + RPM from wheel speed
        float wheelRpm = Mathf.Abs(wheels[2].rpm);
        Rpm01 = Mathf.Clamp01(wheelRpm * Profile.gearRatios[Gear-1] * Profile.finalDrive / 6500f);
        gearCooldown -= Time.fixedDeltaTime;
        if (gearCooldown <= 0f && Rpm01 > 0.88f && Gear < Profile.gearRatios.Length) { Gear++; gearCooldown = 0.7f; }
        else if (gearCooldown <= 0f && Rpm01 < 0.30f && Gear > 1) { Gear--; gearCooldown = 0.7f; }

        bool reversing = throttle < 0 && fwdSpeed < 0.5f;
        float motor = 0f, brake = 0f;
        if (throttle > 0 && SpeedKmh < Profile.topSpeedKmh)
            motor = throttle * Profile.engineTorque * TorqueCurve(Rpm01) * Profile.gearRatios[Gear-1] * Profile.finalDrive / 3.5f;
        else if (reversing) motor = throttle * Profile.engineTorque * 0.55f;
        else if (throttle < 0) brake = Profile.brakeTorque; // braking while moving forward
        if (MobileControls.Brake) { brake = Profile.brakeTorque; motor = 0f; }
        // Brake bhi gradual lagta hai (weight transfer feel), handbrake foran.
        brakeSmooth = Mathf.MoveTowards(brakeSmooth, brake, Profile.brakeTorque * 4.5f * Time.fixedDeltaTime);
        brake = brakeSmooth;

        for (int i = 0; i < wheels.Length; i++)
        {
            var wc = wheels[i]; bool front = i < 2;
            if (front) wc.steerAngle = steerSmooth;
            wc.motorTorque = front ? motor * 0.35f : motor * 0.65f; // rear-biased AWD feel
            wc.brakeTorque = brake;
            if (handbrake && !front) { wc.brakeTorque = Profile.brakeTorque * 1.6f; }
            // Handbrake drift: rear sideways grip drops
            if (!front) SetFriction(wc, Profile.grip, handbrake ? Profile.grip * 0.45f : Profile.grip * 1.15f);
        }
        AntiRoll(0, 1); AntiRoll(2, 3);
        // Downforce grows with speed squared, keeps car planted
        rb.AddForce(-transform.up * SpeedKmh * SpeedKmh * 0.06f * (rb.mass / 800f));
        // Air drag
        rb.AddForce(-rb.linearVelocity * rb.linearVelocity.magnitude * 0.012f * (rb.mass / 800f));
        // Body roll/pitch sway: acceleration se body jhukti hai (visual pivot par).
        Vector3 accel = (rb.linearVelocity - prevVel) / Mathf.Max(Time.fixedDeltaTime, 0.001f); prevVel = rb.linearVelocity;
        float latAcc = Vector3.Dot(accel, transform.right);
        float longAcc = Vector3.Dot(accel, transform.forward);
        swayRoll = Mathf.Lerp(swayRoll, Mathf.Clamp(latAcc * 0.55f, -6.5f, 6.5f), Time.fixedDeltaTime * 4f);
        swayPitch = Mathf.Lerp(swayPitch, Mathf.Clamp(-longAcc * 0.5f, -5f, 5f), Time.fixedDeltaTime * 4f);
        if (bodyVisual) bodyVisual.localRotation = Quaternion.Euler(swayPitch, 0, swayRoll);
        if (SoundManager.Instance) SoundManager.Instance.SetEngine(Mathf.Clamp01(Rpm01 + Mathf.Abs(throttle) * 0.15f));
    }
    void AntiRoll(int left, int right)
    {
        float travelL = 1f, travelR = 1f; WheelHit hit;
        bool gl = wheels[left].GetGroundHit(out hit); if (gl) travelL = (-wheels[left].transform.InverseTransformPoint(hit.point).y - wheels[left].radius) / wheels[left].suspensionDistance;
        bool gr = wheels[right].GetGroundHit(out hit); if (gr) travelR = (-wheels[right].transform.InverseTransformPoint(hit.point).y - wheels[right].radius) / wheels[right].suspensionDistance;
        float force = (travelL - travelR) * 3400f * (rb.mass / 800f); // naram anti-roll = body roll nazar aata hai
        if (gl) rb.AddForceAtPosition(wheels[left].transform.up * -force, wheels[left].transform.position);
        if (gr) rb.AddForceAtPosition(wheels[right].transform.up * force, wheels[right].transform.position);
    }
    void Update()
    {
        if (wheels == null) return;
        for (int i = 0; i < wheels.Length; i++)
        {
            Vector3 pos; Quaternion rot; wheels[i].GetWorldPose(out pos, out rot);
            visuals[i].position = pos; visuals[i].rotation = rot * Quaternion.Euler(0, 0, 90);
        }
        if (smoke) { var em = smoke.emission; em.rateOverTime = Damage > 55f ? (Damage - 55f) * 0.8f : 0f; }
    }
    void OnCollisionEnter(Collision c)
    {
        float impact = c.relativeVelocity.magnitude;
if (impact > 2.5f && CameraFollow.Instance) CameraFollow.Instance.AddShake(Mathf.Clamp(impact * 0.035f, 0f, 0.45f));
        if (impact > 4f) { Damage = Mathf.Min(100f, Damage + (impact - 4f) * 2.2f); if (SoundManager.Instance) SoundManager.Instance.Beep(140f); }
    }
    public int RepairCost => Mathf.RoundToInt(Damage * 60f);
    public void Repair() { Damage = 0; }
}
~~~

## Assets/Scripts/BikeController.cs

~~~csharp
using UnityEngine;
// BSI-STYLE PHYSICS bike: tuned PhysX WheelColliders, weighty steering,
// gradual throttle, lean into turns (visual pivot), wheelie/stoppie,
// collision camera shake. Tuned PhysX hai, BSI ka engine/code nahi.
[RequireComponent(typeof(Rigidbody))]
public class BikeController : MonoBehaviour
{
    public VehicleProfile Profile; WheelCollider[] wheels; Transform[] visuals; Rigidbody rb;
    public float SpeedKmh { get; private set; } public int Gear { get; private set; } = 1;
    public float Rpm01 { get; private set; } public float Damage { get; private set; }
    float steerSmooth, throttleSmooth, gearCooldown; Transform bodyVisual; float leanSmooth;
    public void Init(VehicleProfile p, WheelCollider[] w, Transform[] v)
    {
        Profile = p; wheels = w; visuals = v; rb = GetComponent<Rigidbody>();
        rb.centerOfMass = new Vector3(0, -0.15f, 0); rb.angularDamping = 0.6f;
        // FreezeRotationZ world-axis par heading ke hisab se ghalat axis rokta tha; balance upright torque se hai (FixedUpdate)
        bodyVisual = transform.Find("BodyVisual");
        foreach (var wc in wheels)
        {
            var f = wc.forwardFriction; f.stiffness = p.grip; wc.forwardFriction = f;
            var s = wc.sidewaysFriction; s.stiffness = p.grip * 1.3f; wc.sidewaysFriction = s;
        }
    }
    void FixedUpdate()
    {
        if (wheels == null) return;
float throttleTarget = MobileControls.GetThrottle();
        throttleSmooth = Mathf.MoveTowards(throttleSmooth, throttleTarget,
            (Mathf.Abs(throttleTarget) > Mathf.Abs(throttleSmooth) ? 2.2f : 3.6f) * Time.fixedDeltaTime);
        float throttle = throttleSmooth; float steer = MobileControls.GetSteer();
        SpeedKmh = rb.linearVelocity.magnitude * 3.6f;
        float fwd = Vector3.Dot(rb.linearVelocity, transform.forward);
float speed01 = Mathf.Clamp01(SpeedKmh / Profile.topSpeedKmh);
        float maxSteer = Profile.steerAngle * Mathf.Lerp(1f, 0.3f, speed01);
        float targetSteer = steer * maxSteer;
        bool returning = Mathf.Abs(targetSteer) < Mathf.Abs(steerSmooth) || Mathf.Sign(targetSteer) != Mathf.Sign(steerSmooth);
        steerSmooth = Mathf.MoveTowards(steerSmooth, targetSteer, (returning ? 120f : Mathf.Lerp(80f, 45f, speed01)) * Time.fixedDeltaTime);
        Rpm01 = Mathf.Clamp01(Mathf.Abs(wheels[1].rpm) * Profile.gearRatios[Gear-1] * Profile.finalDrive / 9000f);
        gearCooldown -= Time.fixedDeltaTime;
        if (gearCooldown <= 0f && Rpm01 > 0.9f && Gear < Profile.gearRatios.Length) { Gear++; gearCooldown = 0.7f; }
        else if (gearCooldown <= 0f && Rpm01 < 0.28f && Gear > 1) { Gear--; gearCooldown = 0.7f; }
        float motor = 0, brake = 0;
        if (throttle > 0 && SpeedKmh < Profile.topSpeedKmh) motor = throttle * Profile.engineTorque * Profile.gearRatios[Gear-1];
        else if (throttle < 0 && fwd > 0.5f) brake = Profile.brakeTorque;
        else if (throttle < 0) motor = throttle * Profile.engineTorque * 0.5f;
        if (MobileControls.Brake) { brake = Profile.brakeTorque; motor = 0f; }
        wheels[0].steerAngle = steerSmooth; wheels[1].motorTorque = motor;
        wheels[0].brakeTorque = brake * 0.7f; wheels[1].brakeTorque = MobileControls.GetHandbrake() ? Profile.brakeTorque * 1.5f : brake * 0.5f;
// Lean: mod par bike andar ki taraf jhukti hai (BodyVisual pivot par).
        float leanTarget = -steer * Mathf.Clamp01(SpeedKmh / 55f) * 34f;
        leanSmooth = Mathf.Lerp(leanSmooth, leanTarget, Time.fixedDeltaTime * 5f);
        if (bodyVisual) bodyVisual.localRotation = Quaternion.Euler(0, 0, leanSmooth);
        // Wheelie: hard throttle at low speed lifts front (pitch torque). Stoppie: hard brake.
        if (throttle > 0.9f && SpeedKmh > 8f && SpeedKmh < 55f) rb.AddTorque(-transform.right * rb.mass * 1.1f);
        if (brake > 0 && SpeedKmh > 25f) rb.AddTorque(transform.right * rb.mass * 0.7f);
        rb.AddForce(-transform.up * SpeedKmh * SpeedKmh * 0.01f);
        // Upright balance: bike ko seedha rakho, lean sirf visual hai
        Vector3 upErr = Vector3.Cross(transform.up, Vector3.up);
        rb.AddTorque(upErr * rb.mass * 2.2f - rb.angularVelocity * rb.mass * 0.12f);
        if (SoundManager.Instance) SoundManager.Instance.SetEngine(Mathf.Clamp01(Rpm01 + Mathf.Abs(throttle) * 0.2f));
    }
    void Update()
    {
        if (wheels == null) return;
        for (int i = 0; i < wheels.Length; i++)
        { Vector3 pos; Quaternion rot; wheels[i].GetWorldPose(out pos, out rot); visuals[i].position = pos; visuals[i].rotation = rot * Quaternion.Euler(0,0,90); }
    }
    void OnCollisionEnter(Collision c)
    {
        float i = c.relativeVelocity.magnitude;
        if (i > 2.5f && CameraFollow.Instance) CameraFollow.Instance.AddShake(Mathf.Clamp(i * 0.04f, 0f, 0.45f));
        if (i > 5f) Damage = Mathf.Min(100f, Damage + (i - 5f) * 3f);
    }
    public int RepairCost => Mathf.RoundToInt(Damage * 35f);
    public void Repair() { Damage = 0; }
}
~~~

## Assets/Scripts/CameraFollow.cs

~~~csharp
using UnityEngine;

// Camera modes (C key / CAM button cycles):
//  Front   - front three-quarter view, detailed car front nazar aata hai (default)
//  Chase   - peeche se GTA/BSI style chase view, driving ke liye best
//  Hood    - bonnet ke upar se view
//  Cockpit - driver seat / handlebar view
public enum CameraMode { Front = 0, Chase = 1, Hood = 2, Cockpit = 3 }

public class CameraFollow : MonoBehaviour
{
    public static CameraFollow Instance;
    public Transform Target;
    public CameraMode Mode { get; private set; } = CameraMode.Chase; // default peeche se, building mein clip nahi hota
    Vector3 vel;
    float shake;
    readonly RaycastHit[] cameraHits = new RaycastHit[32];

    void Awake() { Instance = this; }
    bool snapNext = true;
    public void SetTarget(Transform t) { Target = t; snapNext = true; }
    public void SnapBehind() { snapNext = true; }

    public string CycleMode()
    {
        Mode = (CameraMode)(((int)Mode + 1) % 4);
        return ModeName;
    }
    public string ModeName =>
        Mode == CameraMode.Front ? "Front View" :
        Mode == CameraMode.Chase ? "Chase View" :
        Mode == CameraMode.Hood ? "Hood View" : "Cockpit View";

    // Collision / speed-breaker camera shake (BSI feel).
    public void AddShake(float amount) { shake = Mathf.Min(0.6f, shake + amount); }

    VehicleProfile Profile()
    {
        if (!Target) return null;
        var vc = Target.GetComponent<VehicleController>(); if (vc) return vc.Profile;
        var bc = Target.GetComponent<BikeController>(); if (bc) return bc.Profile;
        return null;
    }

    Vector3 LimitCamera(Vector3 desired)
    {
        Vector3 from = Target.position + Vector3.up * 1.6f;
        Vector3 delta = desired-from;
        float distance = delta.magnitude;
        if (distance < 0.01f) return desired;
        int count = Physics.SphereCastNonAlloc(from,0.18f,delta/distance,cameraHits,distance,
            ~0,QueryTriggerInteraction.Ignore);
        float limit = distance;
        for (int i=0;i<count;i++)
        {
            var hit = cameraHits[i];
            if (!hit.transform || hit.transform == Target || hit.transform.IsChildOf(Target)) continue;
            limit = Mathf.Min(limit,Mathf.Max(0.2f,hit.distance-0.15f));
        }
        return from + delta/distance*limit;
    }

    void LateUpdate()
    {
        if (!Target) return;
        var rb = Target.GetComponent<Rigidbody>();
        float speed = rb ? rb.linearVelocity.magnitude : 0f;
        var p = Profile();
        float bodyLen = p != null ? p.bodySize.z : 4f;
        bool isBike = p != null && p.isBike;
        Vector3 fwd = Target.forward; fwd.y = 0;
        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward; fwd.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, fwd);

        Vector3 want; Vector3 lookAt; float smooth = 0.16f; float fov = 62f;
        switch (Mode)
        {
            case CameraMode.Front:
                // Saamne-side se: grille, headlights, bumper, number plate saaf dikhta hai.
                want = Target.position + fwd * (bodyLen * 0.5f + 6.5f) + right * 3.2f + Vector3.up * 2.1f;
                lookAt = Target.position + fwd * (bodyLen * 0.35f) + Vector3.up * 0.75f;
                smooth = 0.10f; fov = 55f;
                break;
            case CameraMode.Hood:
                want = Target.TransformPoint(new Vector3(0, isBike ? 1.05f : 1.12f, bodyLen * 0.5f - 0.15f));
                lookAt = want + Target.forward * 30f - Vector3.up * 1.2f;
                smooth = 0.02f; fov = 68f;
                break;
            case CameraMode.Cockpit:
                want = Target.TransformPoint(isBike ? new Vector3(0, 1.58f, -0.25f)
                                                     : new Vector3(-0.38f, 1.22f, 0.05f));
                lookAt = want + Target.forward * 30f - Vector3.up * 0.8f;
                smooth = 0.02f; fov = 70f;
                break;
            default: // Chase
                want = Target.position - fwd * (9.5f + speed * 0.09f) + Vector3.up * 3.6f;
                lookAt = Target.position + fwd * 6f + Vector3.up * 1.3f;
                smooth = 0.18f; fov = 62f + Mathf.Clamp(speed * 0.55f, 0, 16f);
                break;
        }

        // Building/deewar collision: camera target se want tak raycast, hit ho
        // to camera ko deewar se pehle rok do (spawn par clip wala masla).
        if (Mode == CameraMode.Chase || Mode == CameraMode.Front)
        {
            Vector3 from = Target.position + Vector3.up * 1.6f;
            Vector3 toCam = want - from; float dist = toCam.magnitude;
            if (dist > 0.5f && Physics.Raycast(from, toCam / dist, out var hit, dist, ~0, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(Target))
                want = from + (toCam / dist) * Mathf.Max(2.2f, hit.distance - 0.4f);
        }
        if (snapNext || smooth <= 0.03f) { transform.position = want; vel = Vector3.zero; snapNext = false; }
        else transform.position = Vector3.SmoothDamp(transform.position, want, ref vel, smooth);

        if (shake > 0.001f)
        {
            transform.position += Random.insideUnitSphere * shake;
            shake = Mathf.Lerp(shake, 0f, Time.deltaTime * 6f);
        }
        if (Mode == CameraMode.Chase || Mode == CameraMode.Front) transform.position = LimitCamera(transform.position);
        transform.LookAt(lookAt);
        var cam = GetComponent<Camera>();
        if (cam) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, Time.deltaTime * 3f);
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
        var dn = gameObject.AddComponent<DayNightCycle>(); dn.Sun = sun;
        // Camera
        var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>(); cam.nearClipPlane = 0.15f; cam.farClipPlane = 900f; cam.backgroundColor = new Color(0.55f,0.75f,0.92f);
        cam.clearFlags = RenderSettings.skybox ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor; camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(0, 60, -120);
        // Systems
        gameObject.AddComponent<SoundManager>();
        var gm = gameObject.AddComponent<GameManager>();
        var cityGo = new GameObject("City"); var city = cityGo.AddComponent<CityGenerator>(); city.Generate();
        gm.Setup(city, cam);
        gameObject.AddComponent<HUD>();
        gameObject.AddComponent<VehicleSelectUI>();
    }
}
~~~

## Assets/Scripts/DayNightCycle.cs

~~~csharp
using UnityEngine;
public class DayNightCycle : MonoBehaviour
{
    public Light Sun; public float DayLengthSeconds = 1800f; float t = 0.30f; // slow cycle, golden-hour Saddar look zyada dair
    void Update()
    {
        t = (t + Time.deltaTime / DayLengthSeconds) % 1f;
        float angle = t * 360f - 90f;
        float day = Mathf.Clamp01(Mathf.Sin(t * Mathf.PI * 2f));
        if (Sun) { Sun.transform.rotation = Quaternion.Euler(angle, 35f, 0); Sun.intensity = 0.35f + day * 0.95f; }
        if (RenderSettings.skybox && Sun && RenderSettings.skybox.HasProperty("_SunDir"))
        {
            Vector3 d = -Sun.transform.forward;
            RenderSettings.skybox.SetVector("_SunDir", new Vector4(d.x,d.y,d.z,0));
            RenderSettings.skybox.SetFloat("_Day", Mathf.Clamp01(day*1.3f));
        }
        // Trilight ambient (Bootstrap) ko update karo; ambientLight flat kar deta tha
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.22f,0.26f,0.38f), new Color(0.55f,0.62f,0.72f), day);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.25f,0.23f,0.2f), new Color(0.62f,0.55f,0.45f), day);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.14f,0.12f,0.1f), new Color(0.35f,0.3f,0.24f), day);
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
        if (Screen.currentResolution.height > 1080) Screen.SetResolution(Screen.currentResolution.width * 1080 / Screen.currentResolution.height, 1080, true);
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
        var traffic = gameObject.AddComponent<TrafficAI>(); traffic.Init(city, 14);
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
                    foreach(var c in Physics.OverlapSphere(p+Vector3.up*1.2f,1.8f))
                    {
                        if(c.name=="Ground" || c.name=="OSM road cell" || c.name.EndsWith(" Surface")) continue;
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

## Assets/Scripts/WorldSign.cs

~~~csharp
using UnityEngine;

// Keep small storefront lettering legible nearby and depth-tested against scenery.
public class WorldSign : MonoBehaviour
{


    Renderer rend;
    float nextCheck;
    public static void Attach(GameObject go, Font f)
    {
        if (!f) return;
        go.GetComponent<Renderer>().sharedMaterial = f.material;
        go.AddComponent<WorldSign>();
    }
    void Awake()
    {
        rend = GetComponent<Renderer>();
        nextCheck = Time.time + Mathf.Abs(Mathf.Sin(transform.position.x * 0.17f));
    }
    void Update()
    {
        if (Time.time < nextCheck) return;
        nextCheck = Time.time + 1f;
        var cam = Camera.main;
        if (!cam || !rend) return;
        float d2 = (cam.transform.position-transform.position).sqrMagnitude;
        rend.enabled = d2 < 70f*70f && Vector3.Dot(transform.forward,cam.transform.position-transform.position) < 0;
    }
}
~~~

## Assets/Scripts/UIStyle.cs

~~~csharp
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
~~~

## Assets/Scripts/SteeringWheelUI.cs

~~~csharp
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// On-screen steering wheel (Bus Simulator Indonesia style): touch and drag
// the wheel left/right, it rotates with your finger and springs back to
// centre on release. Writes analog steering to MobileControls.WheelSteer.
public class SteeringWheelUI : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public const float MaxWheelAngle = 135f; // degrees each side
    RectTransform wheelVisual;
    float wheelAngle;          // -135..135, positive = turned right
    float startPointerAngle, startWheelAngle;
    bool dragging;

    public static SteeringWheelUI Build(Transform canvasRoot)
    {
        var go = new GameObject("SteeringWheel");
        go.transform.SetParent(canvasRoot, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0, 0);
        rt.anchoredPosition = new Vector2(195, 205);
        rt.sizeDelta = new Vector2(320, 320);
        var img = go.AddComponent<Image>();           // invisible touch area
        img.color = new Color(0, 0, 0, 0.001f);

        var visual = new GameObject("WheelVisual");
        visual.transform.SetParent(go.transform, false);
        var vrt = visual.AddComponent<RectTransform>();
        vrt.anchorMin = vrt.anchorMax = new Vector2(0.5f, 0.5f);
        vrt.sizeDelta = new Vector2(320, 320);

        var wheelImage = visual.AddComponent<Image>();
        wheelImage.sprite = UIStyle.Wheel();
        wheelImage.raycastTarget = false;
        wheelImage.preserveAspect = true;

        var ui = go.AddComponent<SteeringWheelUI>();
        ui.wheelVisual = vrt;
        return ui;
    }
    float PointerAngle(PointerEventData e)
    {
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)transform, e.position, e.pressEventCamera, out local);
        // Angle from straight-up, positive to the right.
        return Mathf.Atan2(local.x, local.y) * Mathf.Rad2Deg;
    }
    public void OnPointerDown(PointerEventData e)
    {
        dragging = true;
        startPointerAngle = PointerAngle(e);
        startWheelAngle = wheelAngle;
    }
    public void OnDrag(PointerEventData e)
    {
        if (!dragging) return;
        float delta = Mathf.DeltaAngle(startPointerAngle, PointerAngle(e));
        wheelAngle = Mathf.Clamp(startWheelAngle + delta, -MaxWheelAngle, MaxWheelAngle);
        Apply();
    }
    public void OnPointerUp(PointerEventData e) { dragging = false; }

    void OnDisable() { dragging = false; wheelAngle = 0; MobileControls.WheelSteer = 0; }

    void Update()
    {
        if (dragging) return;
        // Spring return to centre, like a real steering wheel.
        if (Mathf.Abs(wheelAngle) > 0.1f)
        {
            wheelAngle = Mathf.MoveTowards(wheelAngle, 0f, 260f * Time.deltaTime);
            Apply();
        }
    }
    void Apply()
    {
        MobileControls.WheelSteer = wheelAngle / MaxWheelAngle;
        if (wheelVisual) wheelVisual.localRotation = Quaternion.Euler(0, 0, -wheelAngle);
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
            compass.text=phase+"  |  "+(nav.RouteAvailable?Mathf.RoundToInt(nav.Remaining)+" m":"Routing")+"\n"+place+"\n"+nav.Instruction;
        }
        else compass.text=area+"  |  Rawalpindi";
    }
}

public class HoldRelease : MonoBehaviour
{
    public System.Action release;
    void OnDisable() { release?.Invoke(); }
}
~~~

## Assets/Scripts/VehicleSelectUI.cs

~~~csharp
using UnityEngine;
using UnityEngine.UI;
public class VehicleSelectUI : MonoBehaviour
{
    GameObject panel;
    void Start()
    {
        var canvas = HUD.MakeCanvas(); panel = new GameObject("VehicleSelect"); panel.transform.SetParent(UIStyle.SafeRoot(canvas), false);
        var img = panel.AddComponent<Image>(); img.color = new Color(0.05f,0.08f,0.14f,0.96f);
        var rt = panel.GetComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        var title = HUD.MakeText(panel.transform, "RAWALPINDI DRIVE 3D\nChoose your vehicle", 64, new Vector2(0.5f,1), new Vector2(0,-130), Color.white);
        title.alignment = TextAnchor.MiddleCenter;
        var list = VehicleCatalog.All;
        for (int i = 0; i < list.Length; i++)
        {
            var p = list[i]; int col = i % 4, row = i / 4;
            bool unlocked = SaveSystem.Unlocked(p.id, p.price);
            string label = p.displayName + "\n" + p.topSpeedKmh + " km/h" + (unlocked ? "" : "\nRs " + p.price.ToString("N0"));
            var b = HUD.MakeButton(panel.transform, label, new Vector2(0.5f,0.5f),
                new Vector2(-660 + col * 440, 130 - row * 285), new Vector2(410, 230),
                unlocked ? new Color(0.12f,0.35f,0.6f) : new Color(0.35f,0.3f,0.2f), 36);
            var captured = p;
            b.onClick.AddListener(() =>
            {
                if (!SaveSystem.Unlocked(captured.id, captured.price))
                {
                    if (SaveSystem.Cash >= captured.price) { SaveSystem.Cash -= captured.price; SaveSystem.Unlock(captured.id); }
                    else { HUD.Instance?.ShowMessage("Not enough cash. Complete rides to earn more."); return; }
                }
                panel.SetActive(false); GameManager.Instance.StartDriving(captured);
            });
        }
        var hint = HUD.MakeText(panel.transform, "PC test: WASD drive, Space handbrake. Mobile: on-screen buttons.", 34, new Vector2(0.5f,0), new Vector2(0,70), Color.gray);
        hint.alignment = TextAnchor.MiddleCenter;
    }
}
~~~

## Assets/Scripts/RoadData.cs

~~~csharp
using System;
using UnityEngine;

[Serializable] public class LatLng { public double lat; public double lng; }
[Serializable] public class RoadDef { public string name; public float width; public LatLng[] points; public long[] nodes; public int oneway; }
[Serializable] public class BuildingDef { public float height; public LatLng[] points; }
[Serializable] public class AreaDef { public string name; public double lat; public double lng; }
[Serializable] public class RoadNetwork { public bool isOsm; public string note; public double originLat; public double originLng; public float worldScale; public RoadDef[] roads; public AreaDef[] areas; public BuildingDef[] buildings; }

public static class GeoConvert
{
    public static Vector3 ToWorld(double lat, double lng, RoadNetwork net)
    {
        double x = (lng - net.originLng) * 111320.0 * Math.Cos(net.originLat * Math.PI / 180.0);
        double z = (lat - net.originLat) * 110540.0;
        return new Vector3((float)(x * net.worldScale), 0f, (float)(z * net.worldScale));
    }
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
        var go=new GameObject("Street name"); go.transform.SetParent(root,false);
        go.transform.position=p+Vector3.up*2.5f-dir*.09f;
        go.transform.rotation=Quaternion.LookRotation(dir);
        var text=go.AddComponent<TextMesh>(); text.text=name; text.fontSize=48; text.characterSize=.065f;
        text.anchor=TextAnchor.MiddleCenter; text.alignment=TextAlignment.Center; text.color=Color.white;
        var font=MatHelper.BuiltinFont();
        if(font){text.font=font;WorldSign.Attach(go,font);}
    }
    public static void Build(Transform root,RoadNetwork network)
    {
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
        for(int i=0;i<segments.Count;i++)
        {
            var s=segments[i]; Vector3 dir=(s.b-s.a).normalized, side=new Vector3(dir.z,0,-dir.x);
            float len=Vector3.Distance(s.a,s.b);
            Vector3 middle=(s.a+s.b)*.5f;
            if(s.width>=11 && len>25 && middle.sqrMagnitude<1800f*1800f && signCount<100)
            {
                Vector3 p=middle+side*(s.width*.5f+2.3f);
                var cell=Cell(p,100);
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
            // Procedural frontage fills gaps outside mapped building footprints.
            if(s.width<11) continue;
            for(float t=16;t<len-8;t+=34)
                foreach(float sign in new[]{-1f,1f})
                {
                    if(rng.NextDouble()<.25) continue;
                    Vector3 p=s.a+dir*t+side*sign*(s.width*.5f+11);
                    if(!Clear(p,11,i)) continue;
                    var cell=Cell(p,20); bool overlap=false;
                    for(int x=-1;x<=1;x++) for(int z=-1;z<=1;z++)
                        if(occupied.TryGetValue(cell+new Vector2Int(x,z),out var list))
                            foreach(var q in list) if(Vector3.Distance(p,q)<18) overlap=true;
                    if(overlap) continue;
                    if(!occupied.TryGetValue(cell,out var placed)) occupied[cell]=placed=new List<Vector3>();
                    placed.Add(p);
                    float h=6+(float)rng.NextDouble()*15;
                    Vector3 size=new Vector3(12+(float)rng.NextDouble()*3,h,12+(float)rng.NextDouble()*3);
                    Get(walls,p).Box(p,size);
                    Get(roofs,p).Box(p+Vector3.up*h,new Vector3(size.x+.25f,.45f,size.z+.25f));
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
        foreach(var b in roofs.Values) b.Finish(root,MatHelper.Mat(new Color(.55f,.51f,.44f)),"Roof cell",false);
    }
}
~~~

## Assets/Scripts/RoadNavigator.cs

~~~csharp
using System.Collections.Generic;
using UnityEngine;

// Routes through shared OSM nodes and respects explicit one-way tags.
public class RoadNavigator
{
    struct Edge { public int a,b,oneway; public string name; }
    struct Link { public int to; public float length; }
    readonly List<Vector3> nodes=new List<Vector3>();
    readonly List<List<Link>> links=new List<List<Link>>();
    readonly List<Edge> edges=new List<Edge>();
    public RoadNavigator(RoadNetwork net)
    {
        var ids=new Dictionary<long,int>();
        int Node(long id,Vector3 p)
        {
            if(ids.TryGetValue(id,out int n)) return n;
            n=nodes.Count; ids[id]=n; nodes.Add(p); links.Add(new List<Link>()); return n;
        }
        foreach(var road in net.roads)
        {
            if(road.points==null || road.nodes==null || road.nodes.Length!=road.points.Length) continue;
            int prev=-1;
            for(int i=0;i<road.points.Length;i++)
            {
                var p=road.points[i];
                int n=Node(road.nodes[i],GeoConvert.ToWorld(p.lat,p.lng,net));
                if(prev>=0 && prev!=n)
                {
                    float len=Vector3.Distance(nodes[prev],nodes[n]);
                    if(len>.01f)
                    {
                        edges.Add(new Edge{a=prev,b=n,oneway=road.oneway,name=road.name});
                        if(road.oneway>=0) links[prev].Add(new Link{to=n,length=len});
                        if(road.oneway<=0) links[n].Add(new Link{to=prev,length=len});
                    }
                }
                prev=n;
            }
        }
    }
    int Snap(Vector3 p,out Vector3 point,out float t)
    {
        int best=-1; float bd=float.MaxValue; point=p; t=0;
        for(int i=0;i<edges.Count;i++)
        {
            var e=edges[i]; Vector3 a=nodes[e.a],d=nodes[e.b]-a;
            float u=Mathf.Clamp01(Vector3.Dot(p-a,d)/d.sqrMagnitude);
            Vector3 q=a+d*u; float ds=(p-q).sqrMagnitude;
            if(ds<bd){bd=ds;best=i;point=q;t=u;}
        }
        return best;
    }
    public string RoadName(Vector3 p)
    {
        int i=Snap(p,out _,out _); return i>=0?edges[i].name:"Unnamed road";
    }
    public bool Route(Vector3 from,Vector3 to,List<Vector3> result)
    {
        result.Clear();
        int si=Snap(from,out Vector3 start,out float st), ti=Snap(to,out Vector3 end,out float tt);
        if(si<0 || ti<0) return false;
        Edge s=edges[si], t=edges[ti];
        if(si==ti && (s.oneway==0 || (s.oneway>0 && tt>=st) || (s.oneway<0 && tt<=st)))
        { result.Add(start); result.Add(end); return true; }
        int count=nodes.Count;
        var dist=new float[count]; var prev=new int[count]; var closed=new bool[count];
        for(int i=0;i<count;i++){dist[i]=float.PositiveInfinity;prev[i]=-1;}
        var open=new SortedSet<(float score,int id)>();
        void Seed(int n,float d)
        {
            if(d>=dist[n]) return;
            dist[n]=d; open.Add((d+Vector3.Distance(nodes[n],end),n));
        }
        if(s.oneway<=0) Seed(s.a,Vector3.Distance(start,nodes[s.a]));
        if(s.oneway>=0) Seed(s.b,Vector3.Distance(start,nodes[s.b]));
        float best=float.PositiveInfinity; int last=-1;
        while(open.Count>0)
        {
            var item=open.Min; open.Remove(item);
            int n=item.id;
            if(closed[n]) continue;
            if(item.score>=best) break;
            closed[n]=true;
            if((n==t.a && t.oneway>=0) || (n==t.b && t.oneway<=0))
            {
                float total=dist[n]+Vector3.Distance(nodes[n],end);
                if(total<best){best=total;last=n;}
            }
            foreach(var l in links[n])
            {
                if(closed[l.to]) continue;
                float d=dist[n]+l.length;
                if(d>=dist[l.to]) continue;
                dist[l.to]=d; prev[l.to]=n;
                open.Add((d+Vector3.Distance(nodes[l.to],end),l.to));
            }
        }
        if(last<0) return false;
        var reverse=new List<Vector3>();
        for(int n=last;n>=0;n=prev[n]) reverse.Add(nodes[n]);
        result.Add(start);
        for(int i=reverse.Count-1;i>=0;i--) if((result[result.Count-1]-reverse[i]).sqrMagnitude>.01f) result.Add(reverse[i]);
        if((result[result.Count-1]-end).sqrMagnitude>.01f) result.Add(end);
        return true;
    }
}
~~~

## Assets/Scripts/NavigationSystem.cs

~~~csharp
using System.Collections.Generic;
using UnityEngine;

public class NavigationSystem : MonoBehaviour
{
    public RoadNavigator Planner { get; private set; }
    public readonly List<Vector3> Route = new List<Vector3>();
    public string Area { get; private set; } = "Rawalpindi";
    public string Instruction { get; private set; } = "";
    public float Remaining { get; private set; }
    public bool RouteAvailable { get; private set; }
    RoadNetwork network;
    float nextRoute, nextArea;
    Vector3 lastTarget;
    string pendingArea=""; int areaSamples;
    bool hadTarget;
    public void Init(CityGenerator city)
    {
        network=city.Network;
        Planner=new RoadNavigator(network);
    }
    public string AreaAt(Vector3 p)
    {
        string name="Rawalpindi"; float best=300f*300f;
        if(network?.areas==null) return name;
        foreach(var a in network.areas)
        {
            float d=(GeoConvert.ToWorld(a.lat,a.lng,network)-p).sqrMagnitude;
            if(d<best){best=d;name=a.name;}
        }
        return name;
    }
    void Update()
    {
        var gm=GameManager.Instance;
        if(!gm || !gm.Player || Planner==null) return;
        Vector3 pos=gm.Player.transform.position; pos.y=0;
        if(Time.time>=nextArea)
        {
            nextArea=Time.time+1;
            string area=AreaAt(pos);
            if(area==pendingArea) areaSamples++; else {pendingArea=area;areaSamples=1;}
            if(area!=Area && (Area=="Rawalpindi" || areaSamples>=2))
            {
                Area=area;
                HUD.Instance?.ShowArea(area);
            }
        }
        bool active=gm.Passengers && gm.Passengers.HasTarget;
        Vector3 target=active?gm.Passengers.TargetPoint:Vector3.zero;
        if(!active)
        {
            Route.Clear(); RouteAvailable=false; Instruction=""; Remaining=0; hadTarget=false;
            return;
        }
        if(Time.time<nextRoute && hadTarget && (target-lastTarget).sqrMagnitude<1) return;
        nextRoute=Time.time+1.5f; hadTarget=true; lastTarget=target;
        RouteAvailable=Planner.Route(pos,target,Route);
        Remaining=0;
        if(!RouteAvailable){Instruction="No connected route";return;}
        for(int i=1;i<Route.Count;i++) Remaining+=Vector3.Distance(Route[i-1],Route[i]);
        Instruction="Continue on "+Planner.RoadName(pos);
        float distance=0;
        for(int i=1;i+1<Route.Count;i++)
        {
            distance+=Vector3.Distance(Route[i-1],Route[i]);
            Vector3 a=Route[i]-Route[i-1],b=Route[i+1]-Route[i];
            if(a.sqrMagnitude<.01f || b.sqrMagnitude<.01f) continue;
            float angle=Vector3.SignedAngle(a,b,Vector3.up);
            if(Mathf.Abs(angle)<28 || distance<5) continue;
            Instruction=(angle>0?"Turn right":"Turn left")+" in "+Mathf.RoundToInt(distance)+" m";
            break;
        }
    }
}
~~~

## Assets/Scripts/NavigationHUD.cs

~~~csharp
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
        foreach(var seg in gm.City.RoadSegments) DrawWorld(seg[0],seg[1],span,Road,0);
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
        var go=new GameObject("Target label");
        go.transform.SetParent(transform,false); go.transform.localPosition=Vector3.up*4.4f;
        var mesh=go.AddComponent<TextMesh>();
        mesh.text=text; mesh.fontSize=64; mesh.characterSize=.12f;
        mesh.anchor=TextAnchor.MiddleCenter; mesh.alignment=TextAlignment.Center; mesh.color=color;
        var font=MatHelper.BuiltinFont();
        if(font){mesh.font=font;go.GetComponent<Renderer>().sharedMaterial=font.material;}
        label=go.transform;
        var post=gameObject.AddComponent<LineRenderer>();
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

## Assets/Scripts/PassengerSystem.cs

~~~csharp
using UnityEngine;

public class PassengerSystem : MonoBehaviour
{
    public enum State { Idle, Offered, ToPickup, ToDestination }
    public State Current;
    public bool IsOnline;
    public int OfferFare;
    public string FromArea="", ToArea="";
    Vector3 pickup,destination;
    GameObject passengerObj,marker;
    CityGenerator city;
    float timer;
    public void Init(CityGenerator c) { city=c; }
    void Update()
    {
        if(IsOnline && Current==State.Idle)
        {
            timer-=Time.deltaTime;
            if(timer<=0) NewOffer();
        }
        var player=GameManager.Instance?GameManager.Instance.Player:null;
        if(!player) return;
        float speed=player.GetComponent<Rigidbody>().linearVelocity.magnitude*3.6f;
        if(Current==State.ToPickup && Vector3.Distance(player.transform.position,pickup)<7 && speed<8)
        {
            Current=State.ToDestination;
            MoveMarker(destination,Color.green);
            if(passengerObj) Destroy(passengerObj);
            HUD.Instance?.ShowMessage("Passenger picked up. Follow the route to drop-off.");
            SoundManager.Instance?.Beep(990);
        }
        else if(Current==State.ToDestination && Vector3.Distance(player.transform.position,destination)<8 && speed<8)
            CompleteRide();
    }
    string PlaceName(Vector3 p)
    {
        var nav=GameManager.Instance.Navigation;
        string area=nav.AreaAt(p);
        return area=="Rawalpindi"?nav.Planner.RoadName(p):area+" · "+nav.Planner.RoadName(p);
    }
    void NewOffer()
    {
        var gm=GameManager.Instance;
        if(!city || !gm || !gm.Player || gm.Navigation?.Planner==null) { timer=3; return; }
        var planner=gm.Navigation.Planner;
        var path=new System.Collections.Generic.List<Vector3>();
        bool found=false;
        for(int i=0;i<20;i++)
        {
            pickup=city.RandomRoadPointNear(gm.Player.transform.position,120,400);
            destination=city.RandomRoadPointNear(pickup,220,650);
            if(planner.Route(gm.Player.transform.position,pickup,path) &&
               planner.Route(pickup,destination,path) && path.Count>1) { found=true; break; }
        }
        if(!found) { timer=5; return; }
        OfferFare=Mathf.RoundToInt(150+Vector3.Distance(pickup,destination)*.25f);
        FromArea=PlaceName(pickup); ToArea=PlaceName(destination);
        Current=State.Offered;
        HUD.Instance?.ShowOffer(FromArea,ToArea,OfferFare);
    }
    public void Accept()
    {
        if(Current!=State.Offered) return;
        Current=State.ToPickup;
        passengerObj=GameObject.CreatePrimitive(PrimitiveType.Capsule);
        passengerObj.name="Passenger";
        passengerObj.transform.position=pickup+Vector3.up;
        Destroy(passengerObj.GetComponent<Collider>());
        passengerObj.GetComponent<Renderer>().sharedMaterial=MatHelper.Mat(new Color(.9f,.5f,.1f));
        MoveMarker(pickup,Color.yellow);
        HUD.Instance?.HideOffer();
        HUD.Instance?.ShowMessage("Pickup: "+FromArea);
    }
    public void Counter()
    {
        if(Current!=State.Offered) return;
        if(Random.value<.5f)
        {
            OfferFare=Mathf.RoundToInt(OfferFare*1.2f);
            Accept();
        }
        else HUD.Instance?.ShowMessage("Passenger declined the higher fare.");
    }
    public void ToggleOnline()
    {
        IsOnline=!IsOnline; timer=1.5f;
        if(!IsOnline && Current==State.Offered){Current=State.Idle; HUD.Instance?.HideOffer();}
        HUD.Instance?.ShowMessage(IsOnline?"Online. Waiting for a ride.":"You are offline.");
    }
    public void Decline(){Current=State.Idle;timer=4;HUD.Instance?.HideOffer();}
    void MoveMarker(Vector3 pos,Color color)
    {
        if(marker) Destroy(marker);
        marker=new GameObject("GPS destination");
        marker.transform.position=pos+Vector3.up*.35f;
        var line=marker.AddComponent<LineRenderer>();
        line.useWorldSpace=false; line.loop=true; line.positionCount=48;
        line.startWidth=line.endWidth=.22f;
        line.sharedMaterial=MatHelper.Transparent(color,1);
        for(int i=0;i<48;i++)
        {
            float a=i*Mathf.PI*2/48;
            line.SetPosition(i,new Vector3(Mathf.Cos(a)*2.3f,0,Mathf.Sin(a)*2.3f));
        }
        marker.AddComponent<TargetBeacon>().Init(Current==State.ToPickup?"PICKUP":"DROP-OFF",color);
    }
    void CompleteRide()
    {
        SaveSystem.Cash+=OfferFare; SaveSystem.XP+=25;
        SaveSystem.Rating+=Random.value<.8f?.02f:-.05f;
        HUD.Instance?.ShowMessage("Ride complete! Earned Rs "+OfferFare);
        SoundManager.Instance?.Cash();
        if(marker) Destroy(marker);
        if(passengerObj) Destroy(passengerObj);
        Current=State.Idle; timer=5;
        HUD.Instance?.RefreshStats();
    }
    public Vector3 TargetPoint=>Current==State.ToPickup?pickup:destination;
    public bool HasTarget=>Current==State.ToPickup || Current==State.ToDestination;
}
~~~

## Assets/Scripts/TrafficAI.cs

~~~csharp
using System.Collections.Generic;
using UnityEngine;
// Traffic: cars + rickshaws road SEGMENTS par chalte hain (left lane), segment
// ke end par agla segment ya wapas mud jate hain. Pehle random waypoint ki
// taraf seedha chal kar buildings ke andar se guzarte thay.
public class TrafficAI : MonoBehaviour
{
    class Agent
    {
        public Rigidbody rb; public Vector3 a, b; public float t, speed; public int dir = 1;
    }
    List<Agent> agents = new List<Agent>(); CityGenerator city;
    System.Random rng = new System.Random(99);

    public void Init(CityGenerator c, int count = 14)
    {
        city = c;
        if (city == null || city.RoadSegments.Count == 0) return;
        for (int i = 0; i < count; i++)
        {
            bool rickshaw = i % 3 == 0;
            var seg = city.RoadSegments[rng.Next(city.RoadSegments.Count)];
            var go = new GameObject(rickshaw ? "Rickshaw" : "TrafficCar");
            var rb = go.AddComponent<Rigidbody>(); rb.mass = rickshaw ? 350 : 900;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var col = go.AddComponent<BoxCollider>();
            col.size = rickshaw ? new Vector3(1.3f,1.5f,2.6f) : new Vector3(1.7f,1.2f,4.2f);
            col.center = Vector3.up * 0.4f;
            if (rickshaw)
            {
                MatHelper.Box(go.transform, "Body", new Vector3(0,0.55f,-0.3f), new Vector3(1.3f,1.1f,1.7f), new Color(0.1f,0.55f,0.25f));
                MatHelper.Box(go.transform, "Front", new Vector3(0,0.45f,0.95f), new Vector3(0.9f,0.9f,0.8f), new Color(0.95f,0.8f,0.1f));
            }
            else
            {
                var cols = new[]{ Color.white, new Color(0.7f,0.7f,0.72f), new Color(0.2f,0.3f,0.6f), new Color(0.6f,0.15f,0.15f) };
                MatHelper.Box(go.transform, "Body", new Vector3(0,0.45f,0), new Vector3(1.7f,0.75f,4.2f), cols[i % cols.Length], 0.5f, 0.7f);
                MatHelper.Box(go.transform, "Cabin", new Vector3(0,1.0f,-0.2f), new Vector3(1.55f,0.6f,2.1f), new Color(0.1f,0.13f,0.18f), 0.8f, 0.9f);
            }
            foreach (var cc in go.GetComponentsInChildren<Collider>())
                if (cc.gameObject != go) Destroy(cc);
            var agent = new Agent { rb = rb, a = seg[0], b = seg[1],
                t = (float)rng.NextDouble(), speed = rickshaw ? 8f : 11f, dir = rng.Next(2) == 0 ? 1 : -1 };
            go.transform.position = LanePoint(agent) + Vector3.up * 0.6f;
            go.transform.rotation=Quaternion.LookRotation((agent.b-agent.a)*agent.dir);
            agents.Add(agent);
        }
    }
    Vector3 LanePoint(Agent ag)
    {
        Vector3 p = Vector3.Lerp(ag.a, ag.b, ag.t);
        Vector3 dirv = (ag.b - ag.a).normalized * ag.dir;
        Vector3 right = new Vector3(dirv.z, 0, -dirv.x);
        return p - right * 1.5f; // left lane (Pakistan left-hand traffic)
    }
    void FixedUpdate()
    {
        var player = GameManager.Instance ? GameManager.Instance.Player : null;
        foreach (var ag in agents)
        {
            float segLen = Vector3.Distance(ag.a, ag.b);
            if (segLen < 1f) continue;
            float sp = ag.speed;
            // Player saamne qareeb ho to slow (takkar se bachao)
            if (player)
            {
                Vector3 toPlayer = player.transform.position - ag.rb.position;
                if (toPlayer.magnitude < 11f && Vector3.Dot(ag.rb.transform.forward, toPlayer.normalized) > 0.6f) sp = 1.5f;
            }
            ag.t += ag.dir * sp * Time.fixedDeltaTime / segLen;
            if (ag.t > 1f || ag.t < 0f)
            {
                Vector3 junction=ag.dir>0?ag.b:ag.a;
                var choices=new List<(Vector3 a,Vector3 b,int dir)>();
                foreach(var seg in city.RoadSegments)
                {
                    if((seg[0]-junction).sqrMagnitude<.25f && (seg[1]-ag.a).sqrMagnitude>.25f && (seg[1]-ag.b).sqrMagnitude>.25f)
                        choices.Add((seg[0],seg[1],1));
                    else if((seg[1]-junction).sqrMagnitude<.25f && (seg[0]-ag.a).sqrMagnitude>.25f && (seg[0]-ag.b).sqrMagnitude>.25f)
                        choices.Add((seg[0],seg[1],-1));
                }
                if(choices.Count>0)
                {
                    var c=choices[rng.Next(choices.Count)];
                    ag.a=c.a; ag.b=c.b; ag.dir=c.dir; ag.t=c.dir>0?0:1;
                }
                else {ag.dir=-ag.dir;ag.t=Mathf.Clamp01(ag.t);}
            }
            Vector3 target = LanePoint(ag) + Vector3.up * 0.6f;
            Vector3 to = target - ag.rb.position; to.y = 0;
            if (to.sqrMagnitude > 0.01f)
            {
                Quaternion want = Quaternion.LookRotation(to.normalized);
                ag.rb.MoveRotation(Quaternion.Slerp(ag.rb.rotation, want, Time.fixedDeltaTime * 2.2f));
            }
            Vector3 vel = ag.rb.transform.forward * sp; vel.y = ag.rb.linearVelocity.y;
            ag.rb.linearVelocity = Vector3.Lerp(ag.rb.linearVelocity, vel, Time.fixedDeltaTime * 2.5f);
        }
    }
}
~~~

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
        }
        AssetDatabase.SaveAssets();
    }
}
~~~

## Tools/import-osm.cjs

~~~javascript
const fs=require('fs');
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,''));
const data=read('MapData/rawalpindi-osm-roads.json');
const detail=read('MapData/rawalpindi-saddar-details.json');
const widths={primary:20,secondary:15,tertiary:11,residential:8,unclassified:8,service:6,living_street:6};
const ways=new Map();
for(const e of [...data.elements,...detail.elements]) if(e.type==='way') ways.set(e.id,e);
const english=t=>t['name:en'] || (t.name && /^[\x20-\x7e]+$/.test(t.name) ? t.name : null);
const roads=[...ways.values()].filter(e=>e.geometry?.length>1 && e.nodes?.length===e.geometry.length && widths[e.tags?.highway]).flatMap(e=>{
  const t=e.tags;
  const runs=[];let run=[];
  for(let i=0;i<e.geometry.length;i++){
    const p=e.geometry[i];
    if(p.lat>=33.578 && p.lat<=33.622 && p.lon>=73.018 && p.lon<=73.092) run.push(i);
    else {if(run.length>1)runs.push(run);run=[];}
  }
  if(run.length>1)runs.push(run);
  return runs.map(indices=>({name:english(t)||'Unnamed road',width:widths[t.highway],
    oneway:t.oneway==='-1'?-1:['yes','1','true'].includes(t.oneway)||t.junction==='roundabout'?1:0,
    nodes:indices.map(i=>e.nodes[i]),points:indices.map(i=>({lat:e.geometry[i].lat,lng:e.geometry[i].lon}))}));
});
const buildings=[...ways.values()].filter(e=>e.tags?.building && e.geometry?.length>=4 && e.nodes?.[0]===e.nodes?.[e.nodes.length-1]).map(e=>{
  const t=e.tags;let h=parseFloat(t.height)||parseFloat(t['building:levels'])*3||9+(e.id%7);
  return {height:Math.max(3,Math.min(50,h)),points:e.geometry.slice(0,-1).map(p=>({lat:p.lat,lng:p.lon}))};
});
const areas=[
{name:'Saddar',lat:33.59784,lng:73.05148},
{name:'Raja Bazaar',lat:33.61231,lng:73.05634},
{name:'Rawalpindi Railway Station',lat:33.60375,lng:73.0483},
{name:'Liaquat Bagh',lat:33.60624,lng:73.06406},
{name:'Committee Chowk',lat:33.6123,lng:73.0662},

{name:'Commercial Market',lat:33.642,lng:73.058},
{name:'Satellite Town',lat:33.648,lng:73.058},
{name:'Faizabad',lat:33.665,lng:73.085}
].filter(a=>a.lat>=33.58&&a.lat<=33.62&&a.lng>=73.02&&a.lng<=73.09);
const net={isOsm:true,note:'© OpenStreetMap contributors, ODbL. Central Rawalpindi road extract and Saddar building footprints.',originLat:33.599,originLng:73.055,worldScale:1,roads,buildings,areas};
fs.writeFileSync('Assets/Resources/rawalpindi_osm.json',JSON.stringify(net));
console.log('Imported',roads.length,'ways,',roads.reduce((n,r)=>n+r.points.length-1,0),'segments,',buildings.length,'building footprints');
~~~

## Tools/import-osm-details.ps1

~~~powershell
$ErrorActionPreference='Stop'
$xml=[System.Xml.XmlDocument]::new()
$xml.Load((Join-Path $PSScriptRoot '../MapData/rawalpindi-saddar.osm'))
$nodes=@{}
foreach($n in $xml.SelectNodes('/osm/node')){
    $nodes[$n.GetAttribute('id')]=@{lat=[double]$n.GetAttribute('lat');lon=[double]$n.GetAttribute('lon')}
}
$ways=[System.Collections.Generic.List[object]]::new()
foreach($way in $xml.SelectNodes('/osm/way')){
    $tags=@{}
    foreach($tag in $way.SelectNodes('tag')){ $tags[$tag.GetAttribute('k')]=$tag.GetAttribute('v') }
    if(!$tags.ContainsKey('highway') -and !$tags.ContainsKey('building')){continue}
    $ids=@();$geometry=@()
    foreach($nd in $way.SelectNodes('nd')){
        $id=$nd.GetAttribute('ref')
        if($nodes.ContainsKey($id)){ $ids+= [long]$id; $geometry+= $nodes[$id] }
    }
    if($geometry.Count -ge 2){
        $ways.Add(@{type='way';id=[long]$way.GetAttribute('id');nodes=$ids;geometry=$geometry;tags=$tags})
    }
}
@{elements=$ways.ToArray()} | ConvertTo-Json -Depth 12 -Compress | Set-Content -Encoding UTF8 (Join-Path $PSScriptRoot '../MapData/rawalpindi-saddar-details.json')
Write-Output "Extracted $($ways.Count) ways"
~~~

## Tools/check-map.cjs

~~~javascript
const fs=require('fs'),n=JSON.parse(fs.readFileSync('Assets/Resources/rawalpindi_osm.json','utf8'));
const pos=new Map(),adj=new Map();let errors=0,segments=0;
for(const r of n.roads){
  if(r.nodes.length!==r.points.length){errors++;continue;}
  for(let i=0;i<r.nodes.length;i++){
    const id=r.nodes[i],p=r.points[i],old=pos.get(id);
    if(old && (Math.abs(old.lat-p.lat)>1e-6 || Math.abs(old.lng-p.lng)>1e-6))errors++;
    pos.set(id,p);if(!adj.has(id))adj.set(id,[]);
    if(!i)continue;
    const a=r.nodes[i-1],b=id;segments++;
    if(r.oneway>=0)adj.get(a).push(b);
    if(r.oneway<=0)adj.get(b).push(a);
  }
}
const dist=(a,b)=>Math.hypot((a.lat-b.lat)*110540,(a.lng-b.lng)*111320*Math.cos(33.599*Math.PI/180));
function nearest(p){let best=null,d=Infinity;for(const [id,q] of pos){const v=dist(p,q);if(v<d){d=v;best=id;}}return best;}
function reachable(start,end){const seen=new Set([start]),q=[start];while(q.length){const a=q.pop();if(a===end)return true;for(const b of adj.get(a)||[])if(!seen.has(b)){seen.add(b);q.push(b);}}return false;}
const saddar=nearest({lat:33.59784,lng:73.05148});
console.log({ways:n.roads.length,segments,nodes:pos.size,buildingFootprints:n.buildings.length,coordinateErrors:errors});
for(const a of n.areas) console.log('Saddar -> '+a.name,reachable(saddar,nearest(a)));
if(errors)process.exitCode=1;
~~~

## ProjectSettings/GraphicsSettings.asset

~~~yaml
%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!30 &1
GraphicsSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 16
  m_Deferred:
    m_Mode: 1
    m_Shader: {fileID: 69, guid: 0000000000000000f000000000000000, type: 0}
  m_DeferredReflections:
    m_Mode: 1
    m_Shader: {fileID: 74, guid: 0000000000000000f000000000000000, type: 0}
  m_ScreenSpaceShadows:
    m_Mode: 1
    m_Shader: {fileID: 64, guid: 0000000000000000f000000000000000, type: 0}
  m_DepthNormals:
    m_Mode: 1
    m_Shader: {fileID: 62, guid: 0000000000000000f000000000000000, type: 0}
  m_MotionVectors:
    m_Mode: 1
    m_Shader: {fileID: 75, guid: 0000000000000000f000000000000000, type: 0}
  m_LightHalo:
    m_Mode: 1
    m_Shader: {fileID: 105, guid: 0000000000000000f000000000000000, type: 0}
  m_LensFlare:
    m_Mode: 1
    m_Shader: {fileID: 102, guid: 0000000000000000f000000000000000, type: 0}
  m_VideoShadersIncludeMode: 2
  m_AlwaysIncludedShaders:
  - {fileID: 46, guid: 0000000000000000f000000000000000, type: 0}
  - {fileID: 7, guid: 0000000000000000f000000000000000, type: 0}
  - {fileID: 15104, guid: 0000000000000000f000000000000000, type: 0}
  - {fileID: 15105, guid: 0000000000000000f000000000000000, type: 0}
  - {fileID: 15106, guid: 0000000000000000f000000000000000, type: 0}
  - {fileID: 10753, guid: 0000000000000000f000000000000000, type: 0}
  - {fileID: 10770, guid: 0000000000000000f000000000000000, type: 0}
  - {fileID: 10783, guid: 0000000000000000f000000000000000, type: 0}
  m_PreloadedShaders: []
  m_PreloadShadersBatchTimeLimit: -1
  m_GraphicsStateCollection: {fileID: 0}
  m_CollectionStartupAction: 0
  m_TraceSavePath: TracedCollection
  m_TraceSendToEditor: 1
  m_AdditionalWarmupCollections: []
  m_WarmupAsync: 1
  m_EnableCacheMissTracing: 0
  m_WarmupProgressivelyLimit: -1
  m_CacheMissCollectionPath: CacheMissCollection
  m_SpritesDefaultMaterial: {fileID: 10754, guid: 0000000000000000f000000000000000, type: 0}
  m_SkinningComputeShader: {fileID: 300, guid: 0000000000000000f000000000000000, type: 0}
  m_BlendShapeComputeShader: {fileID: 301, guid: 0000000000000000f000000000000000, type: 0}
  m_CustomRenderPipeline: {fileID: 0}
  m_TransparencySortMode: 0
  m_TransparencySortAxis: {x: 0, y: 0, z: 1}
  m_DefaultRenderingPath: 1
  m_DefaultMobileRenderingPath: 1
  m_TierSettings: []
  m_LightmapStripping: 0
  m_FogStripping: 0
  m_InstancingStripping: 0
  m_BrgStripping: 0
  m_DefaultLightBaker: 0
  m_LightmapKeepPlain: 1
  m_LightmapKeepDirCombined: 1
  m_LightmapKeepDynamicPlain: 1
  m_LightmapKeepDynamicDirCombined: 1
  m_LightmapKeepShadowMask: 1
  m_LightmapKeepSubtractive: 1
  m_FogKeepLinear: 1
  m_FogKeepExp: 1
  m_FogKeepExp2: 1
  m_AlbedoSwatchInfos: []
  m_RenderPipelineGlobalSettingsMap: {}
  m_ShaderBuildSettings:
    keywordDeclarationOverrides: []
    numInternalDefines: 0
    defines: []
    compilerSettings: []
    fastBuildMode: 0
  m_LightsUseLinearIntensity: 0
  m_LightsUseColorTemperature: 0
  m_LogWhenShaderIsCompiled: 0
  m_LightProbeOutsideHullStrategy: 1
  m_CameraRelativeLightCulling: 0
  m_CameraRelativeShadowCulling: 0
  m_DefaultMeshBufferTarget: 0
~~~

