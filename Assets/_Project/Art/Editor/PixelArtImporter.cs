using UnityEditor;
using UnityEngine;

namespace WhisperOnTheRails.Art
{
    // Imports every texture under Art/Characters as a crisp pixel-art sprite:
    // 32 pixels per unit (one grid cell), point filtering, no compression.
    public sealed class PixelArtImporter : AssetPostprocessor
    {
        private const string Folder = "Assets/_Project/Art/Characters/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder))
                return;

            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
        }
    }
}
