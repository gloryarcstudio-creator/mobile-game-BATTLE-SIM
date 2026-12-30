using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace BattleSim.Core
{
    /// <summary>
    /// The fighters' portraits (Resources/BattleSim/portraits.bytes, made by tools/unity/export-portraits.js). A picture is kept as what never changes and
    /// as shares of an army's main, dark and light colour, so that the same one serves both sides and every colour sold in the shop.
    /// </summary>
    public sealed class Portraits
    {
        const double Top = 2.5; // the brightest linear light the file holds
        readonly byte[] file; readonly Dictionary<string, (int at, int length)> where = new Dictionary<string, (int, int)>();
        /// <summary>How many pixels wide and high each one is.</summary>
        public int Size { get; private set; }
        public IEnumerable<string> Ids => where.Keys;
        public bool Has(string id) => where.ContainsKey(id);

        Portraits(byte[] file) { this.file = file; }
        public static Portraits Read(byte[] file)
        {
            if (file.Length < 9 || Encoding.ASCII.GetString(file, 0, 4) != "BSPT" || file[4] != 1) throw new InvalidDataException("not a file of portraits");
            var p = new Portraits(file) { Size = file[5] | file[6] << 8 }; int n = file[7] | file[8] << 8, at = 9; var sizes = new List<(string id, int length)>();
            for (int i = 0; i < n; i++) { int l = file[at]; string id = Encoding.ASCII.GetString(file, at + 1, l); at += 1 + l; sizes.Add((id, file[at] | file[at + 1] << 8 | file[at + 2] << 16 | file[at + 3] << 24)); at += 4; }
            foreach (var (id, length) in sizes) { p.where[id] = (at, length); at += length; }
            if (at != file.Length) throw new InvalidDataException("portraits cut short"); return p;
        }

        static byte[] curve; // linear light, by its square root, to what the screen takes
        static double Linear(int c) => Math.Pow(c / 255.0, 2.2);

        /// <summary>His picture in an army's colours (0xRRGGBB): red, green, blue and alpha for each pixel, rows from the bottom up as Unity keeps them.</summary>
        public byte[] Paint(string id, int main, int dark, int light)
        {
            var (at, length) = where[id]; int n = Size, area = n * n; var p = new byte[area * 7];
            using (var s = new DeflateStream(new MemoryStream(file, at, length), CompressionMode.Decompress)) { int got = 0, k; while (got < p.Length && (k = s.Read(p, got, p.Length - got)) > 0) got += k; if (got != p.Length) throw new InvalidDataException("a broken portrait: " + id); }
            for (int c = 0; c < 7; c++) // each byte was kept as its difference from what its neighbours foretell
                for (int y = 0, i = c * area; y < n; y++) for (int x = 0; x < n; x++, i++)
                    {
                        int l = x > 0 ? p[i - 1] : 0, u = y > 0 ? p[i - n] : 0, d = x > 0 && y > 0 ? p[i - n - 1] : 0, lo = l < u ? l : u, hi = l < u ? u : l; p[i] = (byte)(p[i] + (d >= hi ? lo : d <= lo ? hi : l + u - d));
                    }
            if (curve == null) { var t = new byte[1024]; for (int i = 0; i < t.Length; i++) { double v = i / 1023.0; t[i] = (byte)Math.Round(255 * Math.Min(1, Math.Pow(v * v * Top, 1 / 2.2))); } curve = t; }
            var army = new float[9]; for (int c = 0; c < 3; c++) { int rgb = c == 0 ? main : c == 1 ? dark : light; for (int q = 0; q < 3; q++) army[c * 3 + q] = (float)Linear(rgb >> 16 - 8 * q & 255); }
            var o = new byte[area * 4]; for (int i = 0; i < area; i++)
            {
                float a = Sq(p[i + 4 * area]), b = Sq(p[i + 5 * area]), e = Sq(p[i + 6 * area]), r = Sq(p[i + area]), g = Sq(p[i + 2 * area]), h = Sq(p[i + 3 * area]);
                if (a + b + e > 0) { r += a * army[0] + b * army[3] + e * army[6]; g += a * army[1] + b * army[4] + e * army[7]; h += a * army[2] + b * army[5] + e * army[8]; }
                float k = 1 / (1 + Math.Max(Math.Max(r, g), h) * (float)Top * .12f); o[i * 4] = Out(r * k); o[i * 4 + 1] = Out(g * k); o[i * 4 + 2] = Out(h * k); o[i * 4 + 3] = p[i]; // the shader's own curve: the brightest places do not burn out
            }
            return o;
        }
        static float Sq(byte v) => v * v * (1 / 65025f);
        static byte Out(float v) => curve[Math.Min(1023, (int)(Math.Sqrt(v) * 1023 + .5))];
    }
}
