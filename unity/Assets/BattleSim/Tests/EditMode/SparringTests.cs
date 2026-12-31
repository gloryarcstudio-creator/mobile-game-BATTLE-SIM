using System;
using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    /// <summary>The small battle beside the fighters' book.</summary>
    public class SparringTests
    {
        static readonly GameData Data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json"));
        static readonly Codex Book = new Codex(TestFiles.Read("Resources/BattleSim/codex.json"));

        [Test]
        public void EveryFighterHasASmallBattleToShow()
        {
            Battle.Map = Field.Island; int won = 0, all = 0; var worst = new List<string>();
            foreach (var d in Data.Races.SelectMany(r => Data.FightersOf(r.Id))) for (int round = 0; round < 2; round++)
            {
                var who = Sparring.Of(Data, Book.Of(d.Id), d, round); Assert.That(who.Any(p => p.Type == d.Id && p.Team == 0), d.Id); Assert.That(who.Count(p => p.Team == 0), Is.InRange(1, 5), d.Id); Assert.That(who.Count(p => p.Team == 1), Is.InRange(1, 5), d.Id);
                var b = new Battle(Data, (uint)(40 + round)); foreach (var p in who) b.Add(p); double far = 0; while (!b.Finished && b.Time < Sparring.Longest) { b.Tick(); foreach (var f in b.Fighters) if (!f.Dead && !f.Removed) far = Math.Max(far, Math.Abs(f.Z)); }
                all++; if (b.Finished && b.Verdict() == 0) won++; if (!b.Finished || b.Time < 1.5 || far > 14) worst.Add($"{d.Id}/{round} against {who.Last().Type}: {b.Time:0.0} s, {b.Verdict()}, {far:0.0} m");
            }
            Console.WriteLine($"won {won} of {all}; odd: {string.Join("; ", worst)}");
            Assert.That(won, Is.GreaterThan(all * .75), "the book shows him beating those he beats"); Assert.That(worst.Count, Is.LessThan(all / 12), string.Join("; ", worst));
        }
    }
}
