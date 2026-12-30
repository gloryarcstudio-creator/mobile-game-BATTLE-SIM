using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>The blows there are. Rakes and punches go right and left in turn.</summary>
    public enum Swing { Down, Across, Back, Up, Stab, Leap, Both, Twirl, Rake, Punch, Slam }

    /// <summary>How each fighter strikes: a few blows in his own order, by what he holds and whose folk he is of. The figure and the effects read the same table, so the trace in the air is that of the blow.</summary>
    public static class Swings
    {
        const Swing D = Swing.Down, A = Swing.Across, B = Swing.Back, U = Swing.Up, S = Swing.Stab, L = Swing.Leap, H = Swing.Both, T = Swing.Twirl, R = Swing.Rake, P = Swing.Punch, M = Swing.Slam;

        static readonly Dictionary<string, Swing[]> Own = new Dictionary<string, Swing[]>
        {
            ["brawler"] = new[] { D, A, B, S }, ["shield"] = new[] { D }, ["warden"] = new[] { D }, ["chief"] = new[] { H, A, D, B }, ["houndsman"] = new[] { S },
            ["brute"] = new[] { D, B, H, A }, ["headsman"] = new[] { H, A, H, B }, ["heaver"] = new[] { P, P, M }, ["duelist"] = new[] { D, B, U, A },
            ["imp"] = new[] { S, A, L }, ["devourer"] = new[] { R, R, M }, ["kindler"] = new[] { D, S, A }, ["changeling"] = new[] { S, A, B, T }, ["lender"] = new[] { S, D, B },
            ["dancer"] = new[] { A, B }, ["treant"] = new[] { P, P, M },
            ["skeleton"] = new[] { D, A, B }, ["blackknight"] = new[] { D, B, U, A }, ["reaper"] = new[] { A, B }, ["plague"] = new[] { D, B, U },
            ["miner"] = new[] { H, H, U }, ["smith"] = new[] { D, H, A }, ["winch"] = new[] { S, A, D },
            ["varan"] = new[] { R, R, L }, ["snaketooth"] = new[] { S, A, B }, ["chameleon"] = new[] { S, B, S, A },
            ["goblin"] = new[] { S, L, A }, ["trapper"] = new[] { D, L, A }, ["headhunter"] = new[] { A, B, L }, ["huckster"] = new[] { D, T, A }, ["sharper"] = new[] { S, B, A },
            ["troll"] = new[] { D, D, A }, ["avenger"] = new[] { H }, ["colossus"] = new[] { D }, ["lumber"] = new[] { H, A, H, B },
            ["amanita"] = new[] { D, B, U }, ["bolete"] = new[] { H, A }, ["deathcap"] = new[] { S, A, B }, ["dizzycap"] = new[] { A, B, T }, ["tinder"] = new[] { S, D, A },
            ["icegolem"] = new[] { P, P, M }, ["skater"] = new[] { A, B }, ["frostmason"] = new[] { H, A, D },
            ["genie"] = new[] { A, B, D }, ["duster"] = new[] { A, B, T }, ["sunpriest"] = new[] { D, S, A },
            ["alpha"] = new[] { D, A, L }, ["bear"] = new[] { R, R, M }, ["skunk"] = new[] { R, R, T }, ["wolverine"] = new[] { R, R, L },
            ["scale"] = new[] { D, B, U, A }, ["spike"] = new[] { R, R, M }, ["firetail"] = new[] { R, R, T },
            ["knight"] = new[] { D, B, S, A }, ["titan"] = new[] { D, A, D, B }, ["stargazer"] = new[] { S, A }, ["luna"] = new[] { A, B, D }, ["starspin"] = new[] { S, D, B },
            ["windup"] = new[] { D, A, S }, ["chimer"] = new[] { D, A }, ["alarm"] = new[] { D, D, A }, ["pendulum"] = new[] { A, B }, ["secondhand"] = new[] { S, A, S, D },
            ["thorn"] = new[] { D, B, A }, ["burdock"] = new[] { A, B, D }, ["nettle"] = new[] { A, B, U },
            ["druse"] = new[] { H, A }, ["prism"] = new[] { S, D, B }, ["diamond"] = new[] { D, B, U },
            ["pixie"] = new[] { S, T, A }, ["gatekeeper"] = new[] { D, T, A }, ["whisper"] = new[] { A, B, U },
            ["snipper"] = new[] { S, S, A }, ["teller"] = new[] { B, A }, ["clerk"] = new[] { D }, ["screener"] = new[] { S, A },
            ["ginger"] = new[] { H, A, D }, ["pinata"] = new[] { L, A, B }, ["zefir"] = new[] { D, L, A }, ["tort"] = new[] { D, A }
        };
        static readonly Swing[] Plain = { D, A };

        /// <summary>The blow he strikes at this count of his blows.</summary>
        public static Swing Of(string type, int blow) { var a = Own.TryGetValue(type, out var o) ? o : Plain; return a[blow % a.Length]; }

        /// <summary>Is it the left hand's turn?</summary>
        public static bool Left(string type, int blow) { var a = Own.TryGetValue(type, out var o) ? o : Plain; int i = blow % a.Length; bool left = i % 2 == 1; return left && (a[i] == R || a[i] == P); }
    }
}
