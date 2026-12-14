#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;


public class HUDSpriteImporter : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').Contains("/Resources/HUD/")) return;
        var imp = (TextureImporter)assetImporter;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.textureCompression = TextureImporterCompression.Uncompressed;

        string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        Vector4 border = Vector4.zero;                          // left, bottom, right, top
        if (file == "HUD_Panel") border = new Vector4(28, 28, 28, 28);
        else if (file == "HUD_BarFrame") border = new Vector4(10, 10, 10, 10);
        else if (file == "HUD_BarFill") border = new Vector4(7, 7, 7, 7);
        var settings = new TextureImporterSettings();
        imp.ReadTextureSettings(settings);
        settings.spriteBorder = border;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(settings);
    }
}
#endif
