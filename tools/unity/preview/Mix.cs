using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleSim.Core;

/// <summary>What the game would play, written to a file: the same waves, the same rules (SoundDesk), the music under it.</summary>
sealed class Mix
{
    readonly SoundBook book; readonly SoundDesk desk = new SoundDesk(); readonly Dictionary<string, Sound> sounds = new Dictionary<string, Sound>(); readonly float[] wave; readonly Dictionary<string, int> played = new Dictionary<string, int>(); int asked;
    public Mix(string json, double seconds) { book = new SoundBook(json); wave = new float[Synth.Samples(seconds)]; }

    public void Play(string name, double at)
    {
        asked++; if (!sounds.TryGetValue(name, out var s)) sounds[name] = s = book.Render(name); if (!desk.Take(name, s.Seconds, s.Steady, at, out double pitch)) return;
        played[name] = played.TryGetValue(name, out int n) ? n + 1 : 1; int from = Synth.Samples(at);
        for (int i = 0; from + i < wave.Length; i++) { double p = i * pitch; int k = (int)p; if (k + 1 >= s.Wave.Length) break; wave[from + i] += (float)((s.Wave[k] + (s.Wave[k + 1] - s.Wave[k]) * (p - k)) * s.Gain * SoundDesk.Level); }
    }

    public void Tune(string name, double from, double to)
    {
        var s = book.Tune(name); int a = Synth.Samples(from), b = Math.Min(wave.Length, Synth.Samples(to));
        for (int i = a; i < b; i++) wave[i] += s.Wave[(i - a) % s.Wave.Length] * s.Gain * SoundDesk.Level * Math.Min(1, (b - i) / (Synth.Rate / 4f));
    }

    public void Save(string path)
    {
        using var w = new BinaryWriter(File.Create(path)); int n = wave.Length * 2; w.Write("RIFF".ToCharArray()); w.Write(36 + n); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Synth.Rate); w.Write(Synth.Rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(n);
        foreach (float v in wave) w.Write((short)(Math.Max(-1, Math.Min(1, v)) * 32767));
        Console.WriteLine($"sound: {played.Values.Sum()} of {asked} played, peak {wave.Max(v => Math.Abs(v)):0.00}, over the top {wave.Count(v => Math.Abs(v) > 1) * 100.0 / wave.Length:0.000}%, loudness {Math.Sqrt(wave.Average(v => (double)v * v)):0.000}");
        Console.WriteLine(string.Join(" ", played.OrderByDescending(p => p.Value).Select(p => $"{p.Key}:{p.Value}")));
    }
}
