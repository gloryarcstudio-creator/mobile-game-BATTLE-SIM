using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>
    /// What sets one fighter apart from another of his kind: the tint of his skin and hair (of a rider: his horse's coat), his height and breadth.
    /// The model tells skin and hair apart from the rest (palette marks 4 and 5); the tints here multiply their colours in linear light. For drawing only.
    /// </summary>
    public sealed class Kin
    {
        public float[] Skin = { 1, 1, 1 }, Hair = { 1, 1, 1 };
        public float Tall = 1, Broad = 1;
        public static readonly Kin Plain = new Kin();

        /// <summary>From the place a fighter is put on: the same before the battle and in it. Never 0, which stands for the plain look of the portraits.</summary>
        public static int Seed(double x, double z, int team) => unchecked(((int)Math.Round(x * 64) * 73856093) ^ ((int)Math.Round(z * 64) * 19349663) ^ (team * 83492791)) | 1;

        // people's own colours: from fair to dark
        static readonly int[] Fair = { 0xf4c9a3, 0xf1c39b, 0xe9b58a, 0xd9a077 }, Folk = { 0xf4c9a3, 0xf1c39b, 0xf1c39b, 0xe3ad80, 0xc98f63, 0x9c6945, 0x74492f }, Sunny = { 0xe0b878, 0xc98b5a, 0xa8703f, 0x85552f },
            Locks = { 0x2b1c14, 0x4a2f1e, 0x6b4226, 0x8a5a3b, 0xb8642c, 0xd9a441, 0x9c948a }, Pale = { 0xf6e2a8, 0xeedb9a, 0xdfe4ee, 0xc9743a, 0x6a4a34 }, Beards = { 0xc8602a, 0x7a4a28, 0x3a2820, 0xd9a441, 0xd8d2c6, 0x9a8f86 },
            Gems = { 0xd9b8f2, 0xc3a2f4, 0xf2b4dc, 0xb0b6f8, 0xe6d2fa }, Djinns = { 0x5aa6dc, 0x4a90d6, 0x68b6dc, 0x6e9ce6 }, Ices = { 0xbfe8f0, 0xa6daf4, 0xd8f2fa, 0xb6ccf6 },
            Coats = { 0x7a4a2a, 0x46342a, 0xa8743e, 0x8d8780, 0xc9a878, 0x5a3420 };
        /// <summary>Engines and those whose colour is their sign.</summary>
        static readonly HashSet<string> Same = new HashSet<string> { "catapult", "ballista", "jking", "slime", "slimelet", "droplet", "mimic", "studen", "pdragon", "tort" };

        /// <summary>No human skin for these, whichever folk they fight for.</summary>
        static readonly HashSet<string> Beasts = new HashSet<string> { "beast", "mammoth", "griffin", "dragon", "drakeling", "basilisk", "sandworm", "stag", "kraken", "treant" };

        public static Kin Of(string race, string type, int seed, ModelData model)
        {
            if (seed == 0 || Same.Contains(type)) return Plain;
            uint h = unchecked((uint)seed * 2654435761u); h ^= h >> 16; h = unchecked(h * 0x85ebca6bu); h ^= h >> 13; h = unchecked(h * 0xc2b2ae35u); h ^= h >> 16; h |= 1; double Next() { h ^= h << 13; h ^= h >> 17; h ^= h << 5; return h / 4294967296.0; }
            for (int i = 0; i < 4; i++) Next(); var k = new Kin(); double tall = Next(), broad = Next(), a = Next(), b = Next(), c = Next(), d = Next();
            k.Tall = (float)(.955 + .09 * tall); k.Broad = (float)(.965 + .075 * broad);
            int[] skins = null, hairs = null; race = race ?? "people";
            switch (race)
            {
                case "people": skins = Folk; hairs = type == "rider" || type == "steppe" ? Coats : Locks; break;
                case "dwarf": skins = Fair; hairs = Beards; break;
                case "elf": skins = Fair; hairs = Pale; break;
                case "sky": skins = Fair; break;
                case "gem": skins = Gems; break; // no brown crystal, no yellow ice
                case "ice": skins = Ices; break;
                case "sand": skins = type == "genie" ? Djinns : Sunny; hairs = Locks; break; // a genie is blue
            }
            if (type == "hound") skins = Coats; else if (Beasts.Contains(type)) skins = null;
            if (skins != null) Towards(k.Skin, model, 4, skins[(int)(a * skins.Length)], .24 * (c - .5)); else Stir(k.Skin, a, b, race == "giant" || race == "undead" || race == "paper" || race == "gear" ? .5 : 1);
            if (hairs != null) Towards(k.Hair, model, 5, hairs[(int)(b * hairs.Length)], .5 * (d - .5)); else Stir(k.Hair, c, d, 1.5);
            return k;
        }

        /// <summary>A little lighter or darker, a little warmer or colder.</summary>
        static void Stir(float[] to, double light, double warm, double much) { double l = 1 + (light - .55) * .8 * much, w = (warm - .5) * .52 * much; to[0] = (float)(l * (1 + w)); to[1] = (float)(l * (1 + w * .1)); to[2] = (float)(l * (1 - w)); }

        /// <summary>The tint that turns the model's own colour with this mark into another one.</summary>
        static void Towards(float[] to, ModelData model, byte mark, int colour, double lighter)
        {
            byte[] own = null; if (model != null) foreach (var p in model.Fine.Palette) if (p[3] == mark && (own == null || p[0] + p[1] + p[2] > own[0] + own[1] + own[2])) own = p; if (own == null) return;
            for (int i = 0; i < 3; i++) to[i] = (float)Math.Max(.05, Math.Min(6, (1 + lighter) * Math.Pow((colour >> (16 - i * 8) & 255) / Math.Max(8.0, own[i]), 2.2)));
        }
    }
}
