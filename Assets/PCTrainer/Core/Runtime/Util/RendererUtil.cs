using UnityEngine;

namespace PCTrainer
{
    /// <summary>Changes the colour of a renderer at runtime (works with URP Lit and Standard).</summary>
    public static class RendererUtil
    {
        public static void SetColor(Renderer r, Color c)
        {
            if (!r) return;
            var m = r.material;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        public static void SetGlow(Renderer r, Color c, float intensity = 2f)
        {
            if (!r) return;
            var m = r.material;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c * 0.5f);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c * 0.5f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * intensity);
        }
    }
}
