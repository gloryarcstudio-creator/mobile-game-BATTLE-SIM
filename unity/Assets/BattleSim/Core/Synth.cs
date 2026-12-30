using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>A rendered sound: its wave (peak 1) and how loud it plays.</summary>
    public sealed class Sound
    {
        public string Name;
        public float[] Wave;
        /// <summary>The wave's own peak before it was brought to 1: play it at this volume.</summary>
        public float Gain;
        /// <summary>Always at the same pitch (interface sounds and signals); the rest vary a little each time.</summary>
        public bool Steady;
        public double Seconds => Wave.Length / (double)Synth.Rate;
    }

    /// <summary>
    /// The game's sounds and its two tunes (sounds.json, exported from the prototype by tools/unity/export-sounds.js).
    /// They are numbers, not recordings: each is turned into a wave when the game starts, so the build carries no audio files.
    /// Render touches no shared state, so it may run on another thread.
    /// </summary>
    public sealed class SoundBook
    {
        struct Part { public string Type; public double A, B, C, D, E; }
        sealed class Song
        {
            public double Bpm, LeadPeak, Cut; public string Lead; public bool Drums;
            public double[] Roots; public double[][] Pads; public (int step, double midi, double len)[][] Phrases;
        }

        readonly Dictionary<string, List<Part>> parts = new Dictionary<string, List<Part>>();
        readonly Dictionary<string, Song> songs = new Dictionary<string, Song>();
        readonly HashSet<string> steady = new HashSet<string>();
        readonly double gust, musicLevel;

        public const string Gust = "gust";
        public IEnumerable<string> Names => parts.Keys.Concat(new[] { Gust });
        public IEnumerable<string> Tunes => songs.Keys;
        public bool Has(string name) => name == Gust || parts.ContainsKey(name);

        public SoundBook(string json)
        {
            var o = (Dictionary<string, object>)MiniJson.Parse(json);
            double N(object v) => Convert.ToDouble(v);
            List<object> L(object v) => (List<object>)v;
            gust = N(o["gustSeconds"]); musicLevel = N(o["musicLevel"]);
            foreach (var f in L(o["fixed"])) steady.Add((string)f);
            foreach (var kv in (Dictionary<string, object>)o["sounds"])
                parts[kv.Key] = L(kv.Value).Select(p => L(p)).Select(p => new Part { Type = (string)p[0], A = N(p[1]), B = N(p[2]), C = N(p[3]), D = N(p[4]), E = N(p[5]) }).ToList();
            foreach (var kv in (Dictionary<string, object>)o["songs"])
            {
                var s = (Dictionary<string, object>)kv.Value;
                songs[kv.Key] = new Song
                {
                    Bpm = N(s["bpm"]), Lead = (string)s["lead"], LeadPeak = N(s["leadPeak"]), Cut = N(s["cut"]), Drums = s.TryGetValue("drums", out var dr) && dr is bool b && b,
                    Roots = L(s["roots"]).Select(N).ToArray(), Pads = L(s["pads"]).Select(p => L(p).Select(N).ToArray()).ToArray(),
                    Phrases = L(s["phrases"]).Select(p => L(p).Select(n => ((int)N(L(n)[0]), N(L(n)[1]), N(L(n)[2]))).ToArray()).ToArray(),
                };
            }
        }

        /// <summary>One sound, ready to play.</summary>
        public Sound Render(string name)
        {
            var s = new Synth(name.Length * 7919 + name[0] * 31 + name[name.Length - 1]);
            float[] wave;
            if (name == Gust) { wave = new float[Synth.Samples(gust)]; s.Gust(wave, gust); }
            else
            {
                var ps = parts[name]; bool Tone(Part p) => Synth.IsTone(p.Type);
                wave = new float[Synth.Samples(ps.Max(p => Tone(p) ? p.C + p.E : p.C))];
                foreach (var p in ps) if (Tone(p)) s.Tone(wave, p.Type, p.A, p.B, p.C, p.D, p.E); else s.Noise(wave, p.Type, p.A, p.B, p.C, p.D, p.E);
            }
            Synth.Soften(wave);
            return Finish(name, wave, 1, steady.Contains(name));
        }

        /// <summary>One of the tunes, a loop: what rings over its end is laid over its beginning, so it goes round with no seam.</summary>
        public Sound Tune(string name)
        {
            var S = songs[name]; var s = new Synth(77); double dt = 30 / S.Bpm; int steps = S.Phrases.Length * 32; var wave = new float[Synth.Samples(steps * dt)];
            double Hz(double midi) => 440 * Math.Pow(2, (midi - 69) / 12);
            for (int k = 0; k < steps; k++) // an eighth note each: four phrases of four bars
            {
                int ph = k / 32, bar = (k & 31) >> 3, i = k & 7; double t = k * dt, root = S.Roots[bar];
                foreach (var (step, midi, len) in S.Phrases[ph]) if (step == (k & 31)) s.Voice(wave, S.Lead, Hz(midi), t, Math.Min(len * dt * 1.5, 1.3), S.LeadPeak, .01, S.Cut);
                if (i == 0) foreach (double m in S.Pads[bar]) s.Voice(wave, "triangle", Hz(m), t, dt * 8.4, .011, dt * 1.5, 0);
                if (!S.Drums)
                {
                    if (i == 0) s.Voice(wave, "triangle", Hz(root), t, dt * 3.6, .07, .01, 0);
                    if (i == 4) s.Voice(wave, "triangle", Hz(root + 7), t, dt * 1.8, .05, .01, 0);
                    if (i == 6) s.Voice(wave, "triangle", Hz(root), t, dt * 1.8, .05, .01, 0);
                    continue;
                }
                s.Voice(wave, "triangle", Hz(root + (i == 3 || i == 7 ? 12 : 0)), t, dt * .85, (i & 1) != 0 ? .045 : .07, .01, 0);
                bool fill = ph == 3 && bar == 3 && i >= 4;
                if (i == 0 || i == 4 || (i == 3 && (bar & 1) != 0)) s.Kick(wave, t);
                if (i == 2 || i == 6 || fill) s.Hit(wave, "bandpass", fill ? 1500 + i * 150 : 1800, .9, t, .13, fill ? .03 + i * .006 : .05);
                if ((i & 1) != 0) s.Hit(wave, "highpass", 7000, .7, t, .045, .022);
            }
            return Finish(name, wave, musicLevel, true);
        }

        static Sound Finish(string name, float[] wave, double level, bool steady)
        {
            float top = 0; foreach (float v in wave) top = Math.Max(top, Math.Abs(v)); if (top > 0) for (int i = 0; i < wave.Length; i++) wave[i] /= top;
            return new Sound { Name = name, Wave = wave, Gain = (float)(top * level), Steady = steady };
        }
    }

    /// <summary>
    /// Decides which of the sounds asked for are played, and how high each comes out. The same one is not begun again within Gap seconds,
    /// at most Most sound together, and all but the steady ones vary a little in pitch, so that a hundred blows are not one blow a hundred times.
    /// </summary>
    public sealed class SoundDesk
    {
        public const double Gap = .045; public const int Most = 16;
        /// <summary>How loud everything is: near twice the prototype, whose browser page is quiet beside the other games on a phone.</summary>
        public const float Level = .9f;
        readonly Dictionary<string, double> last = new Dictionary<string, double>(); readonly List<double> ends = new List<double>(); uint seed = 7;

        /// <summary>To be played now? pitch: how many times faster than written.</summary>
        public bool Take(string name, double seconds, bool steady, double now, out double pitch)
        {
            pitch = 1; if (last.TryGetValue(name, out double t) && now - t < Gap && now >= t) return false;
            ends.RemoveAll(e => e <= now || e > now + 10); if (ends.Count >= Most) return false;
            if (!steady) { seed = (uint)(seed * 16807UL % 2147483647); pitch = .9 + seed / 2147483647.0 * .22; }
            last[name] = now; ends.Add(now + seconds / pitch); return true;
        }
    }

    /// <summary>The synthesiser: tones that slide from one pitch to another and filtered noise, as the prototype makes them with WebAudio.</summary>
    public sealed class Synth
    {
        public const int Rate = 32000;
        const double Quiet = .0001;
        public static int Samples(double seconds) => (int)Math.Round(seconds * Rate);
        public static bool IsTone(string type) => type == "sine" || type == "triangle" || type == "square" || type == "sawtooth";

        uint seed;
        public Synth(int seed) { this.seed = (uint)(seed * 2654435761L % 2147483646 + 1); }
        /// <summary>Noise of its own, from -1 to 1: the battle's dice are not touched.</summary>
        double White() { seed = (uint)(seed * 48271UL % 2147483647); return seed / 1073741823.5 - 1; }

        /// <summary>One point of a wave; p: how far round (0 to 1), step: how far it goes in a sample. The square's and the saw's edges are rounded so that they don't ring false.</summary>
        static double Osc(string type, double p, double step)
        {
            switch (type)
            {
                case "sine": return Math.Sin(p * 2 * Math.PI);
                case "triangle": return p < .25 ? p * 4 : p < .75 ? 2 - p * 4 : p * 4 - 4;
                case "square": return ((p < .5 ? 1 : -1) + Edge(p, step) - Edge(p >= .5 ? p - .5 : p + .5, step)) * .85;
                default: { double q = p >= .5 ? p - .5 : p + .5; return (2 * q - 1 - Edge(q, step)) * .85; }
            }
        }
        static double Edge(double p, double step)
        {
            if (p < step) { p /= step; return p + p - p * p - 1; }
            if (p > 1 - step) { p = (p - 1) / step; return p * p + p + p + 1; }
            return 0;
        }

        /// <summary>A tone sliding from f0 to f1: it springs up in 6 ms and dies away by the end.</summary>
        public void Tone(float[] to, string type, double f0, double f1, double dur, double peak, double delay)
        {
            int at = Samples(delay), n = Samples(dur); double p = 0, f = f0, slide = Math.Pow(f1 / f0, 1.0 / n), g = Quiet; Ramp(n, .006, peak, out int up, out double rise, out double fall);
            for (int i = 0; i < n && at + i < to.Length; i++)
            {
                double step = f / Rate; to[at + i] += (float)(Osc(type, p, step) * g);
                p += step; if (p >= 1) p -= 1; f *= slide; g *= i < up ? rise : fall;
            }
        }

        /// <summary>Noise through a filter that slides from f0 to f1.</summary>
        public void Noise(float[] to, string type, double f0, double q, double dur, double peak, double f1)
        {
            int n = Samples(dur); double f = f0, slide = Math.Pow(f1 / f0, 16.0 / n), g = Quiet; Ramp(n, .006, peak, out int up, out double rise, out double fall); var flt = new Filter(type, f0, q); double k = Even(type);
            for (int i = 0; i < n && i < to.Length; i++)
            {
                if ((i & 15) == 0 && i > 0) { f *= slide; flt.Tune(f); }
                to[i] += (float)(flt.Run(White() * k) * g); g *= i < up ? rise : fall;
            }
        }

        /// <summary>A gust of wind swells and dies away.</summary>
        public void Gust(float[] to, double dur)
        {
            const double top = 1.1; var flt = new Filter("bandpass", 320, .7); double k = Even("bandpass");
            for (int i = 0; i < to.Length; i++)
            {
                double t = i / (double)Rate, a = t < top ? t / top : (dur - t) / (dur - top);
                if ((i & 63) == 0) flt.Tune(t < top ? 320 + 580 * a : 280 + 620 * a);
                to[i] += (float)(flt.Run(White() * k) * a * .2);
            }
        }

        /// <summary>A note of a tune; it rings on over the loop's end into its beginning.</summary>
        public void Voice(float[] to, string type, double f, double t, double dur, double peak, double attack, double cut)
        {
            int at = Samples(t), n = Samples(dur); double p = 0, g = Quiet, step = f / Rate; Ramp(n, attack, peak, out int up, out double rise, out double fall); var flt = cut > 0 ? new Filter("lowpass", cut, 1) : null;
            for (int i = 0; i < n; i++)
            {
                double v = Osc(type, p, step); if (flt != null) v = flt.Run(v); to[(at + i) % to.Length] += (float)(v * g);
                p += step; if (p >= 1) p -= 1; g *= i < up ? rise : fall;
            }
        }

        /// <summary>The bass drum.</summary>
        public void Kick(float[] to, double t)
        {
            int at = Samples(t), n = Samples(.22), down = Samples(.12); double p = 0, f = 150, slide = Math.Pow(48 / 150.0, 1.0 / down), g = .16, fall = Math.Pow(Quiet / .16, 1.0 / n);
            for (int i = 0; i < n; i++) { to[(at + i) % to.Length] += (float)(Math.Sin(p * 2 * Math.PI) * g); p += f / Rate; if (p >= 1) p -= 1; if (i < down) f *= slide; g *= fall; }
        }

        /// <summary>The snare and the hi-hat.</summary>
        public void Hit(float[] to, string type, double f, double q, double t, double dur, double peak)
        {
            int at = Samples(t), n = Samples(dur); double g = peak, fall = Math.Pow(Quiet / peak, 1.0 / n); var flt = new Filter(type, f, q); double k = Even(type);
            for (int i = 0; i < n; i++) { to[(at + i) % to.Length] += (float)(flt.Run(White() * k) * g); g *= fall; }
        }

        static void Ramp(int n, double attack, double peak, out int up, out double rise, out double fall)
        {
            up = Math.Max(1, Math.Min(n - 1, Samples(attack))); rise = Math.Pow(peak / Quiet, 1.0 / up); fall = Math.Pow(Quiet / peak, 1.0 / Math.Max(1, n - up));
        }

        /// <summary>The prototype's noise is spread over 24 kHz, ours over 16: what goes through a low or a band filter would come out louder.</summary>
        static double Even(string type) => type == "highpass" ? 1 : .8165;

        /// <summary>Sums of several parts over 1 are rounded off instead of being cut flat.</summary>
        public static void Soften(float[] wave) { for (int i = 0; i < wave.Length; i++) { double v = Math.Abs(wave[i]); if (v > .8) wave[i] = (float)(Math.Sign(wave[i]) * (.8 + .4 * Math.Tanh((v - .8) / .4))); } }

        /// <summary>A second-order filter, reckoned like WebAudio's (Q in decibels for the low and the high one).</summary>
        sealed class Filter
        {
            readonly char kind; readonly double q; double b0, b1, b2, a1, a2, x1, x2, y1, y2;
            public Filter(string type, double f, double q) { kind = type[0]; this.q = q; Tune(f); }
            public void Tune(double f)
            {
                double w = 2 * Math.PI * Math.Min(f, Rate * .48) / Rate, c = Math.Cos(w), al = Math.Sin(w) / 2 / (kind == 'b' ? q : Math.Pow(10, q / 20)), a0 = 1 + al;
                if (kind == 'l') { b1 = (1 - c) / a0; b0 = b2 = b1 / 2; } else if (kind == 'h') { b1 = -(1 + c) / a0; b0 = b2 = -b1 / 2; } else { b0 = al / a0; b1 = 0; b2 = -b0; }
                a1 = -2 * c / a0; a2 = (1 - al) / a0;
            }
            public double Run(double x) { double y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2; x2 = x1; x1 = x; y2 = y1; y1 = y; return y; }
        }
    }
}
