// Map connectivity audit: directed (one-way aware) routes between the stage
// destinations, required road names, POI/building sanity. Run from repo root:
//   node Tools/check-map.cjs
// Exit code 1 if any check fails. Data: (c) OpenStreetMap contributors, ODbL.
const fs = require('fs');
const n = JSON.parse(fs.readFileSync('Assets/Resources/rawalpindi_osm.json', 'utf8'));
const pos = new Map(), adj = new Map();
let errors = 0, segments = 0;
function dist(a, b) {
  return Math.hypot((a.lat - b.lat) * 110540,
    (a.lng - b.lng) * 111320 * Math.cos(33.599 * Math.PI / 180));
}
for (const r of n.roads) {
  if (!r.nodes || r.nodes.length !== r.points.length) { errors++; continue; }
  for (let i = 0; i < r.nodes.length; i++) {
    const id = r.nodes[i], p = r.points[i], old = pos.get(id);
    if (old && (Math.abs(old.lat - p.lat) > 1e-6 || Math.abs(old.lng - p.lng) > 1e-6)) errors++;
    pos.set(id, p);
    if (!adj.has(id)) adj.set(id, []);
    if (!i) continue;
    const a = r.nodes[i - 1], b = id;
    segments++;
    const w = dist(pos.get(a), p);
    if (r.oneway >= 0) adj.get(a).push([b, w]);
    if (r.oneway <= 0) adj.get(b).push([a, w]);
  }
}
function nearest(p) {
  let best = null, d = Infinity;
  for (const [id, q] of pos) { const v = dist(p, q); if (v < d) { d = v; best = id; } }
  return best;
}
// Dijkstra over the directed graph; returns metres or Infinity.
function routeMetres(start, end) {
  const d = new Map([[start, 0]]), pq = [[0, start]];
  while (pq.length) {
    let mi = 0;
    for (let i = 1; i < pq.length; i++) if (pq[i][0] < pq[mi][0]) mi = i;
    const [du, u] = pq.splice(mi, 1)[0];
    if (u === end) return du;
    if (du > (d.get(u) ?? Infinity)) continue;
    for (const [v, w] of adj.get(u) || []) {
      const nd = du + w;
      if (nd < (d.get(v) ?? Infinity)) { d.set(v, nd); pq.push([nd, v]); }
    }
  }
  return Infinity;
}
const area = name => n.areas.find(a => a.name === name);
let failures = 0;
function check(label, ok, extra = '') {
  console.log((ok ? 'PASS' : 'FAIL'), label, extra);
  if (!ok) failures++;
}
console.log({ ways: n.roads.length, segments, nodes: pos.size,
  buildingFootprints: (n.buildings || []).length, pois: (n.pois || []).length,
  areas: n.areas.length, coordinateErrors: errors });
check('coordinate consistency', errors === 0);
const saddar = nearest(area('Saddar'));
for (const a of n.areas) {
  const m = routeMetres(saddar, nearest(a));
  check('Saddar -> ' + a.name, isFinite(m), isFinite(m) ? (m / 1000).toFixed(2) + ' km' : 'UNREACHABLE');
}
const routes = [
  ['Saddar', 'Faizabad'], ['Faizabad', 'Saddar'],
  ['Saddar', 'Chakri Road'], ['Chakri Road', 'Saddar'],
  ['Saddar', 'Dhamial'], ['Saddar', 'Ranial'],
  ['Saddar', 'Old Airport'], ['Old Airport', 'Saddar'],
  ['Saddar', 'Chaklala Scheme 3'], ['Saddar', 'Kamran Chowk'],
];
for (const [from, to] of routes) {
  if (!area(from) || !area(to)) { check(`route ${from} -> ${to}`, false, 'area missing'); continue; }
  const m = routeMetres(nearest(area(from)), nearest(area(to)));
  check(`route ${from} -> ${to}`, isFinite(m), isFinite(m) ? (m / 1000).toFixed(2) + ' km' : 'UNREACHABLE');
}
const names = new Set(n.roads.map(r => r.name));
for (const name of ['Murree Road', 'Mall Road', 'Bank Road',
  'Haider Road (Lawrence Road)', 'Kashmir Road (Dalhousie Road)',
  'Adamjee Road (Mackeson Road)', 'Chakri Road', 'Dhamial Road',
  'Old Airport Rd', 'New Chaklala Rd'])
  check('road present: ' + name, names.has(name));
check('Rania Mall POI', (n.pois || []).some(p => p.name === 'Rania Mall'));
check('Rania Mall building footprint', (n.buildings || []).some(b => b.name === 'Rania Mall'));
const sensitive = /military|army|air force|ghq|brigade|regiment|ammunition|ordnance|airbase|askari/i;
check('no sensitive POI names', !(n.pois || []).some(p => sensitive.test(p.name)));
console.log(failures ? failures + ' FAILURES' : 'ALL CHECKS PASS');
if (failures) process.exitCode = 1;
