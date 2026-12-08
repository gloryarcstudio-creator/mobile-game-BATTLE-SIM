using System.Collections.Generic;
using UnityEngine;

namespace BattleSim
{
    /// <summary>One shared material per colour, for the pipeline in use (URP if present, else the built-in one).</summary>
    static class Materials
    {
        static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();
        static Shader shader;

        public static Material Get(Color c)
        {
            if (cache.TryGetValue(c, out var m)) return m;
            if (shader == null)
                foreach (var name in new[] { "Universal Render Pipeline/Simple Lit", "Universal Render Pipeline/Lit", "Standard" })
                    if ((shader = Shader.Find(name)) != null) break;
            m = new Material(shader) { color = c };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .1f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", .1f);
            cache[c] = m;
            return m;
        }
    }
}
