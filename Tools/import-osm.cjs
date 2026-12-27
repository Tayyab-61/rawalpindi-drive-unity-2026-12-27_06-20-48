const fs=require('fs');
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,''));
const data=read('MapData/rawalpindi-osm-roads.json');
const detail=read('MapData/rawalpindi-saddar-details.json');
const widths={primary:20,secondary:15,tertiary:11,residential:8,unclassified:8,service:6,living_street:6};
const ways=new Map();
for(const e of [...data.elements,...detail.elements]) if(e.type==='way') ways.set(e.id,e);
const english=t=>t['name:en'] || (t.name && /^[\x20-\x7e]+$/.test(t.name) ? t.name : null);
const roads=[...ways.values()].filter(e=>e.geometry?.length>1 && e.nodes?.length===e.geometry.length && widths[e.tags?.highway]).flatMap(e=>{
  const t=e.tags;
  const runs=[];let run=[];
  for(let i=0;i<e.geometry.length;i++){
    const p=e.geometry[i];
    if(p.lat>=33.578 && p.lat<=33.622 && p.lon>=73.018 && p.lon<=73.092) run.push(i);
    else {if(run.length>1)runs.push(run);run=[];}
  }
  if(run.length>1)runs.push(run);
  return runs.map(indices=>({name:english(t)||'Unnamed road',width:widths[t.highway],
    oneway:t.oneway==='-1'?-1:['yes','1','true'].includes(t.oneway)||t.junction==='roundabout'?1:0,
    nodes:indices.map(i=>e.nodes[i]),points:indices.map(i=>({lat:e.geometry[i].lat,lng:e.geometry[i].lon}))}));
});
const buildings=[...ways.values()].filter(e=>e.tags?.building && e.geometry?.length>=4 && e.nodes?.[0]===e.nodes?.[e.nodes.length-1]).map(e=>{
  const t=e.tags;let h=parseFloat(t.height)||parseFloat(t['building:levels'])*3||9+(e.id%7);
  return {height:Math.max(3,Math.min(50,h)),points:e.geometry.slice(0,-1).map(p=>({lat:p.lat,lng:p.lon}))};
});
const areas=[
{name:'Saddar',lat:33.59784,lng:73.05148},
{name:'Raja Bazaar',lat:33.61231,lng:73.05634},
{name:'Rawalpindi Railway Station',lat:33.60375,lng:73.0483},
{name:'Liaquat Bagh',lat:33.60624,lng:73.06406},
{name:'Committee Chowk',lat:33.6123,lng:73.0662},

{name:'Commercial Market',lat:33.642,lng:73.058},
{name:'Satellite Town',lat:33.648,lng:73.058},
{name:'Faizabad',lat:33.665,lng:73.085}
].filter(a=>a.lat>=33.58&&a.lat<=33.62&&a.lng>=73.02&&a.lng<=73.09);
const net={isOsm:true,note:'© OpenStreetMap contributors, ODbL. Central Rawalpindi road extract and Saddar building footprints.',originLat:33.599,originLng:73.055,worldScale:1,roads,buildings,areas};
fs.writeFileSync('Assets/Resources/rawalpindi_osm.json',JSON.stringify(net));
console.log('Imported',roads.length,'ways,',roads.reduce((n,r)=>n+r.points.length-1,0),'segments,',buildings.length,'building footprints');

