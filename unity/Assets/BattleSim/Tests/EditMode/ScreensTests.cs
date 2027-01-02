using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    /// <summary>What the screens are drawn with: portraits, icons, plates, and the words of the fighters' book.</summary>
    public class ScreensTests
    {
        static GameData data; static Portraits faces;

        [OneTimeSetUp]
        public void Load() { data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); faces = Portraits.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/portraits.bytes"))); }

        [Test]
        public void EveryFighterHasAPortraitThatWearsHisArmysColour()
        {
            foreach (var id in data.Order)
            {
                Assert.That(faces.Has(id), id); byte[] blue = faces.Paint(id, 0x2f6fe0, 0x1f4fa8, 0x7fb0ff), red = faces.Paint(id, 0xd83a3a, 0x9a2020, 0xff8a80); int n = faces.Size * faces.Size;
                Assert.That(blue.Length, Is.EqualTo(n * 4), id); int seen = 0, dyed = 0; for (int i = 0; i < n; i++) { Assert.That(blue[i * 4 + 3], Is.EqualTo(red[i * 4 + 3]), id); if (blue[i * 4 + 3] < 128) continue; seen++; if (blue[i * 4] != red[i * 4]) dyed++; }
                Assert.That(seen / (double)n, Is.InRange(.12, .95), id + ": how much of the picture he fills"); Assert.That(dyed, Is.GreaterThan(0), id + ": nothing on him takes the army's colour"); // the walking oak shows only the edge of his band
            }
        }

        [Test]
        public void EveryIconIsDrawnAndKeepsInsideItsPicture()
        {
            foreach (var name in Paintbox.Icons)
            {
                var p = Paintbox.Icon(name, 64); Assert.That(p.W * p.H * 4, Is.EqualTo(p.Px.Length), name); int seen = 0, edge = 0; for (int y = 0; y < p.H; y++) for (int x = 0; x < p.W; x++) { int a = p.Px[(y * p.W + x) * 4 + 3]; if (a > 127) { seen++; if (x == 0 || y == 0 || x == p.W - 1 || y == p.H - 1) edge++; } }
                Assert.That(seen, Is.GreaterThan(200), name); Assert.That(edge, Is.Zero, name + " runs off its picture");
            }
        }

        [Test]
        public void TheBookSpeaksInWords()
        {
            var book = new Codex(TestFiles.Read("Resources/BattleSim/codex.json"));
            foreach (var id in data.Order) { var e = book.Of(id); Assert.That(e.Numbers, Does.StartWith("❤ "), id); Assert.That(e.Numbers.Length, Is.LessThan(48), id); foreach (char c in e.Skill) Assert.That(char.IsSurrogate(c) || c >= 0x2190 && c < 0x2212, Is.False, id + ": " + e.Skill); }
            Assert.That(book.Of("brawler").Numbers, Is.EqualTo("❤ 72 · ⚔ 20/с · ближний бой")); Assert.That(book.Of("brawler").Skill, Is.Empty); Assert.That(book.Of("archer").Numbers, Is.EqualTo("❤ 60 · ⚔ 8/с по площади · дальность 13"));
            Assert.That(book.Of("ballista").Skill, Is.EqualTo("Урон 55 навылет до 4 врагов, ×2 по щитам.")); Assert.That(book.Of("houndsman").Skill, Is.EqualTo("С ним 3 пса, здоровье каждого 55."));
        }

        [Test]
        public void TheTypefacesHaveEveryLetterTheScreensWrite()
        {
            var need = new HashSet<char>(); var book = new Codex(TestFiles.Read("Resources/BattleSim/codex.json")); foreach (var id in data.Order) { var e = book.Of(id); foreach (var s in new[] { e.Skill, e.Tip, e.Numbers.Replace("❤", "").Replace("⚔", ""), data.Unit(id).Name, data.Unit(id).Desc }) foreach (char c in s) if (c < 0x2190 && c >= ' ') need.Add(c); }
            foreach (var f in new[] { "Rubik", "Nunito" }) { var has = Letters(File.ReadAllBytes(TestFiles.PathOf($"Resources/BattleSim/fonts/{f}.ttf"))); Assert.That(need.Where(c => !has.Contains(c)).Select(c => $"{c} U+{(int)c:x4}"), Is.Empty, f); }
        }

        /// <summary>The characters a TrueType file has a glyph for (its cmap, format 4).</summary>
        static HashSet<char> Letters(byte[] d)
        {
            int U2(int o) => d[o] << 8 | d[o + 1]; int U4(int o) => U2(o) << 16 | U2(o + 2); var r = new HashSet<char>(); int cm = 0; for (int i = 0; i < U2(4); i++) if (d[12 + 16 * i] == 'c' && d[13 + 16 * i] == 'm') cm = U4(12 + 16 * i + 8);
            for (int t = 0; t < U2(cm + 2); t++)
            {
                int s = cm + U4(cm + 4 + 8 * t + 4); if (U2(s) != 4) continue; int n = U2(s + 6) / 2;
                for (int k = 0; k < n; k++) { int end = U2(s + 14 + 2 * k), st = U2(s + 16 + 2 * n + 2 * k), delta = U2(s + 16 + 4 * n + 2 * k), at = s + 16 + 6 * n + 2 * k, off = U2(at); for (int c = st; c <= end && c < 0xffff; c++) if (((off == 0 ? c + delta : U2(at + off + 2 * (c - st))) & 0xffff) != 0) r.Add((char)c); }
            }
            return r;
        }
    }
}
