#!/usr/bin/env python3
"""Stages 2-4: merge an OpenStreetMap Overpass extract into the game map.

Usage:
  python3 Tools/merge-osm-stage.py 2 --source /tmp/osm/saddar.json
  python3 Tools/merge-osm-stage.py 3 --source /tmp/osm/chakri.json --source /tmp/osm/chakri-west.json
  python3 Tools/merge-osm-stage.py 4 --source /tmp/osm/airport.json

Without --source it re-reads the trimmed extract committed in MapData/
(rawalpindi-stage<N>-osm.json), which this script writes on every run so the
merge stays reproducible. Re-running is idempotent: roads are deduped at
node-pair segment level, buildings/POIs by name+position.

Data: (c) OpenStreetMap contributors, ODbL. Attribution lives in the in-game
map credit, README credits and ASSETS-LICENSES.md. Keep it there.

Mobile caps: minor streets are only kept near the stage corridor/centre,
building footprints and POI signs are capped and spaced. Military/airport
sensitive sites are never named: POIs/buildings with military or aeroway
tags, or sensitive name keywords, are dropped or kept unnamed-generic.
"""
import argparse, json, math, os, sys
from collections import defaultdict, deque

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
WIDTHS = {"motorway": 22, "trunk": 20, "primary": 18, "secondary": 15,
          "tertiary": 11, "residential": 8, "unclassified": 8,
          "service": 6, "living_street": 6}
SENSITIVE = ("military", "army", "air force", "armed forces", "paf ", "ghq",
             "brigade", "regiment", "corps", "naval", "ammunition", "ordnance",
             "airbase", "air base", "intelligence", "cantonment board",
             "askari", "officer", "garrison", "headquarter", "ministry of defence",
             "maj gen", "major general", "afic", "afit", "fwo", "nust", "cmh",
             "afip", "afpgmi", "pak forces", "forces academy")

STAGES = {
    2: dict(
        label="Saddar detail",
        bbox=(33.578, 73.032, 33.613, 73.072),
        centre=(33.59541, 73.05125),          # OSM place node "Saddar"
        corridor_names=None,                  # centre-distance filtering
        minor_named_m=10**9, minor_m=650, service_m=350,
        poi_cap=90, poi_spacing=45, building_cap=320, detail_m=10**9,
        areas=[("Kamran Chowk", 33.598411, 73.0558376),
               ("Lalkurti", 33.5798696, 73.0555116),
               ("Gawalmandi", 33.6067569, 73.0568775),
               ("Mohanpura", 33.6084412, 73.0501194)],
        note="Saddar detail (Mall/Bank/Haider/Kashmir/Adamjee roads, bazaar POIs, building footprints incl. Rania Mall)",
    ),
    3: dict(
        label="Chakri Road corridor",
        bbox=(33.488, 72.930, 33.605, 73.075),   # capped before M-2 interchange
        centre=None,
        corridor_names=("Chakri Road", "Dhamial Road", "Chakri Rd - Dhamial Rd Link",
                        "Gijra Rd-Chakri Rd Link"),
        main_m=600, minor_named_m=350, minor_m=180, service_m=100,
        poi_cap=70, poi_spacing=60, building_cap=280, detail_m=450,
        areas=[("Dhamial", 33.5506, 73.0197),
               ("Khalid Colony", 33.5506, 73.0113),
               ("Pir Mehr Ali Shah Town", 33.5468, 72.9992),
               ("Misriot", 33.5163, 72.9842),
               ("Ranial", 33.5392, 72.9795),
               ("Chakri Road", 33.49456, 72.9386)],
        note="Chakri Road corridor via Dhamial Road, capped at Kalas/M-2 side for mobile performance",
    ),
    4: dict(
        label="Old Airport / Chaklala",
        bbox=(33.565, 73.045, 33.635, 73.145),
        centre=None,
        corridor_names=("Old Airport Rd", "Old Airport Road", "New Chaklala Rd",
                        "Chaklala Ave", "Airport Road Flyover", "National Park Road"),
        main_m=900, minor_named_m=500, minor_m=300, service_m=150,
        poi_cap=70, poi_spacing=55, building_cap=300, detail_m=500,
        areas=[("Chaklala Scheme 1", 33.5964, 73.077),
               ("Chaklala Scheme 3", 33.5879, 73.0872),
               ("Gulistan Colony", 33.5707, 73.092),
               ("Fazal Town", 33.6034, 73.1181),
               ("Old Airport", 33.60373, 73.12131)],
        note="Old Airport Road / Chaklala civilian roads and buildings; airport and military sites undetailed and unnamed",
    ),
}


def english(tags):
    name = tags.get("name:en") or tags.get("name")
    if name and all(32 <= ord(c) < 127 for c in name):
        return name.strip()
    return None


def dist_m(a, b):
    return math.hypot((a[0] - b[0]) * 110540,
                      (a[1] - b[1]) * 111320 * math.cos(math.radians(33.59)))


def seg_dist_m(p, a, b):
    ax, ay = a[1] * 92700, a[0] * 110540
    bx, by = b[1] * 92700, b[0] * 110540
    px, py = p[1] * 92700, p[0] * 110540
    dx, dy = bx - ax, by - ay
    t = 0 if dx * dx + dy * dy == 0 else max(0, min(1, ((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy)))
    return math.hypot(px - (ax + dx * t), py - (ay + dy * t))


def sensitive(tags, name):
    if tags.get("military") or tags.get("aeroway") or tags.get("amenity") == "police":
        return True
    low = (name or "").lower()
    return any(k in low for k in SENSITIVE)


def poi_kind(tags):
    amenity, shop = tags.get("amenity", ""), tags.get("shop", "")
    if shop == "mall" or amenity == "marketplace":
        return "mall"
    if amenity in ("restaurant", "fast_food", "cafe", "food_court") or shop in ("bakery", "confectionery"):
        return "food"
    if amenity == "bank":
        return "bank"
    if tags.get("tourism") == "hotel":
        return "hotel"
    if amenity in ("hospital", "clinic", "school", "university", "college", "place_of_worship", "cinema", "library") or tags.get("leisure"):
        return "landmark"
    return "shop"


POI_PRIORITY = {"mall": 0, "landmark": 1, "hotel": 2, "food": 3, "bank": 4, "shop": 5}


def building_kind(tags):
    b = tags.get("building", "yes")
    if tags.get("shop") == "mall" or b in ("commercial", "retail", "office", "warehouse", "industrial"):
        return "commercial"
    if b in ("house", "apartments", "residential", "detached", "terrace", "dormitory"):
        return "house"
    if b in ("school", "university", "college", "kindergarten"):
        return "school"
    if b in ("hospital",):
        return "hospital"
    if b in ("mosque", "church", "temple", "religious"):
        return "worship"
    return "generic"


def building_height(tags, kind, seed):
    try:
        if tags.get("height"):
            return max(3.5, min(32.0, float(str(tags["height"]).split()[0])))
    except ValueError:
        pass
    try:
        if tags.get("building:levels"):
            return max(3.5, min(32.0, float(tags["building:levels"]) * 3.1))
    except ValueError:
        pass
    base = {"commercial": 13, "house": 6.5, "school": 11, "hospital": 13,
            "worship": 9, "generic": 9}[kind]
    return base + (seed % 5) - 2  # deterministic variation, no invented precision


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("stage", type=int, choices=(2, 3, 4))
    ap.add_argument("--source", action="append", default=[])
    args = ap.parse_args()
    cfg = STAGES[args.stage]
    lat_min, lng_min, lat_max, lng_max = cfg["bbox"]

    sources = args.source or [os.path.join(ROOT, "MapData", f"rawalpindi-stage{args.stage}-osm.json")]
    elements, seen_el = [], set()
    for path in sources:
        data = json.load(open(path))
        for e in data.get("elements", []):
            key = (e["type"], e["id"])
            if key not in seen_el:
                seen_el.add(key)
                elements.append(e)
    print(f"stage {args.stage} {cfg['label']}: {len(elements)} source elements from {sources}")

    # Corridor polyline segments (stages 3/4) for distance filtering.
    corridor = []
    if cfg["corridor_names"]:
        for e in elements:
            if e["type"] != "way":
                continue
            if english(e.get("tags", {})) in cfg["corridor_names"]:
                g = [(p["lat"], p["lon"]) for p in e.get("geometry", [])]
                if english(e.get("tags", {})) == "Dhamial Road":
                    g = [pt for pt in g if pt[0] > 33.545]
                corridor += list(zip(g, g[1:]))

    def ref_dist(p):
        if cfg["centre"]:
            return dist_m(p, cfg["centre"])
        return min((seg_dist_m(p, a, b) for a, b in corridor), default=10**9)

    net_path = os.path.join(ROOT, "Assets/Resources/rawalpindi_osm.json")
    net = json.load(open(net_path))
    existing_pairs = set()
    for r in net["roads"]:
        for a, b in zip(r["nodes"], r["nodes"][1:]):
            existing_pairs.add(frozenset((a, b)))

    used = []          # elements actually merged -> trimmed MapData extract
    added_roads = added_segs = 0
    for e in elements:
        if e["type"] != "way":
            continue
        tags = e.get("tags", {})
        hw = tags.get("highway")
        if hw not in WIDTHS or not e.get("geometry") or not e.get("nodes"):
            continue
        if tags.get("access") in ("private", "no") or tags.get("motor_vehicle") == "no":
            continue
        name = english(tags)
        # Clip to stage bbox in runs (keeps node ids, so junctions connect).
        runs, run, run_geo = [], [], []
        for nid, p in zip(e["nodes"], e["geometry"]):
            if lat_min <= p["lat"] <= lat_max and lng_min <= p["lon"] <= lng_max:
                run.append(nid); run_geo.append(p)
            else:
                if len(run) > 1:
                    runs.append((run, run_geo))
                run, run_geo = [], []
        if len(run) > 1:
            runs.append((run, run_geo))
        for run, geo in runs:
            mid = (geo[len(geo) // 2]["lat"], geo[len(geo) // 2]["lon"])
            d = ref_dist(mid)
            if cfg["corridor_names"] and name in cfg["corridor_names"] and d <= cfg["main_m"]:
                pass  # the corridor itself always stays (near itself)
            elif hw in ("motorway", "trunk", "primary", "secondary", "tertiary"):
                if cfg["corridor_names"] and d > cfg["main_m"]:
                    continue
            elif hw in ("residential", "unclassified"):
                if d > (cfg["minor_named_m"] if name else cfg["minor_m"]):
                    continue
            else:  # service / living_street
                if d > cfg["service_m"]:
                    continue
            pairs = [frozenset((a, b)) for a, b in zip(run, run[1:])]
            fresh = [p for p in pairs if p not in existing_pairs]
            if not fresh or len(fresh) < 0.35 * len(pairs):
                continue  # already in the map (segment-level dedupe)
            oneway = -1 if tags.get("oneway") == "-1" else (
                1 if tags.get("oneway") in ("yes", "1", "true") or tags.get("junction") == "roundabout" else 0)
            width = WIDTHS[hw]
            try:
                lanes = int(tags.get("lanes", 0))
            except ValueError:
                lanes = 0
            if lanes:
                # Dual carriageways are two one-way ways in OSM: lanes-aware
                # width stops Mall Road / Old Airport Rd doubling in size.
                width = max(7.0, min(float(width), lanes * 3.6 + 2.0))
            net["roads"].append({
                "name": name or "Unnamed road",
                "width": width,
                "oneway": oneway,
                "nodes": run,
                "points": [{"lat": p["lat"], "lng": p["lon"]} for p in geo],
            })
            existing_pairs.update(pairs)
            added_roads += 1
            added_segs += len(pairs)
            if e not in used:
                used.append(e)

    # Drop tiny disconnected islands (clipped service tracks etc.).
    adj = defaultdict(set)
    for r in net["roads"]:
        for a, b in zip(r["nodes"], r["nodes"][1:]):
            adj[a].add(b); adj[b].add(a)
    comp_of, comps = {}, []
    for n in adj:
        if n in comp_of:
            continue
        cid = len(comps); q = deque([n]); comp_of[n] = cid; size = 0
        while q:
            x = q.popleft(); size += 1
            for y in adj[x]:
                if y not in comp_of:
                    comp_of[y] = cid; q.append(y)
        comps.append(size)
    before = len(net["roads"])
    net["roads"] = [r for r in net["roads"] if comps[comp_of[r["nodes"][0]]] >= 25]
    dropped = before - len(net["roads"])

    # Building footprints (real OSM outlines/heights where mapped).
    net.setdefault("buildings", [])
    have_b = {(round(sum(p["lat"] for p in b["points"]) / len(b["points"]), 5),
               round(sum(p["lng"] for p in b["points"]) / len(b["points"]), 5))
              for b in net["buildings"] if b.get("points")}
    cand_b = []
    for e in elements:
        if e["type"] != "way":
            continue
        tags = e.get("tags", {})
        if "building" not in tags or tags["building"] == "no" or not e.get("geometry"):
            continue
        geo = e["geometry"]
        if len(geo) < 4 or len(geo) > 80:
            continue
        pts = geo[:-1] if geo[0] == geo[-1] else geo
        if len(pts) < 3:
            continue
        centre = (sum(p["lat"] for p in pts) / len(pts), sum(p["lon"] for p in pts) / len(pts))
        if not (lat_min <= centre[0] <= lat_max and lng_min <= centre[1] <= lng_max):
            continue
        if ref_dist(centre) > cfg["detail_m"]:
            continue
        # Footprint area (shoelace, metres) sanity filter.
        area = abs(sum((pts[i]["lon"] * 92700) * (pts[(i + 1) % len(pts)]["lat"] * 110540)
                       - (pts[(i + 1) % len(pts)]["lon"] * 92700) * (pts[i]["lat"] * 110540)
                       for i in range(len(pts)))) / 2
        if area < 25 or area > 25000:
            continue
        name = english(tags)
        kind = building_kind(tags)
        cand_b.append((0 if name else 1, -area, e, pts, centre, kind,
                       None if sensitive(tags, name) else name))
    cand_b.sort(key=lambda x: (x[0], x[1]))
    added_b = 0
    for _, _, e, pts, centre, kind, name in cand_b:
        if added_b >= cfg["building_cap"]:
            break
        key = (round(centre[0], 5), round(centre[1], 5))
        if key in have_b:
            continue
        have_b.add(key)
        b = {"height": round(building_height(e["tags"], kind, e["id"]), 1),
             "kind": kind,
             "points": [{"lat": p["lat"], "lng": p["lon"]} for p in pts]}
        if name:
            b["name"] = name
        net["buildings"].append(b)
        added_b += 1
        if e not in used:
            used.append(e)

    # Named POIs (real OSM names only), spaced and capped.
    net.setdefault("pois", [])
    have_poi = {(p["name"].lower(), round(p["lat"], 4), round(p["lng"], 4)) for p in net["pois"]}
    cand_p = []
    for e in elements:
        tags = e.get("tags", {})
        if not (tags.get("amenity") or tags.get("shop") or tags.get("tourism") or tags.get("leisure")):
            continue
        name = english(tags)
        if not name or len(name) < 3 or sensitive(tags, name):
            continue
        if e["type"] == "node":
            centre = (e["lat"], e["lon"])
        elif e.get("geometry"):
            geo = e["geometry"]
            centre = (sum(p["lat"] for p in geo) / len(geo), sum(p["lon"] for p in geo) / len(geo))
        else:
            continue
        if not (lat_min <= centre[0] <= lat_max and lng_min <= centre[1] <= lng_max):
            continue
        if ref_dist(centre) > cfg["detail_m"]:
            continue
        kind = poi_kind(tags)
        cand_p.append((POI_PRIORITY[kind], ref_dist(centre), e, name, kind, centre))
    cand_p.sort(key=lambda x: (x[0], x[1]))
    added_poi, placed = 0, [(p["lat"], p["lng"]) for p in net["pois"]]
    kind_cap = {"mall": 16, "landmark": 26, "hotel": 10, "food": 26, "bank": 10, "shop": 32}
    kind_count = {}
    for _, _, e, name, kind, centre in cand_p:
        if added_poi >= cfg["poi_cap"] or kind_count.get(kind, 0) >= kind_cap[kind]:
            continue
        key = (name.lower(), round(centre[0], 4), round(centre[1], 4))
        if key in have_poi:
            continue
        if any(dist_m(centre, q) < cfg["poi_spacing"] for q in placed):
            continue
        if any(p["name"].lower() == name.lower() and
               dist_m(centre, (p["lat"], p["lng"])) < 300 for p in net["pois"]):
            continue  # same place mapped twice in OSM
        have_poi.add(key); placed.append(centre)
        net["pois"].append({"name": name, "kind": kind, "lat": centre[0], "lng": centre[1]})
        added_poi += 1
        kind_count[kind] = kind_count.get(kind, 0) + 1
        if e not in used:
            used.append(e)

    # Areas (real OSM place names/coords; destination labels for GPS/minimap).
    have_area = {a["name"] for a in net.get("areas", [])}
    for name, la, ln in cfg["areas"]:
        if name not in have_area:
            net["areas"].append({"name": name, "lat": la, "lng": ln})

    net["note"] = ("© OpenStreetMap contributors, ODbL. Central Rawalpindi + Murree Road to "
                   "Faizabad, Saddar detail, Chakri Road corridor, Old Airport/Chaklala. "
                   + cfg["note"] + ".")
    with open(net_path, "w") as f:
        json.dump(net, f)

    trimmed = {"version": 0.6,
               "generator": "Overpass API extract, trimmed to merged elements by Tools/merge-osm-stage.py",
               "osm3s": {"copyright": "The data included in this document is from www.openstreetmap.org. The data is made available under ODbL."},
               "stage": args.stage, "label": cfg["label"], "bbox": cfg["bbox"],
               "elements": used}
    out = os.path.join(ROOT, "MapData", f"rawalpindi-stage{args.stage}-osm.json")
    with open(out, "w") as f:
        json.dump(trimmed, f)

    print(f"added roads {added_roads} (+{added_segs} segments), island roads dropped {dropped}, "
          f"buildings +{added_b}, POIs +{added_poi}")
    print(f"total roads {len(net['roads'])}, segments {sum(len(r['points']) - 1 for r in net['roads'])}, "
          f"buildings {len(net['buildings'])}, POIs {len(net['pois'])}, areas {len(net['areas'])}")
    print(f"trimmed extract: {out} ({os.path.getsize(out)} bytes, {len(used)} elements)")


if __name__ == "__main__":
    main()
