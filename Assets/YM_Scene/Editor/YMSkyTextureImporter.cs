using System;
using UnityEditor;
using UnityEngine;

// Keep highlights smooth on desktop, and edges clamped even when the view
// points at the top of a non-tileable painting. No CPU copy in the player.
internal sealed class YMSkyTextureImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/YM_Common/Sky/YM_Sky_", StringComparison.Ordinal)
            || !assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = true;
        t.alphaSource = TextureImporterAlphaSource.None;
        t.isReadable = false;
        t.mipmapEnabled = true;
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Trilinear;
        t.anisoLevel = 1;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.ToNearest;
        var win = t.GetPlatformTextureSettings("Standalone");
        win.overridden = true;
        win.format = TextureImporterFormat.BC7;
        win.maxTextureSize = 2048;
        t.SetPlatformTextureSettings(win);
    }
}
