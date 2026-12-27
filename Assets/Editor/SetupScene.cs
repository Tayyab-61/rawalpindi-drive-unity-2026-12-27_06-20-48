using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class SetupScene
{
    // Game legacy Input (Input.GetKey / GetAxisRaw / acceleration) use karti hai.
    // Unity 6 ke naye projects mein default sirf Input System package hota hai,
    // jis se legacy Input runtime par exception deta hai. Is liye Active Input
    // Handling ko "Both" (2) par set karo: 0 = Old, 1 = New, 2 = Both.
    // Returns true agar setting abhi change hui (Editor restart chahiye hoga).
    static bool EnsureLegacyInput()
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (assets == null || assets.Length == 0)
        {
            Debug.LogWarning("ProjectSettings.asset nahi mila. Manually set karo: Edit > Project Settings > Player > Other Settings > Active Input Handling = Both, phir Editor restart karo.");
            return false;
        }
        var so = new SerializedObject(assets[0]);
        var prop = so.FindProperty("activeInputHandler");
        if (prop == null)
        {
            Debug.LogWarning("activeInputHandler property nahi mili. Manually set karo: Edit > Project Settings > Player > Other Settings > Active Input Handling = Both, phir Editor restart karo.");
            return false;
        }
        if (prop.intValue != 2)
        {
            prop.intValue = 2;
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            Debug.Log("Active Input Handling = Both set ho gaya. Ye setting Editor restart par apply hoti hai.");
            return true;
        }
        return false;
    }

    [MenuItem("RawalpindiDrive/Setup Scene")]
    public static void Setup()
    {
        bool inputChanged = EnsureLegacyInput();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = new GameObject("Bootstrap"); go.AddComponent<Bootstrap>();
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        bool saved = EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
        if (!saved) { EditorUtility.DisplayDialog("Rawalpindi Drive", "Scene save nahi hui. Console mein error dekho.", "OK"); return; }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Rawalpindi Drive",
            inputChanged
                ? "Scene ready hai, lekin Input setting abhi change hui hai. Pehle Unity Editor band karke dobara kholo, phir Assets/Scenes/Main.unity kholo aur Play dabao. Warna keyboard kaam nahi karega."
                : "Scene ready hai. Play dabao, ya Android build banao (README dekho).", "OK");
    }
    [MenuItem("RawalpindiDrive/Set Android Player Settings")]
    public static void AndroidSettings()
    {
        EnsureLegacyInput();
        PlayerSettings.companyName = "Tayyab Ali";
        PlayerSettings.productName = "Rawalpindi Drive 3D";
        // Unity 6: NamedBuildTarget overloads (purane BuildTargetGroup walay obsolete hain).
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.tayyabali.rawalpindidrive");
        // Unity 6 API 24 support nahi karta; cast use kiya hai taake enum
        // version ke hisab se compile error na aye. 26 = Android 8.0.
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        // Hamesha horizontal: default orientation LandscapeLeft. Runtime par
        // Bootstrap/GameManager autorotate ko sirf landscape left/right par lock karte hain.
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        EditorUserBuildSettings.buildAppBundle = true; // AAB for Play Store
        Debug.Log("Android settings set: IL2CPP, ARM64, AAB, Landscape (horizontal), package com.tayyabali.rawalpindidrive");
    }
}
