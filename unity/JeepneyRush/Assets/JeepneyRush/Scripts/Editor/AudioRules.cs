using UnityEditor;
using UnityEngine;

namespace JeepneyRush.EditorTools
{
    /// <summary>
    /// Import rules for the folk remixes in Resources/Music: streamed from disk (a 90-second song
    /// decompressed into memory would take ~15 MB), Vorbis at a modest quality, loaded in the
    /// background so starting a track never stalls a frame.
    /// Recorded sound effects in Resources/Audio (engine loop, rev, brake): short, so decompressed
    /// when loaded (the engine loop is re-pitched every frame and must loop without a gap).
    /// </summary>
    public sealed class AudioRules : AssetPostprocessor
    {
        public const string Folder = "Assets/JeepneyRush/Resources/Music/";
        public const string SfxFolder = "Assets/JeepneyRush/Resources/Audio/";

        public override uint GetVersion() => 2;

        private void OnPreprocessAudio()
        {
            string path = assetPath.Replace('\\', '/');
            if (path.StartsWith(SfxFolder))
            {
                var sfx = (AudioImporter)assetImporter;
                sfx.forceToMono = true;
                sfx.loadInBackground = false;
                var ss = sfx.defaultSampleSettings;
                ss.loadType = AudioClipLoadType.DecompressOnLoad;
                ss.compressionFormat = AudioCompressionFormat.Vorbis;
                ss.quality = 0.7f;
                ss.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                sfx.defaultSampleSettings = ss;
                return;
            }
            if (!path.StartsWith(Folder)) return;
            var imp = (AudioImporter)assetImporter;
            imp.forceToMono = false;
            imp.loadInBackground = true;
            var s = imp.defaultSampleSettings;
            s.loadType = AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.5f;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            imp.defaultSampleSettings = s;
        }
    }
}
