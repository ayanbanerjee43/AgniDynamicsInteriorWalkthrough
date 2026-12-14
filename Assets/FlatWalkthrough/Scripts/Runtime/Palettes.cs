using UnityEngine;

namespace FlatWalkthrough
{
    /// <summary>Material slots used by furniture parts.</summary>
    public enum S
    {
        Primary, PrimaryDark, Secondary,
        White, Linen, Dark, Metal, Brass, Glass, Stone, StoneDark, Green, GreenDark, Trunk, Soil,
        Light, Mirror, Screen, Frame, Selection, Book, Ceramic
    }

    public struct NamedColor
    {
        public string name;
        public Color color;
        public NamedColor(string n, float r, float g, float b) { name = n; color = new Color(r, g, b, 1f); }
    }

    /// <summary>A surface finish built from one of the PBR texture sets in Resources/FlatWalkthrough/Textures.</summary>
    public class SurfacePreset
    {
        public string name;
        public string tex;          // texture set name (tex_albedo / tex_normal / tex_mask)
        public float repeat;        // metres per texture repeat
        public Color tint;          // default tint
        public float smooth = 1f;   // multiplier for the mask smoothness
        public float normal = 1f;   // normal strength
        public bool tintable = true;

        public SurfacePreset(string n, string t, float rep, Color c, float sm = 1f, float nm = 1f, bool tintable = true)
        {
            name = n; tex = t; repeat = rep; tint = c; smooth = sm; normal = nm; this.tintable = tintable;
        }
    }

    public struct Finish
    {
        public string name;
        public string tex;   // "" = plain
        public Color color;
        public float smooth;
        public float metal;
        public Finish(string n, string t, Color c, float s, float m) { name = n; tex = t; color = c; smooth = s; metal = m; }
    }

    public static class Palettes
    {
        static Color C(float r, float g, float b) { return new Color(r, g, b, 1f); }

        public static readonly SurfacePreset[] Floors =
        {
            new SurfacePreset("Oak Herringbone", "oak_herringbone", 1.08f, C(0.80f, 0.62f, 0.45f), 1f, 1f),
            new SurfacePreset("Walnut Planks", "wide_planks", 1.2f, C(0.50f, 0.34f, 0.24f), 1f, 1f),
            new SurfacePreset("Calacatta Marble", "marble_calacatta", 1.6f, C(1f, 1f, 1f), 1f, 0.5f),
            new SurfacePreset("Nero Marble", "marble_nero", 1.6f, C(1f, 1f, 1f), 1f, 0.5f),
            new SurfacePreset("Terrazzo", "terrazzo", 1.0f, C(1f, 1f, 1f), 1f, 0.6f),
            new SurfacePreset("Stone Porcelain", "porcelain", 1.2f, C(1f, 1f, 1f), 1f, 1f),
            new SurfacePreset("Microcement", "microcement", 2.0f, C(0.95f, 0.92f, 0.88f), 1f, 1f),
            new SurfacePreset("Wool Carpet", "wool_carpet", 0.8f, C(0.86f, 0.82f, 0.76f), 1f, 1f),
        };

        public static readonly SurfacePreset[] Walls =
        {
            new SurfacePreset("Matte Paint", "plaster", 1.5f, C(0.94f, 0.92f, 0.88f), 1f, 0.6f),
            new SurfacePreset("Venetian Plaster", "venetian_plaster", 2.2f, C(0.93f, 0.89f, 0.83f), 1f, 1f),
            new SurfacePreset("Fluted Panels", "fluted_panel", 0.6f, C(0.92f, 0.9f, 0.86f), 1f, 1f),
            new SurfacePreset("Wood Slats", "wood_slats", 0.6f, C(0.55f, 0.38f, 0.26f), 1f, 1f),
            new SurfacePreset("Calacatta Marble", "marble_calacatta", 1.8f, C(1f, 1f, 1f), 1f, 0.4f),
            new SurfacePreset("Nero Marble", "marble_nero", 1.8f, C(1f, 1f, 1f), 1f, 0.4f),
            new SurfacePreset("White Brick", "brick_white", 1.0f, C(1f, 1f, 1f), 1f, 1f),
            new SurfacePreset("Gloss Tiles", "gloss_tile", 0.6f, C(0.95f, 0.95f, 0.93f), 1f, 1f),
            new SurfacePreset("Deco Wallpaper", "deco_wallpaper", 0.8f, C(1f, 1f, 1f), 1f, 1f, false),
        };

        public static readonly NamedColor[] WallColors =
        {
            new NamedColor("Gallery White", 0.95f, 0.94f, 0.92f),
            new NamedColor("Ivory", 0.95f, 0.92f, 0.85f),
            new NamedColor("Warm Sand", 0.88f, 0.8f, 0.68f),
            new NamedColor("Greige", 0.78f, 0.74f, 0.68f),
            new NamedColor("Taupe", 0.62f, 0.56f, 0.5f),
            new NamedColor("Sage", 0.66f, 0.72f, 0.62f),
            new NamedColor("Eucalyptus", 0.45f, 0.55f, 0.5f),
            new NamedColor("Powder Blue", 0.72f, 0.8f, 0.86f),
            new NamedColor("Dusty Rose", 0.86f, 0.7f, 0.68f),
            new NamedColor("Terracotta", 0.74f, 0.45f, 0.34f),
            new NamedColor("Ochre", 0.8f, 0.62f, 0.32f),
            new NamedColor("Deep Teal", 0.16f, 0.33f, 0.35f),
            new NamedColor("Midnight", 0.15f, 0.18f, 0.26f),
            new NamedColor("Charcoal", 0.22f, 0.22f, 0.23f),
        };

        public static readonly NamedColor[] FloorTints =
        {
            new NamedColor("Natural", 1f, 1f, 1f),
            new NamedColor("Light Oak", 0.88f, 0.72f, 0.54f),
            new NamedColor("Honey Oak", 0.80f, 0.62f, 0.45f),
            new NamedColor("Smoked Oak", 0.6f, 0.47f, 0.36f),
            new NamedColor("Walnut", 0.5f, 0.34f, 0.24f),
            new NamedColor("Ebony", 0.25f, 0.2f, 0.17f),
            new NamedColor("Whitewash", 0.92f, 0.88f, 0.82f),
            new NamedColor("Ash Grey", 0.7f, 0.68f, 0.64f),
            new NamedColor("Warm Grey", 0.78f, 0.74f, 0.68f),
            new NamedColor("Slate", 0.45f, 0.47f, 0.5f),
            new NamedColor("Sand", 0.9f, 0.84f, 0.74f),
            new NamedColor("Blush", 0.95f, 0.85f, 0.8f),
            new NamedColor("Sage", 0.78f, 0.84f, 0.76f),
            new NamedColor("Charcoal", 0.3f, 0.3f, 0.31f),
        };

        public static readonly NamedColor[] Fabrics =
        {
            new NamedColor("Ivory Boucle", 0.93f, 0.9f, 0.84f),
            new NamedColor("Oatmeal", 0.82f, 0.75f, 0.64f),
            new NamedColor("Stone Grey", 0.58f, 0.57f, 0.55f),
            new NamedColor("Charcoal", 0.2f, 0.2f, 0.22f),
            new NamedColor("Cognac", 0.6f, 0.34f, 0.18f),
            new NamedColor("Camel", 0.74f, 0.55f, 0.36f),
            new NamedColor("Rust", 0.66f, 0.3f, 0.2f),
            new NamedColor("Mustard", 0.84f, 0.62f, 0.2f),
            new NamedColor("Olive", 0.42f, 0.45f, 0.26f),
            new NamedColor("Emerald", 0.08f, 0.34f, 0.26f),
            new NamedColor("Peacock", 0.05f, 0.3f, 0.34f),
            new NamedColor("Navy", 0.12f, 0.17f, 0.32f),
            new NamedColor("Blush", 0.88f, 0.64f, 0.62f),
            new NamedColor("Bordeaux", 0.4f, 0.1f, 0.14f),
        };

        public static readonly Finish[] Finishes =
        {
            new Finish("Natural Oak", "oak_grain", C(0.85f, 0.68f, 0.5f), 0.9f, 0f),
            new Finish("Walnut", "oak_grain", C(0.46f, 0.3f, 0.2f), 0.95f, 0f),
            new Finish("Smoked Oak", "oak_grain", C(0.58f, 0.45f, 0.35f), 0.9f, 0f),
            new Finish("Ebony", "oak_grain", C(0.18f, 0.15f, 0.13f), 1f, 0f),
            new Finish("White Lacquer", "", C(0.93f, 0.92f, 0.9f), 0.75f, 0f),
            new Finish("Matte Black", "", C(0.06f, 0.06f, 0.065f), 0.3f, 0f),
            new Finish("Brushed Brass", "brushed_metal", C(0.86f, 0.68f, 0.4f), 1f, 1f),
            new Finish("Brushed Steel", "brushed_metal", C(0.8f, 0.8f, 0.82f), 1f, 1f),
        };

        public static Color Darken(Color c, float f) { return new Color(c.r * f, c.g * f, c.b * f, 1f); }

        public static bool Same(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f;
        }

        public static string[] Names(SurfacePreset[] p)
        {
            var n = new string[p.Length];
            for (int i = 0; i < p.Length; i++) n[i] = p[i].name;
            return n;
        }
    }
}
