using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// OSM road geometry, batched by 200 m cells. Buildings are procedural scenery.
public static class OsmCityBuilder
{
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
        var go=new GameObject("Street name"); go.transform.SetParent(root,false);
        go.transform.position=p+Vector3.up*2.5f-dir*.09f;
        go.transform.rotation=Quaternion.LookRotation(dir);
        var text=go.AddComponent<TextMesh>(); text.text=name; text.fontSize=48; text.characterSize=.065f;
        text.anchor=TextAnchor.MiddleCenter; text.alignment=TextAlignment.Center; text.color=Color.white;
        var font=MatHelper.BuiltinFont();
        if(font){text.font=font;WorldSign.Attach(go,font);}
    }
    public static void Build(Transform root,RoadNetwork network)
    {
        var segments=new List<Segment>();
        var grid=new Dictionary<Vector2Int,List<int>>();
        var roads=new Dictionary<Vector2Int,Batch>();
        var paint=new Dictionary<Vector2Int,Batch>();
        var walls=new Dictionary<Vector2Int,Batch>();
        var roofs=new Dictionary<Vector2Int,Batch>();
        var walks=new Dictionary<Vector2Int,Batch>();
        var mapped=new Dictionary<Vector2Int,Batch>();
        var trunks=new Dictionary<Vector2Int,Batch>();
        var leaves=new Dictionary<Vector2Int,Batch>();
        var metal=new Dictionary<Vector2Int,Batch>();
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
                Get(mapped,centre).Footprint(points,building.height);
                var cell=Cell(centre,20);
                if(!occupied.TryGetValue(cell,out var list)) occupied[cell]=list=new List<Vector3>();
                list.Add(centre);
            }
        for(int i=0;i<segments.Count;i++)
        {
            var s=segments[i]; Vector3 dir=(s.b-s.a).normalized, side=new Vector3(dir.z,0,-dir.x);
            float len=Vector3.Distance(s.a,s.b);
            Vector3 middle=(s.a+s.b)*.5f;
            if(s.width>=11 && len>25 && middle.sqrMagnitude<1800f*1800f && signCount<100)
            {
                Vector3 p=middle+side*(s.width*.5f+2.3f);
                var cell=Cell(p,100);
                if(Clear(p,2,i) && signCells.Add(cell))
                {
                    string roadName=s.name;
                    if(roadName!="Unnamed road")
                    {
                        StreetSign(root,p,dir,roadName);
                        signCount++;
                    }
                }
            }
            if(s.width>=11 && len>28 && middle.sqrMagnitude<1400f*1400f)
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
            // Procedural frontage fills gaps outside mapped building footprints.
            if(s.width<11) continue;
            for(float t=16;t<len-8;t+=34)
                foreach(float sign in new[]{-1f,1f})
                {
                    if(rng.NextDouble()<.25) continue;
                    Vector3 p=s.a+dir*t+side*sign*(s.width*.5f+11);
                    if(!Clear(p,11,i)) continue;
                    var cell=Cell(p,20); bool overlap=false;
                    for(int x=-1;x<=1;x++) for(int z=-1;z<=1;z++)
                        if(occupied.TryGetValue(cell+new Vector2Int(x,z),out var list))
                            foreach(var q in list) if(Vector3.Distance(p,q)<18) overlap=true;
                    if(overlap) continue;
                    if(!occupied.TryGetValue(cell,out var placed)) occupied[cell]=placed=new List<Vector3>();
                    placed.Add(p);
                    float h=6+(float)rng.NextDouble()*15;
                    Vector3 size=new Vector3(12+(float)rng.NextDouble()*3,h,12+(float)rng.NextDouble()*3);
                    Get(walls,p).Box(p,size);
                    Get(roofs,p).Box(p+Vector3.up*h,new Vector3(size.x+.25f,.45f,size.z+.25f));
                }
        }
        var asphalt=MatHelper.Textured(Resources.Load<Texture2D>("Textures/asphalt_worn"),Color.white,1,1);
        var facade=MatHelper.Textured(Resources.Load<Texture2D>("Textures/building_facade"),Color.white,1,1);
        foreach(var b in roads.Values) b.Finish(root,asphalt,"OSM road cell",true);
        foreach(var b in paint.Values) b.Finish(root,MatHelper.Mat(new Color(.9f,.83f,.5f)),"Road markings",false);
        foreach(var b in walls.Values) b.Finish(root,facade,"Building cell",true);
        foreach(var b in mapped.Values) b.Finish(root,facade,"Mapped building cell",true);
        var pavement=MatHelper.Textured(Resources.Load<Texture2D>("Textures/concrete_pavement"),Color.white,1,1);
        foreach(var b in walks.Values) b.Finish(root,pavement,"Pavement",false);
        foreach(var b in trunks.Values) b.Finish(root,MatHelper.Mat(new Color(.34f,.23f,.15f)),"Tree trunks",false);
        foreach(var b in leaves.Values) b.Finish(root,MatHelper.Mat(new Color(.20f,.43f,.23f)),"Tree canopies",false);
        foreach(var b in metal.Values) b.Finish(root,MatHelper.Mat(new Color(.28f,.32f,.34f)),"Street lights",false);
        foreach(var b in roofs.Values) b.Finish(root,MatHelper.Mat(new Color(.55f,.51f,.44f)),"Roof cell",false);
    }
}





