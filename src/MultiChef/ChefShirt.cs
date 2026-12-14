using System.Collections.Generic;
using UnityEngine;

namespace MultiChef
{
    // Recolors the chef's shirt by swapping one flat color in the outfit texture.
    // The chef's "body" renderer uses one 2048px texture painted in three flat colors.
    internal static class ChefShirt
    {
        internal struct Option { public string Name; public Color Color; public Option(string n, Color c) { Name = n; Color = c; } }

        // Index 0 keeps the game's own look. A few colors that are easy to tell apart.
        internal static readonly Option[] Options =
        {
            new Option("Default", Color.clear),
            new Option("Red",    new Color(0.80f, 0.16f, 0.16f)),
            new Option("Blue",   new Color(0.16f, 0.38f, 0.85f)),
            new Option("Green",  new Color(0.18f, 0.66f, 0.24f)),
            new Option("Yellow", new Color(0.95f, 0.80f, 0.15f)),
            new Option("Purple", new Color(0.55f, 0.25f, 0.78f)),
            new Option("Orange", new Color(0.95f, 0.50f, 0.12f)),
        };

        // The outfit texture's three colors (sRGB). KeyIndex picks the one that is the shirt.
        internal static readonly Color[] Palette =
        {
            new Color(0.94f, 0.94f, 0.98f), // light
            new Color(0.388f, 0.412f, 0.518f), // mid
            new Color(0.247f, 0.235f, 0.302f), // dark
        };
        internal static int KeyIndex = 2;

        private static readonly Dictionary<int, Texture2D> cache = new Dictionary<int, Texture2D>();
        private static readonly Dictionary<int, Material> matCache = new Dictionary<int, Material>();

        internal static int Clamp(int i) => i < 0 || i >= Options.Length ? 0 : i;

        internal static Texture2D Recolor(Texture source, Color target, int keyIndex)
        {
            int w = source.width, h = source.height;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(source, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true, false) { name = source.name + "_multichef" };
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);

            var px = tex.GetPixels32();
            var key = Palette[keyIndex];
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                // Soft membership in the key color vs the other palette colors, so blurred edges blend.
                float wk = 0f, sum = 0f;
                for (int k = 0; k < Palette.Length; k++)
                {
                    float d = Dist2(c, Palette[k]);
                    float g = Mathf.Exp(-d / 0.004f);
                    sum += g;
                    if (k == keyIndex) wk = g;
                }
                if (sum <= 1e-6f || wk <= 1e-4f) continue;
                float t = wk / sum;
                // Keep any shading: move by the difference between the key color and the target.
                var shifted = new Color(c.r + target.r - key.r, c.g + target.g - key.g, c.b + target.b - key.b, c.a);
                px[i] = Color.Lerp(c, shifted, t);
            }
            tex.SetPixels32(px);
            tex.Apply(true, true); // upload and free the CPU copy
            return tex;
        }

        private static float Dist2(Color a, Color b)
        {
            float dr = a.r - b.r, dg = a.g - b.g, db = a.b - b.b;
            return dr * dr + dg * dg + db * db;
        }

        private static Material MaterialFor(Material original, int option)
        {
            if (matCache.TryGetValue(option, out var m) && m != null) return m;
            if (!cache.TryGetValue(option, out var tex) || tex == null)
            {
                tex = Recolor(original.GetTexture("_Texture"), Options[option].Color, KeyIndex);
                cache[option] = tex;
            }
            m = new Material(original) { name = original.name + "_" + Options[option].Name };
            m.SetTexture("_Texture", tex);
            matCache[option] = m;
            return m;
        }

        private static readonly Dictionary<Renderer, Material> originals = new Dictionary<Renderer, Material>();

        // Applies a shirt option to every "body" renderer under root (a ChefController or the end-screen FakeChef).
        internal static void Apply(GameObject root, int option)
        {
            option = Clamp(option);
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.name != "body") continue;
                if (!originals.TryGetValue(r, out var original) || original == null)
                {
                    original = r.sharedMaterial;
                    if (original == null || !original.HasProperty("_Texture")) continue;
                    originals[r] = original;
                }
                r.sharedMaterial = option == 0 ? original : MaterialFor(original, option);
            }
        }
    }
}
