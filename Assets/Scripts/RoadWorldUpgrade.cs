using System.Collections.Generic;
using UnityEngine;

// Real-map upgrade (27 Dec 2026): virtual road-edge barriers, distance
// boards and shared speed-breaker construction.
//
// Best-practice method (GTA / Bus Simulator Indonesia style boundary):
// invisible colliders just outside both road edges keep the player on the
// road network. 163 km of OSM roads would need ~13,000 static colliders, so
// barrier chunks are precomputed once and only the chunks within 230 m of
// the player are streamed into a fixed pool of box colliders. Openings are
// left at junctions (trimmed by the crossing road's width) and wherever a
// barrier chunk would cross another road, so turns always work. Barriers
// live on their own physics layer: the player collides with them, traffic
// AI and ride markers ignore them.
public static class RoadLayers
{
    public const int Player = 8;
    public const int Barrier = 9;
    public const int Traffic = 10;
    public const int Pedestrian = 11;

    public static void Setup()
    {
        // Player <-> Barrier: collide (that is the whole point).
        // Traffic <-> Barrier: ignore, traffic follows the road graph itself.
        Physics.IgnoreLayerCollision(Barrier, Traffic, true);
        Physics.IgnoreLayerCollision(Barrier, Barrier, true);
        Physics.IgnoreLayerCollision(Barrier, 0, true); // static scenery
        // Traffic vehicles do not pile into each other physically; their
        // following logic handles spacing. Player <-> Traffic still collides.
        Physics.IgnoreLayerCollision(Traffic, Traffic, true);
        // On-foot character: road-edge barriers must not block footpaths or
        // crossings, and traffic must not shove the character. Buildings,
        // ground (layer 0) and the player vehicle still collide.
        Physics.IgnoreLayerCollision(Pedestrian, Barrier, true);
        Physics.IgnoreLayerCollision(Pedestrian, Traffic, true);
        Physics.IgnoreLayerCollision(Pedestrian, Pedestrian, true);
    }

    public static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
    }
}

public class RoadBarrierSystem : MonoBehaviour
{
    struct Chunk { public Vector3 centre; public Quaternion rot; public float length; }
    struct Seg { public Vector3 a, b; public float width; }

    readonly List<Chunk> chunks = new List<Chunk>();
    readonly Dictionary<Vector2Int, List<int>> grid = new Dictionary<Vector2Int, List<int>>();
    readonly List<Seg> segs = new List<Seg>();
    readonly Dictionary<Vector2Int, List<int>> segGrid = new Dictionary<Vector2Int, List<int>>();
    BoxCollider[] pool;
    CityGenerator city;
    float nextUpdate, resetCooldown;
    const float StreamRadius = 230f;
    const int PoolSize = 440;

    static Vector2Int Cell(Vector3 p, float size) =>
        new Vector2Int(Mathf.FloorToInt(p.x / size), Mathf.FloorToInt(p.z / size));
    static Vector2Int NodeKey(Vector3 p) =>
        new Vector2Int(Mathf.RoundToInt(p.x * 2f), Mathf.RoundToInt(p.z * 2f));

    public void Init(CityGenerator c)
    {
        city = c;
        RoadLayers.Setup();
        if (city == null || city.RoadSegments.Count == 0) return;

        for (int i = 0; i < city.RoadSegments.Count; i++)
        {
            float w = i < city.RoadSegmentWidths.Count ? city.RoadSegmentWidths[i] : 11f;
            segs.Add(new Seg { a = city.RoadSegments[i][0], b = city.RoadSegments[i][1], width = w });
        }
        // Segment grid (for "is this point inside another road?" tests).
        for (int i = 0; i < segs.Count; i++)
        {
            var min = Cell(Vector3.Min(segs[i].a, segs[i].b) - Vector3.one * 30f, 60f);
            var max = Cell(Vector3.Max(segs[i].a, segs[i].b) + Vector3.one * 30f, 60f);
            for (int x = min.x; x <= max.x; x++)
                for (int z = min.y; z <= max.y; z++)
                {
                    var key = new Vector2Int(x, z);
                    if (!segGrid.TryGetValue(key, out var list)) segGrid[key] = list = new List<int>();
                    list.Add(i);
                }
        }
        // Junction info: how many segment ends meet, and the widest road there.
        var nodeDegree = new Dictionary<Vector2Int, int>();
        var nodeWidth = new Dictionary<Vector2Int, float>();
        foreach (var s in segs)
            foreach (var p in new[] { s.a, s.b })
            {
                var key = NodeKey(p);
                nodeDegree.TryGetValue(key, out int d); nodeDegree[key] = d + 1;
                nodeWidth.TryGetValue(key, out float w); nodeWidth[key] = Mathf.Max(w, s.width);
            }

        float TrimAt(Vector3 p)
        {
            var key = NodeKey(p);
            int degree = nodeDegree.TryGetValue(key, out int d) ? d : 1;
            if (degree >= 3)
            {
                // Junction: leave an opening as wide as the crossing road so
                // the player can turn into it, plus a small margin.
                float crossing = nodeWidth.TryGetValue(key, out float w) ? w : 11f;
                return Mathf.Clamp(crossing * 0.5f + 1.2f, 4f, 12f);
            }
            if (degree == 1) return 0.5f;   // dead end: barrier closes the end
            return -0.6f;                   // bend/continuation: slight overlap
        }

        for (int i = 0; i < segs.Count; i++)
        {
            var s = segs[i];
            Vector3 delta = s.b - s.a;
            float len = delta.magnitude;
            if (len < 2f) continue;
            Vector3 dir = delta / len;
            Vector3 side = new Vector3(dir.z, 0, -dir.x);
            float trimA = TrimAt(s.a), trimB = TrimAt(s.b);
            float from = trimA, to = len - trimB;
            if (to - from < 1.5f) continue;
            foreach (float sign in new[] { -1f, 1f })
            {
                float offset = s.width * 0.5f + 0.55f; // just outside the kerb
                for (float t = from; t < to; t += 28f)
                {
                    float end = Mathf.Min(t + 28f, to);
                    if (end - t < 1.2f) continue;
                    Vector3 mid = s.a + dir * ((t + end) * 0.5f) + side * sign * offset;
                    // Skip chunks that would cross another road (junction
                    // mouths, overlapping carriageways): the opening must
                    // stay drivable.
                    if (InsideOtherRoad(mid, i)) continue;
                    var chunk = new Chunk
                    {
                        centre = mid + Vector3.up * 1.1f,
                        rot = Quaternion.LookRotation(dir),
                        length = end - t + 0.4f
                    };
                    int index = chunks.Count;
                    chunks.Add(chunk);
                    var key = Cell(mid, 100f);
                    if (!grid.TryGetValue(key, out var list)) grid[key] = list = new List<int>();
                    list.Add(index);
                }
            }
        }

        pool = new BoxCollider[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            var go = new GameObject("RoadBarrier");
            go.transform.SetParent(transform, false);
            go.layer = RoadLayers.Barrier;
            var col = go.AddComponent<BoxCollider>();
            col.enabled = false;
            pool[i] = col;
        }
        Debug.Log("Road barriers: " + chunks.Count + " chunks precomputed, " +
                  PoolSize + " streamed colliders around the player.");
    }

    bool InsideOtherRoad(Vector3 p, int ignore)
    {
        if (!segGrid.TryGetValue(Cell(p, 60f), out var list)) return false;
        foreach (int i in list)
        {
            if (i == ignore) continue;
            var s = segs[i];
            Vector3 d = s.b - s.a;
            float t = Mathf.Clamp01(Vector3.Dot(p - s.a, d) / Mathf.Max(0.001f, d.sqrMagnitude));
            if (Vector3.Distance(p, s.a + d * t) < s.width * 0.5f + 0.2f) return true;
        }
        return false;
    }

    // Distance from a point to the nearest road centreline, and that road's
    // half width. Used by the off-road safety net.
    bool NearestRoadDistance(Vector3 p, out float distance, out float halfWidth)
    {
        distance = float.MaxValue; halfWidth = 5.5f;
        if (!segGrid.TryGetValue(Cell(p, 60f), out var list)) return false;
        foreach (int i in list)
        {
            var s = segs[i];
            Vector3 d = s.b - s.a;
            float t = Mathf.Clamp01(Vector3.Dot(p - s.a, d) / Mathf.Max(0.001f, d.sqrMagnitude));
            float dist = Vector3.Distance(p, s.a + d * t);
            if (dist < distance) { distance = dist; halfWidth = s.width * 0.5f; }
        }
        return distance < float.MaxValue;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (pool == null || !gm || !gm.Player) return;
        if (Time.time < nextUpdate) return;
        nextUpdate = Time.time + 0.4f;
        Vector3 player = gm.FocusPosition;

        // Stream barrier chunks near the player into the pool (nearest first).
        var candidates = new List<(float dist, int index)>();
        var centre = Cell(player, 100f);
        for (int x = -3; x <= 3; x++)
            for (int z = -3; z <= 3; z++)
            {
                if (!grid.TryGetValue(centre + new Vector2Int(x, z), out var list)) continue;
                foreach (int i in list)
                {
                    float d = Vector3.Distance(player, chunks[i].centre);
                    if (d < StreamRadius) candidates.Add((d, i));
                }
            }
        candidates.Sort((a, b) => a.dist.CompareTo(b.dist));
        int used = Mathf.Min(candidates.Count, pool.Length);
        for (int i = 0; i < pool.Length; i++)
        {
            if (i < used)
            {
                var chunk = chunks[candidates[i].index];
                var col = pool[i];
                col.transform.position = chunk.centre;
                col.transform.rotation = chunk.rot;
                col.size = new Vector3(0.6f, 2.2f, chunk.length);
                col.enabled = true;
            }
            else pool[i].enabled = false;
        }

        // Safety net: if the vehicle somehow ends up well off the road
        // network (physics glitch, barrier gap), put it back on the road.
        resetCooldown -= 0.4f;
        Vector3 flat = player; flat.y = 0;
        // Off-road safety net is for the vehicle only; on foot the player
        // may legitimately be on footpaths, in markets, anywhere.
        bool offRoad = !gm.OnFoot && (player.y < -4f ||
            (NearestRoadDistance(flat, out float dist, out float half) && dist > half + 7f));
        if (offRoad && resetCooldown <= 0f)
        {
            resetCooldown = 4f;
            gm.ResetCar();
            HUD.Instance?.ShowMessage("Back on the road.");
        }
    }
}

// Pakistani speed breaker: yellow/black stripes, realistic low profile
// (about 0.12 m high, 1.1 m deep) with two sloped ramp colliders so the
// suspension bounces instead of the car launching or stopping dead.
public static class SpeedBreakerBuilder
{
    public static void Build(Transform root, Vector3 pos, Vector3 dir, float roadWidth)
    {
        dir.y = 0; dir.Normalize();
        Vector3 side = new Vector3(dir.z, 0, -dir.x);
        Quaternion rot = Quaternion.LookRotation(dir);
        float width = Mathf.Max(3f, roadWidth - 1.2f);
        int stripes = 7;
        for (int i = 0; i < stripes; i++)
        {
            float off = -width / 2f + (i + 0.5f) * (width / stripes);
            var stripe = MatHelper.Detail(root, "SpeedBreakerStripe",
                pos + side * off + Vector3.up * 0.19f,
                new Vector3(width / stripes, 0.12f, 1.1f),
                i % 2 == 0 ? new Color(0.92f, 0.75f, 0.12f) : new Color(0.1f, 0.1f, 0.1f),
                0f, 0.35f);
            stripe.transform.rotation = rot;
        }
        // Ramp colliders (invisible): up-slope and down-slope.
        foreach (float sign in new[] { -1f, 1f })
        {
            var go = new GameObject("SpeedBreakerRamp");
            go.transform.SetParent(root, false);
            go.transform.position = pos + dir * sign * 0.28f + Vector3.up * 0.16f;
            go.transform.rotation = rot * Quaternion.Euler(sign * 13f, 0, 0);
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(width, 0.05f, 0.62f);
        }
    }
}

// Green distance board near Saddar with real route distances (graph metres,
// 1 world unit = 1 metre) to the named areas.
public static class DistanceBoards
{
    public static void Build(Transform root, CityGenerator city, RoadNavigator planner)
    {
        if (city == null || city.Network?.areas == null || planner == null) return;
        var areas = city.Network.areas;
        if (areas.Length == 0) return;
        Vector3 anchor = GeoConvert.ToWorld(areas[0].lat, areas[0].lng, city.Network);
        if (!city.NearestRoad(anchor, out Vector3 centre, out Vector3 dir)) return;
        Vector3 side = new Vector3(dir.z, 0, -dir.x);
        Vector3 pos = centre + side * 9.5f;
        Quaternion rot = Quaternion.LookRotation(side); // face the road

        var lines = new List<string> { areas[0].name.ToUpperInvariant() };
        var path = new List<Vector3>();
        // Board space is limited: main destinations only, Faizabad included.
        string[] boardAreas = { "Raja Bazaar", "Rawalpindi Railway Station",
            "Committee Chowk", "Faizabad", "Chakri Road", "Old Airport" };
        foreach (var area in areas)
        {
            if (area == areas[0]) continue;
            if (System.Array.IndexOf(boardAreas, area.name) < 0) continue;
            Vector3 target = GeoConvert.ToWorld(area.lat, area.lng, city.Network);
            string distText;
            if (planner.Route(centre, target, path) && path.Count > 1)
            {
                float metres = 0;
                for (int i = 1; i < path.Count; i++) metres += Vector3.Distance(path[i - 1], path[i]);
                distText = metres >= 1000f ? (metres / 1000f).ToString("0.0") + " km"
                                           : Mathf.RoundToInt(metres) + " m";
            }
            else distText = Mathf.RoundToInt(Vector3.Distance(centre, target)) + " m";
            lines.Add(area.name + "  " + distText);
        }

        var pole = MatHelper.Detail(root, "DistanceBoardPole", pos + Vector3.up * 1.6f,
            new Vector3(0.18f, 3.2f, 0.18f), new Color(0.32f, 0.35f, 0.36f));
        pole.transform.rotation = rot;
        var board = MatHelper.Detail(root, "DistanceBoard", pos + Vector3.up * 3.6f,
            new Vector3(6.4f, 2.6f, 0.16f), new Color(0.05f, 0.32f, 0.18f), 0.1f, 0.4f);
        board.transform.rotation = rot;
        var go = new GameObject("DistanceBoardText");
        go.transform.SetParent(root, false);
        go.transform.position = pos + Vector3.up * 3.6f - side * 0.11f;
        go.transform.rotation = rot;
        var text = go.AddComponent<TextMesh>();
        text.text = string.Join("\n", lines);
        text.fontSize = 44; text.characterSize = 0.07f;
        text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center;
        text.color = Color.white;
        var font = MatHelper.BuiltinFont();
        if (font) { text.font = font; WorldSign.Attach(go, font); }
    }
}
