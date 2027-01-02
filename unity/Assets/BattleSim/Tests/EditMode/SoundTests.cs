using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    /// <summary>The sounds made out of numbers, and the notes the battle leaves about what is to be heard.</summary>
    public class SoundTests
    {
        static SoundBook book;
        static SoundBook Book => book ?? (book = new SoundBook(TestFiles.Read("Resources/BattleSim/sounds.json")));

        [Test]
        public void EverySoundIsHeardAndEndsQuietly()
        {
            foreach (var name in Book.Names)
            {
                var s = Book.Render(name); int n = s.Wave.Length;
                Assert.That(s.Wave.All(v => !float.IsNaN(v) && Math.Abs(v) <= 1), name);
                Assert.That(s.Wave.Max(v => Math.Abs(v)), Is.EqualTo(1).Within(1e-4), name);
                Assert.That(s.Gain, Is.InRange(.01f, 1.3f), name); Assert.That(s.Seconds, Is.InRange(.03, 3), name);
                Assert.That(Math.Abs(s.Wave[0]), Is.LessThan(.05), name + " starts with a click"); Assert.That(s.Wave.Skip(n - 8).Max(v => Math.Abs(v)), Is.LessThan(.05), name + " ends with a click");
            }
        }

        [Test]
        public void TheSameSoundEveryTime() => Assert.That(Book.Render("boom").Wave, Is.EqualTo(new SoundBook(TestFiles.Read("Resources/BattleSim/sounds.json")).Render("boom").Wave));

        [Test]
        public void TunesGoRoundWithoutASeam()
        {
            foreach (var (name, seconds) in new[] { ("calm", 40.0), ("battle", 128 * 30 / 132.0) })
            {
                var w = Book.Tune(name); Assert.That(w.Seconds, Is.EqualTo(seconds).Within(.01), name); Assert.That(w.Steady, name);
                double most = 0; for (int i = 1; i < w.Wave.Length; i++) most = Math.Max(most, Math.Abs(w.Wave[i] - w.Wave[i - 1]));
                Assert.That(Math.Abs(w.Wave[0] - w.Wave[w.Wave.Length - 1]), Is.LessThanOrEqualTo(most), name);
                Assert.That(w.Wave.Select(v => (double)v).Average(), Is.EqualTo(0).Within(.02), name); // no lean to one side
                // sound in every second of it
                for (int s = 0; s < (int)w.Seconds; s++) Assert.That(w.Wave.Skip(s * Synth.Rate).Take(Synth.Rate).Max(v => Math.Abs(v)), Is.GreaterThan(.05f), $"{name}, second {s}");
            }
        }

        [Test]
        public void EveryCueInTheGameHasASound()
        {
            var names = new HashSet<string>(Regex.Matches(TestFiles.Read("Core/Battle.cs"), "(?:Cue|CueSeldom|Heard)\\(([^;]*?)\\);").Cast<Match>().SelectMany(m => Regex.Matches(m.Groups[1].Value, "\"(\\w+)\"").Cast<Match>()).Select(m => m.Groups[1].Value));
            Assert.That(names.Count, Is.GreaterThan(80)); foreach (var n in names) Assert.That(Book.Has(n), n);
        }

        [Test]
        public void ListeningDoesNotChangeTheBattle()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var heard = new HashSet<string>();
            var all = data.Order.Where(k => Battle.IsSupported(data.Unit(k))).ToList();
            for (int g = 0; g + 7 < all.Count; g += 8)
            {
                Battle Run(bool listen)
                {
                    var b = new Battle(data, (uint)(100 + g)); if (listen) b.Cues = new List<string>();
                    for (int i = 0; i < 8; i++) { b.Add(new Placement(all[g + i], 0, i * 1.8 - 6.3, 7)); b.Add(new Placement(all[g + 7 - i], 1, i * 1.8 - 6.3, -7)); }
                    for (int k = 0; k < 60 * 25 && !(b.Over && b.Time > .1); k++) { b.Tick(); if (listen) { foreach (var c in b.Cues) heard.Add(c); b.Cues.Clear(); } }
                    return b;
                }
                Battle x = Run(false), y = Run(true); Assert.That(x.Cues, Is.Null); Assert.That(y.Time, Is.EqualTo(x.Time));
                Assert.That(y.Fighters.Select(f => (f.Def.Id, f.X, f.Z, f.Hp)), Is.EqualTo(x.Fighters.Select(f => (f.Def.Id, f.X, f.Z, f.Hp))), "group " + g);
            }
            Assert.That(heard.Count, Is.GreaterThan(55), string.Join(" ", heard));
        }
    }
}
