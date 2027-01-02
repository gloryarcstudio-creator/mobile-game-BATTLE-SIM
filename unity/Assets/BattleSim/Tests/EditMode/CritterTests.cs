using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    /// <summary>The hares, birds, crabs and others that live on the fields and have no part in the war.</summary>
    public class CritterTests
    {
        static readonly Dictionary<string, Look> Looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json"));
        static readonly Dictionary<string, Field> Fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json"));
        static readonly (double x, double z, double r)[] Nobody = new (double, double, double)[0];

        [Test]
        public void EveryLookHasSmallFolkOfItsOwn()
        {
            foreach (var look in Looks.Values)
            {
                var c = new Critters(); c.Set(look, null); Assert.That(c.All.Count, Is.InRange(5, 14), look.Id); var forms = new HashSet<Critters.Doing>();
                for (int i = 0; i < 900; i++) { c.Step(1 / 30.0, Nobody); foreach (var o in c.All) forms.Add(o.Doing); if (i % 90 != 0) continue; c.Draw(); Assert.That(c.Shape.Triangles, Is.InRange(100, 4000), look.Id); Assert.That(c.Shape.Index.Max(), Is.LessThan(c.Shape.Count)); foreach (var v in c.Shape.Pos.Concat(c.Shape.Normal)) Assert.That(!float.IsNaN(v) && Math.Abs(v) < 40, look.Id); }
                Assert.That(forms.Contains(Critters.Doing.Flee), Is.False, look.Id + ": frightened by nobody"); c.Clear(); Assert.AreEqual(0, c.All.Count);
            }
        }

        [Test]
        public void TheyDoNotSitInOneAnother()
        {
            foreach (var look in Looks.Values) for (int visit = 0; visit < 6; visit++)
            {
                var c = new Critters(); for (int i = 0; i <= visit; i++) c.Set(look, Fields["island"]);
                for (int i = 0; i < 1800; i++)
                {
                    c.Step(1 / 30.0, Nobody); if (i % 10 != 0) continue; var on = c.All.Where(o => o.Form != Critters.Form.Moth && (o.Doing == Critters.Doing.Rest || o.Doing == Critters.Doing.Stroll)).ToList();
                    for (int a = 0; a < on.Count; a++) for (int b = 0; b < a; b++) Assert.That(Math.Sqrt((on[a].X - on[b].X) * (on[a].X - on[b].X) + (on[a].Z - on[b].Z) * (on[a].Z - on[b].Z)), Is.GreaterThan(.7), $"{look.Id}: a {on[a].Form} in a {on[b].Form}");
                }
            }
        }

        [Test]
        public void OnEveryFieldTheyKeepToFirmGroundAndRunFromTheFighters()
        {
            var was = Battle.Map; int ran = 0, dived = 0, flew = 0, back = 0;
            try
            {
                foreach (var f in Fields.Values)
                {
                    Battle.Map = f; var look = Looks[f.Theme]; var place = new Scenery(f, look, PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/" + f.Theme + ".bytes"))));
                    var c = new Critters(); c.Set(look, f, Nobody, place.Quiet); Assert.That(c.All.Count(o => o.Seen), Is.GreaterThan(c.All.Count / 2), f.Id + ": no room for them"); var before = c.All.Select(o => o.Doing).ToArray();
                    for (int i = 0; i < 1500; i++)
                    {
                        double a = i / 30.0 * .5; var foes = i < 1200 ? new[] { (Math.Sin(a) * 7, Math.Cos(a) * 9, .4), (-Math.Sin(a) * 4, Math.Cos(a) * 5, .4), (Math.Cos(a * .7) * 11, Math.Sin(a * .7) * 11, .6) } : Nobody; c.Step(1 / 30.0, foes);
                        for (int k = 0; k < c.All.Count; k++)
                        {
                            var o = c.All[k]; bool moth = o.Form == Critters.Form.Moth, air = o.Form == Critters.Form.Bird && (o.Doing == Critters.Doing.Flee || o.Doing == Critters.Doing.Back);
                            if (o.Seen && !moth && !air) { Assert.That(f.OnGround(o.X, o.Z), f.Id + ": a " + o.Form + " walks on water"); Assert.That(o.Y, Is.EqualTo(f.HillY(o.X, o.Z)).Within(.01), f.Id); }
                            if (o.Doing != before[k]) { if (o.Doing == Critters.Doing.Flee) { if (o.Form == Critters.Form.Bird) flew++; else ran++; } if (o.Doing == Critters.Doing.Hide) dived++; if (o.Doing == Critters.Doing.Back) back++; before[k] = o.Doing; }
                            if (o.Doing == Critters.Doing.Rest || o.Doing == Critters.Doing.Stroll) if (!moth) Assert.That(foes.All(q => Math.Sqrt((q.Item1 - o.X) * (q.Item1 - o.X) + (q.Item2 - o.Z) * (q.Item2 - o.Z)) - q.Item3 > 1.9), f.Id + ": a " + o.Form + " lets a fighter tread on it");
                        }
                    }
                }
            }
            finally { Battle.Map = was; }
            TestContext.WriteLine($"ran {ran}, flew {flew}, dived {dived}, came back {back}"); Assert.Greater(ran, 200); Assert.Greater(flew, 60); Assert.Greater(dived, 8); Assert.Greater(back, 60);
        }
    }
}
