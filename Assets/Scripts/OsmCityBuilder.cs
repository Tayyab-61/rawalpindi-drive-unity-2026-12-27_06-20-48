using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// OSM road geometry, batched by 200 m cells. Buildings are procedural scenery.
public static class OsmCityBuilder
{
    public static readonly List<Vector3> LampPositions=new List<Vector3>();
    public static Material ShopSignMaterial(Color color)
    {
        var material=MatHelper.Mat(color,.1f,.45f);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor",color*.12f);
        return material;
    }
    struct Segment
    {
        public Vector3 a,b;
        public float width; public string name;
    }
    class Batch
    {
        public readonly List<Vector3> vertices = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int> indices = new List<int>();
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector2 tile)
        {
            int k=vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            uv.Add(Vector2.zero); uv.Add(new Vector2(tile.x,0)); uv.Add(tile); uv.Add(new Vector2(0,tile.y));
            indices.Add(k); indices.Add(k+1); indices.Add(k+2);
            indices.Add(k); indices.Add(k+2); indices.Add(k+3);
        }
        public void Box(Vector3 p,Vector3 size)
        {
            Vector3 x=Vector3.right*size.x/2, y=Vector3.up*size.y, z=Vector3.forward*size.z/2;
            Vector3 a=p-x-z,b=p+x-z,c=p+x+z,d=p-x+z;
            Quad(a,a+y,b+y,b,new Vector2(size.x/7,size.y/8));
            Quad(b,b+y,c+y,c,new Vector2(size.z/7,size.y/8));
            Quad(c,c+y,d+y,d,new Vector2(size.x/7,size.y/8));
            Quad(d,d+y,a+y,a,new Vector2(size.z/7,size.y/8));
            Quad(a+y,d+y,c+y,b+y,Vector2.one);
        }
        // Box aligned to a road direction: size.x across, size.y up, size.z along.
        public void OrientedBox(Vector3 p,Vector3 dir,Vector3 size)
        {
            Vector3 side=new Vector3(dir.z,0,-dir.x);
            Vector3 x=side*size.x/2, y=Vector3.up*size.y, z=dir*size.z/2;
            Vector3 a=p-x-z,b=p+x-z,c=p+x+z,d=p-x+z;
            Quad(a,a+y,b+y,b,new Vector2(size.z/7,size.y/8));
            Quad(b,b+y,c+y,c,new Vector2(size.x/7,size.y/8));
            Quad(c,c+y,d+y,d,new Vector2(size.z/7,size.y/8));
            Quad(d,d+y,a+y,a,new Vector2(size.x/7,size.y/8));
            Quad(a+y,d+y,c+y,b+y,Vector2.one);
        }
        // Vertical quad facing -sideSign*side (toward the road), for shopfronts.
        public void FrontQuad(Vector3 centre,Vector3 dir,float width,float height,bool flip)
        {
            Vector3 half=dir*width/2, up=Vector3.up*height;
            if(flip) Quad(centre+half,centre+half+up,centre-half+up,centre-half,
                new Vector2(width/4,height/3));
            else Quad(centre-half,centre-half+up,centre+half+up,centre+half,
                new Vector2(width/4,height/3));
        }
        public void Canopy(Vector3 centre,float radius)
        {
            float[] heights={-1f,-.25f,.55f,1f};
            float[] radii={.25f,1f,.8f,.06f};
            for(int ring=0;ring<3;ring++) for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4,b=(i+1)*Mathf.PI/4;
                Vector3 Point(float angle,int r) => centre+new Vector3(Mathf.Cos(angle)*radii[r]*radius,
                    heights[r]*radius,Mathf.Sin(angle)*radii[r]*radius);
                Quad(Point(a,ring),Point(a,ring+1),Point(b,ring+1),Point(b,ring),Vector2.one);
            }
        }
        public void Footprint(List<Vector3> p,float height)
        {
            if(p.Count<3) return;
            float area=0;
            for(int i=0;i<p.Count;i++)
            {
                Vector3 a=p[i],b=p[(i+1)%p.Count];
                area+=a.x*b.z-b.x*a.z;
            }
            if(area>0) p.Reverse();
            Vector3 up=Vector3.up*height;
            for(int i=0;i<p.Count;i++)
            {
                Vector3 a=p[i],b=p[(i+1)%p.Count];
                Quad(a,b,b+up,a+up,new Vector2(Vector3.Distance(a,b)/7,height/8));
            }
            var remaining=new List<int>();
            for(int i=0;i<p.Count;i++) remaining.Add(i);
            int guard=p.Count*p.Count;
            while(remaining.Count>2 && guard-->0)
            {
                bool cut=false;
                for(int j=0;j<remaining.Count;j++)
                {
                    int ia=remaining[(j+remaining.Count-1)%remaining.Count],ib=remaining[j],ic=remaining[(j+1)%remaining.Count];
                    Vector3 a=p[ia],b=p[ib],c=p[ic];
                    if(Cross(a,b,c)>=-.001f) continue;
                    bool inside=false;
                    foreach(int k in remaining)
                        if(k!=ia && k!=ib && k!=ic && Cross(a,b,p[k])<=0 && Cross(b,c,p[k])<=0 && Cross(c,a,p[k])<=0)
                        {inside=true;break;}
                    if(inside) continue;
                    int n=vertices.Count;
                    vertices.Add(a+up);vertices.Add(b+up);vertices.Add(c+up);
                    uv.Add(new Vector2(a.x/7,a.z/7));uv.Add(new Vector2(b.x/7,b.z/7));uv.Add(new Vector2(c.x/7,c.z/7));
                    indices.Add(n);indices.Add(n+1);indices.Add(n+2);
                    remaining.RemoveAt(j);cut=true;break;
                }
                if(!cut) break;
            }
        }
        static float Cross(Vector3 a,Vector3 b,Vector3 c) =>
            (b.x-a.x)*(c.z-a.z)-(b.z-a.z)*(c.x-a.x);
        public void Finish(Transform root,Material mat,string name,bool collider)
        {
            if(vertices.Count==0) return;
            var mesh=new Mesh { name=name,indexFormat=IndexFormat.UInt32 };
            mesh.SetVertices(vertices); mesh.SetUVs(0,uv); mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go=new GameObject(name); go.transform.SetParent(root,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=mat;
            if(collider) go.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
    }
    static Vector2Int Cell(Vector3 p,float size) =>
        new Vector2Int(Mathf.FloorToInt(p.x/size),Mathf.FloorToInt(p.z/size));
    static Batch Get(Dictionary<Vector2Int,Batch> batches,Vector3 p)
    {
        var key=Cell(p,200);
        if(!batches.TryGetValue(key,out var b)) batches[key]=b=new Batch();
        return b;
    }
    static float Distance(Vector3 p,Vector3 a,Vector3 b)
    {
        Vector3 d=b-a;
        return Vector3.Distance(p,a+d*Mathf.Clamp01(Vector3.Dot(p-a,d)/Mathf.Max(.001f,d.sqrMagnitude)));
    }
    static void StreetSign(Transform root,Vector3 p,Vector3 dir,string name)
    {
        var pole=MatHelper.Detail(root,"Sign pole",p+Vector3.up*1.25f,new Vector3(.12f,2.5f,.12f),new Color(.32f,.35f,.36f));
        var board=MatHelper.Detail(root,"Street sign",p+Vector3.up*2.5f,new Vector3(5f,1.05f,.14f),new Color(.06f,.28f,.31f));
        board.transform.rotation=Quaternion.LookRotation(dir);
        // Dono taraf se parha jaye: oncoming aur opposite traffic dono ke liye.
        foreach(float face in new[]{-1f,1f})
        {
            var go=new GameObject("Street name"); go.transform.SetParent(root,false);
            go.transform.position=p+Vector3.up*2.5f+dir*face*.09f;
            go.transform.rotation=Quaternion.LookRotation(dir*face);
            var text=go.AddComponent<TextMesh>(); text.text=name; text.fontSize=48; text.characterSize=.065f;
            text.anchor=TextAnchor.MiddleCenter; text.alignment=TextAlignment.Center; text.color=Color.white;
            var font=MatHelper.BuiltinFont();
            if(font){text.font=font;WorldSign.Attach(go,font);}
        }
    }
    public static void Build(Transform root,RoadNetwork network)
    {
        LampPositions.Clear();
        var segments=new List<Segment>();
        var grid=new Dictionary<Vector2Int,List<int>>();
        var roads=new Dictionary<Vector2Int,Batch>();
        var paint=new Dictionary<Vector2Int,Batch>();
        var walls=new Dictionary<Vector2Int,Batch>();
        var roofs=new Dictionary<Vector2Int,Batch>();
        var walks=new Dictionary<Vector2Int,Batch>();
        var mapped=new Dictionary<Vector2Int,Batch>();
        var mappedCommercial=new Dictionary<Vector2Int,Batch>();
        var mappedHouse=new Dictionary<Vector2Int,Batch>();
        var mappedCivic=new Dictionary<Vector2Int,Batch>();
        var trunks=new Dictionary<Vector2Int,Batch>();
        var leaves=new Dictionary<Vector2Int,Batch>();
        var metal=new Dictionary<Vector2Int,Batch>();
        var lamps=new Dictionary<Vector2Int,Batch>();
        var windowFrames=new Dictionary<Vector2Int,Batch>();
        var windowGlass=new Dictionary<Vector2Int,Batch>();
        var wallsCream=new Dictionary<Vector2Int,Batch>();
        var wallsBrick=new Dictionary<Vector2Int,Batch>();
        var shutters=new Dictionary<Vector2Int,Batch>();
        var signRed=new Dictionary<Vector2Int,Batch>();
        var signBlue=new Dictionary<Vector2Int,Batch>();
        var signGreen=new Dictionary<Vector2Int,Batch>();
        var breakerYellow=new Dictionary<Vector2Int,Batch>();
        var breakerBlack=new Dictionary<Vector2Int,Batch>();
        var potholes=new Dictionary<Vector2Int,Batch>();
        const float gridSize=50;
        foreach(var road in network.roads)
        {
            if(road.points==null || road.points.Length<2) continue;
            var pts=new Vector3[road.points.Length];
            for(int i=0;i<pts.Length;i++) pts[i]=GeoConvert.ToWorld(road.points[i].lat,road.points[i].lng,network);
            for(int i=1;i<pts.Length;i++)
            {
                Vector3 a=pts[i-1],b=pts[i],delta=b-a;
                if(delta.sqrMagnitude<.01f) continue;
                int index=segments.Count;
                segments.Add(new Segment{a=a,b=b,width=road.width,name=road.name});
                var min=Cell(Vector3.Min(a,b)-Vector3.one*35,gridSize);
                var max=Cell(Vector3.Max(a,b)+Vector3.one*35,gridSize);
                for(int x=min.x;x<=max.x;x++) for(int z=min.y;z<=max.y;z++)
                {
                    var key=new Vector2Int(x,z);
                    if(!grid.TryGetValue(key,out var list)) grid[key]=list=new List<int>();
                    list.Add(index);
                }
                Vector3 dir=delta.normalized, side=new Vector3(dir.z,0,-dir.x);
                Vector3 prev=i>1?(a-pts[i-2]).normalized:dir;
                Vector3 next=i+1<pts.Length?(pts[i+1]-b).normalized:dir;
                Vector3 sa=(side+new Vector3(prev.z,0,-prev.x)).normalized;
                Vector3 sb=(side+new Vector3(next.z,0,-next.x)).normalized;
                if(sa.sqrMagnitude<.01f) sa=side;
                if(sb.sqrMagnitude<.01f) sb=side;
                float half=road.width*.5f;
                sa*=half/Mathf.Max(.6f,Vector3.Dot(sa,side));
                sb*=half/Mathf.Max(.6f,Vector3.Dot(sb,side));
                float height=.13f+road.width*.001f;
                Vector3 up=Vector3.up*height;
                var batch=Get(roads,(a+b)*.5f);
                // Winding faces upward, UVs follow the road.
                batch.Quad(a-sa+up,b-sb+up,b+sb+up,a+sa+up,
                    new Vector2(delta.magnitude/7,road.width/7));
                float len=delta.magnitude;
                if(road.width>=11)
                    for(float t=5;t<len-4;t+=12)
                    {
                        Vector3 c=a+dir*t+Vector3.up*(height+.025f);
                        Get(paint,c).Quad(c-dir*1.5f-side*.10f,c+dir*1.5f-side*.10f,
                            c+dir*1.5f+side*.10f,c-dir*1.5f+side*.10f,Vector2.one);
                    }
            }
        }
        bool Clear(Vector3 p,float radius,int ignore=-1)
        {
            if(!grid.TryGetValue(Cell(p,gridSize),out var list)) return true;
            foreach(int i in list)
                if(i!=ignore && Distance(p,segments[i].a,segments[i].b)<segments[i].width*.5f+radius) return false;
            return true;
        }
        var rng=new System.Random(524);
        int signCount=0;
        var signCells=new HashSet<Vector2Int>();
        var occupied=new Dictionary<Vector2Int,List<Vector3>>();
        if(network.buildings!=null)
            foreach(var building in network.buildings)
            {
                if(building.points==null || building.points.Length<3) continue;
                var points=new List<Vector3>(); Vector3 centre=Vector3.zero;
                foreach(var ll in building.points)
                {
                    Vector3 p=GeoConvert.ToWorld(ll.lat,ll.lng,network);
                    points.Add(p); centre+=p;
                }
                centre/=points.Count;
                // Real OSM footprint; colour family from the mapped building
                // type (commercial / house / school-hospital-worship / generic).
                var mappedBatch=building.kind=="commercial"?Get(mappedCommercial,centre)
                    :building.kind=="house"?Get(mappedHouse,centre)
                    :(building.kind=="school"||building.kind=="hospital"||building.kind=="worship")
                        ?Get(mappedCivic,centre):Get(mapped,centre);
                mappedBatch.Footprint(points,building.height);
                var cell=Cell(centre,20);
                if(!occupied.TryGetValue(cell,out var list)) occupied[cell]=list=new List<Vector3>();
                list.Add(centre);
            }
        Vector3 anchor=network.areas!=null && network.areas.Length>0
            ? GeoConvert.ToWorld(network.areas[0].lat,network.areas[0].lng,network)
            : Vector3.zero;
        // Street name boards: named district/corridor roads first (anywhere
        // on the map, incl. Chakri Road and Old Airport), then other named
        // roads near the centre. Caps keep TextMesh draw calls bounded;
        // CityStreaming only shows signs within 380 m of the player.
        string[] priorityRoads={"Mall Road","Bank Road","Haider Road (Lawrence Road)",
            "Kashmir Road (Dalhousie Road)","Kashmir Road","Adamjee Road (Mackeson Road)",
            "Adamjee Street","City Saddar Road","Murree Road","Chakri Road","Dhamial Road",
            "Old Airport Rd","Old Airport Road","New Chaklala Rd","Chaklala Ave"};
        for(int pass=0;pass<2;pass++)
            for(int i=0;i<segments.Count;i++)
            {
                var s=segments[i];
                if(s.name=="Unnamed road" || s.width<8) continue;
                bool priority=System.Array.IndexOf(priorityRoads,s.name)>=0;
                if(pass==0 && !priority) continue;
                if(pass==1 && priority) continue;
                if(signCount>=(priority?300:620)) continue;
                Vector3 dir=(s.b-s.a).normalized, side=new Vector3(dir.z,0,-dir.x);
                float len=Vector3.Distance(s.a,s.b);
                if(len<=18) continue;
                Vector3 middle=(s.a+s.b)*.5f;
                if(!priority && middle.sqrMagnitude>5200f*5200f) continue;
                Vector3 p=middle+side*(s.width*.5f+2.3f);
                if(Clear(p,2,i) && signCells.Add(Cell(p,priority?130:160)))
                {
                    StreetSign(root,p,dir,s.name);
                    signCount++;
                }
            }
        string[] shopNames={"Chai Dhaba","Mobile Zone","Kiryana Store","Burger Point",
            "Garments House","City Pharmacy","Fresh Bakery","Auto Workshop",
            "Tea Stall","Electronics City","Pindi Chai Dhaba","Raja Mobile Plaza"};
        int shopSignCount=0, breakerCount=0, potholeCount=0;
        for(int i=0;i<segments.Count;i++)
        {
            var s=segments[i]; Vector3 dir=(s.b-s.a).normalized, side=new Vector3(dir.z,0,-dir.x);
            float len=Vector3.Distance(s.a,s.b);
            Vector3 middle=(s.a+s.b)*.5f;
            bool corridorRoad=System.Array.IndexOf(priorityRoads,s.name)>=0;
            if(s.width>=11 && len>20 && (middle.sqrMagnitude<1400f*1400f || corridorRoad)
               && rng.NextDouble()<.75)
            {
                Vector3 p=middle-side*(s.width*.5f+2.4f);
                if(Clear(p,1,i))
                {
                    if(rng.NextDouble()<.45)
                    {
                        Get(trunks,p).Box(p,new Vector3(.3f,3.5f,.3f));
                        Get(leaves,p).Canopy(p+Vector3.up*4.2f,1.6f);
                    }
                    else
                    {
                        Get(metal,p).Box(p,new Vector3(.15f,6.2f,.15f));
                        Get(metal,p).Box(p+Vector3.up*6.1f,new Vector3(.9f,.18f,.5f));
                        Get(lamps,p).Box(p+Vector3.up*6.075f,new Vector3(.72f,.025f,.38f));
                        LampPositions.Add(p+Vector3.up*5.95f);
                    }
                }
            }
            if(len>6)
                foreach(float sign in new[]{-1f,1f})
                {
                    Vector3 c=(s.a+s.b)*.5f+side*sign*(s.width*.5f+1);
                    if(!Clear(c,1,i)) continue;
                    Vector3 a=s.a+side*sign*(s.width*.5f+.2f)+Vector3.up*.25f;
                    Vector3 b=s.b+side*sign*(s.width*.5f+.2f)+Vector3.up*.25f;
                    Vector3 off=side*sign*1.6f;
                    if(sign>0) Get(walks,c).Quad(a,b,b+off,a+off,new Vector2(len/5,1));
                    else Get(walks,c).Quad(a+off,b+off,b,a,new Vector2(len/5,1));
                }
            // Speed breakers: minor roads par junction se pehle, realistic
            // low profile (0.12 m) yellow/black stripes + ramp colliders.
            // Main roads (Murree Road waghera, width>=15) par breaker nahi hota.
            if(s.width<=11 && len>48 && breakerCount<430 && rng.NextDouble()<.38)
            {
                Vector3 bp=s.a+dir*(len-22f);
                float bw=Mathf.Max(3f,s.width-1.2f);
                for(int stripe=0;stripe<7;stripe++)
                {
                    float off=-bw/2f+(stripe+.5f)*(bw/7f);
                    var batch=stripe%2==0?Get(breakerYellow,bp):Get(breakerBlack,bp);
                    batch.OrientedBox(bp+side*off+Vector3.up*.13f,dir,
                        new Vector3(bw/7f,.12f,1.1f));
                }
                foreach(float rampSign in new[]{-1f,1f})
                {
                    var ramp=new GameObject("SpeedBreakerRamp");
                    ramp.transform.SetParent(root,false);
                    ramp.transform.position=bp+dir*rampSign*.28f+Vector3.up*.16f;
                    ramp.transform.rotation=Quaternion.LookRotation(dir)*Quaternion.Euler(rampSign*13f,0,0);
                    ramp.AddComponent<BoxCollider>().size=new Vector3(bw,.05f,.62f);
                }
                breakerCount++;
            }
            // Potholes: visual dark patches (physics bump jaan boojh kar nahi,
            // wheel phansne ka risk hota hai).
            if(len>30 && potholeCount<750 && rng.NextDouble()<.3)
            {
                Vector3 hp=s.a+dir*(float)(rng.NextDouble()*len)
                    +side*(float)(rng.NextDouble()-.5)*s.width*.6f+Vector3.up*.16f;
                Get(potholes,hp).Quad(hp-dir*.8f-side*.6f,hp+dir*.8f-side*.6f,
                    hp+dir*.8f+side*.6f,hp-dir*.8f+side*.6f,Vector2.one);
                potholeCount++;
            }
            // Continuous building frontage dono taraf, road ki direction mein
            // aligned, footpath ke peeche. Saddar ke qareeb dense (har 16.5 m),
            // door sparse. Shopfront: shutter, coloured sign board, awning,
            // AC unit, rooftop water tank. Sab batched meshes, detail par
            // collider nahi (building body par hai).
            float anchorDist=Vector3.Distance(middle,anchor);
            // Frontage profiles per district, matched to the real area:
            // Saddar bazaar = continuous tall shopfronts; Chakri Road =
            // lower houses/small shops with gaps; Old Airport/Chaklala =
            // mid-rise commercial; Murree Road dense to Faizabad (Stage 1).
            bool murree=s.name=="Murree Road";
            bool bazaar=s.name=="Mall Road"||s.name=="Bank Road"
                ||s.name=="Haider Road (Lawrence Road)"
                ||s.name=="Kashmir Road (Dalhousie Road)"||s.name=="Kashmir Road"
                ||s.name=="Adamjee Road (Mackeson Road)"||s.name=="Adamjee Street"
                ||s.name=="City Saddar Road";
            bool chakri=s.name=="Chakri Road"||s.name=="Dhamial Road";
            bool airport=s.name=="Old Airport Rd"||s.name=="Old Airport Road"
                ||s.name=="New Chaklala Rd"||s.name=="Chaklala Ave";
            bool dense=anchorDist<1900f || murree || bazaar || airport;
            if(s.width<(dense||chakri?8:11)) continue;
            float step=bazaar?13.5f:chakri?21f:dense?16.5f:34f;
            for(float t=step*.5f;t<len-4;t+=step)
                foreach(float sign in new[]{-1f,1f})
                {
                    if(rng.NextDouble()<(bazaar?.03:chakri?.3:dense?.06:.25)) continue;
                    float depth=(chakri?8f:10f)+(float)rng.NextDouble()*3f;
                    float along=step-1.2f;
                    Vector3 p=s.a+dir*t+side*sign*(s.width*.5f+2f+depth*.5f);
                    if(!Clear(p,depth*.55f,i)) continue;
                    var cell=Cell(p,20); bool overlap=false;
                    for(int x=-1;x<=1;x++) for(int z=-1;z<=1;z++)
                        if(occupied.TryGetValue(cell+new Vector2Int(x,z),out var list))
                            foreach(var q in list) if(Vector3.Distance(p,q)<13) overlap=true;
                    if(overlap) continue;
                    if(!occupied.TryGetValue(cell,out var placed)) occupied[cell]=placed=new List<Vector3>();
                    placed.Add(p);
                    float h=bazaar?8f+(float)rng.NextDouble()*14f
                        :chakri?5f+(float)rng.NextDouble()*6.5f
                        :airport?8f+(float)rng.NextDouble()*13f
                        :(anchorDist<800f?9f:murree?11f:dense?7f:6f)
                        +(float)rng.NextDouble()*(anchorDist<800f?15f:murree?17f:dense?12f:10f)
                        +(s.width>=15?4f:0f);
                    double tone=rng.NextDouble();
                    var wallBatch=tone<.45?Get(walls,p):tone<.75?Get(wallsCream,p):Get(wallsBrick,p);
                    wallBatch.OrientedBox(p,dir,new Vector3(depth,h,along));
                    Get(roofs,p).OrientedBox(p+Vector3.up*h,dir,
                        new Vector3(depth+.3f,.45f,along+.3f));
                    if(s.width>=11 || bazaar || chakri)
                    {
                        Vector3 front=p-side*sign*(depth*.5f+.06f);
                        bool flip=sign>0;
                        Get(shutters,front).FrontQuad(front,dir,along*.8f,3.2f,flip);
                        var signBatch=rng.Next(3)==0?Get(signRed,front)
                            :rng.Next(2)==0?Get(signBlue,front):Get(signGreen,front);
                        signBatch.FrontQuad(front+Vector3.up*3.4f,dir,along*.85f,1.1f,flip);
                        if(dense||chakri)
                        {
                            // Thin, collider-free facade details face the street.
                            Vector3 outward=-side*sign;
                            int columns=Mathf.Max(1,Mathf.FloorToInt(along/3));
                            for(float floor=5.2f;floor+1.5f<h-.6f;floor+=3)
                                for(int col=0;col<columns;col++)
                                {
                                    Vector3 centre=front+dir*((col+.5f)/columns-.5f)*along+Vector3.up*floor;
                                    Get(windowFrames,centre).FrontQuad(centre,dir,1.65f,1.55f,flip);
                                    Get(windowGlass,centre).FrontQuad(centre+outward*.025f+Vector3.up*.12f,
                                        dir,1.40f,1.30f,flip);
                                }
                        }
                        Get(metal,front).OrientedBox(
                            front-side*sign*.7f+Vector3.up*3.25f,dir,
                            new Vector3(1.4f,.08f,along*.8f)); // awning
                        if(rng.NextDouble()<.4 && h>6f)
                            Get(metal,front).OrientedBox(
                                front-side*sign*.3f+Vector3.up*(4.5f+(float)rng.NextDouble()*(h-5.5f)),
                                dir,new Vector3(.5f,.6f,.8f)); // AC unit
                        if((dense||chakri) && shopSignCount<200 && rng.NextDouble()<(bazaar?.24:.16))
                        {
                            var signGo=new GameObject("ShopSign");
                            signGo.transform.SetParent(root,false);
                            signGo.transform.position=front-side*sign*.16f+Vector3.up*3.95f;
                            signGo.transform.rotation=Quaternion.LookRotation(side*sign);
                            var tm=signGo.AddComponent<TextMesh>();
                            tm.text=shopNames[rng.Next(shopNames.Length)];
                            tm.fontSize=56; tm.characterSize=.075f;
                            tm.anchor=TextAnchor.MiddleCenter;
                            tm.alignment=TextAlignment.Center;
                            tm.color=Color.white;
                            var shopFont=MatHelper.BuiltinFont();
                            if(shopFont){tm.font=shopFont;WorldSign.Attach(signGo,shopFont);}
                            shopSignCount++;
                        }
                    }
                    if(rng.NextDouble()<.35)
                        Get(metal,p).OrientedBox(
                            p+Vector3.up*(h+.45f)+dir*(float)(rng.NextDouble()-.5)*along*.5f,
                            dir,new Vector3(1.6f,1.1f,1.6f)); // rooftop water tank
                }
        }
        var asphalt=MatHelper.Textured(Resources.Load<Texture2D>("Textures/asphalt_worn"),Color.white,1,1);
        var facade=MatHelper.Textured(Resources.Load<Texture2D>("Textures/building_facade"),Color.white,1,1);
        foreach(var b in roads.Values) b.Finish(root,asphalt,"OSM road cell",true);
        foreach(var b in paint.Values) b.Finish(root,MatHelper.Mat(new Color(.9f,.83f,.5f)),"Road markings",false);
        foreach(var b in walls.Values) b.Finish(root,facade,"Building cell",true);
        foreach(var b in mapped.Values) b.Finish(root,facade,"Mapped building cell",true);
        var facadeCommercial=MatHelper.Textured(Resources.Load<Texture2D>("Textures/building_facade"),new Color(.9f,.94f,1f),1,1);
        var facadeHouse=MatHelper.Textured(Resources.Load<Texture2D>("Textures/building_facade"),new Color(1f,.9f,.76f),1,1);
        var facadeCivic=MatHelper.Textured(Resources.Load<Texture2D>("Textures/building_facade"),new Color(.94f,.9f,.84f),1,1);
        foreach(var b in mappedCommercial.Values) b.Finish(root,facadeCommercial,"Mapped building cell",true);
        foreach(var b in mappedHouse.Values) b.Finish(root,facadeHouse,"Mapped building cell",true);
        foreach(var b in mappedCivic.Values) b.Finish(root,facadeCivic,"Mapped building cell",true);
        var pavement=MatHelper.Textured(Resources.Load<Texture2D>("Textures/concrete_pavement"),Color.white,1,1);
        foreach(var b in walks.Values) b.Finish(root,pavement,"Pavement",false);
        foreach(var b in trunks.Values) b.Finish(root,MatHelper.Mat(new Color(.34f,.23f,.15f)),"Tree trunks",false);
        foreach(var b in leaves.Values) b.Finish(root,MatHelper.Mat(new Color(.20f,.43f,.23f)),"Tree canopies",false);
        foreach(var b in metal.Values) b.Finish(root,MatHelper.Mat(new Color(.28f,.32f,.34f)),"Street lights",false);
        foreach(var b in lamps.Values) b.Finish(root,MatHelper.Emissive(new Color(1,.76f,.40f)),"Lamp lenses",false);
        foreach(var b in windowFrames.Values) b.Finish(root,MatHelper.Mat(new Color(.23f,.22f,.20f),.4f,.45f),"Window frames",false);
        foreach(var b in windowGlass.Values) b.Finish(root,MatHelper.Mat(new Color(.13f,.22f,.27f),.8f,.88f),"Window glass",false);
        foreach(var b in roofs.Values) b.Finish(root,MatHelper.Mat(new Color(.55f,.51f,.44f)),"Roof cell",false);
        var facadeCream=MatHelper.Textured(Resources.Load<Texture2D>("Textures/building_facade"),new Color(1f,.92f,.78f),1,1);
        var facadeBrick=MatHelper.Textured(Resources.Load<Texture2D>("Textures/building_facade"),new Color(.92f,.72f,.62f),1,1);
        foreach(var b in wallsCream.Values) b.Finish(root,facadeCream,"Building cell",true);
        foreach(var b in wallsBrick.Values) b.Finish(root,facadeBrick,"Building cell",true);
        var shutterMat=MatHelper.Textured(Resources.Load<Texture2D>("Textures/shop_shutter"),Color.white,1,1);
        foreach(var b in shutters.Values) b.Finish(root,shutterMat,"Shop shutters",false);
        foreach(var b in signRed.Values) b.Finish(root,ShopSignMaterial(new Color(.82f,.2f,.14f)),"Shop signs",false);
        foreach(var b in signBlue.Values) b.Finish(root,ShopSignMaterial(new Color(.1f,.42f,.78f)),"Shop signs",false);
        foreach(var b in signGreen.Values) b.Finish(root,ShopSignMaterial(new Color(.08f,.55f,.28f)),"Shop signs",false);
        foreach(var b in breakerYellow.Values) b.Finish(root,MatHelper.Mat(new Color(.92f,.75f,.12f),0f,.35f),"Speed breakers",false);
        foreach(var b in breakerBlack.Values) b.Finish(root,MatHelper.Mat(new Color(.1f,.1f,.1f),0f,.35f),"Speed breakers",false);
        foreach(var b in potholes.Values) b.Finish(root,MatHelper.Mat(new Color(.07f,.07f,.08f),0f,.1f),"Potholes",false);
    }
}





