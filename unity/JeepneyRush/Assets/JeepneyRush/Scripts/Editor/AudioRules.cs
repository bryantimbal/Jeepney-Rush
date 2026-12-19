using UnityEditor;
using UnityEngine;

namespace JeepneyRush.EditorTools
{
    /// <summary>
    /// Import rules for the folk remixes in Resources/Music: streamed from disk (a 90-second song
    /// decompressed into memory would take ~15 MB), Vorbis at a modest quality, loaded in the
    /// background so starting a track never stalls a frame.
    /// </summary>
    public sealed class AudioRules : AssetPostprocessor
    {
        public const string Folder = "Assets/JeepneyRush/Resources/Music/";

        public override uint GetVersion() => 1;

        private void OnPreprocessAudio()
        {
            if (!assetPath.Replace('\\', '/').StartsWith(Folder)) return;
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
