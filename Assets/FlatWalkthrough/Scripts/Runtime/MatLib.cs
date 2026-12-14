using System.Collections.Generic;
using UnityEngine;

namespace FlatWalkthrough
{
    /// <summary>
    /// Creates URP materials from template materials kept in Resources/FlatWalkthrough/Templates
    /// (created by Tools > Flat Walkthrough > Setup). Because the templates live in Resources, their
    /// shader variants (normal map, metallic map, emission, alpha clip, transparency) are always in the build.
    /// </summary>
    public static class MatLib
    {
        const string T = "FlatWalkthrough/Templates/";
        const string TX = "FlatWalkthrough/Textures/";

        static readonly Dictionary<string, Material> templates = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<S, Material> fixedMats = new Dictionary<S, Material>();
        static readonly Dictionary<string, Material> emissive = new Dictionary<string, Material>();
        static readonly List<Material> books = new List<Material>();

        /// <summary>Emissive material groups whose glow changes with the lighting scenario.</summary>
        public static readonly string[] EmissiveGroups = { "Cove", "Downlight", "Lamp", "Pendant", "Mirror" };

        /// <summary>Forget cached materials (the editor calls this before rebuilding the scene).</summary>
        public static void ClearCaches()
        {
            templates.Clear();
            textures.Clear();
            fixedMats.Clear();
            emissive.Clear();
            books.Clear();
        }

        static Material Template(string name)
        {
            Material m;
            if (templates.TryGetValue(name, out m) && m != null) return m;
            m = Resources.Load<Material>(T + name);
            if (m == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                m = new Material(sh);
                Debug.LogWarning("[Flat Walkthrough] Template material '" + name + "' missing. Run Tools > Flat Walkthrough > 1. Setup Project.");
            }
            templates[name] = m;
            return m;
        }

        public static Texture2D Tex(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            Texture2D t;
            if (textures.TryGetValue(name, out t) && t != null) return t;
            t = Resources.Load<Texture2D>(TX + name);
            textures[name] = t;
            return t;
        }

        // ------------------------------------------------------------ PBR

        public static Material NewPBR(string tex, Color tint, float repeatMeters, float smoothMul = 1f, float normalScale = 1f)
        {
            var m = new Material(Template("FlatPBR"));
            SetPBR(m, tex, tint, repeatMeters, smoothMul, normalScale);
            return m;
        }

        public static void SetPBR(Material m, string tex, Color tint, float repeatMeters, float smoothMul = 1f, float normalScale = 1f)
        {
            Texture2D a = null, n = null, k = null;
            if (!string.IsNullOrEmpty(tex))
            {
                a = Tex(tex + "_albedo");
                n = Tex(tex + "_normal");
                k = Tex(tex + "_mask");
            }
            m.SetTexture("_BaseMap", a != null ? a : Texture2D.whiteTexture);
            m.SetTexture("_BumpMap", n != null ? n : Tex("default_normal"));
            m.SetTexture("_MetallicGlossMap", k != null ? k : Tex("default_mask"));
            m.SetFloat("_Smoothness", Mathf.Clamp01(smoothMul));
            m.SetFloat("_BumpScale", normalScale);
            float s = repeatMeters > 0.001f ? 1f / repeatMeters : 1f;
            m.SetTextureScale("_BaseMap", new Vector2(s, s));
            m.SetColor("_BaseColor", tint);
        }

        public static void ApplySurface(Material m, SurfacePreset p, Color tint)
        {
            SetPBR(m, p.tex, p.tintable ? tint : Color.white, p.repeat, p.smooth, p.normal);
        }

        /// <summary>Plain (untextured) finish on the PBR template. smooth is absolute, metal 0 or 1.</summary>
        public static void SetPlain(Material m, Color c, float smooth, float metal)
        {
            m.SetTexture("_BaseMap", Texture2D.whiteTexture);
            m.SetTexture("_BumpMap", Tex("default_normal"));
            m.SetTexture("_MetallicGlossMap", Tex(metal > 0.5f ? "default_mask_metal" : "default_mask"));
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_BumpScale", 1f);
            m.SetColor("_BaseColor", c);
        }

        public static Material NewPlain(Color c, float smooth = 0.3f, float metal = 0f)
        {
            var m = new Material(Template("FlatPBR"));
            SetPlain(m, c, smooth, metal);
            return m;
        }

        public static void ApplyFinish(Material m, Finish f)
        {
            if (string.IsNullOrEmpty(f.tex)) SetPlain(m, f.color, f.smooth, f.metal);
            else SetPBR(m, f.tex, f.color, f.tex == "brushed_metal" ? 0.5f : 1.2f, f.smooth, 0.6f);
        }

        // ------------------------------------------------------------ special

        public static Material NewGlass(Color tint)
        {
            var m = new Material(Template("FlatGlass"));
            m.SetColor("_BaseColor", tint);
            return m;
        }

        public static Material NewClip(Texture2D albedo, Texture2D normal, Color c)
        {
            var m = new Material(Template("FlatClip"));
            if (albedo != null) m.SetTexture("_BaseMap", albedo);
            m.SetTexture("_BumpMap", normal != null ? normal : Tex("default_normal"));
            m.SetColor("_BaseColor", c);
            return m;
        }

        /// <summary>Shared emissive material for a glow group (cove strips, downlights, lamp shades...).</summary>
        public static Material Emissive(string group)
        {
            Material m;
            if (emissive.TryGetValue(group, out m) && m != null) return m;
            m = new Material(Template("FlatEmissive"));
            m.name = "Emissive_" + group;
            Color baseC = group == "Mirror" ? new Color(0.9f, 0.9f, 0.9f) : new Color(1f, 0.95f, 0.85f);
            m.SetColor("_BaseColor", baseC);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            emissive[group] = m;
            SetEmission(group, 1f);
            return m;
        }

        /// <summary>Register a scene material (loaded from the saved scene) as the material of a glow group.</summary>
        public static void RegisterEmissive(string group, Material m)
        {
            if (m != null) emissive[group] = m;
        }

        public static void SetEmission(string group, float intensity)
        {
            Material m;
            if (!emissive.TryGetValue(group, out m) || m == null) return;
            var warm = new Color(1f, 0.78f, 0.52f);
            float k = group == "Cove" ? 8f : group == "Downlight" ? 8f : group == "Mirror" ? 3f : 4f;
            Color e = warm * (k * intensity);
            m.SetColor("_EmissionColor", e);
            // When off, keep the visible surface softly white rather than black.
            m.SetColor("_BaseColor", intensity > 0.01f ? new Color(1f, 0.95f, 0.85f) : new Color(0.9f, 0.9f, 0.88f));
        }

        public static Material ContactShadow
        {
            get { return Template("FlatContactShadow"); }
        }

        public static Material Unlit(Color c)
        {
            var m = new Material(Template("FlatUnlit"));
            m.SetColor("_BaseColor", c);
            return m;
        }

        // ------------------------------------------------------------ fixed palette

        public static Material Fixed(S slot)
        {
            Material m;
            if (fixedMats.TryGetValue(slot, out m) && m != null) return m;
            switch (slot)
            {
                case S.White: m = NewPlain(new Color(0.93f, 0.93f, 0.91f), 0.55f); break;
                case S.Ceramic: m = NewPlain(new Color(0.96f, 0.96f, 0.95f), 0.9f); break;
                case S.Linen: m = NewPBR("linen", new Color(0.95f, 0.93f, 0.89f), 0.4f, 1f, 0.6f); break;
                case S.Dark: m = NewPlain(new Color(0.07f, 0.07f, 0.075f), 0.4f); break;
                case S.Metal: m = NewPBR("brushed_metal", new Color(0.8f, 0.8f, 0.82f), 0.5f, 1f, 0.5f); break;
                case S.Brass: m = NewPBR("brushed_metal", new Color(0.86f, 0.68f, 0.4f), 0.5f, 1f, 0.5f); break;
                case S.Glass: m = NewGlass(new Color(0.85f, 0.92f, 0.95f, 0.18f)); break;
                case S.Stone: m = NewPBR("marble_calacatta", Color.white, 1.2f, 1f, 0.4f); break;
                case S.StoneDark: m = NewPBR("marble_nero", Color.white, 1.2f, 1f, 0.4f); break;
                case S.Green: m = NewPlain(new Color(0.2f, 0.36f, 0.16f), 0.35f); break;
                case S.GreenDark: m = NewPlain(new Color(0.1f, 0.24f, 0.11f), 0.35f); break;
                case S.Trunk: m = NewPBR("oak_grain", new Color(0.4f, 0.3f, 0.22f), 0.5f, 0.5f); break;
                case S.Soil: m = NewPlain(new Color(0.14f, 0.1f, 0.08f), 0.05f); break;
                case S.Light: m = Emissive("Lamp"); break;
                case S.Mirror: m = NewPlain(new Color(0.75f, 0.78f, 0.8f), 0.98f, 1f); break;
                case S.Screen: m = NewPlain(new Color(0.015f, 0.015f, 0.02f), 0.95f); break;
                case S.Frame: m = NewPlain(new Color(0.94f, 0.93f, 0.91f), 0.5f); break;
                case S.Selection: m = Unlit(new Color(0.85f, 0.68f, 0.38f)); break;
                default: m = NewPlain(Color.magenta); break;
            }
            m.name = "Fixed_" + slot;
            fixedMats[slot] = m;
            return m;
        }

        /// <summary>Used when loading a baked scene: reuse its saved fixed materials.</summary>
        public static void RegisterFixed(S slot, Material m)
        {
            if (m != null) fixedMats[slot] = m;
        }

        static readonly Color[] bookColors =
        {
            new Color(0.45f, 0.12f, 0.12f), new Color(0.12f, 0.2f, 0.36f), new Color(0.85f, 0.78f, 0.62f),
            new Color(0.14f, 0.3f, 0.24f), new Color(0.92f, 0.9f, 0.86f), new Color(0.2f, 0.18f, 0.17f),
            new Color(0.72f, 0.45f, 0.25f), new Color(0.5f, 0.5f, 0.52f)
        };

        public static Material Book(int i)
        {
            if (books.Count > 0 && books[0] == null) books.Clear();
            if (books.Count == 0)
                foreach (var c in bookColors) books.Add(NewPlain(c, 0.25f));
            return books[Mathf.Abs(i) % books.Count];
        }
    }
}
