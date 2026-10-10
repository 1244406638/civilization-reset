using UnityEditor;
using UnityEngine;

namespace CivilizationReset.Editor
{
    public sealed class PrototypeAssetImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            bool boot = (assetPath.StartsWith("Assets/Resources/UI01/") || assetPath.StartsWith("Assets/Resources/UI02/") || assetPath.StartsWith("Assets/Resources/UI03/") || assetPath.StartsWith("Assets/Resources/UI04/"));
            boot=boot||assetPath.StartsWith("Assets/Resources/UI05/")||assetPath.StartsWith("Assets/Resources/UI06/")||assetPath.StartsWith("Assets/Resources/UI07/");
            boot=boot||assetPath.StartsWith("Assets/Resources/BossAnimations/")||assetPath.StartsWith("Assets/Resources/PlayerAnimations/")||assetPath.StartsWith("Assets/Resources/WorldArt/");
            if (!boot && !assetPath.StartsWith("Assets/Resources/GameUI/")) return;
            var t=(TextureImporter)assetImporter;
            t.textureType=TextureImporterType.Default;t.textureShape=TextureImporterShape.Texture2D;t.npotScale=TextureImporterNPOTScale.None;t.mipmapEnabled=false;t.alphaIsTransparency=true;
            t.wrapMode=TextureWrapMode.Clamp;t.maxTextureSize=boot ? 2048 : 1024;
            t.textureCompression=boot ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
        }
    }
}
