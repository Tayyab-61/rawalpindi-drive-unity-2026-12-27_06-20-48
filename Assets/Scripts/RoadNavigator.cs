using System.Collections.Generic;
using UnityEngine;

// Routes through shared OSM nodes and respects explicit one-way tags.
public class RoadNavigator
{
    struct Edge { public int a,b,oneway; public string name; }
    struct Link { public int to; public float length; }
    readonly List<Vector3> nodes=new List<Vector3>();
    readonly List<List<Link>> links=new List<List<Link>>();
    readonly List<Edge> edges=new List<Edge>();
    public RoadNavigator(RoadNetwork net)
    {
        var ids=new Dictionary<long,int>();
        int Node(long id,Vector3 p)
        {
            if(ids.TryGetValue(id,out int n)) return n;
            n=nodes.Count; ids[id]=n; nodes.Add(p); links.Add(new List<Link>()); return n;
        }
        foreach(var road in net.roads)
        {
            if(road.points==null || road.nodes==null || road.nodes.Length!=road.points.Length) continue;
            int prev=-1;
            for(int i=0;i<road.points.Length;i++)
            {
                var p=road.points[i];
                int n=Node(road.nodes[i],GeoConvert.ToWorld(p.lat,p.lng,net));
                if(prev>=0 && prev!=n)
                {
                    float len=Vector3.Distance(nodes[prev],nodes[n]);
                    if(len>.01f)
                    {
                        edges.Add(new Edge{a=prev,b=n,oneway=road.oneway,name=road.name});
                        if(road.oneway>=0) links[prev].Add(new Link{to=n,length=len});
                        if(road.oneway<=0) links[n].Add(new Link{to=prev,length=len});
                    }
                }
                prev=n;
            }
        }
    }
    int Snap(Vector3 p,out Vector3 point,out float t)
    {
        int best=-1; float bd=float.MaxValue; point=p; t=0;
        for(int i=0;i<edges.Count;i++)
        {
            var e=edges[i]; Vector3 a=nodes[e.a],d=nodes[e.b]-a;
            float u=Mathf.Clamp01(Vector3.Dot(p-a,d)/d.sqrMagnitude);
            Vector3 q=a+d*u; float ds=(p-q).sqrMagnitude;
            if(ds<bd){bd=ds;best=i;point=q;t=u;}
        }
        return best;
    }
    public string RoadName(Vector3 p)
    {
        int i=Snap(p,out _,out _); return i>=0?edges[i].name:"Unnamed road";
    }
    public bool Route(Vector3 from,Vector3 to,List<Vector3> result)
    {
        result.Clear();
        int si=Snap(from,out Vector3 start,out float st), ti=Snap(to,out Vector3 end,out float tt);
        if(si<0 || ti<0) return false;
        Edge s=edges[si], t=edges[ti];
        if(si==ti && (s.oneway==0 || (s.oneway>0 && tt>=st) || (s.oneway<0 && tt<=st)))
        { result.Add(start); result.Add(end); return true; }
        int count=nodes.Count;
        var dist=new float[count]; var prev=new int[count]; var closed=new bool[count];
        for(int i=0;i<count;i++){dist[i]=float.PositiveInfinity;prev[i]=-1;}
        var open=new SortedSet<(float score,int id)>();
        void Seed(int n,float d)
        {
            if(d>=dist[n]) return;
            dist[n]=d; open.Add((d+Vector3.Distance(nodes[n],end),n));
        }
        if(s.oneway<=0) Seed(s.a,Vector3.Distance(start,nodes[s.a]));
        if(s.oneway>=0) Seed(s.b,Vector3.Distance(start,nodes[s.b]));
        float best=float.PositiveInfinity; int last=-1;
        while(open.Count>0)
        {
            var item=open.Min; open.Remove(item);
            int n=item.id;
            if(closed[n]) continue;
            if(item.score>=best) break;
            closed[n]=true;
            if((n==t.a && t.oneway>=0) || (n==t.b && t.oneway<=0))
            {
                float total=dist[n]+Vector3.Distance(nodes[n],end);
                if(total<best){best=total;last=n;}
            }
            foreach(var l in links[n])
            {
                if(closed[l.to]) continue;
                float d=dist[n]+l.length;
                if(d>=dist[l.to]) continue;
                dist[l.to]=d; prev[l.to]=n;
                open.Add((d+Vector3.Distance(nodes[l.to],end),l.to));
            }
        }
        if(last<0) return false;
        var reverse=new List<Vector3>();
        for(int n=last;n>=0;n=prev[n]) reverse.Add(nodes[n]);
        result.Add(start);
        for(int i=reverse.Count-1;i>=0;i--) if((result[result.Count-1]-reverse[i]).sqrMagnitude>.01f) result.Add(reverse[i]);
        if((result[result.Count-1]-end).sqrMagnitude>.01f) result.Add(end);
        return true;
    }
}
