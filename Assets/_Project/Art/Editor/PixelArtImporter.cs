using UnityEditor;
using UnityEngine;

namespace WhisperOnTheRails.Art
{
    // Imports a new texture under Art/Characters as a crisp pixel-art sprite: 120 pixels per unit,
    // point filtering, no compression. A texture that already has a .meta file keeps its own settings.
    public sealed class PixelArtImporter : AssetPostprocessor
    {
        private const string Folder = "Assets/_Project/Art/Characters/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder))
                return;

            TextureImporter importer = (TextureImporter)assetImporter;
            if (!importer.importSettingsMissing)
                return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 120f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
        }
    }
}
