using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Spatially culled GPU-instanced roadside planting with two canopy LODs.
public class RoadsideInstances : MonoBehaviour
{
    struct Tree { public Matrix4x4 trunk,crown; }
    readonly Dictionary<Vector2Int,List<Tree>> cells=new Dictionary<Vector2Int,List<Tree>>();
    readonly Dictionary<Vector2Int,List<int>> roadCells=new Dictionary<Vector2Int,List<int>>();
    readonly Plane[] planes=new Plane[6];
    Mesh trunkMesh,nearMesh,farMesh;
    Material bark,leaf;
    Camera cam;
    CinematicRenderer settings;
    const float CellSize=80;
    static Vector2Int Cell(Vector3 p)=>new Vector2Int(Mathf.FloorToInt(p.x/CellSize),Mathf.FloorToInt(p.z/CellSize));
    static Mesh Canopy(int rings,int sides)
    {
        var v=new List<Vector3>(); var uv=new List<Vector2>(); var tri=new List<int>();
        for(int y=0;y<=rings;y++) for(int x=0;x<=sides;x++)
        {
            float t=y/(float)rings, a=x/(float)sides*Mathf.PI*2;
            float r=Mathf.Max(.025f,Mathf.Sin(t*Mathf.PI));
            v.Add(new Vector3(Mathf.Cos(a)*r,2*t-1,Mathf.Sin(a)*r)); uv.Add(new Vector2(x/(float)sides,t));
            if(y==0||x==0) continue;
            int n=y*(sides+1)+x;
            tri.Add(n-sides-2);tri.Add(n);tri.Add(n-sides-1);
            tri.Add(n-sides-2);tri.Add(n-1);tri.Add(n);
        }
        var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tri,0);m.RecalculateNormals();m.RecalculateBounds();return m;
    }
    public void Init(CityGenerator city,Camera camera,CinematicRenderer quality)
    {
        cam=camera;settings=quality;
        if(!SystemInfo.supportsInstancing) return;
        for(int i=0;i<city.RoadSegments.Count;i++)
        {
            var seg=city.RoadSegments[i];
            float pad=city.RoadSegmentWidths[i]*.5f+4;
            var lo=Cell(Vector3.Min(seg[0],seg[1])-Vector3.one*pad);
            var hi=Cell(Vector3.Max(seg[0],seg[1])+Vector3.one*pad);
            for(int x=lo.x;x<=hi.x;x++) for(int z=lo.y;z<=hi.y;z++)
            {
                var key=new Vector2Int(x,z);
                if(!roadCells.TryGetValue(key,out var list)) roadCells[key]=list=new List<int>();
                list.Add(i);
            }
        }
        var primitive=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunkMesh=primitive.GetComponent<MeshFilter>().sharedMesh; Destroy(primitive);
        nearMesh=Canopy(5,10); farMesh=Canopy(3,6);
        bark=new Material(MatHelper.Mat(new Color(.32f,.21f,.12f)));
        leaf=new Material(MatHelper.Mat(new Color(.21f,.43f,.19f)));
        bark.enableInstancing=true;leaf.enableInstancing=true;
        var rng=new System.Random(782);
        int count=0;
        for(int i=0;i<city.RoadSegments.Count && count<6000;i++)
        {
            var seg=city.RoadSegments[i]; Vector3 d=seg[1]-seg[0];
            float len=d.magnitude; if(len<12) continue;
            d/=len;Vector3 side=new Vector3(d.z,0,-d.x);
            float width=i<city.RoadSegmentWidths.Count?city.RoadSegmentWidths[i]:11;
            for(float t=8;t<len-4 && count<6000;t+=24+(float)rng.NextDouble()*18)
            {
                float sign=rng.Next(2)==0?-1:1;
                Vector3 p=seg[0]+d*t+side*sign*(width*.5f+3.5f+(float)rng.NextDouble()*1.2f);
                bool onRoad=false;
                if(roadCells.TryGetValue(Cell(p),out var nearby))
                    foreach(int index in nearby)
                    {
                        var road=city.RoadSegments[index];
                        Vector3 delta=road[1]-road[0];
                        float tRoad=Mathf.Clamp01(Vector3.Dot(p-road[0],delta)/delta.sqrMagnitude);
                        if((p-(road[0]+delta*tRoad)).sqrMagnitude <
                            Mathf.Pow(city.RoadSegmentWidths[index]*.5f+2,2)) { onRoad=true; break; }
                    }
                if(onRoad) continue;
                // Reject footprints on neighboring roads or building meshes.
                bool blocked=false;
                foreach(var hit in Physics.OverlapSphere(p+Vector3.up*1.5f,1.2f))
                    if(hit.name=="Building cell" || hit.name=="Mapped building cell") {blocked=true;break;}
                if(blocked) continue;
                float scale=.75f+(float)rng.NextDouble()*.6f;
                Quaternion rot=Quaternion.Euler(0,(float)rng.NextDouble()*360,0);
                var tree=new Tree {
                    trunk=Matrix4x4.TRS(p+Vector3.up*1.5f*scale,rot,new Vector3(.28f,1.5f,.28f)*scale),
                    crown=Matrix4x4.TRS(p+Vector3.up*4.1f*scale,rot,new Vector3(1.7f,2.0f,1.7f)*scale)
                };
                var key=Cell(p);if(!cells.TryGetValue(key,out var list)) cells[key]=list=new List<Tree>();
                list.Add(tree);count++;
            }
        }
    }
    readonly Matrix4x4[] trunks=new Matrix4x4[1023], crowns=new Matrix4x4[1023];
    void LateUpdate()
    {
        if(!cam || !settings || !leaf) return;
        GeometryUtility.CalculateFrustumPlanes(cam,planes);
        float max=settings.Quality==CinematicRenderer.Preset.Low?85:settings.Quality==CinematicRenderer.Preset.Medium?150:280;
        foreach(var pair in cells)
        {
            Vector3 centre=new Vector3((pair.Key.x+.5f)*CellSize,4,(pair.Key.y+.5f)*CellSize);
            float dist=Vector3.Distance(cam.transform.position,centre);
            if(dist>max+60 || !GeometryUtility.TestPlanesAABB(planes,new Bounds(centre,new Vector3(90,18,90)))) continue;
            int n=0;
            foreach(var tree in pair.Value)
            {
                trunks[n]=tree.trunk;crowns[n]=tree.crown;n++;
                if(n==1023){Draw(n,dist);n=0;}
            }
            if(n>0) Draw(n,dist);
        }
    }
    void Draw(int n,float distance)
    {
        Graphics.DrawMeshInstanced(trunkMesh,0,bark,trunks,n,null,ShadowCastingMode.On,true,0,null);
        Graphics.DrawMeshInstanced(distance<85?nearMesh:farMesh,0,leaf,crowns,n,null,ShadowCastingMode.On,true,0,null);
    }
    void OnDestroy()
    {
        if(nearMesh) Destroy(nearMesh);if(farMesh) Destroy(farMesh);
        if(bark) Destroy(bark);if(leaf) Destroy(leaf);
    }
}
