using UnityEngine;
using UnityEditor;

// Import generated PBR data in linear space. Normal textures use Unity's normal packing.
public class PbrTextureImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/PBR/")) return;
        var importer=(TextureImporter)assetImporter;
        bool normal=assetPath.EndsWith("_normal.png");
        importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        importer.sRGBTexture=false;
        importer.mipmapEnabled=true;
        importer.wrapMode=TextureWrapMode.Repeat;
        importer.alphaSource=TextureImporterAlphaSource.FromInput;
        importer.textureCompression=TextureImporterCompression.CompressedHQ;
        importer.maxTextureSize=512;
    }
}
