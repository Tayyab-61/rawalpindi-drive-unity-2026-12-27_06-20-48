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
            // Stage 1: bias traffic onto main roads (Murree Road corridor)
            // so the corridor feels alive; side streets still get some.
            if (SegWidth(i) < 11f && rng.NextDouble() < .65) continue;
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
