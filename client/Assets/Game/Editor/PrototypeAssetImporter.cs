using UnityEditor;
using UnityEngine;

namespace CivilizationReset.Editor
{
    public sealed class PrototypeAssetImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/GameUI/")) return;
            var t=(TextureImporter)assetImporter;
            t.textureType=TextureImporterType.Default;t.mipmapEnabled=false;t.alphaIsTransparency=true;
            t.wrapMode=TextureWrapMode.Clamp;t.maxTextureSize=1024;
            t.textureCompression=TextureImporterCompression.Compressed;
        }
    }
}
