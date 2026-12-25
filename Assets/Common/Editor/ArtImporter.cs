using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ArtGame.EditorTools
{
    [Serializable] public class ManifestItem { public string name; public float ppu, px, py; public int w, h, index, sub, ticks; public string clip, label; public bool data; }
    [Serializable] public class Manifest { public ManifestItem[] items; }

    /// <summary>每个 Art/Generated 文件夹里的图按各自的 manifest.json 自动设置尺寸和枢轴。</summary>
    public class ArtImporter : AssetPostprocessor
    {
        public const string Sub = "/Art/Generated/";
        static readonly Dictionary<string, (DateTime stamp, Dictionary<string, ManifestItem> map)> cache = new Dictionary<string, (DateTime, Dictionary<string, ManifestItem>)>();

        /// <summary>root 例如 Assets/Common 或 Assets/Levels/01_StarryNight。</summary>
        public static Dictionary<string, ManifestItem> Map(string root)
        {
            string p = root + Sub + "manifest.json"; var t = File.GetLastWriteTimeUtc(p);
            if (!cache.TryGetValue(root, out var c) || c.stamp != t) { c = (t, JsonUtility.FromJson<Manifest>(File.ReadAllText(p)).items.ToDictionary(i => i.name)); cache[root] = c; }
            return c.map;
        }

        public override uint GetVersion() => 4;

        void OnPreprocessTexture()
        {
            int k = assetPath.IndexOf(Sub, StringComparison.Ordinal); if (k < 0 || !File.Exists(assetPath.Substring(0, k) + Sub + "manifest.json")) return;
            if (!Map(assetPath.Substring(0, k)).TryGetValue(Path.GetFileNameWithoutExtension(assetPath), out var m)) return;
            var ti = (TextureImporter)assetImporter;
            ti.mipmapEnabled = false; ti.maxTextureSize = 8192; ti.npotScale = TextureImporterNPOTScale.None; ti.filterMode = FilterMode.Bilinear;
            if (m.data)
            {
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false; ti.alphaSource = TextureImporterAlphaSource.None;
                ti.textureCompression = TextureImporterCompression.Uncompressed; ti.wrapMode = m.name == "RevealNoise" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; return;
            }
            ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.spritePixelsPerUnit = m.ppu; ti.wrapMode = TextureWrapMode.Clamp; ti.alphaIsTransparency = false;
            var s = new TextureImporterSettings(); ti.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Custom; s.spritePivot = new Vector2(m.px, m.py); s.spriteMeshType = SpriteMeshType.FullRect; s.spriteGenerateFallbackPhysicsShape = false; ti.SetTextureSettings(s);
            ti.textureCompression = m.w % 4 == 0 && m.h % 4 == 0 || m.w * m.h > 1500000 ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
        }
    }
}
