// Renders the game's procedural music and sound effects to 16-bit mono WAVs (promo videos, store trailers).
//   dotnet run --project unity/tools/ExportAudio -- <outDir>
using System;
using System.IO;
using JeepneyRush.Logic.Audio;

string dir = args.Length > 0 ? args[0] : "audio-out";
Directory.CreateDirectory(dir);

void Wav(string name, float[] s)
{
    using var w = new BinaryWriter(File.Create(Path.Combine(dir, name + ".wav")));
    int n = s.Length, rate = Synth.Rate;
    w.Write("RIFF"u8.ToArray()); w.Write(36 + n * 2); w.Write("WAVE"u8.ToArray());
    w.Write("fmt "u8.ToArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
    w.Write("data"u8.ToArray()); w.Write(n * 2);
    foreach (var v in s) w.Write((short)Math.Round(Math.Clamp(v, -1f, 1f) * 32767));
    Console.WriteLine($"{name}: {n / (float)rate:0.00} s");
}

Wav("music_soundtrip", MusicComposer.RenderSoundTrip());
Wav("music_run", MusicComposer.RenderRun());
foreach (var s in new[] { Sfx.Horn, Sfx.HornJingle, Sfx.HornToot, Sfx.Coin, Sfx.CoinRush, Sfx.NewBest, Sfx.Turbo, Sfx.LevelUp, Sfx.Purchase, Sfx.Start, Sfx.AirBrake, Sfx.Wiper, Sfx.ComboUp, Sfx.Whistle })
    Wav("sfx_" + s.ToString().ToLowerInvariant(), SoundBank.Make(s));
