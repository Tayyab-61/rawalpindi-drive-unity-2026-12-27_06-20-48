using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Modern crowd NPCs, built for mobile:
//  - Fixed pool (no Instantiate/Destroy after Init), kinematic logic only,
//    no per-NPC Rigidbody/Collider.
//  - Rendering is GPU-instanced by shared palette material: every body part
//    of every NPC is one matrix in one of ~20 material batches, so 64 NPCs
//    cost roughly 20 draw calls instead of ~600 renderers.
//  - Agents walk footpaths along the OSM road graph and cross at zebra
//    crossings (stripes are instanced too). They wait at the kerb for a gap,
//    traffic yields to them, and they step aside for the player vehicle.
//  - Counts/radius scale with the graphics quality preset and a simple FPS
//    governor; far agents update at a throttled rate and drop detail parts.
public class PedestrianSystem : MonoBehaviour
{
    enum State { Footpath, WaitCross, Crossing }

    class Agent
    {
        public bool active;
        public State state;
        public int seg, dir, side;
        public float t, speed, phase, waitTimer, crossT;
        public Vector3 pos, heading, crossFrom, crossTo;
        public bool female;
        public int skin, top, bottom, hair;
        public float height;
        public int updateBucket;
        public float accumulatedDt;
    }

    public const int MaxAgents = 64;
    readonly Agent[] agents = new Agent[MaxAgents];
    readonly System.Random rng = new System.Random(20261227);
    CityGenerator city;
    Camera cam;
    CinematicRenderer quality;
    TrafficAI traffic;

    // Crossing points read by TrafficAI so vehicles yield.
    public static readonly Vector3[] CrossingPoints = new Vector3[MaxAgents];
    public static int CrossingCount;

    // Shared palette materials (instancing batches).
    Material[] skinMats, topMats, bottomMats, hairMats;
    Material zebraMat;
    Mesh cubeMesh, sphereMesh;
    readonly Dictionary<Material, List<Matrix4x4>> batches = new Dictionary<Material, List<Matrix4x4>>();
    readonly Dictionary<Material, List<Matrix4x4>> sphereBatches = new Dictionary<Material, List<Matrix4x4>>();
    readonly List<Matrix4x4> zebraBatch = new List<Matrix4x4>();
    readonly Matrix4x4[] matrixBuffer = new Matrix4x4[1023];
    readonly Plane[] frustum = new Plane[6];

    // Segment spatial grid so spawning never scans the whole 16k-segment map.
    readonly Dictionary<Vector2Int, List<int>> segGrid = new Dictionary<Vector2Int, List<int>>();
    const float GridCell = 80f;

    float qualityTimer, fpsEma = 60f, governorTimer;
    int activeCap = 36;
    int frame;

    static readonly Color[] SkinPalette =
    {
        new Color(0.72f, 0.52f, 0.36f), new Color(0.62f, 0.42f, 0.28f), new Color(0.50f, 0.33f, 0.21f)
    };
    static readonly Color[] TopPalette =
    {
        new Color(0.85f, 0.30f, 0.32f), new Color(0.15f, 0.45f, 0.75f), new Color(0.12f, 0.55f, 0.42f),
        new Color(0.95f, 0.72f, 0.20f), new Color(0.55f, 0.30f, 0.70f), new Color(0.92f, 0.90f, 0.86f),
        new Color(0.20f, 0.22f, 0.28f), new Color(0.90f, 0.48f, 0.62f)
    };
    static readonly Color[] BottomPalette =
    {
        new Color(0.16f, 0.20f, 0.34f), new Color(0.92f, 0.90f, 0.84f), new Color(0.25f, 0.25f, 0.27f),
        new Color(0.45f, 0.36f, 0.26f), new Color(0.35f, 0.18f, 0.30f)
    };
    static readonly Color[] HairPalette =
    {
        new Color(0.08f, 0.06f, 0.05f), new Color(0.16f, 0.10f, 0.07f),
        new Color(0.55f, 0.20f, 0.28f), new Color(0.20f, 0.35f, 0.55f)
    };

    public void Init(CityGenerator c, Camera camera, CinematicRenderer q, TrafficAI t)
    {
        city = c; cam = camera; quality = q; traffic = t;
        if (city == null || city.RoadSegments.Count == 0) return;

        skinMats = MakePalette(SkinPalette);
        topMats = MakePalette(TopPalette);
        bottomMats = MakePalette(BottomPalette);
        hairMats = MakePalette(HairPalette);
        zebraMat = MatHelper.Mat(new Color(0.94f, 0.94f, 0.92f), 0f, 0.3f);
        zebraMat.enableInstancing = true;
        cubeMesh = PrimitiveMesh(PrimitiveType.Cube);
        sphereMesh = PrimitiveMesh(PrimitiveType.Sphere);

        for (int i = 0; i < city.RoadSegments.Count; i++)
        {
            var s = city.RoadSegments[i];
            var min = Cell(Vector3.Min(s[0], s[1]) - Vector3.one * 20f);
            var max = Cell(Vector3.Max(s[0], s[1]) + Vector3.one * 20f);
            for (int x = min.x; x <= max.x; x++)
                for (int z = min.y; z <= max.y; z++)
                {
                    var key = new Vector2Int(x, z);
                    if (!segGrid.TryGetValue(key, out var list)) segGrid[key] = list = new List<int>();
                    list.Add(i);
                }
        }
        for (int i = 0; i < MaxAgents; i++)
            agents[i] = new Agent { updateBucket = i % 4 };
        RefreshQualityCap();
        Debug.Log("Pedestrians: pool " + MaxAgents + ", active cap " + activeCap + " (instanced).");
    }

    static Material[] MakePalette(Color[] colors)
    {
        var mats = new Material[colors.Length];
        for (int i = 0; i < colors.Length; i++)
        {
            mats[i] = MatHelper.Mat(colors[i], 0f, 0.4f);
            mats[i].enableInstancing = true;
        }
        return mats;
    }

    static Mesh PrimitiveMesh(PrimitiveType type)
    {
        var go = GameObject.CreatePrimitive(type);
        var mesh = go.GetComponent<MeshFilter>().sharedMesh;
        Object.Destroy(go);
        return mesh;
    }

    static Vector2Int Cell(Vector3 p) =>
        new Vector2Int(Mathf.FloorToInt(p.x / GridCell), Mathf.FloorToInt(p.z / GridCell));

    float Width(int seg) => seg < city.RoadSegmentWidths.Count ? city.RoadSegmentWidths[seg] : 11f;
    float Length(int seg) => Vector3.Distance(city.RoadSegments[seg][0], city.RoadSegments[seg][1]);

    int QualityCap()
    {
        if (!quality) return 36;
        switch (quality.Quality)
        {
            case CinematicRenderer.Preset.Low: return 20;
            case CinematicRenderer.Preset.Medium: return 36;
            case CinematicRenderer.Preset.High: return 52;
            default: return MaxAgents;
        }
    }

    float SpawnRadius()
    {
        if (!quality) return 115f;
        switch (quality.Quality)
        {
            case CinematicRenderer.Preset.Low: return 85f;
            case CinematicRenderer.Preset.Medium: return 115f;
            case CinematicRenderer.Preset.High: return 145f;
            default: return 170f;
        }
    }

    void RefreshQualityCap() => activeCap = QualityCap();

    Vector3 Focus()
    {
        var gm = GameManager.Instance;
        return gm ? gm.FocusPosition : Vector3.zero;
    }

    bool TrySpawn(Agent a, Vector3 focus)
    {
        float radius = SpawnRadius();
        var centre = Cell(focus);
        int span = Mathf.CeilToInt(radius / GridCell);
        for (int attempt = 0; attempt < 28; attempt++)
        {
            int gx = centre.x + rng.Next(-span, span + 1);
            int gz = centre.y + rng.Next(-span, span + 1);
            if (!segGrid.TryGetValue(new Vector2Int(gx, gz), out var list) || list.Count == 0) continue;
            int seg = list[rng.Next(list.Count)];
            float width = Width(seg), length = Length(seg);
            if (width < 6f || length < 14f) continue;
            // Bias crowds to main roads / markets (wide roads), keep side
            // streets quieter, like real Saddar/Murree Road footpaths.
            if (width < 11f && rng.NextDouble() < 0.55) continue;
            float t = 0.08f + (float)rng.NextDouble() * 0.84f;
            var s = city.RoadSegments[seg];
            Vector3 centrePoint = Vector3.Lerp(s[0], s[1], t);
            float dist = Vector3.Distance(centrePoint, focus);
            if (dist < 16f || dist > radius) continue;

            a.seg = seg;
            a.t = t;
            a.dir = rng.Next(2) == 0 ? 1 : -1;
            a.side = rng.Next(2) == 0 ? 1 : -1;
            a.speed = 1.05f + (float)rng.NextDouble() * 0.65f;
            a.phase = (float)rng.NextDouble() * Mathf.PI * 2f;
            a.female = rng.NextDouble() < 0.42;
            a.skin = rng.Next(skinMats.Length);
            a.top = rng.Next(topMats.Length);
            a.bottom = rng.Next(bottomMats.Length);
            a.hair = rng.Next(hairMats.Length);
            a.height = 0.94f + (float)rng.NextDouble() * 0.12f;
            a.waitTimer = 0f;
            a.accumulatedDt = 0f;
            // About a third start as crossing pedestrians at a zebra point.
            if (width >= 8f && rng.NextDouble() < 0.34f) BeginCrossing(a, true);
            else { a.state = State.Footpath; PlaceOnFootpath(a); }
            a.active = true;
            return true;
        }
        return false;
    }

    Vector3 RoadDir(int seg)
    {
        var s = city.RoadSegments[seg];
        Vector3 d = s[1] - s[0]; d.y = 0;
        return d.sqrMagnitude > 0.001f ? d.normalized : Vector3.forward;
    }

    void PlaceOnFootpath(Agent a)
    {
        var s = city.RoadSegments[a.seg];
        Vector3 dir = RoadDir(a.seg);
        Vector3 side = new Vector3(dir.z, 0, -dir.x);
        Vector3 p = Vector3.Lerp(s[0], s[1], a.t) + side * a.side * (Width(a.seg) * 0.5f + 1.15f);
        p.y = 0.22f;
        a.pos = p;
        a.heading = dir * a.dir;
    }

    void BeginCrossing(Agent a, bool atSpawn)
    {
        var s = city.RoadSegments[a.seg];
        Vector3 dir = RoadDir(a.seg);
        Vector3 side = new Vector3(dir.z, 0, -dir.x);
        // Zebra points sit near junctions or mid-block on main roads.
        float t = atSpawn ? a.t : Mathf.Clamp(a.t, 0.06f, 0.94f);
        Vector3 centre = Vector3.Lerp(s[0], s[1], t);
        float half = Width(a.seg) * 0.5f + 0.9f;
        float laneJitter = (float)(rng.NextDouble() - 0.5) * 1.6f;
        a.crossFrom = centre + side * a.side * half + dir * laneJitter;
        a.crossTo = centre - side * a.side * half + dir * laneJitter;
        a.crossFrom.y = 0.22f; a.crossTo.y = 0.22f;
        a.pos = a.crossFrom;
        a.heading = (a.crossTo - a.crossFrom).normalized;
        a.crossT = 0f;
        a.waitTimer = 0.4f + (float)rng.NextDouble() * 1.6f;
        a.state = State.WaitCross;
    }

    bool CrossingGapClear(Agent a)
    {
        // Wait while any traffic car or the player vehicle is close to the
        // crossing line and approaching it. Traffic also yields (TrafficAI
        // reads CrossingPoints), so the wait is short in practice.
        Vector3 mid = (a.crossFrom + a.crossTo) * 0.5f;
        if (traffic != null)
        {
            var positions = traffic.AgentPositions;
            var forwards = traffic.AgentForwards;
            for (int i = 0; i < traffic.AgentCount; i++)
            {
                Vector3 delta = mid - positions[i];
                float ahead = Vector3.Dot(forwards[i], delta);
                float lateral = Mathf.Abs(Vector3.Cross(forwards[i], delta).y);
                if (ahead > -2f && ahead < 20f && lateral < Width(a.seg) * 0.6f + 2f)
                    return false;
            }
        }
        var gm = GameManager.Instance;
        if (gm && gm.Player && !gm.OnFoot)
        {
            Vector3 delta = mid - gm.Player.transform.position;
            if (delta.sqrMagnitude < 15f * 15f) return false;
        }
        return true;
    }

    void UpdateAgent(Agent a, float dt, Vector3 focus)
    {
        float distFocus = Vector3.Distance(a.pos, focus);
        if (distFocus > SpawnRadius() + 45f)
        {
            if (!TrySpawn(a, focus)) a.active = false;
            return;
        }

        switch (a.state)
        {
            case State.Footpath:
            {
                float length = Mathf.Max(1f, Length(a.seg));
                a.t += a.dir * a.speed * dt / length;
                a.phase += dt * 7.4f * (a.speed / 1.35f);
                if (a.t <= 0.03f || a.t >= 0.97f)
                {
                    a.t = Mathf.Clamp(a.t, 0.03f, 0.97f);
                    // At the end of a block: cross the road or turn back.
                    if (Width(a.seg) >= 8f && rng.NextDouble() < 0.45f)
                    {
                        BeginCrossing(a, false);
                        break;
                    }
                    a.dir = -a.dir;
                }
                PlaceOnFootpath(a);
                break;
            }
            case State.WaitCross:
            {
                a.waitTimer -= dt;
                a.heading = (a.crossTo - a.crossFrom).normalized;
                if (a.waitTimer <= 0f && (CrossingGapClear(a) || a.waitTimer < -3.5f))
                    a.state = State.Crossing;
                break;
            }
            case State.Crossing:
            {
                Vector3 toTarget = a.crossTo - a.pos;
                float remaining = toTarget.magnitude;
                // Step aside / pause if the player vehicle is right here.
                var gm = GameManager.Instance;
                bool blocked = false;
                if (gm && gm.Player && !gm.OnFoot)
                {
                    Vector3 delta = a.pos - gm.Player.transform.position;
                    if (delta.sqrMagnitude < 3.2f * 3.2f) blocked = true;
                }
                if (!blocked && remaining > 0.05f)
                {
                    float step = Mathf.Min(remaining, a.speed * 1.18f * dt);
                    a.pos += toTarget / remaining * step;
                    a.heading = toTarget / remaining;
                    a.phase += dt * 8.2f;
                }
                if (remaining <= 0.12f)
                {
                    a.side = -a.side;
                    a.dir = rng.Next(2) == 0 ? 1 : -1;
                    a.state = State.Footpath;
                    PlaceOnFootpath(a);
                }
                break;
            }
        }

        // Gentle separation so NPCs do not walk through each other.
        for (int i = 0; i < MaxAgents; i++)
        {
            var other = agents[i];
            if (other == a || !other.active) continue;
            Vector3 delta = a.pos - other.pos;
            delta.y = 0;
            float d2 = delta.sqrMagnitude;
            if (d2 > 0.0001f && d2 < 0.42f * 0.42f)
                a.pos += delta.normalized * (0.42f - Mathf.Sqrt(d2)) * 0.5f;
        }
    }

    void Update()
    {
        if (city == null || city.RoadSegments.Count == 0) return;
        frame++;
        Vector3 focus = Focus();

        // Quality + FPS governor: shrink the crowd before touching visuals
        // the player chose. Recovers slowly when frame rate is healthy.
        qualityTimer -= Time.deltaTime;
        if (qualityTimer <= 0f) { qualityTimer = 1f; RefreshQualityCap(); }
        fpsEma = Mathf.Lerp(fpsEma, 1f / Mathf.Max(Time.deltaTime, 0.0001f), 0.04f);
        governorTimer -= Time.deltaTime;
        if (governorTimer <= 0f)
        {
            governorTimer = 2.5f;
            int cap = QualityCap();
            if (fpsEma < 24f && activeCap > 12) activeCap = Mathf.Max(12, activeCap - 8);
            else if (fpsEma > 45f && activeCap < cap) activeCap = Mathf.Min(cap, activeCap + 4);
        }

        int active = 0;
        for (int i = 0; i < MaxAgents; i++) if (agents[i].active) active++;
        for (int i = 0; i < MaxAgents && active < activeCap; i++)
        {
            if (agents[i].active) continue;
            if (TrySpawn(agents[i], focus)) active++;
            else break;
        }
        // Retire extras immediately when the cap drops.
        for (int i = MaxAgents - 1; i >= 0 && active > activeCap; i--)
            if (agents[i].active) { agents[i].active = false; active--; }

        CrossingCount = 0;
        for (int i = 0; i < MaxAgents; i++)
        {
            var a = agents[i];
            if (!a.active) continue;
            float dist = Vector3.Distance(a.pos, focus);
            // Throttled updates: near every frame, mid every 2nd, far 4th.
            int stride = dist < 55f ? 1 : dist < 110f ? 2 : 4;
            a.accumulatedDt += Time.deltaTime;
            if (stride == 1 || (frame + a.updateBucket) % stride == 0)
            {
                UpdateAgent(a, a.accumulatedDt, focus);
                a.accumulatedDt = 0f;
            }
            if (a.active && a.state == State.Crossing && CrossingCount < MaxAgents)
                CrossingPoints[CrossingCount++] = a.pos;
        }
    }

    void AddPart(Material mat, Matrix4x4 matrix) => AddTo(batches, mat, matrix);
    void AddSphere(Material mat, Matrix4x4 matrix) => AddTo(sphereBatches, mat, matrix);
    static void AddTo(Dictionary<Material, List<Matrix4x4>> dict, Material mat, Matrix4x4 matrix)
    {
        if (!dict.TryGetValue(mat, out var list)) dict[mat] = list = new List<Matrix4x4>(128);
        list.Add(matrix);
    }

    static Matrix4x4 PartMatrix(Matrix4x4 root, Vector3 localPos, float pitchDeg, Vector3 scale)
    {
        var local = Matrix4x4.TRS(localPos, Quaternion.Euler(pitchDeg, 0, 0), scale);
        return root * local;
    }

    void LateUpdate()
    {
        if (city == null || !cam) return;
        foreach (var list in batches.Values) list.Clear();
        foreach (var list in sphereBatches.Values) list.Clear();
        zebraBatch.Clear();
        GeometryUtility.CalculateFrustumPlanes(cam, frustum);
        Vector3 eye = cam.transform.position;
        float maxDist = SpawnRadius() + 30f;

        for (int i = 0; i < MaxAgents; i++)
        {
            var a = agents[i];
            if (!a.active) continue;
            float dist = Vector3.Distance(a.pos, eye);
            if (dist > maxDist) continue;
            if (!GeometryUtility.TestPlanesAABB(frustum, new Bounds(a.pos + Vector3.up, Vector3.one * 2.4f)))
                continue;
            bool detail = dist < 85f; // LOD: far NPCs drop arms/hair detail

            float moving = a.state == State.WaitCross ? 0f : 1f;
            float swing = Mathf.Sin(a.phase) * 32f * moving;
            float bob = Mathf.Abs(Mathf.Cos(a.phase)) * 0.035f * moving;
            Quaternion rot = a.heading.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(a.heading) : Quaternion.identity;
            var root = Matrix4x4.TRS(a.pos + Vector3.up * bob, rot,
                new Vector3(1f, a.height, 1f));

            Material top = topMats[a.top], bottom = bottomMats[a.bottom];
            Material skin = skinMats[a.skin], hair = hairMats[a.hair];
            float shoulderW = a.female ? 0.235f : 0.27f;

            // Torso + tunic (top colour batch).
            AddPart(top, PartMatrix(root, new Vector3(0, 1.20f, 0), 3f,
                new Vector3(a.female ? 0.38f : 0.44f, 0.54f, 0.26f)));
            AddPart(top, PartMatrix(root, new Vector3(0, a.female ? 0.80f : 0.88f, 0), 0f,
                new Vector3(0.42f, a.female ? 0.52f : 0.34f, 0.27f)));
            if (detail)
            {
                // Arms swing opposite the legs.
                AddPart(top, PartMatrix(root, new Vector3(-shoulderW, 1.12f, 0), -swing,
                    new Vector3(0.115f, 0.62f, 0.13f)));
                AddPart(top, PartMatrix(root, new Vector3(shoulderW, 1.12f, 0), swing,
                    new Vector3(0.115f, 0.62f, 0.13f)));
            }
            // Legs (bottom colour batch), pivoting at the hip via offset math:
            // translate to hip, pitch, then drop half the leg length.
            foreach (float sx in new[] { -1f, 1f })
            {
                float legSwing = sx < 0 ? swing : -swing;
                var hip = Matrix4x4.TRS(new Vector3(sx * 0.11f, 0.91f, 0),
                    Quaternion.Euler(legSwing, 0, 0), Vector3.one);
                var leg = Matrix4x4.TRS(new Vector3(0, -0.44f, 0), Quaternion.identity,
                    new Vector3(0.155f, 0.88f, 0.17f));
                AddPart(bottom, root * hip * leg);
            }
            // Head + hair/hijab as instanced spheres (separate batch set).
            AddSphere(skin, PartMatrix(root, new Vector3(0, 1.62f, 0), 0f,
                new Vector3(0.23f, 0.27f, 0.24f)));
            if (detail)
            {
                if (a.female)
                {
                    AddSphere(hair, PartMatrix(root, new Vector3(0, 1.66f, -0.03f), 0f,
                        new Vector3(0.30f, 0.32f, 0.30f)));
                    AddPart(hair, PartMatrix(root, new Vector3(0, 1.34f, -0.12f), 0f,
                        new Vector3(0.34f, 0.42f, 0.10f)));
                }
                else
                {
                    AddSphere(hair, PartMatrix(root, new Vector3(0, 1.74f, -0.015f), 0f,
                        new Vector3(0.25f, 0.14f, 0.26f)));
                }
            }

            // Zebra stripes under crossing/waiting NPCs (one instanced batch).
            if (a.state != State.Footpath && dist < 120f)
            {
                Vector3 dir = RoadDir(a.seg);
                Vector3 side = new Vector3(dir.z, 0, -dir.x);
                Vector3 centre = (a.crossFrom + a.crossTo) * 0.5f;
                float half = Width(a.seg) * 0.5f;
                int stripes = 7;
                Quaternion stripeRot = Quaternion.LookRotation(dir);
                for (int k = 0; k < stripes; k++)
                {
                    float off = -half + (k + 0.5f) * (Width(a.seg) / stripes);
                    Vector3 p = centre + side * off;
                    p.y = 0.16f;
                    zebraBatch.Add(Matrix4x4.TRS(p, stripeRot,
                        new Vector3(Width(a.seg) / stripes * 0.55f, 0.03f, 2.6f)));
                }
            }
        }

        foreach (var entry in batches)
            DrawInstanced(cubeMesh, entry.Key, entry.Value);
        foreach (var entry in sphereBatches)
            DrawInstanced(sphereMesh, entry.Key, entry.Value);
        if (zebraBatch.Count > 0) DrawInstanced(cubeMesh, zebraMat, zebraBatch);
    }

    void DrawInstanced(Mesh mesh, Material mat, List<Matrix4x4> list)
    {
        for (int start = 0; start < list.Count; start += matrixBuffer.Length)
        {
            int count = Mathf.Min(matrixBuffer.Length, list.Count - start);
            list.CopyTo(start, matrixBuffer, 0, count);
            Graphics.DrawMeshInstanced(mesh, 0, mat, matrixBuffer, count, null,
                ShadowCastingMode.Off, true, 0, null);
        }
    }
}
