#!/usr/bin/env python3
"""Stage 1 (Murree Road to Faizabad): merge the Overpass extract in
MapData/rawalpindi-murree-overpass.json into Assets/Resources/rawalpindi_osm.json.

Data: (c) OpenStreetMap contributors, ODbL. Keep attribution in game credits.
Re-run after refreshing the Overpass extract. Existing roads win on exact
node-sequence duplicates; new northern roads are appended. Tiny disconnected
road islands (<25 nodes, usually clipped service tracks) are dropped so the
player never meets a dead-end network that does not connect to the city.
"""
import json, math
from collections import defaultdict, deque

ROOT = "."
WIDTHS = {"motorway": 24, "trunk": 22, "primary": 20, "secondary": 15,
          "tertiary": 11, "residential": 8, "unclassified": 8,
          "service": 6, "living_street": 6}
# Stage-1 map bounds: Saddar (south) to Faizabad (north).
LAT_MIN, LAT_MAX, LNG_MIN, LNG_MAX = 33.578, 33.670, 73.018, 73.100


def english(tags):
    name = tags.get("name:en") or tags.get("name")
    if name and all(32 <= ord(c) < 127 for c in name):
        return name.strip()
    return None


def main():
    net = json.load(open(f"{ROOT}/Assets/Resources/rawalpindi_osm.json"))
    over = json.load(open(f"{ROOT}/MapData/rawalpindi-murree-overpass.json"))
    nodes = {e["id"]: (e["lat"], e["lon"]) for e in over["elements"] if e["type"] == "node"}

    # Mobile performance: minor streets only near the Murree Road corridor.
    # Main/secondary/tertiary roads are kept everywhere in bounds so areas
    # stay connected; far residential/service lanes (Islamabad sectors etc.)
    # would add tens of thousands of segments nobody drives in Stage 1.
    murree_pts = []
    for e in over["elements"]:
        if e["type"] == "way" and (e.get("tags", {}).get("name") == "Murree Road"):
            for nid in e.get("nodes", []):
                if nid in nodes:
                    murree_pts.append(nodes[nid])

    def near_murree(lat, lng, metres):
        for la, ln in murree_pts:
            if abs(la - lat) * 110540 < metres and abs(ln - lng) * 92700 < metres:
                if math.hypot((la - lat) * 110540, (ln - lng) * 92700) < metres:
                    return True
        return False

    existing = {tuple(r["nodes"]) for r in net["roads"]}
    existing |= {tuple(reversed(r["nodes"])) for r in net["roads"]}
    added = 0
    for e in over["elements"]:
        if e["type"] != "way":
            continue
        tags = e.get("tags", {})
        if tags.get("highway") not in WIDTHS or "nodes" not in e:
            continue
        # Clip to bounds in runs, like Tools/import-osm.cjs does.
        runs, run = [], []
        for nid in e["nodes"]:
            if nid not in nodes:
                if len(run) > 1:
                    runs.append(run)
                run = []
                continue
            lat, lng = nodes[nid]
            if LAT_MIN <= lat <= LAT_MAX and LNG_MIN <= lng <= LNG_MAX:
                run.append(nid)
            else:
                if len(run) > 1:
                    runs.append(run)
                run = []
        if len(run) > 1:
            runs.append(run)
        oneway = -1 if tags.get("oneway") == "-1" else (
            1 if tags.get("oneway") in ("yes", "1", "true") or tags.get("junction") == "roundabout" else 0)
        hw = tags["highway"]
        for run in runs:
            if tuple(run) in existing:
                continue
            if hw in ("residential", "service", "living_street", "unclassified"):
                limit = 650 if hw != "unclassified" else 1100
                mid = nodes[run[len(run) // 2]]
                if not near_murree(mid[0], mid[1], limit):
                    continue
            existing.add(tuple(run))
            net["roads"].append({
                "name": english(tags) or "Unnamed road",
                "width": WIDTHS[tags["highway"]],
                "oneway": oneway,
                "nodes": run,
                "points": [{"lat": nodes[n][0], "lng": nodes[n][1]} for n in run],
            })
            added += 1

    # Drop tiny disconnected islands so traffic/routing never strand there.
    adj = defaultdict(set)
    for r in net["roads"]:
        for a, b in zip(r["nodes"], r["nodes"][1:]):
            adj[a].add(b)
            adj[b].add(a)
    comp_of, comps = {}, []
    for n in adj:
        if n in comp_of:
            continue
        cid = len(comps)
        q, size = deque([n]), 0
        comp_of[n] = cid
        while q:
            x = q.popleft()
            size += 1
            for y in adj[x]:
                if y not in comp_of:
                    comp_of[y] = cid
                    q.append(y)
        comps.append(size)
    before = len(net["roads"])
    net["roads"] = [r for r in net["roads"] if comps[comp_of[r["nodes"][0]]] >= 25]
    dropped = before - len(net["roads"])

    # Real area names/coords from OSM place nodes (MapData/rawalpindi-murree-poi.json)
    # plus metro station coords (MapData/rawalpindi-murree-metro.json).
    areas = [
        ("Saddar", 33.59784, 73.05148),
        ("Raja Bazaar", 33.61231, 73.05634),
        ("Rawalpindi Railway Station", 33.60375, 73.04830),
        ("Liaquat Bagh", 33.60624, 73.06406),
        ("Committee Chowk", 33.61230, 73.06620),
        ("Waris Khan", 33.62082, 73.06608),
        ("Chandni Chowk", 33.62998, 73.07195),
        ("Rehmanabad", 33.63609, 73.07489),
        ("6th Road", 33.64361, 73.07789),
        ("Shamsabad", 33.65171, 73.08145),
        ("Satellite Town", 33.63840, 73.06969),
        ("Faizabad", 33.66136, 73.08284),
    ]
    net["areas"] = [{"name": n, "lat": la, "lng": ln} for n, la, ln in areas]
    # Rawalpindi-Islamabad Metro Bus stations on Murree Road (real OSM names/coords).
    stations = [
        ("Saddar Station", 33.59350, 73.05583),
        ("Marir Chowk Station", 33.59979, 73.06297),
        ("Liaquat Bagh Station", 33.60607, 73.06582),
        ("Committee Chowk Station", 33.61385, 73.06508),
        ("Waris Khan Station", 33.62082, 73.06608),
        ("Chandni Chowk Station", 33.62998, 73.07195),
        ("Rehmanabad Station", 33.63609, 73.07489),
        ("6th Road Station", 33.64361, 73.07789),
        ("Shamsabad Station", 33.65044, 73.08034),
        ("Faizabad Station", 33.66136, 73.08284),
    ]
    net["stations"] = [{"name": n, "lat": la, "lng": ln} for n, la, ln in stations]
    net["note"] = ("© OpenStreetMap contributors, ODbL. Central Rawalpindi + "
                   "Murree Road to Faizabad extract and Saddar building footprints.")

    with open(f"{ROOT}/Assets/Resources/rawalpindi_osm.json", "w") as f:
        json.dump(net, f)

    # Connectivity proof: shortest road path Saddar -> Faizabad.
    coord = {}
    for r in net["roads"]:
        for nid, p in zip(r["nodes"], r["points"]):
            coord[nid] = (p["lat"], p["lng"])

    def nearest(lat, lng):
        return min(coord, key=lambda n: (coord[n][0] - lat) ** 2 + (coord[n][1] - lng) ** 2)

    import heapq
    src, dst = nearest(33.59784, 73.05148), nearest(33.66216, 73.08344)
    dist = {src: 0.0}
    pq = [(0.0, src)]
    while pq:
        d, x = heapq.heappop(pq)
        if x == dst:
            break
        if d > dist.get(x, 1e18):
            continue
        for y in adj[x]:
            if y not in coord:
                continue
            step = math.hypot((coord[x][0] - coord[y][0]) * 110540,
                              (coord[x][1] - coord[y][1]) * 111320 * math.cos(math.radians(33.6)))
            nd = d + step
            if nd < dist.get(y, 1e18):
                dist[y] = nd
                heapq.heappush(pq, (nd, y))
    murree = [r for r in net["roads"] if r["name"] == "Murree Road"]
    mp = [p for r in murree for p in r["points"]]
    print(f"added {added} roads, dropped {dropped} island roads, total {len(net['roads'])}")
    print(f"segments {sum(len(r['points']) - 1 for r in net['roads'])}")
    print(f"Murree Road segs {len(murree)} lat {min(p['lat'] for p in mp):.4f}..{max(p['lat'] for p in mp):.4f}")
    print(f"Saddar->Faizabad road distance: {dist.get(dst, float('nan')):.0f} m")
    print("components kept:", sorted([c for c in comps if c >= 25], reverse=True))


if __name__ == "__main__":
    main()
