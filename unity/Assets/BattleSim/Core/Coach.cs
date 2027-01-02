using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>
    /// Shows a newcomer the first battle, one step at a time, and waits until he has done each of them himself: choose a card, paint a line of fighters,
    /// look at the enemy, press «В бой!», and in the battle find the speed button. What the screen looks like it is told; what to show it says.
    /// </summary>
    public sealed class Coach
    {
        public enum Step { None, Card, Paint, Enemy, Go, Wait, Speed }
        /// <summary>A rectangle on the screen, y down, in the screens' units.</summary>
        public struct Box
        {
            public double L, T, R, B; public Box(double l, double t, double r, double b) { L = l; T = t; R = r; B = b; }
            public Box With(Box o) => new Box(Math.Min(L, o.L), Math.Min(T, o.T), Math.Max(R, o.R), Math.Max(B, o.B));
            public bool Meets(Box o) => L < o.R && o.L < R && T < o.B && o.T < B;
        }
        /// <summary>How long a step stays that passes by itself, and how far into the battle the speed is shown.</summary>
        public const double Look = 5, Hurry = 4.5, Fight = 1.2, Round = 2.4;
        /// <summary>So many fighters make a first line.</summary>
        public const int Line = 3;

        double age; bool lifted; string text;
        public Step Now { get; private set; }
        public bool On => Now != Step.None;
        /// <summary>One of the four steps before the battle.</summary>
        public bool Teaching => Now >= Step.Card && Now <= Step.Go;
        /// <summary>It has been seen to the battle, or put aside: it is not shown again.</summary>
        public bool Done { get; private set; }
        /// <summary>The second line is wanted, behind the first: there is gold left.</summary>
        public bool Second { get; private set; }
        /// <summary>What to say; how long it has been said, seconds; and which of the four steps it is (0 to 3, -1 in battle).</summary>
        public string Text => text; public double Age => age; public int Number => Teaching ? (int)Now - 1 : -1;

        void Show(Step s, string say, bool second = false) { Now = s; text = say; age = 0; Second = second; }
        void ToPaint() => Show(Step.Paint, "Веди пальцем по синей зоне");
        void ToGo() => Show(Step.Go, "Теперь жми «В бой!»");

        public void Begin() { Done = lifted = false; Show(Step.Card, "Выбери бойца"); }
        /// <summary>The level has been left: if the battle was never reached, all of it comes again next time.</summary>
        public void Stop() { Now = Step.None; text = null; }
        /// <summary>«Пропустить».</summary>
        public void Skip() { Done = true; Stop(); }

        /// <summary>A card was touched; first: the one the hand points at (others alone lose the first level).</summary>
        public void Card(bool first) { if (Now != Step.Card) return; if (first) ToPaint(); else Show(Step.Card, "Начни с Рубаки"); }
        /// <summary>The finger has left the field.</summary>
        public void Lift() { if (On) lifted = true; }
        /// <summary>A touch anywhere: enough of looking at the enemy.</summary>
        public bool Touch() { if (Now != Step.Enemy || age < .35) return false; ToGo(); return true; }
        public void SpeedPressed() { if (Now == Step.Speed) Stop(); }

        /// <summary>While placing. blue: how many fighters stand; rich: gold is left for two more; first: the first card is chosen; painting: a finger is on the field.</summary>
        public void Place(double dt, int blue, bool rich, bool first, bool erasing, bool painting)
        {
            if (!On) return; age += dt; if (!Teaching) { Stop(); return; }
            if (lifted && !painting)
            {
                lifted = false; if (Now == Step.Card || Now == Step.Paint) { if (blue >= Line) { if (rich) Show(Step.Paint, "Золото ещё есть. Добавь бойцов", true); else Show(Step.Enemy, "Это враг. Разбей его!"); } else if (blue > 0) Show(Step.Paint, "Веди дальше, не отпуская"); }
            }
            if (blue == 0 && (Now == Step.Enemy || Now == Step.Go || Second)) ToPaint(); // the army was taken away: from the first line again
            if (Now == Step.Paint && blue == 0 && !erasing && !painting && !first) Show(Step.Card, "Начни с Рубаки");
            if (Now == Step.Enemy && age > Look) ToGo();
        }

        /// <summary>In battle: once it is reached the lesson counts as learnt.</summary>
        public void Battle(double dt, double time, bool over)
        {
            if (!On) return; age += dt; if (Teaching) { Done = true; Show(Step.Wait, null); }
            if (over) { Stop(); return; } if (Now == Step.Wait && time >= Fight) Show(Step.Speed, "Тут можно ускорить бой"); else if (Now == Step.Speed && age > Hurry) Stop();
        }

        /// <summary>Along the line the hand draws: how far (0 to 1), how clearly it is seen, and how hard it presses (its size).</summary>
        public static (double at, double clear, double size) Swipe(double age)
        {
            double p = age % Round / Round, e = Math.Max(0, Math.Min(1, (p - .14) / .6)); return (e * e * (3 - 2 * e), p < .06 ? p / .06 : p > .9 ? (1 - p) / .1 : 1, p < .1 ? 1 - p * 1.6 : p < .82 ? .84 : 1);
        }

        /// <summary>Where the line is drawn, from the front to the back of the zone: a third of the way in; the second one just behind the army, else before it, else as far from everyone as there is room.</summary>
        public static double Row(double front, double back, IReadOnlyCollection<double> stand)
        {
            double first = front + (back - front) * .3; if (stand == null || stand.Count == 0) return first; double side = Math.Sign(back - front), lo = double.MaxValue, hi = double.MinValue; foreach (double z in stand) { double d = (z - front) * side; lo = Math.Min(lo, d); hi = Math.Max(hi, d); }
            double deep = Math.Abs(back - front), best = .6, far = -1; if (hi + 1.2 <= deep - .6) return front + (hi + 1.2) * side; if (lo - 1.2 >= .6) return front + (lo - 1.2) * side;
            for (double d = .6; d <= deep - .6; d += .2) { double near = double.MaxValue; foreach (double z in stand) near = Math.Min(near, Math.Abs((z - front) * side - d)); if (near > far) { far = near; best = d; } } return front + best * side;
        }

        /// <summary>Where a note (w by h) stands: beside what must stay in sight, on the side with the most room; its left upper corner.</summary>
        public static (double x, double y) Beside(Box keep, Box room, double w, double h, double gap = 10)
        {
            double cx = (keep.L + keep.R) / 2, cy = (keep.T + keep.B) / 2, most = double.MinValue, x = cx - w / 2, y = keep.T - h - gap; void Try(double free, double px, double py) { if (free > most) { most = free; x = px; y = py; } }
            if (cx > room.L && cx < room.R) { double above = Math.Min(keep.T - gap, room.B), below = Math.Max(keep.B + gap, room.T); Try(above - h - room.T, cx - w / 2, above - h); Try(room.B - below - h, cx - w / 2, below); }
            if (cy > room.T && cy < room.B) { double left = Math.Min(keep.L - gap, room.R), right = Math.Max(keep.R + gap, room.L); Try(left - w - room.L, left - w, cy - h / 2); Try(room.R - right - w, right, cy - h / 2); }
            return (Math.Max(room.L, Math.Min(Math.Max(room.L, room.R - w), x)), Math.Max(room.T, Math.Min(Math.Max(room.T, room.B - h), y)));
        }
    }
}
