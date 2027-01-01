using System.IO;
using System.Linq;
using UnityEditor;

namespace JeepneyRush.EditorTools
{
    /// <summary>
    /// Import rules for everything in Resources/Textures, applied automatically whenever a
    /// texture is (re)imported – so copying a new version of the textures over the project
    /// never brings back uncompressed images.
    ///   Android: ASTC 4x4 for text and UI (stays crisp), ASTC 6x6 for everything else
    ///   (about 4x smaller than 4x4 / 9x smaller than RGBA32), max 1024 px except the splash.
    /// </summary>
    public sealed class TextureRules : AssetPostprocessor
    {
        public const string Folder = "Assets/JeepneyRush/Resources/Textures/";
        private static readonly string[] Tiled = { "road", "sidewalk", "curb", "facade", "grass", "sand", "road_dirt", "dirt", "curb_dirt", "road_concrete", "road_baguio", "curb_concrete", "road_cobble", "road_highway", "road_nayon", "river_flow", "spillway_flow" };

        /// <summary>Bump when the rules change: Unity then re-imports every texture with the new rules.</summary>
        public override uint GetVersion() => 9;

        private void OnPreprocessTexture()
        {
            // app icons: uncompressed (Unity warns that compressed icons lose quality; they're only used at build time)
            if (assetPath.Replace('\\', '/').StartsWith(AppIcons.Dir)) { ApplyIcon((TextureImporter)assetImporter); return; }
            if (!assetPath.Replace('\\', '/').StartsWith(Folder)) return;
            Apply((TextureImporter)assetImporter, Path.GetFileNameWithoutExtension(assetPath));
        }

        /// <summary>Text, logos and UI need sharp edges; photos/patterns compress harder.</summary>
        public static bool IsRoadPaint(string name) => name == "para_zone" || name == "pabili_zone" || name == "gas_label";

        public static bool IsSharp(string name) => IsRoadPaint(name) ||
            name.StartsWith("ui_") || name.StartsWith("stop_") || name.EndsWith("_sign") || name.EndsWith("_label") || name.EndsWith("_fascia")
            || name == "logo" || name == "ninjatech_logo" || name == "shop_signs" || name == "edsa_ads" || name.StartsWith("jeepney_sign") || name.StartsWith("dash_");

        /// <summary>App icon sources: full quality, no mipmaps, no compression on any platform.</summary>
        public static void ApplyIcon(TextureImporter imp)
        {
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            var android = imp.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 2048;
            android.format = TextureImporterFormat.RGBA32;
            imp.SetPlatformTextureSettings(android);
        }

        public static void Apply(TextureImporter imp, string name)
        {
            bool ui = name.StartsWith("ui_") || name == "logo" || name == "ninjatech_logo";
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.alphaIsTransparency = true;
            imp.isReadable = false;
            // keep the real size: Unity's default rescales non-power-of-two images (720x820 → 1024x1024),
            // which stretched the studio logo and the menu logo. ASTC handles any size.
            imp.npotScale = TextureImporterNPOTScale.None;
            bool bigLogo = name == "logo" || name == "ninjatech_logo";
            // UI icons are drawn near their real size; the logos are drawn smaller on lower-res phones, so they get mipmaps
            imp.mipmapEnabled = (!ui || bigLogo) && !name.StartsWith("dash_"); // dashboard atlases: seen up close, and mips would bleed neighbouring frames
            imp.wrapMode = Tiled.Contains(name) ? UnityEngine.TextureWrapMode.Repeat : UnityEngine.TextureWrapMode.Clamp;
            // road paint is seen at a grazing angle: trilinear + strong anisotropic filtering keeps it from blurring away
            bool roadPaint = IsRoadPaint(name);
            imp.filterMode = roadPaint ? UnityEngine.FilterMode.Trilinear : UnityEngine.FilterMode.Bilinear;
            imp.anisoLevel = roadPaint ? 9 : name == "road" ? 4 : 1;
            imp.maxTextureSize = name == "ui_splash_bg" ? 1024 : 2048;
            imp.textureCompression = ui ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;

            var android = imp.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 1024;
            android.format = IsSharp(name) ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6;
            android.compressionQuality = 50;
            imp.SetPlatformTextureSettings(android);
        }
    }
}
