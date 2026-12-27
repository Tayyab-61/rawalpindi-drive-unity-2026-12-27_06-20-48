using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Combine static scenery in small spatial cells to retain frustum culling.
public static class CityBatcher
{
    public static void Combine(Transform root)
    {
        var groups = new Dictionary<(Material,int,int,ShadowCastingMode,bool),List<MeshRenderer>>();
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
        {
            var f = r.GetComponent<MeshFilter>();
            if (!r.enabled || !f || !f.sharedMesh || !f.sharedMesh.isReadable ||
                !r.sharedMaterial || r.GetComponent<TextMesh>() || r.GetComponent<WorldSign>()) continue;
            if (r.GetComponent<MeshCollider>()) continue;
            Vector3 p = r.transform.position;
            var key = (r.sharedMaterial,Mathf.FloorToInt(p.x/180f),Mathf.FloorToInt(p.z/180f),
                r.shadowCastingMode,r.receiveShadows);
            if (!groups.TryGetValue(key,out var list)) groups[key] = list = new List<MeshRenderer>();
            list.Add(r);
        }
        foreach (var entry in groups)
        {
            var renderers = entry.Value;
            if (renderers.Count < 3) continue;
            var parts = new CombineInstance[renderers.Count];
            for (int i=0;i<renderers.Count;i++)
            {
                var r = renderers[i];
                parts[i].mesh = r.GetComponent<MeshFilter>().sharedMesh;
                parts[i].transform = root.worldToLocalMatrix*r.transform.localToWorldMatrix;
            }
            var mesh = new Mesh { name = "City cell", indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(parts,true,true);
            mesh.RecalculateBounds();
            var go = new GameObject("City batch"); go.transform.SetParent(root,false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var batch = go.AddComponent<MeshRenderer>();
            batch.sharedMaterial = entry.Key.Item1;
            batch.shadowCastingMode = entry.Key.Item4;
            batch.receiveShadows = entry.Key.Item5;
            foreach (var r in renderers) r.enabled = false;
        }
    }
}
