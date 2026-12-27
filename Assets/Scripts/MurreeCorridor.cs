using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Stage 1 (Murree Road corridor, Saddar/Committee Chowk to Faizabad):
// elevated Metro Bus pillars + deck along Murree Road, real station boards
// (names/coords from OpenStreetMap), green area signboards and roadside food
// stalls. Everything is batched into a few meshes or capped TextMesh signs
// so mobile draw calls stay low. Military/sensitive sites are deliberately
// left undetailed: no names, no special geometry.
public static class MurreeCorridor
{
    // Simple merged-box mesh builder (same style as OsmCityBuilder batches).
    class MeshBatch
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int> idx = new List<int>();
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int k = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.one); uv.Add(Vector2.up);
            idx.Add(k); idx.Add(k + 1); idx.Add(k + 2);
            idx.Add(k); idx.Add(k + 2); idx.Add(k + 3);
        }
        // Box aligned to dir: size.x across, size.y up, size.z along.
        public void Box(Vector3 p, Vector3 dir, Vector3 size)
        {
            Vector3 side = new Vector3(dir.z, 0, -dir.x);
            Vector3 x = side * size.x / 2, y = Vector3.up * size.y, z = dir * size.z / 2;
            Vector3 a = p - x - z, b = p + x - z, c = p + x + z, d = p - x + z;
            Quad(a, a + y, b + y, b);
            Quad(b, b + y, c + y, c);
            Quad(c, c + y, d + y, d);
            Quad(d, d + y, a + y, a);
            Quad(a + y, d + y, c + y, b + y);
        }
        public void Finish(Transform root, Material mat, string name)
        {
            if (v.Count == 0) return;
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(idx, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }
    }

    static void Board(Transform root, Vector3 pos, Vector3 faceDir, string text,
        Color boardColor, float width = 7f, float height = 1.6f, float poleH = 3.4f)
    {
        var pole = MatHelper.Detail(root, "AreaSignPole", pos + Vector3.up * poleH / 2,
            new Vector3(.16f, poleH, .16f), new Color(.32f, .35f, .36f));
        pole.transform.rotation = Quaternion.LookRotation(faceDir);
        var board = MatHelper.Detail(root, "AreaSign", pos + Vector3.up * (poleH + height / 2),
            new Vector3(width, height, .14f), boardColor, .1f, .4f);
        board.transform.rotation = Quaternion.LookRotation(faceDir);
        foreach (float face in new[] { -1f, 1f })
        {
            var go = new GameObject("AreaSignText");
            go.transform.SetParent(root, false);
            go.transform.position = pos + Vector3.up * (poleH + height / 2) + faceDir * face * .09f;
            go.transform.rotation = Quaternion.LookRotation(faceDir * face);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text; tm.fontSize = 52; tm.characterSize = .075f;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.color = Color.white;
            var font = MatHelper.BuiltinFont();
            if (font) { tm.font = font; WorldSign.Attach(go, font); }
        }
    }

    public static void Build(Transform root, CityGenerator city)
    {
        if (city == null || city.Network == null || !city.Network.isOsm) return;
        var net = city.Network;
        var concrete = new MeshBatch();
        var deckBatch = new MeshBatch();
        var stallWood = new MeshBatch();
        var stallCloth = new MeshBatch();
        var rng = new System.Random(786);
        string[] stallNames = { "Chai Stall", "Pakora Stall", "Samosa Point",
            "Fruit Chaat", "Dahi Bhallay", "Burger Stall", "Juice Corner" };
        int stallSigns = 0;
        float sinceStall = 120f;

        foreach (var road in net.roads)
        {
            if (road.name != "Murree Road" || road.points == null) continue;
            for (int i = 1; i < road.points.Length; i++)
            {
                Vector3 a = GeoConvert.ToWorld(road.points[i - 1].lat, road.points[i - 1].lng, net);
                Vector3 b = GeoConvert.ToWorld(road.points[i].lat, road.points[i].lng, net);
                Vector3 delta = b - a;
                float len = delta.magnitude;
                if (len < 4f) continue;
                Vector3 dir = delta / len;
                Vector3 side = new Vector3(dir.z, 0, -dir.x);
                // Elevated metro track runs beside/above the corridor edge:
                // pillars every ~36 m, continuous deck at 11 m. No colliders:
                // road barriers already keep the player on the carriageway.
                float offset = road.width * .5f + 3.2f;
                for (float t = 18f; t < len; t += 36f)
                {
                    Vector3 p = a + dir * t - side * offset;
                    concrete.Box(p, dir, new Vector3(1.7f, 10.6f, 1.7f));
                    concrete.Box(p + Vector3.up * 10.6f, dir, new Vector3(4.6f, .7f, 2.2f));
                }
                Vector3 mid = (a + b) * .5f - side * offset;
                deckBatch.Box(mid + Vector3.up * 11.3f, dir, new Vector3(7.2f, .8f, len + 1f));
                deckBatch.Box(mid + Vector3.up * 12.1f - side * 3.4f, dir, new Vector3(.35f, .9f, len + 1f));
                deckBatch.Box(mid + Vector3.up * 12.1f + side * 3.4f, dir, new Vector3(.35f, .9f, len + 1f));

                // Roadside food stalls on the footpath edge, alternating
                // sides, roughly every 170 m. Generic names only: named
                // places Tayyab marks himself are added at his positions.
                sinceStall += len;
                if (sinceStall > 170f && len > 20f)
                {
                    sinceStall = 0f;
                    float sign = rng.Next(2) == 0 ? 1f : -1f;
                    Vector3 p = a + dir * (len * .5f) + side * sign * (road.width * .5f + 2.6f);
                    stallWood.Box(p + Vector3.up * .45f, dir, new Vector3(1.5f, .9f, 2.6f));
                    stallWood.Box(p + Vector3.up * .95f, dir, new Vector3(1.7f, .12f, 2.9f));
                    stallCloth.Box(p + Vector3.up * 2.25f, dir, new Vector3(2.6f, .1f, 3.6f));
                    foreach (float cx in new[] { -1.1f, 1.1f })
                        foreach (float cz in new[] { -1.6f, 1.6f })
                            stallWood.Box(p + side * cx + dir * cz, dir, new Vector3(.07f, 2.25f, .07f));
                    if (stallSigns < 28)
                    {
                        var go = new GameObject("FoodStallSign");
                        go.transform.SetParent(root, false);
                        go.transform.position = p - side * sign * .85f + Vector3.up * 1.75f;
                        go.transform.rotation = Quaternion.LookRotation(-side * sign);
                        var tm = go.AddComponent<TextMesh>();
                        tm.text = stallNames[rng.Next(stallNames.Length)];
                        tm.fontSize = 48; tm.characterSize = .06f;
                        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
                        tm.color = new Color(1f, .85f, .3f);
                        var font = MatHelper.BuiltinFont();
                        if (font) { tm.font = font; WorldSign.Attach(go, font); }
                        stallSigns++;
                    }
                }
            }
        }
        concrete.Finish(root, MatHelper.Mat(new Color(.68f, .68f, .66f), .05f, .3f), "Metro pillars");
        deckBatch.Finish(root, MatHelper.Mat(new Color(.58f, .59f, .58f), .05f, .3f), "Metro deck");
        stallWood.Finish(root, MatHelper.Mat(new Color(.45f, .3f, .17f), 0f, .25f), "Food stalls");
        stallCloth.Finish(root, MatHelper.Mat(new Color(.75f, .22f, .16f), 0f, .3f), "Stall canopies");

        // Real metro stations: platform + roof + name board at OSM coords,
        // snapped to the nearest Murree Road segment edge.
        if (net.stations != null)
            foreach (var st in net.stations)
            {
                Vector3 p = GeoConvert.ToWorld(st.lat, st.lng, net);
                if (!city.NearestRoad(p, out Vector3 centre, out Vector3 dir)) continue;
                Vector3 side = new Vector3(dir.z, 0, -dir.x);
                Vector3 pos = centre - side * 13.5f;
                var platform = new MeshBatch();
                platform.Box(pos + Vector3.up * 8.6f, dir, new Vector3(6f, .7f, 42f));
                platform.Box(pos + Vector3.up * 12.6f, dir, new Vector3(7.4f, .35f, 44f));
                for (float t = -18f; t <= 18f; t += 9f)
                    platform.Box(pos + dir * t + Vector3.up * 9.3f, dir, new Vector3(.4f, 3.3f, .4f));
                platform.Box(pos + dir * 16f, dir, new Vector3(4f, 8.6f, 5f)); // stairs block
                platform.Finish(root, MatHelper.Mat(new Color(.62f, .64f, .63f), .1f, .35f),
                    "Metro station " + st.name);
                Board(root, centre + side * 11.5f, side, st.name.ToUpperInvariant(),
                    new Color(.08f, .35f, .22f), 8.5f, 1.5f, 3.2f);
            }

        // Green area boards for the corridor areas (real names from OSM).
        string[] corridorAreas = { "Committee Chowk", "Liaquat Bagh", "Waris Khan",
            "Chandni Chowk", "Rehmanabad", "6th Road", "Shamsabad", "Faizabad" };
        if (net.areas != null)
            foreach (var area in net.areas)
            {
                if (System.Array.IndexOf(corridorAreas, area.name) < 0) continue;
                Vector3 p = GeoConvert.ToWorld(area.lat, area.lng, net);
                if (!city.NearestRoad(p, out Vector3 centre, out Vector3 dir)) continue;
                Vector3 side = new Vector3(dir.z, 0, -dir.x);
                Board(root, centre + side * 12.5f + dir * 14f, side,
                    area.name.ToUpperInvariant(), new Color(.05f, .32f, .18f), 7.5f, 1.6f, 3.6f);
            }
        Debug.Log("Murree corridor built: metro pillars/deck, stations, area boards, food stalls.");
    }
}

// Distance streaming for mobile: batched city cells (200 m) and world signs
// are only active near the player. Distant areas load when needed and
// unload behind, so a Faizabad-sized map costs like the old Saddar map.
public class CityStreaming : MonoBehaviour
{
    struct Item { public GameObject go; public Vector3 centre; public float radius; }
    readonly List<Item> items = new List<Item>();
    float next;
    const float CellRadius = 720f;   // batched geometry + colliders
    const float SignRadius = 380f;   // TextMesh signs (draw-call heavy)

    public void Init(Transform cityRoot)
    {
        if (!cityRoot) return;
        foreach (Transform child in cityRoot)
        {
            var go = child.gameObject;
            bool isSign = go.name.Contains("Sign") || go.name.Contains("Text");
            var rend = go.GetComponent<MeshRenderer>();
            if (!isSign && !rend) continue;
            if (go.name == "Ground" || go.name.StartsWith("Metro")) continue;
            Vector3 centre = rend ? rend.bounds.center : go.transform.position;
            items.Add(new Item { go = go, centre = centre, radius = isSign ? SignRadius : CellRadius });
        }
        Debug.Log("City streaming: " + items.Count + " items, cells " + CellRadius + " m, signs " + SignRadius + " m.");
        Refresh(true);
    }

    void Update()
    {
        if (Time.time < next) return;
        next = Time.time + .5f;
        Refresh(false);
    }

    void Refresh(bool force)
    {
        var gm = GameManager.Instance;
        Vector3 player = gm && gm.Player ? gm.Player.transform.position
            : gm && gm.City ? GeoConvert.ToWorld(33.59784, 73.05148, gm.City.Network)
            : Vector3.zero;
        foreach (var item in items)
        {
            if (!item.go) continue;
            float d = Vector3.Distance(player, item.centre);
            // Hysteresis so cells do not flicker at the boundary.
            bool want = item.go.activeSelf ? d < item.radius + 90f : d < item.radius;
            if (force || want != item.go.activeSelf) item.go.SetActive(want);
        }
    }
}
