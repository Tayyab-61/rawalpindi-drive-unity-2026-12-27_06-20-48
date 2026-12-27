using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Render pooled traffic by mesh/material while retaining its original physics objects.
public class TrafficInstanceRenderer : MonoBehaviour
{
    struct Part
    {
        public Transform transform;
        public Mesh mesh;
        public Material material;
        public bool silhouette;
    }
    class Vehicle
    {
        public Transform root;
        public readonly List<Part> parts=new List<Part>();
    }
    readonly List<Vehicle> vehicles=new List<Vehicle>();
    readonly Dictionary<(Mesh,Material),List<Matrix4x4>> batches=new Dictionary<(Mesh,Material),List<Matrix4x4>>();
    readonly Matrix4x4[] matrices=new Matrix4x4[1023];
    readonly Plane[] planes=new Plane[6];
    Camera cam;
    CinematicRenderer settings;
    public void Init(TrafficAI traffic,Camera camera,CinematicRenderer quality)
    {
        cam=camera;settings=quality;
        if(!SystemInfo.supportsInstancing) return;
        var roots=new List<GameObject>(); traffic.CollectVisualRoots(roots);
        foreach(var root in roots)
        {
            var vehicle=new Vehicle { root=root.transform };
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                var filter=renderer.GetComponent<MeshFilter>();
                var material=renderer.sharedMaterial;
                if(!filter || !filter.sharedMesh || filter.sharedMesh.subMeshCount!=1 ||
                   !material || material.shader.name!="Standard" || !renderer.enabled) continue;
                material.enableInstancing=true;
                string name=renderer.gameObject.name;
                vehicle.parts.Add(new Part { transform=renderer.transform,mesh=filter.sharedMesh,
                    material=material,silhouette=name=="Body" || name=="Cabin" ||
                    name=="Front" || name=="Tank" || name=="Seat" || name=="Rider" });
                renderer.enabled=false;
            }
            vehicles.Add(vehicle);
        }
    }
    void LateUpdate()
    {
        if(!cam || !settings) return;
        foreach(var list in batches.Values) list.Clear();
        GeometryUtility.CalculateFrustumPlanes(cam,planes);
        float max=settings.Quality==CinematicRenderer.Preset.Low?110:
            settings.Quality==CinematicRenderer.Preset.Medium?170:240;
        Vector3 eye=cam.transform.position;
        foreach(var vehicle in vehicles)
        {
            if(!vehicle.root) continue;
            Vector3 p=vehicle.root.position;
            float dist=(p-eye).sqrMagnitude;
            if(dist>max*max || !GeometryUtility.TestPlanesAABB(planes,new Bounds(p,Vector3.one*12))) continue;
            foreach(var part in vehicle.parts)
            {
                if(!part.transform || !part.mesh || !part.material || (dist>80*80 && !part.silhouette)) continue;
                var key=(part.mesh,part.material);
                if(!batches.TryGetValue(key,out var list)) batches[key]=list=new List<Matrix4x4>();
                list.Add(part.transform.localToWorldMatrix);
            }
        }
        foreach(var entry in batches)
        {
            var list=entry.Value;
            for(int start=0;start<list.Count;start+=matrices.Length)
            {
                int count=Mathf.Min(matrices.Length,list.Count-start);
                list.CopyTo(start,matrices,0,count);
                Graphics.DrawMeshInstanced(entry.Key.Item1,0,entry.Key.Item2,matrices,count,
                    null,settings.Quality==CinematicRenderer.Preset.Low?ShadowCastingMode.Off:ShadowCastingMode.On,true,0,null);
            }
        }
    }
}
