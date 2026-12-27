using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Material references retain the Built-in shaders in Android players.
[InitializeOnLoad]
public class BuiltinShaderAssets : IPreprocessBuildWithReport
{
    static BuiltinShaderAssets() { EditorApplication.delayCall+=Ensure; }
    public int callbackOrder=>-100;
    public void OnPreprocessBuild(BuildReport report)=>Ensure();
    static void Ensure()
    {
        const string folder="Assets/Resources/BuiltinShaders";
        if(!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Resources","BuiltinShaders");
        foreach(var pair in new[]{("Standard","Standard"),("Sprites/Default","Sprite"),("Skybox/Procedural","Sky")})
        {
            var shader=Shader.Find(pair.Item1);
            if(!shader) throw new BuildFailedException("Missing Built-in shader "+pair.Item1);
            string path=folder+"/"+pair.Item2+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat) AssetDatabase.CreateAsset(new Material(shader),path);
            else if(mat.shader!=shader){mat.shader=shader;EditorUtility.SetDirty(mat);}
            if(pair.Item1=="Standard")
            {
                mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(mat && !mat.enableInstancing) { mat.enableInstancing=true; EditorUtility.SetDirty(mat); }
            }
        }
        const string rendering="Assets/Resources/Rendering";
        if(!AssetDatabase.IsValidFolder(rendering)) AssetDatabase.CreateFolder("Assets/Resources","Rendering");
        foreach(var name in new[]{"Cinematic","WetReflection"})
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(rendering+"/"+name+".shader");
            if(!shader) { Debug.LogWarning("Rendering shader not imported yet: "+name); continue; }
            string path=rendering+"/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat) AssetDatabase.CreateAsset(new Material(shader),path);
            else if(mat.shader!=shader) { mat.shader=shader; EditorUtility.SetDirty(mat); }
        }
        var standard=Shader.Find("Standard");
        if(standard)
        {
            foreach(var variant in new[]{"PbrVariant","EmissionVariant"})
            {
                string path=folder+"/"+variant+".mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat) { mat=new Material(standard); AssetDatabase.CreateAsset(mat,path); }
                mat.enableInstancing=true;
                if(variant=="PbrVariant")
                {
                    mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/PBR/asphalt_worn_normal.png"));
                    var packed=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/PBR/asphalt_worn_moc.png");
                    mat.SetTexture("_MetallicGlossMap",packed); mat.SetTexture("_OcclusionMap",packed);
                    mat.EnableKeyword("_NORMALMAP"); mat.EnableKeyword("_METALLICGLOSSMAP");
                }
                else { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor",Color.white); }
                EditorUtility.SetDirty(mat);
            }
        }
        AssetDatabase.SaveAssets();
    }
}
