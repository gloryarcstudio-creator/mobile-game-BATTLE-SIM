using System.Collections.Generic;
using UnityEngine;

namespace BattleSim
{
    /// <summary>What covers a fighter from head to foot for a while.</summary>
    enum Coat { None, Stone, Ice, Ash, Fire, Paper, Gold, Venom, Worn, Rage, Hoar }

    /// <summary>Shared materials, all of the game's own low-poly shader (Resources/BattleSim/shaders), which suits either pipeline.</summary>
    static class Materials
    {
        static readonly Dictionary<Color, Material> plain = new Dictionary<Color, Material>(), standing = new Dictionary<Color, Material>();
        static readonly Dictionary<int, Material> bodies = new Dictionary<int, Material>();
        static readonly int ColorId = Shader.PropertyToID("_Color"), CoatId = Shader.PropertyToID("_Coat"), FlashId = Shader.PropertyToID("_Flash"), FadeId = Shader.PropertyToID("_Fade"),
            SkyId = Shader.PropertyToID("_BsSky"), GroundId = Shader.PropertyToID("_BsGround"), SunId = Shader.PropertyToID("_BsSun"), OnId = Shader.PropertyToID("_BsLookOn");
        static Shader shader;

        static Shader LowPoly
        {
            get
            {
                if (shader != null) return shader;
                shader = Resources.Load<Shader>("BattleSim/shaders/LowPoly");
                if (shader == null || !shader.isSupported)
                    foreach (var name in new[] { "Universal Render Pipeline/Simple Lit", "Universal Render Pipeline/Lit", "Standard" })
                    {
                        var other = Shader.Find(name);
                        if (other != null) { Debug.LogWarning("BattleSim/LowPoly is not supported here, using " + name); shader = other; break; }
                    }
                return shader;
            }
        }

        /// <summary>One plain colour, for the field and for small things.</summary>
        public static Material Get(Color c)
        {
            if (plain.TryGetValue(c, out var m) && m != null) return m;
            m = new Material(LowPoly) { enableInstancing = true };
            if (m.HasProperty(ColorId)) m.SetColor(ColorId, c);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            return plain[c] = m;
        }

        /// <summary>For what stands on the field, trees, walls, pillars: holes open in it where it would hide a fighter from the eye (BsVeil in the shader).</summary>
        public static Material Standing(Color c)
        {
            if (standing.TryGetValue(c, out var m) && m != null) return m;
            m = new Material(LowPoly) { enableInstancing = true }; if (m.HasProperty(ColorId)) m.SetColor(ColorId, c); if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); if (!bare) m.EnableKeyword("_VEIL_ON");
            return standing[c] = m;
        }

        static bool bare;
        /// <summary>For a slow phone: turf in one tone, no shadows of clouds, nothing is seen through.</summary>
        public static void Plain(bool on)
        {
            Shader.SetGlobalFloat("_BsPlain", on ? 1 : 0); bare = on; foreach (var m in standing.Values) if (m != null) { if (on) m.DisableKeyword("_VEIL_ON"); else m.EnableKeyword("_VEIL_ON"); }
        }

        /// <summary>A fighter's: his mesh has its own colours. how: how thick the coat lies, flash: a blow just taken, seen: 1 solid, less is see-through (all in steps, so a crowd shares a few materials).</summary>
        public static Material Body(Coat coat = Coat.None, float how = 1, float flash = 0, float seen = 1)
        {
            int h = coat == Coat.None ? 0 : Mathf.Clamp(Mathf.CeilToInt(how * 5), 0, 5), k = Mathf.Clamp(Mathf.RoundToInt(flash * 5), 0, 5), s = Mathf.Clamp(Mathf.CeilToInt(seen * 5), 1, 5), key = (int)coat * 216 + h * 36 + k * 6 + s;
            if (bodies.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(LowPoly);
            Color c = coat == Coat.Stone ? BattleView.Hex(0xb4b6bd) : coat == Coat.Ice ? BattleView.Hex(0xbfe6ff) : coat == Coat.Hoar ? BattleView.Hex(0xebfcff) : coat == Coat.Ash ? BattleView.Hex(0x8a8580) : coat == Coat.Fire ? BattleView.Hex(0x5a2a14) : coat == Coat.Rage ? BattleView.Hex(0xe0301a) : coat == Coat.Gold ? BattleView.Hex(0xffe2a0) : coat == Coat.Venom ? BattleView.Hex(0x7fb23a) : coat == Coat.Worn ? BattleView.Hex(0x4e4034) : BattleView.Hex(0xfbf7ee);
            c.a = coat == Coat.None ? 0 : h / 5f * (coat == Coat.Ash ? .55f : coat == Coat.Fire ? .5f : coat == Coat.Venom ? .3f : coat == Coat.Rage ? .28f : coat == Coat.Worn ? .5f : coat == Coat.Paper ? 1 : coat == Coat.Stone ? .94f : coat == Coat.Ice ? .84f : coat == Coat.Hoar ? .74f : .88f);
            if (m.HasProperty(CoatId)) { m.SetColor(CoatId, c); m.SetFloat(FlashId, k / 5f); m.SetFloat(FadeId, s / 5f); if (s < 5) m.EnableKeyword("_FADE_ON"); }
            return bodies[key] = m;
        }

        static Material dust, tracks;
        /// <summary>Dust and smoke: laid over what is behind them, drawn after all that is solid.</summary>
        public static Material Dust()
        {
            if (dust != null) return dust; dust = new Material(LowPoly);
            if (dust.HasProperty("_Write")) { dust.SetFloat("_Src", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); dust.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); dust.SetFloat("_Write", 0); dust.SetOverrideTag("RenderType", "Transparent"); dust.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent; }
            return dust;
        }

        /// <summary>The same for what lies on the ground (tracks): drawn before all dust and water, which goes over it.</summary>
        public static Material Tracks()
        {
            if (tracks == null) tracks = new Material(Dust()) { renderQueue = Dust().renderQueue - 20 }; return tracks;
        }

        public enum Wet { Sea, Pool, Lava, LavaSea, Clouds, Ice, Stars, Duckweed, Cream } // as Look.Sea counts them
        static readonly Dictionary<(Color, int), Material> waters = new Dictionary<(Color, int), Material>();
        /// <summary>Moving water in this colour: the sea with foam at the shores (see Shores), a pool, calmer and without it, or molten rock.</summary>
        public static Material Water(Color c, Wet pool)
        {
            if (waters.TryGetValue((c, (int)pool), out var m) && m != null) return m;
            m = new Material(LowPoly);
            if (m.HasProperty(ColorId)) m.SetColor(ColorId, c);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Pool")) { m.SetFloat("_Pool", (int)pool); m.EnableKeyword("_WATER_ON"); }
            return waters[(c, (int)pool)] = m;
        }

        static readonly Vector4[] shores = new Vector4[16];
        /// <summary>The islands the sea breaks on: x, z and how wide each is at the water.</summary>
        public static void Shores(Vector4[] isles)
        {
            for (int i = 0; i < shores.Length; i++) shores[i] = i < isles.Length ? isles[i] : Vector4.zero;
            Shader.SetGlobalVectorArray("_BsIsles", shores); Shader.SetGlobalFloat("_BsIsleCount", Mathf.Min(isles.Length, shores.Length));
        }

        static readonly Vector4[] feet = new Vector4[Core.Tread.Most];
        /// <summary>Where the fighters press the grass down.</summary>
        public static void Feet(Core.Tread t)
        {
            int n = t?.Count ?? 0; for (int i = 0; i < n; i++) feet[i] = new Vector4(t.Spots[i * 4], t.Spots[i * 4 + 1], t.Spots[i * 4 + 2], t.Spots[i * 4 + 3]);
            Shader.SetGlobalVectorArray("_BsFeet", feet); Shader.SetGlobalFloat("_BsFeetCount", n);
        }

        static Texture2D worn;
        /// <summary>What the battle has done to the grass and the turf; none: it is as it grew.</summary>
        public static void Worn(Core.Meadow m)
        {
            if (m == null || m.Bare) { Shader.SetGlobalVector("_BsWornAt", Vector4.zero); return; }
            if (worn == null) worn = new Texture2D(Core.Meadow.Side, Core.Meadow.Side, TextureFormat.RGBA32, false, true) { name = "Worn", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            if (m.New) { m.New = false; worn.LoadRawTextureData(m.Map); worn.Apply(false); }
            Shader.SetGlobalTexture("_BsWorn", worn); Shader.SetGlobalVector("_BsWornAt", new Vector4(.5f / (float)m.Half, 1, (float)m.Solid, 0));
        }

        /// <summary>Distance paled into the sky's colour, from near to far metres.</summary>
        public static void Haze(Color c, float near, float far)
        {
            Shader.SetGlobalVector("_BsHaze", c); Shader.SetGlobalVector("_BsSpan", new Vector4(near, 1 / Mathf.Max(1, far - near), 0, 0));
        }

        /// <summary>How hard the wind blows across (a minus: to the left): what grows leans with it.</summary>
        public static void Gale(float how) => Shader.SetGlobalFloat("_BsGale", how);
        /// <summary>What the weather leaves on everything: snow on what faces up, wet, 0 to 1 each.</summary>
        public static void Fallen(double snow, double wet, int bed) => Shader.SetGlobalVector("_BsFallen", new Vector4((float)snow, (float)wet, bed, 0));
        /// <summary>The light of the place: its sky from above, its ground from below, its sun.</summary>
        public static void Light(Color sky, Color ground, Color sun)
        {
            Shader.SetGlobalVector(SkyId, sky); Shader.SetGlobalVector(GroundId, ground); Shader.SetGlobalVector(SunId, sun); Shader.SetGlobalFloat(OnId, 1);
        }
    }
}
