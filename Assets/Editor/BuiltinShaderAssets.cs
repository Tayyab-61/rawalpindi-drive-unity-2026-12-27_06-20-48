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
        }
        AssetDatabase.SaveAssets();
    }
}
