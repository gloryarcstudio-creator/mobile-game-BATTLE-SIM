using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    /// <summary>What the game leaves out on a slow phone, and when.</summary>
    public sealed class EaseTests
    {
        /// <summary>So many seconds at so many pictures a second: how often the level changed.</summary>
        static int Run(Ease e, double secs, System.Func<int, double> rate)
        {
            int n = 0; for (double t = 0; t < secs;) { double dt = 1 / rate(e.Level); t += dt; if (e.Frame(dt)) n++; } return n;
        }

        [Test]
        public void ASmoothPhoneKeepsEverything()
        {
            var e = new Ease(); Assert.That(Run(e, 60, l => 60), Is.EqualTo(0)); Assert.That(e.Level, Is.EqualTo(0));
            for (int i = 0; i < 20; i++) { e.Frame(3); Run(e, 5, l => 60); } // loading, a call: pauses are no lag
            Assert.That(e.Level, Is.EqualTo(0));
        }

        [Test]
        public void ItStepsDownUntilItIsSmoothAndNoFarther()
        {
            var e = new Ease(); int n = Run(e, 60, l => l == 0 ? 25 : l == 1 ? 34 : 58); Assert.That(e.Level, Is.EqualTo(2)); Assert.That(n, Is.EqualTo(2));
            Assert.That(Ease.Load(e.Save()).Level, Is.EqualTo(2)); Assert.That(Ease.Load("").Level, Is.EqualTo(0)); Assert.That(Ease.Load("99").Level, Is.EqualTo(Ease.Last));
        }

        [Test]
        public void OneHeavyMomentChangesNothing()
        {
            var e = new Ease(); for (int i = 0; i < 10; i++) { Run(e, 2, l => 30); Run(e, 6, l => 60); } Assert.That(e.Level, Is.EqualTo(0));
        }

        [Test]
        public void WhereItDoesNotHelpTheFineryComesBackForGood()
        {
            var e = new Ease(); Run(e, 60, l => 30); Assert.That(e.Level, Is.EqualTo(0)); e.Begin(); Assert.That(Run(e, 60, l => 30), Is.EqualTo(0));
        }

        [Test]
        public void WhereItHelpsALittleItStaysAtTheLast()
        {
            var e = new Ease(); Run(e, 90, l => 20 + l * 5); Assert.That(e.Level, Is.EqualTo(Ease.Last));
        }

        [Test]
        public void AfterACalmBattleItTriesAFinerLookOnce()
        {
            var e = new Ease(); Run(e, 30, l => l == 0 ? 30 : 60); Assert.That(e.Level, Is.EqualTo(1));
            Assert.That(e.Begin(), Is.False, "the last battle lagged"); Run(e, 20, l => 60); Assert.That(e.Begin(), Is.True); Assert.That(e.Level, Is.EqualTo(0));
            Run(e, 20, l => l == 0 ? 30 : 60); Assert.That(e.Level, Is.EqualTo(1)); // too much after all
            for (int i = 0; i < 5; i++) { e.Begin(); Run(e, 20, l => 60); } Assert.That(e.Level, Is.EqualTo(1));
            e.Reset(); Assert.That(e.Level, Is.EqualTo(0));
        }
    }
}
