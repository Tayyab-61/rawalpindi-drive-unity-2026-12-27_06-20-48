using UnityEditor;
using UnityEngine;

public static class ImportedGolfValidation
{
    [MenuItem("RawalpindiDrive/Validate Golf Visual")]
    public static void Validate()
    {
        Check();
    }
    public static void Batch()
    {
        int errors=Check();
        if(Application.isBatchMode) EditorApplication.Exit(errors==0?0:1);
    }
    static int Check()
    {
        int errors=0;
        const string path="Assets/Resources/VehicleVisuals/VW Golf MK7 GTI.prefab";
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(!prefab || !ImportedGolfVisual.TryLoad(out _))
        {
            Debug.LogError("Golf visual or wheel hierarchy is missing."); return 1;
        }
        int meshes=0;
        foreach(var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!filter.sharedMesh) { Debug.LogError("Missing mesh on "+filter.name); errors++; continue; }
            meshes++;
            var renderer=filter.GetComponent<MeshRenderer>();
            if(!renderer) continue;
            foreach(var material in renderer.sharedMaterials)
                if(!material || !material.shader || !material.shader.isSupported)
                { Debug.LogError("Missing or unsupported material on "+filter.name); errors++; }
        }
        Debug.Log("Golf visual validation found "+meshes+" meshes and "+errors+" errors.");
        return errors;
    }
}
