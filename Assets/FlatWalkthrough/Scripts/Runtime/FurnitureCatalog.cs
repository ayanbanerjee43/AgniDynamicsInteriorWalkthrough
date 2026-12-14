using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlatWalkthrough
{
    public class FurnitureDef
    {
        public string id;
        public string name;
        public string room;                 // grouping in the "Add" list ("" = not addable)
        public string[] variants;
        public bool hasPrimary = true;
        public string primaryTex = "fabric_weave";
        public float primaryRepeat = 0.35f;
        public string primaryLabel = "Upholstery";
        public string[] variantTex;         // optional: primary texture per variant (rugs)
        public bool hasSecondary = true;
        public string secondaryLabel = "Wood / metal finish";
        public Color defaultColor = new Color(0.82f, 0.75f, 0.64f);
        public int defaultFinish;
        public bool contactShadow = true;
        public Action<int, FurnitureBuilder> build;
    }

    /// <summary>
    /// All furniture: real models (Khronos sample assets, see CREDITS.md) mixed with detailed procedural
    /// pieces built from rounded boxes. Convention: +Z = front, back against the wall is -Z, Y=0 is the floor.
    /// Add your own pieces by adding a FurnitureDef; use b.Model("Name", ...) for imported models.
    /// </summary>
    public static class FurnitureCatalog
    {
        static List<FurnitureDef> all;

        public static List<FurnitureDef> All { get { if (all == null) Create(); return all; } }

        public static FurnitureDef Get(string id)
        {
            foreach (var d in All) if (d.id == id) return d;
            return null;
        }

        static Color C(float r, float g, float b) { return new Color(r, g, b, 1f); }

        static void Create()
        {
            var F = Palettes.Fabrics;
            all = new List<FurnitureDef>
            {
                // ---------------- living
                new FurnitureDef { id = "sofa", name = "Sofa", room = "Living",
                    variants = new[] { "Velvet Sofa", "Chesterfield Leather", "Boucle Curve" },
                    primaryTex = "velvet", defaultColor = F[9].color, defaultFinish = 6, build = Sofa },
                new FurnitureDef { id = "armchair", name = "Armchair", room = "Living",
                    variants = new[] { "Velvet Lounge Chair", "Boucle Swivel", "Wingback" },
                    primaryTex = "fabric_weave", defaultColor = F[5].color, defaultFinish = 1, build = Armchair },
                new FurnitureDef { id = "coffeetable", name = "Coffee Table", room = "Living",
                    variants = new[] { "Marble Nest", "Stone Block", "Glass & Brass" },
                    hasPrimary = false, defaultFinish = 6, build = CoffeeTable },
                new FurnitureDef { id = "sidetable", name = "Side Table", room = "Living",
                    variants = new[] { "Marble Pedestal", "Brass Drum" },
                    hasPrimary = false, defaultFinish = 6, build = SideTable },
                new FurnitureDef { id = "tvunit", name = "Media Console", room = "Living",
                    variants = new[] { "Floating Console", "Fluted Sideboard" },
                    primaryTex = "fluted_panel", primaryRepeat = 0.6f, primaryLabel = "Door colour",
                    defaultColor = C(0.9f, 0.88f, 0.84f), defaultFinish = 1, build = TvUnit },
                new FurnitureDef { id = "dining", name = "Dining Set", room = "Living",
                    variants = new[] { "Marble Oval 6-Seater", "Walnut 6-Seater", "Round 4-Seater" },
                    primaryTex = "fabric_weave", primaryLabel = "Chair upholstery",
                    defaultColor = F[1].color, defaultFinish = 1, build = Dining },
                new FurnitureDef { id = "console", name = "Console Table", room = "Living",
                    variants = new[] { "Marble & Brass", "Fluted Oak" },
                    primaryTex = "fluted_panel", primaryRepeat = 0.6f, primaryLabel = "Panel colour",
                    defaultColor = C(0.9f, 0.88f, 0.84f), defaultFinish = 6, build = Console },
                new FurnitureDef { id = "rug", name = "Rug", room = "Decor",
                    variants = new[] { "Abstract", "Art Deco", "Kilim" },
                    variantTex = new[] { "rug_abstract", "rug_deco", "rug_kilim" },
                    primaryLabel = "Rug tint", hasSecondary = false, contactShadow = false,
                    defaultColor = Color.white, build = Rug },
                new FurnitureDef { id = "plant", name = "Plant", room = "Decor",
                    variants = new[] { "Fiddle Leaf", "Olive Tree", "Snake Plant" },
                    primaryTex = "", primaryLabel = "Planter colour", hasSecondary = false,
                    defaultColor = C(0.88f, 0.86f, 0.82f), build = Plant },
                new FurnitureDef { id = "floorlamp", name = "Floor Lamp", room = "Decor",
                    variants = new[] { "Arc Lamp", "Tripod Lamp" },
                    primaryTex = "linen", primaryRepeat = 0.3f, primaryLabel = "Shade colour",
                    defaultColor = C(0.95f, 0.92f, 0.86f), defaultFinish = 6, build = FloorLamp },
                new FurnitureDef { id = "sconce", name = "Wall Sconce", room = "Decor",
                    variants = new[] { "Barn Sconce" }, hasPrimary = false, contactShadow = false,
                    secondaryLabel = "Metal finish", defaultFinish = 6, build = Sconce },
                new FurnitureDef { id = "bookshelf", name = "Shelving", room = "Decor",
                    variants = new[] { "Brass Etagere", "Walnut Wall Shelf" },
                    primaryTex = "", primaryLabel = "Accent colour",
                    defaultColor = C(0.88f, 0.86f, 0.82f), defaultFinish = 6, build = Bookshelf },
                // ---------------- bedroom
                new FurnitureDef { id = "bed", name = "Bed", room = "Bedroom",
                    variants = new[] { "Channel Tufted King", "Walnut Platform", "Brass Canopy" },
                    primaryTex = "velvet", primaryLabel = "Upholstery / throw",
                    defaultColor = F[1].color, defaultFinish = 1, build = Bed },
                new FurnitureDef { id = "nightstand", name = "Nightstand", room = "Bedroom",
                    variants = new[] { "Fluted Drawer", "Marble Drum" },
                    primaryTex = "fluted_panel", primaryRepeat = 0.6f, primaryLabel = "Front colour",
                    defaultColor = C(0.9f, 0.88f, 0.84f), defaultFinish = 1, build = Nightstand },
                new FurnitureDef { id = "wardrobe", name = "Wardrobe", room = "Bedroom",
                    variants = new[] { "Fluted 3-Door", "Mirror Sliding" },
                    primaryTex = "fluted_panel", primaryRepeat = 0.6f, primaryLabel = "Door colour",
                    defaultColor = C(0.9f, 0.88f, 0.84f), defaultFinish = 6, build = Wardrobe },
                new FurnitureDef { id = "desk", name = "Desk", room = "Bedroom",
                    variants = new[] { "Writing Desk", "Floating Desk" },
                    primaryTex = "leather", primaryLabel = "Chair upholstery",
                    defaultColor = F[4].color, defaultFinish = 1, build = Desk },
                // ---------------- kitchen / bath (fixed, baked into the lightmaps)
                new FurnitureDef { id = "kitchen", name = "Kitchen", room = "",
                    variants = new[] { "L-Shape + Island", "Galley" },
                    primaryTex = "", primaryLabel = "Cabinet colour", secondaryLabel = "Handle finish",
                    defaultColor = C(0.2f, 0.27f, 0.24f), defaultFinish = 6, contactShadow = false, build = Kitchen },
                new FurnitureDef { id = "vanity", name = "Vanity", room = "",
                    variants = new[] { "Floating Walnut" }, primaryTex = "", primaryLabel = "Cabinet colour",
                    secondaryLabel = "Tap finish", defaultColor = C(0.42f, 0.29f, 0.2f), defaultFinish = 5,
                    contactShadow = false, build = Vanity },
                new FurnitureDef { id = "toilet", name = "WC", room = "", variants = new[] { "Wall Hung" },
                    hasPrimary = false, secondaryLabel = "Flush plate", defaultFinish = 5, contactShadow = false, build = Toilet },
                new FurnitureDef { id = "shower", name = "Shower", room = "", variants = new[] { "Walk-in" },
                    hasPrimary = false, secondaryLabel = "Fitting finish", defaultFinish = 5, contactShadow = false, build = Shower },
            };
        }

        // ============================================================ helpers

        static void Legs(FurnitureBuilder b, S s, float hx, float hz, float h, float t)
        {
            b.Box(s, -hx, 0f, -hz, t, h, t);
            b.Box(s, hx, 0f, -hz, t, h, t);
            b.Box(s, -hx, 0f, hz, t, h, t);
            b.Box(s, hx, 0f, hz, t, h, t);
        }

        static void TaperLegs(FurnitureBuilder b, S s, float hx, float hz, float h, float splay = 0.03f, float d = 0.035f)
        {
            foreach (float x in new[] { -hx, hx })
                foreach (float z in new[] { -hz, hz })
                    b.CylBetween(s, new Vector3(x + Mathf.Sign(x) * splay, 0f, z + Mathf.Sign(z) * splay), new Vector3(x, h, z), d);
        }

        static void TableLamp(FurnitureBuilder b, float x, float y, float z, float scale = 1f)
        {
            b.CylE(S.Ceramic, x, y, z, 0.16f * scale, 0.04f * scale, 0.16f * scale);
            b.Sphere(S.Ceramic, new Vector3(x, y + 0.14f * scale, z), new Vector3(0.2f, 0.22f, 0.2f) * scale);
            b.Cyl(S.Brass, x, y + 0.24f * scale, z, 0.015f, 0.12f * scale);
            b.Cyl(S.Light, x, y + 0.32f * scale, z, 0.3f * scale, 0.2f * scale);
            b.LampLight(new Vector3(x, y + 0.4f * scale, z), 2.4f, 0.7f);
        }

        static void Books(FurnitureBuilder b, float x, float y, float z, int n, float rotY = 0f)
        {
            float yy = y;
            for (int i = 0; i < n; i++)
            {
                float t = 0.03f + (i % 2) * 0.012f;
                b.Box(S.Book, x, yy, z, 0.26f - i * 0.02f, t, 0.19f - i * 0.01f, rotY + i * 7f);
                yy += t;
            }
        }

        // ============================================================ living

        static void Sofa(int v, FurnitureBuilder b)
        {
            if (v == 0) { b.Model("GlamVelvetSofa", Vector3.zero); return; }
            if (v == 1) { b.Model("SheenWoodLeatherSofa", Vector3.zero, 0f, 0.92f); return; }
            // Boucle curve sectional 2.6 m
            b.Box(S.Secondary, 0f, 0f, 0f, 2.4f, 0.07f, 0.8f);
            b.RBox(S.Primary, 0f, 0.07f, 0f, 2.6f, 0.3f, 1.0f, 0.09f);
            b.RBox(S.Primary, -0.63f, 0.36f, 0.09f, 1.24f, 0.17f, 0.8f, 0.08f);
            b.RBox(S.Primary, 0.63f, 0.36f, 0.09f, 1.24f, 0.17f, 0.8f, 0.08f);
            b.RBox(S.Primary, 0f, 0.3f, -0.37f, 2.6f, 0.52f, 0.26f, 0.13f);
            b.RBox(S.Primary, -1.19f, 0.07f, 0.02f, 0.26f, 0.56f, 0.96f, 0.12f);
            b.RBox(S.Primary, 1.19f, 0.07f, 0.02f, 0.26f, 0.56f, 0.96f, 0.12f);
            b.RBoxR(S.PrimaryDark, new Vector3(-0.78f, 0.7f, -0.14f), new Vector3(0.46f, 0.42f, 0.14f), 0.06f, new Vector3(-12f, 12f, 0f));
            b.RBoxR(S.PrimaryDark, new Vector3(0.78f, 0.7f, -0.14f), new Vector3(0.46f, 0.42f, 0.14f), 0.06f, new Vector3(-12f, -12f, 0f));
        }

        static void Armchair(int v, FurnitureBuilder b)
        {
            if (v == 0) { b.Model("SheenChair", Vector3.zero, 0f, 1.08f); return; }
            if (v == 1)
            {
                b.Cyl(S.Secondary, 0f, 0f, 0f, 0.5f, 0.04f);
                b.Cyl(S.Secondary, 0f, 0.04f, 0f, 0.1f, 0.12f);
                b.RBox(S.Primary, 0f, 0.16f, 0.02f, 0.82f, 0.26f, 0.8f, 0.12f);
                b.RBox(S.Primary, 0f, 0.4f, 0.08f, 0.62f, 0.12f, 0.6f, 0.06f);
                for (int i = -3; i <= 3; i++)
                {
                    float a = i * 26f * Mathf.Deg2Rad;
                    var p = new Vector3(Mathf.Sin(a) * 0.32f, 0.58f, -Mathf.Cos(a) * 0.32f + 0.04f);
                    b.RBoxR(S.Primary, p, new Vector3(0.2f, 0.4f, 0.16f), 0.07f, new Vector3(0f, -i * 26f, 0f));
                }
                return;
            }
            TaperLegs(b, S.Secondary, 0.3f, 0.27f, 0.22f, 0.02f, 0.04f);
            b.RBox(S.Primary, 0f, 0.22f, 0.02f, 0.82f, 0.2f, 0.78f, 0.06f);
            b.RBox(S.Primary, 0f, 0.4f, 0.06f, 0.62f, 0.12f, 0.62f, 0.05f);
            b.RBox(S.Primary, 0f, 0.4f, -0.31f, 0.82f, 0.74f, 0.16f, 0.07f);
            b.RBoxR(S.Primary, new Vector3(-0.37f, 0.92f, -0.17f), new Vector3(0.1f, 0.4f, 0.32f), 0.045f, new Vector3(0f, -15f, 0f));
            b.RBoxR(S.Primary, new Vector3(0.37f, 0.92f, -0.17f), new Vector3(0.1f, 0.4f, 0.32f), 0.045f, new Vector3(0f, 15f, 0f));
            b.RBox(S.Primary, -0.37f, 0.4f, 0.02f, 0.1f, 0.3f, 0.72f, 0.045f);
            b.RBox(S.Primary, 0.37f, 0.4f, 0.02f, 0.1f, 0.3f, 0.72f, 0.045f);
        }

        static void CoffeeTable(int v, FurnitureBuilder b)
        {
            if (v == 0)
            {
                b.Cyl(S.Secondary, 0f, 0f, 0f, 0.62f, 0.04f);
                b.Cyl(S.Secondary, 0f, 0.04f, 0f, 0.5f, 0.3f);
                b.Cyl(S.Stone, 0f, 0.34f, 0f, 0.92f, 0.035f);
                b.Cyl(S.Stone, 0.52f, 0.27f, 0.32f, 0.56f, 0.03f);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 120f * Mathf.Deg2Rad;
                    b.Cyl(S.Secondary, 0.52f + Mathf.Cos(a) * 0.22f, 0f, 0.32f + Mathf.Sin(a) * 0.22f, 0.025f, 0.27f);
                }
                b.Model("GlassVaseFlowers", new Vector3(-0.12f, 0.375f, -0.05f), 20f, 1.2f);
                Books(b, 0.18f, 0.375f, 0.12f, 3, 15f);
            }
            else if (v == 1)
            {
                b.RBox(S.Stone, 0f, 0f, 0f, 1.2f, 0.34f, 0.7f, 0.03f);
                b.Model("GlassVaseFlowers", new Vector3(-0.25f, 0.34f, 0f), 0f, 1.2f);
                Books(b, 0.3f, 0.34f, 0.05f, 2, -10f);
            }
            else
            {
                foreach (float x in new[] { -0.56f, 0.56f })
                    foreach (float z in new[] { -0.28f, 0.28f })
                        b.Box(S.Secondary, x, 0f, z, 0.025f, 0.4f, 0.025f);
                b.Box(S.Secondary, 0f, 0.38f, -0.28f, 1.14f, 0.02f, 0.025f);
                b.Box(S.Secondary, 0f, 0.38f, 0.28f, 1.14f, 0.02f, 0.025f);
                b.Box(S.Secondary, -0.56f, 0.38f, 0f, 0.025f, 0.02f, 0.58f);
                b.Box(S.Secondary, 0.56f, 0.38f, 0f, 0.025f, 0.02f, 0.58f);
                b.Box(S.Glass, 0f, 0.4f, 0f, 1.2f, 0.012f, 0.64f);
                b.Box(S.StoneDark, 0f, 0.1f, 0f, 1.12f, 0.02f, 0.56f);
                b.Model("GlassVaseFlowers", new Vector3(0.2f, 0.412f, 0f), 0f, 1.2f);
            }
        }

        static void SideTable(int v, FurnitureBuilder b)
        {
            if (v == 0)
            {
                b.Cyl(S.Stone, 0f, 0f, 0f, 0.36f, 0.03f);
                b.Cyl(S.Stone, 0f, 0.03f, 0f, 0.14f, 0.49f);
                b.Cyl(S.Stone, 0f, 0.52f, 0f, 0.46f, 0.03f);
            }
            else
            {
                b.Cyl(S.Secondary, 0f, 0f, 0f, 0.44f, 0.5f);
                b.Cyl(S.StoneDark, 0f, 0.5f, 0f, 0.46f, 0.03f);
            }
            TableLamp(b, 0f, 0.55f, 0f, 0.9f);
        }

        static void TvUnit(int v, FurnitureBuilder b)
        {
            if (v == 0)
            {
                b.RBox(S.Secondary, 0f, 0.28f, 0f, 2.2f, 0.36f, 0.42f, 0.012f);
                for (int i = 0; i < 4; i++)
                    b.RBox(S.Primary, -0.825f + i * 0.55f, 0.3f, 0.21f, 0.53f, 0.32f, 0.02f, 0.006f);
            }
            else
            {
                b.Box(S.Secondary, -0.95f, 0f, 0f, 0.05f, 0.12f, 0.38f);
                b.Box(S.Secondary, 0.95f, 0f, 0f, 0.05f, 0.12f, 0.38f);
                b.RBox(S.Secondary, 0f, 0.12f, 0f, 2.1f, 0.6f, 0.45f, 0.012f);
                for (int i = 0; i < 3; i++)
                    b.RBox(S.Primary, -0.68f + i * 0.68f, 0.15f, 0.225f, 0.66f, 0.54f, 0.02f, 0.006f);
            }
            float top = v == 0 ? 0.64f : 0.72f;
            // 65" TV on the wall + soundbar
            b.RBox(S.Dark, 0f, 1.05f, -0.17f, 1.46f, 0.84f, 0.035f, 0.008f);
            b.Box(S.Screen, 0f, 1.06f, -0.152f, 1.43f, 0.81f, 0.002f);
            b.RBox(S.Dark, 0f, top, -0.05f, 0.9f, 0.07f, 0.1f, 0.03f);
            b.Model("GlassVaseFlowers", new Vector3(0.75f, top, 0.02f), 0f, 1.2f);
            Books(b, -0.8f, top, 0.02f, 3, 8f);
            b.Sphere(S.Brass, new Vector3(-0.55f, top + 0.06f, 0.02f), new Vector3(0.12f, 0.12f, 0.12f));
        }

        static void DiningChair(FurnitureBuilder b, float x, float z, float rot)
        {
            b.Push(x, z, rot);
            foreach (float sx in new[] { -0.18f, 0.18f })
            {
                b.CylBetween(S.Secondary, new Vector3(sx * 1.1f, 0f, 0.2f), new Vector3(sx, 0.42f, 0.17f), 0.03f);
                b.CylBetween(S.Secondary, new Vector3(sx * 1.1f, 0f, -0.22f), new Vector3(sx, 0.42f, -0.17f), 0.03f);
            }
            b.RBox(S.Primary, 0f, 0.4f, 0f, 0.48f, 0.09f, 0.47f, 0.035f);
            for (int i = -2; i <= 2; i++)
            {
                float a = i * 18f * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Sin(a) * 0.3f, 0.66f, -Mathf.Cos(a) * 0.3f + 0.08f);
                b.RBoxR(S.Primary, p, new Vector3(0.13f, 0.34f, 0.06f), 0.025f, new Vector3(-8f, -i * 18f, 0f));
            }
            b.Pop();
        }

        static void Dining(int v, FurnitureBuilder b)
        {
            if (v == 0)
            {
                b.CylE(S.Stone, 0f, 0.72f, 0f, 2.0f, 0.035f, 1.0f);
                foreach (float x in new[] { -0.5f, 0.5f })
                {
                    b.CylE(S.Secondary, x, 0f, 0f, 0.42f, 0.03f, 0.3f);
                    b.CylE(S.Secondary, x, 0.03f, 0f, 0.26f, 0.69f, 0.16f);
                }
            }
            else if (v == 1)
            {
                b.RBox(S.Secondary, 0f, 0.71f, 0f, 2.0f, 0.045f, 0.95f, 0.012f);
                foreach (float x in new[] { -0.85f, 0.85f })
                    foreach (float z in new[] { -0.36f, 0.36f })
                        b.CylBetween(S.Secondary, new Vector3(x * 1.03f, 0f, z * 1.05f), new Vector3(x, 0.71f, z), 0.06f);
            }
            else
            {
                b.Cyl(S.Secondary, 0f, 0f, 0f, 0.56f, 0.04f);
                b.Cyl(S.Secondary, 0f, 0.04f, 0f, 0.3f, 0.68f);
                b.Cyl(S.Stone, 0f, 0.72f, 0f, 1.2f, 0.035f);
            }
            float top = v == 1 ? 0.755f : 0.755f;
            if (v == 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    b.Push(0f, 0f, i * 90f + 45f);
                    DiningChair(b, 0f, -0.74f, 0f);
                    b.Pop();
                }
            }
            else
            {
                float hz = v == 0 ? 0.62f : 0.6f;
                foreach (float x in new[] { -0.6f, 0f, 0.6f })
                {
                    DiningChair(b, x, -hz, 0f);
                    DiningChair(b, x, hz, 180f);
                }
            }
            b.Model("GlassVaseFlowers", new Vector3(-0.06f, top, 0f), 30f, 1.3f);
            b.Cyl(S.Brass, 0.3f, top, 0.05f, 0.08f, 0.02f);
            b.Cyl(S.White, 0.3f, top + 0.02f, 0.05f, 0.05f, 0.2f);
        }

        static void Console(int v, FurnitureBuilder b)
        {
            if (v == 0)
            {
                foreach (float x in new[] { -0.6f, 0.6f })
                {
                    b.Box(S.Secondary, x, 0f, -0.12f, 0.03f, 0.8f, 0.03f);
                    b.Box(S.Secondary, x, 0f, 0.12f, 0.03f, 0.8f, 0.03f);
                }
                b.Box(S.Secondary, 0f, 0.12f, 0f, 1.24f, 0.02f, 0.3f);
                b.RBox(S.Stone, 0f, 0.8f, 0f, 1.35f, 0.04f, 0.36f, 0.008f);
            }
            else
            {
                b.RBox(S.Secondary, 0f, 0f, 0f, 1.3f, 0.82f, 0.36f, 0.01f);
                b.RBox(S.Primary, 0f, 0.05f, 0.181f, 1.24f, 0.72f, 0.02f, 0.005f);
            }
            float top = v == 0 ? 0.84f : 0.82f;
            TableLamp(b, -0.45f, top, 0f, 1f);
            b.Model("GlassVaseFlowers", new Vector3(0.3f, top, 0f), 0f, 1.3f);
            Books(b, 0.0f, top, 0.02f, 2, 0f);
        }

        static void Rug(int v, FurnitureBuilder b)
        {
            // texture comes from the variant; geometry: soft-edged slab
            b.RBox(S.Primary, 0f, 0f, 0f, 3.0f, 0.014f, 2.2f, 0.006f);
        }

        static void Plant(int v, FurnitureBuilder b)
        {
            if (v == 0) { b.Model("DiffuseTransmissionPlant", Vector3.zero); return; }
            if (v == 1)
            {
                b.RBox(S.Primary, 0f, 0f, 0f, 0.5f, 0.5f, 0.5f, 0.04f);
                b.Box(S.Soil, 0f, 0.47f, 0f, 0.44f, 0.04f, 0.44f);
                Vector3 p = new Vector3(0f, 0.5f, 0f);
                var rnd = new System.Random(11);
                Vector3 prev = p;
                for (int i = 0; i < 5; i++)
                {
                    var n = prev + new Vector3(((float)rnd.NextDouble() - 0.5f) * 0.12f, 0.24f, ((float)rnd.NextDouble() - 0.5f) * 0.12f);
                    b.CylBetween(S.Trunk, prev, n, 0.06f - i * 0.006f);
                    prev = n;
                }
                for (int i = 0; i < 26; i++)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                    float r = 0.1f + (float)rnd.NextDouble() * 0.38f;
                    float h = 1.35f + (float)rnd.NextDouble() * 0.6f;
                    float s = 0.18f + (float)rnd.NextDouble() * 0.16f;
                    b.Sphere(i % 3 == 0 ? S.GreenDark : S.Green, new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r), new Vector3(s, s * 0.8f, s));
                }
                return;
            }
            b.Cyl(S.Primary, 0f, 0f, 0f, 0.36f, 0.4f);
            b.Cyl(S.Soil, 0f, 0.38f, 0f, 0.32f, 0.03f);
            var rr = new System.Random(3);
            for (int i = 0; i < 11; i++)
            {
                float x = ((float)rr.NextDouble() - 0.5f) * 0.16f;
                float z = ((float)rr.NextDouble() - 0.5f) * 0.16f;
                float h = 0.5f + (float)rr.NextDouble() * 0.4f;
                b.BoxR(i % 2 == 0 ? S.GreenDark : S.Green, new Vector3(x, 0.4f + h * 0.5f, z), new Vector3(0.07f, h, 0.012f),
                    new Vector3(((float)rr.NextDouble() - 0.5f) * 14f, (float)rr.NextDouble() * 180f, ((float)rr.NextDouble() - 0.5f) * 14f));
            }
        }

        static void FloorLamp(int v, FurnitureBuilder b)
        {
            if (v == 0)
            {
                b.Model("LightsPunctualLamp", Vector3.zero);
                b.LampLight(new Vector3(0.1f, 1.15f, 0f), 3.2f, 1.0f);
                return;
            }
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                b.CylBetween(S.Secondary, new Vector3(Mathf.Cos(a) * 0.3f, 0f, Mathf.Sin(a) * 0.3f), new Vector3(0f, 1.25f, 0f), 0.028f);
            }
            b.Cyl(S.Primary, 0f, 1.2f, 0f, 0.5f, 0.36f);
            b.Cyl(S.Light, 0f, 1.21f, 0f, 0.46f, 0.01f);
            b.LampLight(new Vector3(0f, 1.3f, 0f), 3f, 0.9f);
        }

        static void Sconce(int v, FurnitureBuilder b)
        {
            b.Model("AnisotropyBarnLamp", new Vector3(0f, 1.55f, 0f), 0f, 1.4f);
            b.LampLight(new Vector3(0f, 1.35f, 0.2f), 2.2f, 0.6f);
        }

        static void Bookshelf(int v, FurnitureBuilder b)
        {
            if (v == 0)
            {
                foreach (float x in new[] { -0.5f, 0.5f })
                    foreach (float z in new[] { -0.17f, 0.17f })
                        b.Box(S.Secondary, x, 0f, z, 0.025f, 1.9f, 0.025f);
                float[] ys = { 0.05f, 0.5f, 0.95f, 1.4f, 1.85f };
                foreach (float y in ys) b.RBox(S.StoneDark, 0f, y, 0f, 1.04f, 0.03f, 0.37f, 0.005f);
                var rnd = new System.Random(5);
                for (int s = 0; s < 4; s++)
                {
                    float y0 = ys[s] + 0.03f;
                    float x = -0.44f;
                    float limit = s % 2 == 0 ? 0.0f : 0.15f;
                    while (x < limit)
                    {
                        float w = 0.03f + (float)rnd.NextDouble() * 0.035f;
                        float h = 0.22f + (float)rnd.NextDouble() * 0.09f;
                        b.Box(S.Book, x + w * 0.5f, y0, 0f, w, h, 0.22f);
                        x += w + 0.004f;
                    }
                    if (s == 0) b.Model("GlassVaseFlowers", new Vector3(0.25f, y0, 0f), 0f, 1.2f);
                    if (s == 1) b.Sphere(S.Primary, new Vector3(0.32f, y0 + 0.1f, 0f), new Vector3(0.2f, 0.2f, 0.2f));
                    if (s == 2) b.Cyl(S.Primary, 0.25f, y0, 0f, 0.14f, 0.26f);
                    if (s == 3) Books(b, 0.25f, y0, 0f, 3, 10f);
                }
            }
            else
            {
                foreach (float y in new[] { 0.9f, 1.3f, 1.7f })
                    b.RBox(S.Secondary, 0f, y, -0.12f, 1.4f, 0.04f, 0.26f, 0.008f);
                for (int i = 0; i < 9; i++) b.Box(S.Book, -0.6f + i * 0.045f, 0.94f, -0.12f, 0.04f, 0.24f + (i % 3) * 0.02f, 0.18f);
                b.Model("GlassVaseFlowers", new Vector3(0.35f, 1.34f, -0.12f), 0f, 1.2f);
                b.Cyl(S.Primary, -0.3f, 1.34f, -0.12f, 0.14f, 0.22f);
                b.Sphere(S.Brass, new Vector3(0.4f, 1.8f, -0.12f), new Vector3(0.14f, 0.14f, 0.14f));
                Books(b, -0.4f, 1.74f, -0.12f, 3, 5f);
            }
        }

        // ============================================================ bedroom

        static void Bedding(FurnitureBuilder b, float w, float y, bool coloured)
        {
            b.RBox(S.White, 0f, y, 0.05f, w, 0.24f, 2.02f, 0.07f);
            b.RBox(coloured ? S.Primary : S.Linen, 0f, y + 0.2f, 0.27f, w + 0.05f, 0.08f, 1.56f, 0.04f);
            b.RBox(coloured ? S.Primary : S.Linen, -w * 0.5f - 0.01f, y - 0.05f, 0.27f, 0.04f, 0.3f, 1.56f, 0.015f);
            b.RBox(coloured ? S.Primary : S.Linen, w * 0.5f + 0.01f, y - 0.05f, 0.27f, 0.04f, 0.3f, 1.56f, 0.015f);
            b.RBox(coloured ? S.Linen : S.PrimaryDark, 0f, y + 0.27f, 0.78f, w + 0.08f, 0.04f, 0.5f, 0.02f);
            float pw = w > 1.5f ? 0.72f : 0.6f;
            float px = w > 1.5f ? w * 0.25f : 0f;
            int n = w > 1.5f ? 2 : 1;
            for (int i = 0; i < n; i++)
            {
                float x = n == 1 ? 0f : (i == 0 ? -px : px);
                b.RBoxR(S.Linen, new Vector3(x, y + 0.38f, -0.78f), new Vector3(pw, 0.2f, 0.42f), 0.09f, new Vector3(-18f, 0f, 0f));
                b.RBoxR(S.PrimaryDark, new Vector3(x * 0.7f, y + 0.42f, -0.6f), new Vector3(0.44f, 0.36f, 0.13f), 0.06f, new Vector3(-12f, x > 0 ? -8f : 8f, 0f));
            }
        }

        static void Bed(int v, FurnitureBuilder b)
        {
            if (v == 0)
            {
                Legs(b, S.Secondary, 0.95f, 1.0f, 0.08f, 0.06f);
                b.RBox(S.Primary, 0f, 0.08f, 0.02f, 2.06f, 0.3f, 2.16f, 0.06f);
                Bedding(b, 1.95f, 0.38f, false);
                for (int i = 0; i < 7; i++)
                    b.RBox(S.Primary, -0.9f + i * 0.3f, 0.08f, -1.11f, 0.3f, 1.4f, 0.16f, 0.07f);
                b.RBox(S.Primary, 0f, 0f, 1.38f, 1.4f, 0.44f, 0.42f, 0.06f);
            }
            else if (v == 1)
            {
                b.Box(S.Dark, 0f, 0f, 0f, 1.9f, 0.1f, 2.0f);
                b.RBox(S.Secondary, 0f, 0.1f, 0.05f, 2.3f, 0.2f, 2.3f, 0.02f);
                Bedding(b, 1.95f, 0.3f, true);
                b.RBox(S.Secondary, 0f, 0.1f, -1.13f, 2.9f, 1.05f, 0.08f, 0.01f);
                b.RBox(S.PrimaryDark, 0f, 0.42f, -1.07f, 2.0f, 0.62f, 0.07f, 0.03f);
            }
            else
            {
                foreach (float x in new[] { -1.05f, 1.05f })
                    foreach (float z in new[] { -1.12f, 1.12f })
                        b.Cyl(S.Secondary, x, 0f, z, 0.04f, 2.2f);
                foreach (float z in new[] { -1.12f, 1.12f }) b.CylBetween(S.Secondary, new Vector3(-1.05f, 2.2f, z), new Vector3(1.05f, 2.2f, z), 0.035f);
                foreach (float x in new[] { -1.05f, 1.05f }) b.CylBetween(S.Secondary, new Vector3(x, 2.2f, -1.12f), new Vector3(x, 2.2f, 1.12f), 0.035f);
                b.RBox(S.Primary, 0f, 0.1f, 0.02f, 2.06f, 0.28f, 2.16f, 0.05f);
                Bedding(b, 1.95f, 0.38f, false);
                b.RBox(S.Primary, 0f, 0.38f, -1.08f, 2.06f, 0.9f, 0.1f, 0.045f);
            }
        }

        static void Nightstand(int v, FurnitureBuilder b)
        {
            if (v == 0)
            {
                TaperLegs(b, S.Secondary, 0.2f, 0.16f, 0.12f, 0f, 0.03f);
                b.RBox(S.Secondary, 0f, 0.12f, 0f, 0.5f, 0.44f, 0.42f, 0.01f);
                b.RBox(S.Primary, 0f, 0.15f, 0.21f, 0.46f, 0.38f, 0.015f, 0.004f);
                b.Box(S.Brass, 0f, 0.42f, 0.225f, 0.14f, 0.015f, 0.015f);
            }
            else
            {
                b.Cyl(S.Stone, 0f, 0f, 0f, 0.46f, 0.55f);
            }
            float top = v == 0 ? 0.56f : 0.55f;
            TableLamp(b, 0f, top, -0.04f, 1f);
            if (v == 0) Books(b, 0.12f, top, 0.08f, 2, 12f);
        }

        static void Wardrobe(int v, FurnitureBuilder b)
        {
            const float w = 2.1f, h = 2.4f, d = 0.62f;
            b.Box(S.Dark, 0f, 0f, 0f, w - 0.04f, 0.08f, d - 0.06f);
            b.RBox(S.Secondary, 0f, 0.08f, 0f, w, h - 0.08f, d, 0.008f);
            float dw = w / 3f;
            for (int i = 0; i < 3; i++)
            {
                float x = -w / 2 + dw * (i + 0.5f);
                bool mirror = v == 1 && i == 1;
                if (mirror) b.Box(S.Mirror, x, 0.12f, d / 2 + 0.012f, dw - 0.02f, h - 0.2f, 0.02f);
                else b.RBox(S.Primary, x, 0.12f, d / 2 + 0.012f, dw - 0.02f, h - 0.2f, 0.022f, 0.006f);
                if (v == 0) b.RBox(S.Brass, x + (i == 2 ? -dw * 0.38f : dw * 0.38f), 0.85f, d / 2 + 0.04f, 0.022f, 0.7f, 0.022f, 0.01f);
                else b.Box(S.Dark, x + dw * 0.45f, 0.9f, d / 2 + 0.025f, 0.012f, 0.6f, 0.005f);
            }
        }

        static void Desk(int v, FurnitureBuilder b)
        {
            if (v == 0)
            {
                TaperLegs(b, S.Secondary, 0.55f, 0.24f, 0.72f, 0.0f, 0.035f);
                b.RBox(S.Secondary, 0f, 0.72f, 0f, 1.3f, 0.035f, 0.6f, 0.01f);
                b.RBox(S.Secondary, 0f, 0.62f, -0.02f, 1.2f, 0.1f, 0.52f, 0.008f);
                b.Box(S.Brass, -0.3f, 0.66f, 0.245f, 0.12f, 0.012f, 0.012f);
                b.Box(S.Brass, 0.3f, 0.66f, 0.245f, 0.12f, 0.012f, 0.012f);
            }
            else
            {
                b.RBox(S.Secondary, 0f, 0.72f, 0f, 1.3f, 0.04f, 0.5f, 0.01f);
                b.RBox(S.Secondary, 0f, 1.15f, -0.12f, 1.3f, 0.03f, 0.26f, 0.006f);
                b.RBox(S.Secondary, 0f, 1.5f, -0.12f, 1.3f, 0.03f, 0.26f, 0.006f);
                for (int i = 0; i < 8; i++) b.Box(S.Book, -0.55f + i * 0.045f, 1.18f, -0.12f, 0.04f, 0.24f + (i % 3) * 0.02f, 0.18f);
                b.Model("GlassVaseFlowers", new Vector3(0.4f, 1.53f, -0.12f), 0f, 1.1f);
            }
            float top = v == 0 ? 0.755f : 0.76f;
            // laptop + lamp + books
            b.Box(S.Metal, -0.1f, top, 0f, 0.34f, 0.012f, 0.24f);
            b.BoxR(S.Metal, new Vector3(-0.1f, top + 0.11f, -0.12f), new Vector3(0.34f, 0.22f, 0.008f), new Vector3(-15f, 0f, 0f));
            TableLamp(b, 0.45f, top, -0.12f, 0.9f);
            Books(b, -0.48f, top, -0.1f, 3, 6f);
            // chair
            b.Push(-0.05f, 0.55f, 180f);
            TaperLegs(b, S.Secondary, 0.2f, 0.2f, 0.44f, 0.02f, 0.03f);
            b.RBox(S.Primary, 0f, 0.44f, 0f, 0.5f, 0.08f, 0.48f, 0.035f);
            for (int i = -2; i <= 2; i++)
            {
                float a = i * 22f * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Sin(a) * 0.28f, 0.66f, -Mathf.Cos(a) * 0.28f + 0.06f);
                b.RBoxR(S.Primary, p, new Vector3(0.12f, 0.26f, 0.05f), 0.02f, new Vector3(-6f, -i * 22f, 0f));
            }
            b.Pop();
        }

        // ============================================================ kitchen

        static void BaseRunX(FurnitureBuilder b, float x0, float x1, float depth, bool counter)
        {
            float len = x1 - x0, cx = (x0 + x1) * 0.5f, cz = depth * 0.5f;
            b.Box(S.Dark, cx, 0f, cz - 0.04f, len, 0.1f, depth - 0.08f);
            b.Box(S.PrimaryDark, cx, 0.1f, cz, len, 0.76f, depth);
            int doors = Mathf.Max(1, Mathf.RoundToInt(len / 0.6f));
            float dw = len / doors;
            for (int i = 0; i < doors; i++)
            {
                float dx = x0 + dw * (i + 0.5f);
                b.RBox(S.Primary, dx, 0.12f, depth + 0.011f, dw - 0.006f, 0.48f, 0.02f, 0.004f);
                b.RBox(S.Primary, dx, 0.61f, depth + 0.011f, dw - 0.006f, 0.24f, 0.02f, 0.004f);
                b.RBox(S.Secondary, dx, 0.58f, depth + 0.026f, dw * 0.55f, 0.016f, 0.012f, 0.006f);
            }
            if (counter) b.Box(S.Stone, cx, 0.86f, cz + 0.015f, len, 0.04f, depth + 0.03f);
        }

        static void Kitchen(int v, FurnitureBuilder b)
        {
            // Origin = inner back-right corner of the room. The main run goes along -X against the back wall (z=0).
            const float L = 3.4f, D = 0.62f;
            BaseRunX(b, -L, 0f, D, true);
            // marble backsplash (kept below the window) with a brass shelf
            b.Box(S.Stone, -0.78f, 0.9f, 0.01f, 1.56f, 0.62f, 0.02f);
            b.Box(S.Stone, -L / 2f, 0.9f, 0.01f, L, 0.09f, 0.02f);
            b.Box(S.Secondary, -0.8f, 1.52f, 0.13f, 1.1f, 0.03f, 0.26f);
            // sink under the window + tap
            b.Box(S.Metal, -2.4f, 0.87f, 0.33f, 0.7f, 0.035f, 0.44f);
            b.Box(S.Dark, -2.4f, 0.895f, 0.33f, 0.6f, 0.01f, 0.36f);
            b.Cyl(S.Secondary, -2.4f, 0.9f, 0.08f, 0.04f, 0.32f);
            b.CylBetween(S.Secondary, new Vector3(-2.4f, 1.21f, 0.08f), new Vector3(-2.4f, 1.21f, 0.28f), 0.025f);
            // induction hob
            b.Box(S.Screen, -0.9f, 0.9f, 0.32f, 0.78f, 0.008f, 0.5f);
            // tall unit: fridge + oven column at the far end
            b.RBox(S.Primary, -L - 0.33f, 0f, D / 2f, 0.64f, 2.3f, D, 0.006f);
            b.RBox(S.Primary, -L - 0.97f, 0f, D / 2f, 0.64f, 2.3f, D, 0.006f);
            b.Box(S.Screen, -L - 0.97f, 0.9f, D + 0.005f, 0.56f, 0.6f, 0.012f);
            b.Box(S.Secondary, -L - 0.08f, 0.6f, D + 0.03f, 0.016f, 1.1f, 0.016f);
            b.Box(S.Secondary, -L - 0.97f, 1.56f, D + 0.03f, 0.4f, 0.016f, 0.016f);
            if (v == 0)
            {
                // Island with waterfall marble ends + stools
                b.Push(-2.3f, 2.25f, 0f);
                b.Box(S.PrimaryDark, 0f, 0.1f, 0f, 2.2f, 0.8f, 0.8f);
                for (int i = 0; i < 4; i++)
                    b.RBox(S.Primary, -0.825f + i * 0.55f, 0.12f, -0.411f, 0.54f, 0.74f, 0.02f, 0.004f);
                b.Box(S.Stone, 0f, 0.88f, 0.1f, 2.5f, 0.04f, 1.1f);
                b.Box(S.Stone, -1.23f, 0f, 0.1f, 0.04f, 0.88f, 1.1f);
                b.Box(S.Stone, 1.23f, 0f, 0.1f, 0.04f, 0.88f, 1.1f);
                for (int i = 0; i < 3; i++)
                {
                    float x = -0.7f + i * 0.7f;
                    b.Push(x, 0.9f, 180f);
                    b.Cyl(S.Secondary, 0f, 0f, 0f, 0.36f, 0.02f);
                    b.Cyl(S.Secondary, 0f, 0.02f, 0f, 0.05f, 0.62f);
                    b.RBox(S.Dark, 0f, 0.64f, 0f, 0.42f, 0.07f, 0.4f, 0.03f);
                    b.RBox(S.Dark, 0f, 0.71f, -0.18f, 0.4f, 0.22f, 0.05f, 0.02f);
                    b.Pop();
                }
                b.Model("GlassVaseFlowers", new Vector3(0.6f, 0.92f, 0.1f), 0f, 1.3f);
                b.Cyl(S.Ceramic, -0.5f, 0.92f, 0.15f, 0.34f, 0.08f);
                b.Pop();
            }
            else
            {
                // Galley: second run opposite
                b.Push(-2.3f, 3.0f, 180f);
                BaseRunX(b, -2.3f, 2.3f, D, true);
                b.Model("GlassVaseFlowers", new Vector3(0.8f, 0.9f, 0.3f), 0f, 1.3f);
                b.Pop();
            }
        }

        // ============================================================ bathroom

        static void Vanity(int v, FurnitureBuilder b)
        {
            b.RBox(S.Primary, 0f, 0.42f, 0f, 1.2f, 0.42f, 0.5f, 0.01f);
            b.Box(S.Dark, 0f, 0.62f, 0.251f, 1.1f, 0.012f, 0.004f);
            b.RBox(S.StoneDark, 0f, 0.84f, 0f, 1.24f, 0.03f, 0.52f, 0.004f);
            b.CylE(S.Ceramic, 0.18f, 0.87f, 0.03f, 0.46f, 0.14f, 0.36f);
            b.CylE(S.Dark, 0.18f, 1.005f, 0.03f, 0.4f, 0.006f, 0.3f);
            b.Cyl(S.Secondary, 0.18f, 0.87f, -0.21f, 0.035f, 0.32f);
            b.CylBetween(S.Secondary, new Vector3(0.18f, 1.17f, -0.21f), new Vector3(0.18f, 1.17f, -0.07f), 0.022f);
            // backlit round mirror
            b.Push(0f, -0.235f, 0f);
            var ring = b.Cyl(S.Light, 0f, 1.6f, 0f, 0.86f, 0.02f);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.transform.localPosition = new Vector3(0f, 1.6f, 0.005f);
            ring.GetComponent<MeshRenderer>().sharedMaterial = MatLib.Emissive("Mirror");
            var mir = b.Cyl(S.Mirror, 0f, 1.6f, 0f, 0.8f, 0.012f);
            mir.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            mir.transform.localPosition = new Vector3(0f, 1.6f, 0.028f);
            b.Pop();
            b.Cyl(S.Ceramic, -0.4f, 0.87f, -0.1f, 0.08f, 0.16f);
            b.Sphere(S.Green, new Vector3(-0.4f, 1.08f, -0.1f), new Vector3(0.16f, 0.12f, 0.16f));
        }

        static void Toilet(int v, FurnitureBuilder b)
        {
            b.RBox(S.Ceramic, 0f, 0.22f, 0.05f, 0.37f, 0.2f, 0.54f, 0.09f);
            b.RBox(S.Ceramic, 0f, 0.41f, 0.05f, 0.37f, 0.03f, 0.52f, 0.012f);
            b.RBox(S.Ceramic, 0f, 0.2f, -0.24f, 0.36f, 0.28f, 0.08f, 0.03f);
            b.RBox(S.Secondary, 0f, 0.95f, -0.255f, 0.24f, 0.16f, 0.014f, 0.005f);
        }

        static void Shower(int v, FurnitureBuilder b)
        {
            b.Box(S.StoneDark, 0f, 0f, 0f, 1.2f, 0.02f, 1.0f);
            b.Box(S.Dark, 0f, 0.02f, 0.3f, 0.8f, 0.003f, 0.04f);
            b.Box(S.Glass, 0f, 0.02f, 0.49f, 0.9f, 2.0f, 0.01f);
            b.Box(S.Secondary, 0f, 2.0f, 0.49f, 0.92f, 0.03f, 0.03f);
            b.Box(S.Secondary, -0.45f, 0.02f, 0.49f, 0.03f, 2.0f, 0.03f);
            b.Box(S.Secondary, 0.45f, 0.02f, 0.49f, 0.03f, 2.0f, 0.03f);
            b.CylBetween(S.Secondary, new Vector3(0.45f, 2.0f, 0.49f), new Vector3(0.6f, 2.0f, 0.49f), 0.02f);
            // rain head + mixer
            b.CylBetween(S.Secondary, new Vector3(0f, 2.25f, -0.5f), new Vector3(0f, 2.25f, -0.15f), 0.025f);
            b.Cyl(S.Secondary, 0f, 2.22f, -0.12f, 0.3f, 0.015f);
            b.Cyl(S.Secondary, 0.3f, 1.0f, -0.49f, 0.08f, 0.2f);
            // niche shelf
            b.Box(S.Brass, -0.35f, 1.1f, -0.44f, 0.4f, 0.02f, 0.1f);
            b.Cyl(S.Ceramic, -0.45f, 1.12f, -0.44f, 0.06f, 0.18f);
            b.Cyl(S.Dark, -0.3f, 1.12f, -0.44f, 0.06f, 0.2f);
        }
    }
}
