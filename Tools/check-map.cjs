const fs=require('fs'),n=JSON.parse(fs.readFileSync('Assets/Resources/rawalpindi_osm.json','utf8'));
const pos=new Map(),adj=new Map();let errors=0,segments=0;
for(const r of n.roads){
  if(r.nodes.length!==r.points.length){errors++;continue;}
  for(let i=0;i<r.nodes.length;i++){
    const id=r.nodes[i],p=r.points[i],old=pos.get(id);
    if(old && (Math.abs(old.lat-p.lat)>1e-6 || Math.abs(old.lng-p.lng)>1e-6))errors++;
    pos.set(id,p);if(!adj.has(id))adj.set(id,[]);
    if(!i)continue;
    const a=r.nodes[i-1],b=id;segments++;
    if(r.oneway>=0)adj.get(a).push(b);
    if(r.oneway<=0)adj.get(b).push(a);
  }
}
const dist=(a,b)=>Math.hypot((a.lat-b.lat)*110540,(a.lng-b.lng)*111320*Math.cos(33.599*Math.PI/180));
function nearest(p){let best=null,d=Infinity;for(const [id,q] of pos){const v=dist(p,q);if(v<d){d=v;best=id;}}return best;}
function reachable(start,end){const seen=new Set([start]),q=[start];while(q.length){const a=q.pop();if(a===end)return true;for(const b of adj.get(a)||[])if(!seen.has(b)){seen.add(b);q.push(b);}}return false;}
const saddar=nearest({lat:33.59784,lng:73.05148});
console.log({ways:n.roads.length,segments,nodes:pos.size,buildingFootprints:n.buildings.length,coordinateErrors:errors});
for(const a of n.areas) console.log('Saddar -> '+a.name,reachable(saddar,nearest(a)));
if(errors)process.exitCode=1;
