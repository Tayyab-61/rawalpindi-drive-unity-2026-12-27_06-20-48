using System.Collections.Generic;
using UnityEngine;

// Imported cars follow the road graph. Kinematic bodies keep them on the lane
// even when they touch the player or scenery.
public class TrafficAI : MonoBehaviour
{
    class Agent
    {
        public GameObject go;
        public Rigidbody rb;
        public int seg, dir;
        public float t, cruise, current;
        public bool turning;
        public int nextSeg, nextDir;
        public float nextT, turnT, turnLength;
        public Vector3 turnStart, turnControl, turnEnd;
    }

    readonly List<Agent> agents = new List<Agent>();
    readonly Dictionary<Vector2Int, List<int>> adjacency = new Dictionary<Vector2Int, List<int>>();
    readonly Dictionary<Vector2Int, List<int>> segGrid = new Dictionary<Vector2Int, List<int>>();
    const float GridCell = 100f;
    readonly HashSet<int> seenScratch = new HashSet<int>();
    static Vector2Int GridKey(Vector3 p) =>
        new Vector2Int(Mathf.FloorToInt(p.x / GridCell), Mathf.FloorToInt(p.z / GridCell));
    readonly System.Random rng = new System.Random(99);
    CityGenerator city;
    float respawnTimer;

    // Snapshot for PedestrianSystem gap checks (preallocated, no GC).
    public readonly Vector3[] AgentPositions = new Vector3[64];
    public readonly Vector3[] AgentForwards = new Vector3[64];
    public int AgentCount { get; private set; }

    public void CollectVisualRoots(List<GameObject> roots)
    {
        foreach (var agent in agents) if (agent.go) roots.Add(agent.go);
    }

    static Vector2Int NodeKey(Vector3 p) =>
        new Vector2Int(Mathf.RoundToInt(p.x * 2f), Mathf.RoundToInt(p.z * 2f));

    float Width(int seg) => seg < city.RoadSegmentWidths.Count ? city.RoadSegmentWidths[seg] : 11f;
    int OneWay(int seg) => seg < city.RoadSegmentOneway.Count ? city.RoadSegmentOneway[seg] : 0;
    float Length(int seg) => Vector3.Distance(city.RoadSegments[seg][0], city.RoadSegments[seg][1]);

    public void Init(CityGenerator c, int count = 42)
    {
        city = c;
        RoadLayers.Setup();
        if (city == null || city.RoadSegments.Count == 0) return;
        for (int i = 0; i < city.RoadSegments.Count; i++)
        {
            foreach (var p in city.RoadSegments[i])
            {
                var key = NodeKey(p);
                if (!adjacency.TryGetValue(key, out var list)) adjacency[key] = list = new List<int>();
                if (!list.Contains(i)) list.Add(i);
            }
        }

        for (int i = 0; i < city.RoadSegments.Count; i++)
        {
            var s = city.RoadSegments[i];
            var min = GridKey(Vector3.Min(s[0], s[1]) - Vector3.one * 30f);
            var max = GridKey(Vector3.Max(s[0], s[1]) + Vector3.one * 30f);
            for (int x = min.x; x <= max.x; x++)
                for (int z = min.y; z <= max.y; z++)
                {
                    var key = new Vector2Int(x, z);
                    if (!segGrid.TryGetValue(key, out var list)) segGrid[key] = list = new List<int>();
                    list.Add(i);
                }
        }
        Vector3 anchor = GeoConvert.ToWorld(33.59784, 73.05148, city.Network);
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Imported traffic car");
            if (!TrafficCarVisual.TryBuild(go.transform, i))
            {
                Destroy(go);
                Debug.LogError("Imported traffic cars could not load. Check Resources/TrafficCarCatalog and its models, atlas and Standard material.");
                break;
            }
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1.7f, 1.2f, 4.2f);
            col.center = Vector3.up * 0.4f;
            RoadLayers.SetLayerRecursive(go, RoadLayers.Traffic);
            var agent = new Agent { go = go, rb = rb };
            if (PlaceNear(agent, anchor, 35f, 300f)) agents.Add(agent);
            else Destroy(go);
        }
    }

    Vector3 LanePoint(int seg, float t, int dir)
    {
        var s = city.RoadSegments[seg];
        Vector3 forward = (s[1] - s[0]).normalized * dir;
        Vector3 right = new Vector3(forward.z, 0f, -forward.x);
        float width = Width(seg);
        float offset = OneWay(seg) != 0 ? 0f : Mathf.Min(width * 0.25f, Mathf.Max(0f, width * 0.5f - 0.95f), 3.6f);
        Vector3 p = Vector3.Lerp(s[0], s[1], t) - right * offset;
        // OSM asphalt is at 0.13 + width * 0.001. The visual bottom is
        // 0.2 below the rigidbody origin.
        p.y += 0.13f + width * 0.001f + 0.2f + 0.015f;
        return p;
    }

    float Cruise(int seg) => (Width(seg) >= 15f ? 15f : Width(seg) >= 11f ? 11.5f : 8.5f)
        * (0.85f + (float)rng.NextDouble() * 0.3f);

    bool PlaceNear(Agent ag, Vector3 centre, float minDist, float maxDist)
    {
        // Reservoir sampling over the spatial grid only: respawns used to
        // scan all ~16k segments and spike the frame on mobile.
        int chosen = -1, chosenDir = 1, matches = 0;
        float chosenT = 0f;
        var centreCell = GridKey(centre);
        int span = Mathf.CeilToInt(maxDist / GridCell);
        var seen = seenScratch; seen.Clear();
        for (int gx = centreCell.x - span; gx <= centreCell.x + span; gx++)
        for (int gz = centreCell.y - span; gz <= centreCell.y + span; gz++)
        {
            if (!segGrid.TryGetValue(new Vector2Int(gx, gz), out var cellSegs)) continue;
            foreach (int i in cellSegs)
            {
            if (!seen.Add(i)) continue;
            if (Width(i) < 4f || Length(i) < 8f) continue;
            var s = city.RoadSegments[i];
            Vector3 d = s[1] - s[0];
            float near = Mathf.Clamp01(Vector3.Dot(centre - s[0], d) / d.sqrMagnitude);
            if ((Vector3.Lerp(s[0], s[1], near) - centre).sqrMagnitude > maxDist * maxDist) continue;
            float t = 0.15f + (float)rng.NextDouble() * 0.7f;
            int oneWay = OneWay(i);
            int dir = oneWay > 0 ? 1 : oneWay < 0 ? -1 : (rng.Next(2) == 0 ? 1 : -1);
            Vector3 pos = LanePoint(i, t, dir);
            float dist = Vector3.Distance(pos, centre);
            if (dist < minDist || dist > maxDist) continue;
            bool occupied = false;
            foreach (var other in agents)
                if (other != ag && (other.rb.position - pos).sqrMagnitude < 64f) { occupied = true; break; }
            if (occupied) continue;
            if (rng.Next(++matches) == 0) { chosen = i; chosenT = t; chosenDir = dir; }
            }
        }
        if (chosen < 0) return false;
        ag.seg = chosen; ag.t = chosenT; ag.dir = chosenDir;
        ag.turning = false; ag.cruise = Cruise(chosen); ag.current = ag.cruise;
        var road = city.RoadSegments[chosen];
        ag.rb.position = LanePoint(chosen, chosenT, chosenDir);
        ag.rb.rotation = Quaternion.LookRotation((road[1] - road[0]) * chosenDir, Vector3.up);
        return true;
    }

    bool ChooseNext(Agent ag, out int next, out int dir)
    {
        var road = city.RoadSegments[ag.seg];
        Vector3 junction = ag.dir > 0 ? road[1] : road[0];
        next = -1; dir = 1;
        int choices = 0;
        if (adjacency.TryGetValue(NodeKey(junction), out var list))
            foreach (int i in list)
            {
                if (i == ag.seg || Width(i) < 4f || Length(i) < 1f) continue;
                var s = city.RoadSegments[i];
                int candidateDir = 0;
                if ((s[0] - junction).sqrMagnitude < 0.25f && OneWay(i) >= 0) candidateDir = 1;
                else if ((s[1] - junction).sqrMagnitude < 0.25f && OneWay(i) <= 0) candidateDir = -1;
                if (candidateDir == 0) continue;
                if (rng.Next(++choices) == 0) { next = i; dir = candidateDir; }
            }
        if (next >= 0) return true;
        if (OneWay(ag.seg) == 0) { next = ag.seg; dir = -ag.dir; return true; }
        return false;
    }

    static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, float t)
    {
        float u = 1f - t;
        return u * u * a + 2f * u * t * b + t * t * c;
    }

    static float CrossXZ(Vector3 a, Vector3 b) => a.x * b.z - a.z * b.x;

    void BeginTurn(Agent ag, int next, int dir)
    {
        var road = city.RoadSegments[ag.seg];
        Vector3 junction = ag.dir > 0 ? road[1] : road[0];
        ag.nextSeg = next; ag.nextDir = dir;
        float reach = Mathf.Min(5f, Length(next) * 0.3f);
        ag.nextT = dir > 0 ? reach / Length(next) : 1f - reach / Length(next);
        ag.turnStart = LanePoint(ag.seg, ag.t, ag.dir);
        ag.turnEnd = LanePoint(next, ag.nextT, dir);
        var outgoing = city.RoadSegments[next];
        Vector3 incomingDir = ((road[1] - road[0]) * ag.dir).normalized;
        Vector3 outgoingDir = ((outgoing[1] - outgoing[0]) * dir).normalized;
        float cross = CrossXZ(incomingDir, outgoingDir);
        ag.turnControl = (ag.turnStart + ag.turnEnd) * 0.5f;
        if (Vector3.Dot(incomingDir, outgoingDir) > 0.985f)
        {
            // Continue in the lane through almost straight road segments.
        }
        else if (Mathf.Abs(cross) > 0.05f)
        {
            float along = CrossXZ(ag.turnEnd - ag.turnStart, outgoingDir) / cross;
            Vector3 intersection = ag.turnStart + incomingDir * along;
            ag.turnControl = Vector3.Distance(new Vector3(intersection.x, 0, intersection.z),
                new Vector3(junction.x, 0, junction.z)) < Mathf.Max(12f, Width(ag.seg))
                ? intersection : junction;
        }
        else if (Vector3.Dot(incomingDir, outgoingDir) < 0f) ag.turnControl = junction;
        ag.turnControl.y = (ag.turnStart.y + ag.turnEnd.y) * 0.5f;
        ag.turnLength = 0f;
        Vector3 prev = ag.turnStart;
        for (int i = 1; i <= 8; i++)
        {
            Vector3 p = Curve(ag.turnStart, ag.turnControl, ag.turnEnd, i / 8f);
            ag.turnLength += Vector3.Distance(prev, p); prev = p;
        }
        ag.turnLength = Mathf.Max(0.1f, ag.turnLength);
        ag.turnT = 0f; ag.turning = true;
    }

    void Advance(Agent ag, float distance)
    {
        for (int step = 0; step < 8 && distance > 0.0001f; step++)
        {
            if (ag.turning)
            {
                float available = (1f - ag.turnT) * ag.turnLength;
                float used = Mathf.Min(distance, available);
                ag.turnT = Mathf.Min(1f, ag.turnT + used / ag.turnLength);
                distance -= used;
                if (ag.turnT >= 0.9999f)
                {
                    ag.seg = ag.nextSeg; ag.dir = ag.nextDir; ag.t = ag.nextT;
                    ag.turning = false; ag.cruise = Cruise(ag.seg);
                }
                continue;
            }

            float length = Length(ag.seg);
            if (length < 0.01f) break;
            float remaining = (ag.dir > 0 ? 1f - ag.t : ag.t) * length;
            float turnReach = Mathf.Min(5f, length * 0.3f);
            if (remaining <= turnReach + 0.001f && ChooseNext(ag, out int next, out int dir))
            {
                BeginTurn(ag, next, dir);
                continue;
            }
            float straight = remaining > turnReach + 0.001f ? remaining - turnReach : remaining;
            float move = Mathf.Min(distance, straight);
            ag.t = Mathf.Clamp01(ag.t + ag.dir * move / length);
            distance -= move;
            if (move < 0.0001f) break;
        }
    }

    void FixedUpdate()
    {
        if (city == null || city.RoadSegments.Count == 0) return;
        var player = GameManager.Instance ? GameManager.Instance.Player : null;
        // Respawn/stream around the character when on foot.
        Vector3 playerPos = GameManager.Instance ? GameManager.Instance.FocusPosition : Vector3.zero;
        AgentCount = Mathf.Min(agents.Count, AgentPositions.Length);
        for (int i = 0; i < AgentCount; i++)
        {
            AgentPositions[i] = agents[i].rb.position;
            AgentForwards[i] = agents[i].rb.rotation * Vector3.forward;
        }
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
            float target = ag.cruise;
            if (ag.turning) target = Mathf.Min(target, 5.5f);
            else
            {
                float remaining = (ag.dir > 0 ? 1f - ag.t : ag.t) * Length(ag.seg);
                if (remaining < 18f) target = Mathf.Min(target, 5.5f);
            }
            Vector3 forward = ag.rb.rotation * Vector3.forward;
            foreach (var other in agents)
            {
                if (other == ag) continue;
                Vector3 delta = other.rb.position - ag.rb.position;
                float ahead = Vector3.Dot(forward, delta);
                if (ahead > 0f && ahead < 14f && Mathf.Abs(Vector3.Cross(forward, delta).y) < 1.5f)
                    target = Mathf.Min(target, ahead < 6f ? 0f : other.current);
            }
            if (player)
            {
                Vector3 delta = playerPos - ag.rb.position;
                float ahead = Vector3.Dot(forward, delta);
                if (ahead > 0f && ahead < 14f && Mathf.Abs(Vector3.Cross(forward, delta).y) < 2f)
                    target = Mathf.Min(target, ahead < 7f ? 0f : 2f);
            }
            // Yield to pedestrians on a zebra crossing ahead.
            for (int i = 0; i < PedestrianSystem.CrossingCount; i++)
            {
                Vector3 delta = PedestrianSystem.CrossingPoints[i] - ag.rb.position;
                float ahead = Vector3.Dot(forward, delta);
                if (ahead > 2f && ahead < 17f &&
                    Mathf.Abs(Vector3.Cross(forward, delta).y) < 2.4f)
                    target = Mathf.Min(target, ahead < 8f ? 0f : 2.5f);
            }
            ag.current = Mathf.MoveTowards(ag.current, target, (target > ag.current ? 2.2f : 5.5f) * Time.fixedDeltaTime);
            Advance(ag, ag.current * Time.fixedDeltaTime);
            Vector3 pos, tangent;
            if (ag.turning)
            {
                pos = Curve(ag.turnStart, ag.turnControl, ag.turnEnd, ag.turnT);
                tangent = (1f - ag.turnT) * (ag.turnControl - ag.turnStart) + ag.turnT * (ag.turnEnd - ag.turnControl);
            }
            else
            {
                pos = LanePoint(ag.seg, ag.t, ag.dir);
                var s = city.RoadSegments[ag.seg];
                tangent = (s[1] - s[0]) * ag.dir;
            }
            tangent.y = 0f;
            ag.rb.MovePosition(pos);
            if (tangent.sqrMagnitude > 0.001f) ag.rb.MoveRotation(Quaternion.LookRotation(tangent, Vector3.up));
        }
    }
}
