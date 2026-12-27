using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Stages 2-4 district detail: Saddar bazaar, Chakri Road corridor and
// Old Airport / Chaklala. Real named places come from OpenStreetMap POIs in
// the map JSON (pois array, ODbL) - signboards use those real names at their
// real positions only. Everything else (parked cars/rickshaws, generic food
// stalls, fictional shop names in OsmCityBuilder) is scenery. Geometry is
// batched into 200 m cells and signs are capped, so CityStreaming keeps the
// mobile cost near the player only. Airport/military sensitive sites are
// filtered out of the POI data at merge time and stay unnamed/generic here.
public static class DistrictDetail
{
    class Batch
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

    static Vector2Int Cell(Vector3 p) =>
        new Vector2Int(Mathf.FloorToInt(p.x / 200f), Mathf.FloorToInt(p.z / 200f));
    static Batch Get(Dictionary<Vector2Int, Batch> batches, Vector3 p)
    {
        var key = Cell(p);
        if (!batches.TryGetValue(key, out var b)) batches[key] = b = new Batch();
        return b;
    }
    static void FinishAll(Transform root, Dictionary<Vector2Int, Batch> batches, Material mat, string name)
    {
        foreach (var b in batches.Values) b.Finish(root, mat, name);
    }

    static readonly HashSet<string> SaddarRoads = new HashSet<string>
    {
        "Mall Road", "Bank Road", "Haider Road (Lawrence Road)",
        "Kashmir Road (Dalhousie Road)", "Kashmir Road",
        "Adamjee Road (Mackeson Road)", "Adamjee Street", "City Saddar Road",
        "Naseer ud Din Road (Canning Road)", "Bakery Road", "Liaqat Road"
    };
    static readonly HashSet<string> ChakriRoads = new HashSet<string>
    {
        "Chakri Road", "Dhamial Road", "Chakri Rd - Dhamial Rd Link",
        "Gijra Rd-Chakri Rd Link", "Girja Road", "Misrial Road"
    };
    static readonly HashSet<string> AirportRoads = new HashSet<string>
    {
        "Old Airport Rd", "Old Airport Road", "New Chaklala Rd",
        "Chaklala Ave", "National Park Road"
    };

    // Nearest road centreline point + direction + width + which side p is on.
    static bool NearestRoad(CityGenerator city, Vector3 p, out Vector3 centre,
        out Vector3 dir, out float width, out float sideSign)
    {
        centre = p; dir = Vector3.forward; width = 11f; sideSign = 1f;
        float best = float.MaxValue;
        for (int i = 0; i < city.RoadSegments.Count; i++)
        {
            Vector3 a = city.RoadSegments[i][0], b = city.RoadSegments[i][1];
            Vector3 ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 0.01f) continue;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / len2);
            Vector3 q = a + ab * t;
            float d = (p - q).sqrMagnitude;
            if (d >= best) continue;
            best = d; centre = q; dir = ab.normalized;
            width = i < city.RoadSegmentWidths.Count ? city.RoadSegmentWidths[i] : 11f;
            Vector3 side = new Vector3(dir.z, 0, -dir.x);
            sideSign = Vector3.Dot(p - q, side) >= 0 ? 1f : -1f;
        }
        return city.RoadSegments.Count > 0;
    }

    static void TextSign(Transform root, Vector3 pos, Vector3 faceAwayFromRoad,
        string text, Color color, float characterSize)
    {
        var go = new GameObject("PoiSignText");
        go.transform.SetParent(root, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.LookRotation(faceAwayFromRoad);
        var tm = go.AddComponent<TextMesh>();
        tm.text = text; tm.fontSize = 52; tm.characterSize = characterSize;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
        tm.color = color;
        var font = MatHelper.BuiltinFont();
        if (font) { tm.font = font; WorldSign.Attach(go, font); }
    }

    public static void Build(Transform root, CityGenerator city)
    {
        if (city == null || city.Network == null || !city.Network.isOsm) return;
        var net = city.Network;
        var rng = new System.Random(20261227);

        var carWhite = new Dictionary<Vector2Int, Batch>();
        var carSilver = new Dictionary<Vector2Int, Batch>();
        var carBlue = new Dictionary<Vector2Int, Batch>();
        var carRed = new Dictionary<Vector2Int, Batch>();
        var carBlack = new Dictionary<Vector2Int, Batch>();
        var glass = new Dictionary<Vector2Int, Batch>();
        var tyres = new Dictionary<Vector2Int, Batch>();
        var rickGreen = new Dictionary<Vector2Int, Batch>();
        var rickYellow = new Dictionary<Vector2Int, Batch>();
        var stallWood = new Dictionary<Vector2Int, Batch>();
        var stallCloth = new Dictionary<Vector2Int, Batch>();
        var boardRed = new Dictionary<Vector2Int, Batch>();
        var boardBlue = new Dictionary<Vector2Int, Batch>();
        var boardGreen = new Dictionary<Vector2Int, Batch>();
        var poles = new Dictionary<Vector2Int, Batch>();
        var carBatches = new[] { carWhite, carSilver, carBlue, carRed, carBlack };

        void ParkedVehicle(Vector3 p, Vector3 dir, bool rickshaw)
        {
            if (rickshaw)
            {
                Get(rickGreen, p).Box(p + Vector3.up * 0.15f, dir, new Vector3(1.3f, 1.15f, 1.8f));
                Get(rickYellow, p).Box(p + dir * 1.05f + Vector3.up * 0.1f, dir, new Vector3(0.95f, 0.85f, 0.8f));
                Get(glass, p).Box(p - dir * 0.1f + Vector3.up * 1.05f, dir, new Vector3(1.15f, 0.55f, 1.5f));
            }
            else
            {
                var body = Get(carBatches[rng.Next(carBatches.Length)], p);
                body.Box(p + Vector3.up * 0.12f, dir, new Vector3(1.72f, 0.72f, 4.15f));
                Get(glass, p).Box(p - dir * 0.15f + Vector3.up * 0.78f, dir, new Vector3(1.55f, 0.58f, 2.05f));
                foreach (float sx in new[] { -0.78f, 0.78f })
                    foreach (float sz in new[] { -1.35f, 1.35f })
                        Get(tyres, p).Box(p + new Vector3(dir.z, 0, -dir.x) * sx + dir * sz,
                            dir, new Vector3(0.18f, 0.62f, 0.62f));
            }
        }

        void Stall(Vector3 p, Vector3 dir)
        {
            Get(stallWood, p).Box(p + Vector3.up * 0.45f, dir, new Vector3(1.5f, 0.9f, 2.6f));
            Get(stallWood, p).Box(p + Vector3.up * 0.95f, dir, new Vector3(1.7f, 0.12f, 2.9f));
            Get(stallCloth, p).Box(p + Vector3.up * 2.25f, dir, new Vector3(2.6f, 0.1f, 3.6f));
            Vector3 side = new Vector3(dir.z, 0, -dir.x);
            foreach (float cx in new[] { -1.1f, 1.1f })
                foreach (float cz in new[] { -1.6f, 1.6f })
                    Get(stallWood, p).Box(p + side * cx + dir * cz, dir, new Vector3(0.07f, 2.25f, 0.07f));
        }

        // Parked cars/rickshaws + generic food stalls along the named
        // district roads. No colliders: bazaar parking must never trap the
        // player; virtual barriers already keep driving on the carriageway.
        string[] stallNames = { "Pakora Stall", "Samosa Point", "Chai Stall",
            "Fruit Chaat", "Dahi Bhallay", "Burger Stall", "Juice Corner",
            "Gol Gappay", "Naan Centre", "BBQ Point" };
        int stallSigns = 0, parked = 0;
        foreach (var road in net.roads)
        {
            if (road.points == null) continue;
            bool saddar = SaddarRoads.Contains(road.name);
            bool chakri = ChakriRoads.Contains(road.name);
            bool airport = AirportRoads.Contains(road.name);
            if (!saddar && !chakri && !airport) continue;
            float parkEvery = saddar ? 30f : 58f;
            float stallEvery = saddar ? 115f : 250f;
            float sincePark = (float)rng.NextDouble() * parkEvery;
            float sinceStall = 60f + (float)rng.NextDouble() * stallEvery;
            for (int i = 1; i < road.points.Length; i++)
            {
                Vector3 a = GeoConvert.ToWorld(road.points[i - 1].lat, road.points[i - 1].lng, net);
                Vector3 b = GeoConvert.ToWorld(road.points[i].lat, road.points[i].lng, net);
                Vector3 delta = b - a;
                float len = delta.magnitude;
                if (len < 6f) continue;
                Vector3 dir = delta / len;
                Vector3 side = new Vector3(dir.z, 0, -dir.x);
                sincePark += len; sinceStall += len;
                if (sincePark > parkEvery && parked < 420)
                {
                    sincePark = 0f;
                    float sign = rng.Next(2) == 0 ? 1f : -1f;
                    // Half on the footpath edge, like real Saddar parking.
                    Vector3 p = a + dir * (len * 0.5f) + side * sign * (road.width * 0.5f + 0.35f);
                    ParkedVehicle(p, dir * (rng.Next(2) == 0 ? 1f : -1f), rng.NextDouble() < 0.3);
                    parked++;
                }
                if (sinceStall > stallEvery && len > 16f)
                {
                    sinceStall = 0f;
                    float sign = rng.Next(2) == 0 ? 1f : -1f;
                    Vector3 p = a + dir * (len * 0.5f) + side * sign * (road.width * 0.5f + 2.7f);
                    Stall(p, dir);
                    if (stallSigns < 64)
                    {
                        TextSign(root, p - side * sign * 0.9f + Vector3.up * 1.78f,
                            side * sign, stallNames[rng.Next(stallNames.Length)],
                            new Color(1f, 0.85f, 0.3f), 0.06f);
                        stallSigns++;
                    }
                }
            }
        }

        // Real named POIs from OSM: signboard at the road edge nearest the
        // real position, facing the road. Malls/markets get a bigger board;
        // food places also get a stall. Names are never invented here.
        int poiSigns = 0;
        if (net.pois != null)
            foreach (var poi in net.pois)
            {
                if (poiSigns >= 220) break;
                Vector3 p = GeoConvert.ToWorld(poi.lat, poi.lng, net);
                if (!NearestRoad(city, p, out Vector3 centre, out Vector3 dir,
                        out float width, out float sideSign)) continue;
                if (Vector3.Distance(p, centre) > 90f) continue; // too far from a road to sign
                Vector3 side = new Vector3(dir.z, 0, -dir.x);
                Vector3 edge = centre + side * sideSign * (width * 0.5f + 2.3f);
                bool big = poi.kind == "mall" || poi.kind == "landmark" || poi.kind == "hotel";
                float boardW = Mathf.Clamp(poi.name.Length * 0.42f, 3.6f, big ? 11f : 8f);
                float boardH = big ? 1.7f : 1.15f;
                float poleH = big ? 4.6f : 3.1f;
                Get(poles, edge).Box(edge, dir, new Vector3(0.14f, poleH, 0.14f));
                var boardBatch = poi.kind == "food" ? Get(boardRed, edge)
                    : poi.kind == "bank" ? Get(boardBlue, edge)
                    : poi.kind == "mall" ? Get(boardBlue, edge)
                    : Get(boardGreen, edge);
                boardBatch.Box(edge + Vector3.up * poleH, dir, new Vector3(0.14f, boardH, boardW));
                TextSign(root, edge - side * sideSign * 0.1f + Vector3.up * (poleH + boardH * 0.5f),
                    side * sideSign, poi.name.ToUpperInvariant(), Color.white,
                    big ? 0.085f : 0.068f);
                if (poi.kind == "food")
                    Stall(edge + dir * 3.4f, dir);
                poiSigns++;
            }

        // Green area boards for the Stage 2-4 areas (real OSM place names).
        string[] districtAreas = { "Kamran Chowk", "Lalkurti", "Gawalmandi",
            "Mohanpura", "Dhamial", "Khalid Colony", "Pir Mehr Ali Shah Town",
            "Misriot", "Ranial", "Chakri Road", "Chaklala Scheme 1",
            "Chaklala Scheme 3", "Gulistan Colony", "Fazal Town", "Old Airport" };
        if (net.areas != null)
            foreach (var area in net.areas)
            {
                if (System.Array.IndexOf(districtAreas, area.name) < 0) continue;
                Vector3 p = GeoConvert.ToWorld(area.lat, area.lng, net);
                if (!NearestRoad(city, p, out Vector3 centre, out Vector3 dir,
                        out float width, out float sideSign)) continue;
                Vector3 side = new Vector3(dir.z, 0, -dir.x);
                Vector3 edge = centre + side * sideSign * (width * 0.5f + 2.6f) + dir * 10f;
                Get(poles, edge).Box(edge, dir, new Vector3(0.16f, 3.6f, 0.16f));
                float boardW = Mathf.Clamp(area.name.Length * 0.5f, 5f, 12f);
                Get(boardGreen, edge).Box(edge + Vector3.up * 3.6f, dir,
                    new Vector3(0.14f, 1.6f, boardW));
                foreach (float face in new[] { -1f, 1f })
                    TextSign(root, edge + side * face * 0.1f + Vector3.up * 4.4f,
                        side * face, area.name.ToUpperInvariant(), Color.white, 0.08f);
            }

        FinishAll(root, carWhite, MatHelper.Mat(new Color(0.92f, 0.92f, 0.9f), 0.5f, 0.7f), "Parked vehicles cell");
        FinishAll(root, carSilver, MatHelper.Mat(new Color(0.68f, 0.7f, 0.72f), 0.5f, 0.7f), "Parked vehicles cell");
        FinishAll(root, carBlue, MatHelper.Mat(new Color(0.18f, 0.3f, 0.62f), 0.5f, 0.7f), "Parked vehicles cell");
        FinishAll(root, carRed, MatHelper.Mat(new Color(0.62f, 0.14f, 0.14f), 0.5f, 0.7f), "Parked vehicles cell");
        FinishAll(root, carBlack, MatHelper.Mat(new Color(0.12f, 0.12f, 0.14f), 0.5f, 0.7f), "Parked vehicles cell");
        FinishAll(root, glass, MatHelper.Mat(new Color(0.1f, 0.14f, 0.19f), 0.8f, 0.9f), "Parked vehicle glass cell");
        FinishAll(root, tyres, MatHelper.Mat(new Color(0.05f, 0.05f, 0.06f), 0f, 0.3f), "Parked vehicle tyres cell");
        FinishAll(root, rickGreen, MatHelper.Mat(new Color(0.1f, 0.55f, 0.25f), 0.2f, 0.5f), "Parked rickshaws cell");
        FinishAll(root, rickYellow, MatHelper.Mat(new Color(0.95f, 0.8f, 0.1f), 0.2f, 0.5f), "Parked rickshaws cell");
        FinishAll(root, stallWood, MatHelper.Mat(new Color(0.45f, 0.3f, 0.17f), 0f, 0.25f), "Food stalls cell");
        FinishAll(root, stallCloth, MatHelper.Mat(new Color(0.75f, 0.22f, 0.16f), 0f, 0.3f), "Stall canopies cell");
        FinishAll(root, boardRed, OsmCityBuilder.ShopSignMaterial(new Color(0.82f, 0.2f, 0.14f)), "PoiSign boards cell");
        FinishAll(root, boardBlue, OsmCityBuilder.ShopSignMaterial(new Color(0.08f, 0.32f, 0.68f)), "PoiSign boards cell");
        FinishAll(root, boardGreen, MatHelper.Mat(new Color(0.05f, 0.32f, 0.18f), 0.1f, 0.4f), "PoiSign boards cell");
        FinishAll(root, poles, MatHelper.Mat(new Color(0.32f, 0.35f, 0.36f), 0.4f, 0.4f), "Sign poles cell");
        Debug.Log("District detail built: " + poiSigns + " real POI signs, " +
                  parked + " parked vehicles, " + stallSigns + " generic stall signs.");
    }
}
