using UnityEditor;
using UnityEngine;

namespace ArtGame.EditorTools
{
    /// <summary>Audio 文件夹里的导入规则：Music_ 压成 Vorbis，Sfx_ 直接解压到内存，播放没有延迟。</summary>
    public class AudioRules : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Audio/")) return;
            var a = (AudioImporter)assetImporter; bool music = assetPath.Contains("/Music_"); var s = a.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; s.quality = .6f; s.preloadAudioData = true; a.defaultSampleSettings = s; a.forceToMono = true;
        }
    }
}
