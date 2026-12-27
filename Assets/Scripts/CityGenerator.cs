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
    // Parallel to RoadSegments: real OSM width (metres) and one-way flag.
    public List<float> RoadSegmentWidths = new List<float>();
    public List<int> RoadSegmentOneway = new List<int>();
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
        RoadPoints.Clear(); RoadSegments.Clear(); RoadSegmentWidths.Clear(); RoadSegmentOneway.Clear();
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
                if ((a-b).sqrMagnitude > 1f) { RoadSegments.Add(new[]{b,a}); RoadSegmentWidths.Add(road.width); RoadSegmentOneway.Add(road.oneway); }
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
                        if (col.name=="OSM road cell" || col.name=="RoadBarrier" || col.name.StartsWith("SpeedBreaker") || col.name.EndsWith(" Surface") || col.attachedRigidbody || col.gameObject.name == "Ground") continue;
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
            if (!col || col is MeshCollider || col.name=="RoadBarrier" || col.name.StartsWith("SpeedBreaker")) continue;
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
        // Realistic low Pakistani breaker with ramp colliders (shared builder).
        SpeedBreakerBuilder.Build(transform, pos, dir.normalized, w);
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






