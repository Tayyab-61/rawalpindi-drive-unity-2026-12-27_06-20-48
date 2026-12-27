using UnityEditor;
using UnityEngine;

// Compile the project shaders in the current Editor graphics API.
public static class GraphicsValidation
{
    [MenuItem("RawalpindiDrive/Validate Graphics Shaders")]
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
        foreach(var name in new[]{"Cinematic","WetReflection","FogBeam"})
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Rendering/"+name+".shader");
            if(!shader) { Debug.LogError("Missing shader "+name); errors++; continue; }
            var mat=new Material(shader);
            for(int pass=0;pass<mat.passCount;pass++) ShaderUtil.CompilePass(mat,pass,true);
            foreach(var msg in ShaderUtil.GetShaderMessages(shader))
            {
                if(msg.severity.ToString()=="Error") { Debug.LogError(name+": "+msg.message); errors++; }
                else Debug.LogWarning(name+": "+msg.message);
            }
            if(!shader.isSupported) { Debug.LogError("Unsupported shader "+name); errors++; }
            Object.DestroyImmediate(mat);
        }
        Debug.Log("Graphics shader validation errors: "+errors);
        return errors;
    }
}
