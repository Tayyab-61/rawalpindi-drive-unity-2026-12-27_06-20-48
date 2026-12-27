using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Copy only mesh visuals from the imported prefab. Its colliders are never instantiated.
public static class ImportedGolfVisual
{
    const float SourceWheelRadius=.32709372f;
    static readonly string[] WheelNames={"WheelFL","WheelFR","WheelRL","WheelRR"};
    static readonly Dictionary<Material,Material> Materials=new Dictionary<Material,Material>();
    static GameObject source;
    static bool warned;

    public static bool TryLoad(out GameObject prefab)
    {
        if(!source) source=Resources.Load<GameObject>("VehicleVisuals/VW Golf MK7 GTI");
        prefab=source;
        bool valid=prefab && prefab.transform.Find("Chassis");
        if(valid)
        {
            valid=false;
            foreach(var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
                if(filter.sharedMesh) { valid=true; break; }
            foreach(string name in WheelNames)
                if(!prefab.transform.Find("WheelTransforms/"+name)) valid=false;
        }
        if(!valid && !warned)
        {
            Debug.LogWarning("Golf visual could not be loaded. Reimport VehicleVisuals and its ImportedCars dependencies.");
            warned=true;
        }
        return valid;
    }
    static float Scale(VehicleProfile profile) => profile.wheelRadius/SourceWheelRadius;
    public static Vector3 WheelPosition(GameObject prefab,VehicleProfile profile,int index)
    {
        Transform wheel=prefab.transform.Find("WheelTransforms/"+WheelNames[index]);
        return prefab.transform.InverseTransformPoint(wheel.position)*Scale(profile);
    }
    public static void BuildBody(GameObject prefab,VehicleProfile profile,Transform parent)
    {
        var model=new GameObject("Golf model");
        model.transform.SetParent(parent,false);
        model.transform.localScale=Vector3.one*Scale(profile);
        foreach(Transform child in prefab.transform)
            if(child.name!="WheelTransforms") CopyNode(child,model.transform,false);
    }
    public static Transform BuildWheel(GameObject prefab,VehicleProfile profile,Transform parent,int index)
    {
        var anchor=new GameObject("WheelVisual"+index).transform;
        anchor.SetParent(parent,false);
        anchor.localPosition=WheelPosition(prefab,profile,index);
        // The existing wheel controller rotates its visual anchor by 90 degrees for cylinder tires.
        var correction=new GameObject("Wheel orientation").transform;
        correction.SetParent(anchor,false);
        correction.localRotation=Quaternion.Euler(0,0,-90);
        correction.localScale=Vector3.one*Scale(profile);
        var wheel=prefab.transform.Find("WheelTransforms/"+WheelNames[index]);
        CopyNode(wheel,correction,true);
        return anchor;
    }
    static void CopyNode(Transform original,Transform parent,bool atOrigin)
    {
        var go=new GameObject(original.name);
        go.transform.SetParent(parent,false);
        if(!atOrigin)
        {
            go.transform.localPosition=original.localPosition;
            go.transform.localRotation=original.localRotation;
            go.transform.localScale=original.localScale;
        }
        var filter=original.GetComponent<MeshFilter>();
        var renderer=original.GetComponent<MeshRenderer>();
        if(filter && filter.sharedMesh && renderer)
        {
            go.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
            var copy=go.AddComponent<MeshRenderer>();
            var sourceMaterials=renderer.sharedMaterials;
            for(int i=0;i<sourceMaterials.Length;i++) sourceMaterials[i]=ConvertMaterial(sourceMaterials[i]);
            copy.sharedMaterials=sourceMaterials;
            copy.enabled=renderer.enabled;
            copy.shadowCastingMode=ShadowCastingMode.On;
            if(sourceMaterials.Length>0 && sourceMaterials[0] &&
               sourceMaterials[0].name.IndexOf("tail_brake_light",System.StringComparison.OrdinalIgnoreCase)>=0)
                go.name="TailLight";
        }
        foreach(Transform child in original) CopyNode(child,go.transform,false);
        go.SetActive(original.gameObject.activeSelf);
    }
    static Material ConvertMaterial(Material original)
    {
        if(!original) return MatHelper.Mat(Color.gray);
        if(Materials.TryGetValue(original,out var cached)) return cached;
        var standard=Resources.Load<Material>("BuiltinShaders/Standard");
        if(!standard) return original;
        var mat=new Material(standard);
        mat.name=original.name;
        if(original.HasProperty("_Color")) mat.SetColor("_Color",original.GetColor("_Color"));
        if(original.HasProperty("_Metallic")) mat.SetFloat("_Metallic",original.GetFloat("_Metallic"));
        if(original.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness",original.GetFloat("_Glossiness"));
        if(original.HasProperty("_MainTex"))
        {
            mat.SetTexture("_MainTex",original.GetTexture("_MainTex"));
            mat.SetTextureScale("_MainTex",original.GetTextureScale("_MainTex"));
            mat.SetTextureOffset("_MainTex",original.GetTextureOffset("_MainTex"));
        }
        if(original.HasProperty("_BumpMap") && original.GetTexture("_BumpMap"))
        {
            mat.SetTexture("_BumpMap",original.GetTexture("_BumpMap")); mat.EnableKeyword("_NORMALMAP");
        }
        string name=original.name.ToLowerInvariant();
        if(name.Contains("head_lowbeam") || name.Contains("head_daytime") || name.Contains("tail_brake_light"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor",name.Contains("tail_brake")?new Color(1,.025f,.01f):new Color(1,.9f,.72f)*1.6f);
        }
        Materials[original]=mat;
        return mat;
    }
}
