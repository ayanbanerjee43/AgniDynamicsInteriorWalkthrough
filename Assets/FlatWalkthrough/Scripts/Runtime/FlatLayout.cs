using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlatWalkthrough
{
    public enum SurfaceKind { Floor, Wall, Feature, Ceiling, Other }

    public class Room
    {
        public string name;
        public float x0, z0, x1, z1;
        public float height = 3f;
        public bool cove;                  // false ceiling with LED cove + downlights
        public char featureEdge;           // 'W','E','S','N' or '\0'
        public int floorPreset, wallPreset, featurePreset;
        public Color floorTint, wallTint, featureTint;
        public Vector3 spawn;
        public float spawnYaw;

        // runtime
        public readonly List<Renderer> floors = new List<Renderer>(), walls = new List<Renderer>(), features = new List<Renderer>();
        public Material floorMat, wallMat, featureMat;

        public Vector3 Center { get { return new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f); } }
        public float W { get { return x1 - x0; } }
        public float D { get { return z1 - z0; } }
        public bool Contains(float x, float z) { return x >= x0 && x <= x1 && z >= z0 && z <= z1; }
        public bool HasFeature { get { return featureEdge != '\0'; } }
    }

    public struct Opening
    {
        public bool alongX;        // wall runs along X at z = line (else along Z at x = line)
        public float line, center, width, bottom, top;
        public bool window, entrance;
        public int leaf;           // interior door leaf opens to +1 / -1 side of the line, 0 = open arch

        public static Opening Door(bool alongX, float line, float center, float width, float top = 2.2f, int leaf = 0)
        { return new Opening { alongX = alongX, line = line, center = center, width = width, bottom = 0f, top = top, leaf = leaf }; }

        public static Opening Window(bool alongX, float line, float center, float width, float sill, float top)
        { return new Opening { alongX = alongX, line = line, center = center, width = width, bottom = sill, top = top, window = true }; }
    }

    /// <summary>Marks a floor / wall / ceiling piece so clicks can select its room and colours can be changed.</summary>
    public class RoomSurface : MonoBehaviour
    {
        public int roomIndex;
        public SurfaceKind kind;
    }

    /// <summary>Collects what the builder creates so the editor can mark it static / lightmapped.</summary>
    public class BuildContext
    {
        public bool forBake;
        public readonly List<GameObject> statics = new List<GameObject>();
        public readonly List<Renderer> smallEmitters = new List<Renderer>();
        public readonly List<Light> bakedLights = new List<Light>();
    }

    /// <summary>
    /// The apartment: a luxury 2BHK of about 12 m x 10 m with coved ceilings, downlights, feature walls,
    /// floor-to-ceiling glazing onto a balcony, curtains, art and interior doors.
    /// Edit CreateRooms() / CreateOpenings() to change the plan.
    /// </summary>
    public class FlatLayout
    {
        public const float WallThick = 0.12f;  // each room builds its own slab, shared walls are 0.24 m
        public const float RoofY = 3.1f;

        public readonly List<Room> rooms = new List<Room>();
        public readonly List<Opening> openings = new List<Opening>();
        public Bounds bounds = new Bounds(new Vector3(6f, 1.5f, 5f), new Vector3(12f, 3f, 10f));

        Transform root;
        BuildContext ctx;
        Material exteriorMat, frameMat, doorMat;

        public FlatLayout() { CreateRooms(); CreateOpenings(); }

        static Color C(float r, float g, float b) { return new Color(r, g, b, 1f); }

        void CreateRooms()
        {
            var WC = Palettes.WallColors;
            rooms.Clear();
            rooms.Add(new Room { name = "Living & Dining", x0 = 0f, z0 = 0f, x1 = 7f, z1 = 5.5f, cove = true, featureEdge = 'W',
                floorPreset = 0, floorTint = C(0.82f, 0.64f, 0.47f), wallPreset = 0, wallTint = WC[1].color, featurePreset = 3, featureTint = C(0.5f, 0.35f, 0.24f),
                spawn = new Vector3(6.2f, 0f, 1.2f), spawnYaw = -62f });
            rooms.Add(new Room { name = "Kitchen", x0 = 7f, z0 = 0f, x1 = 12f, z1 = 5.5f, height = 3f,
                floorPreset = 5, floorTint = Color.white, wallPreset = 0, wallTint = WC[1].color,
                spawn = new Vector3(7.7f, 0f, 4.4f), spawnYaw = 135f });
            rooms.Add(new Room { name = "Master Bedroom", x0 = 0f, z0 = 5.5f, x1 = 4.5f, z1 = 10f, cove = true, featureEdge = 'N',
                floorPreset = 1, floorTint = C(0.6f, 0.45f, 0.33f), wallPreset = 1, wallTint = WC[2].color, featurePreset = 2, featureTint = WC[3].color,
                spawn = new Vector3(3.9f, 0f, 6.1f), spawnYaw = -40f });
            rooms.Add(new Room { name = "Guest Bedroom", x0 = 7.5f, z0 = 5.5f, x1 = 12f, z1 = 10f, cove = true, featureEdge = 'E',
                floorPreset = 7, floorTint = C(0.86f, 0.8f, 0.72f), wallPreset = 0, wallTint = WC[5].color, featurePreset = 8, featureTint = Color.white,
                spawn = new Vector3(8.1f, 0f, 6.1f), spawnYaw = 50f });
            rooms.Add(new Room { name = "Bathroom", x0 = 4.5f, z0 = 7f, x1 = 7.5f, z1 = 10f, height = 2.7f, featureEdge = 'N',
                floorPreset = 3, floorTint = Color.white, wallPreset = 7, wallTint = C(0.95f, 0.95f, 0.93f), featurePreset = 4, featureTint = Color.white,
                spawn = new Vector3(6.0f, 0f, 7.35f), spawnYaw = 10f });
            rooms.Add(new Room { name = "Hallway", x0 = 4.5f, z0 = 5.5f, x1 = 7.5f, z1 = 7f, height = 2.7f,
                floorPreset = 0, floorTint = C(0.82f, 0.64f, 0.47f), wallPreset = 0, wallTint = WC[1].color,
                spawn = new Vector3(6f, 0f, 5.9f), spawnYaw = 0f });
        }

        void CreateOpenings()
        {
            openings.Clear();
            openings.Add(Opening.Door(true, 5.5f, 6.0f, 1.2f, 2.4f));          // living <-> hallway (arch)
            openings.Add(Opening.Door(false, 7f, 2.75f, 2.2f, 2.6f));          // living <-> kitchen (wide arch)
            openings.Add(Opening.Door(false, 4.5f, 6.25f, 0.9f, 2.2f, -1));    // hallway -> master bedroom
            openings.Add(Opening.Door(false, 7.5f, 6.25f, 0.9f, 2.2f, +1));    // hallway -> guest bedroom
            openings.Add(Opening.Door(true, 7f, 6.0f, 0.8f, 2.2f, +1));        // hallway -> bathroom
            var e = Opening.Door(true, 0f, 1.5f, 1.0f, 2.3f);                  // main entrance (closed)
            e.entrance = true;
            openings.Add(e);
            openings.Add(Opening.Window(true, 0f, 4.6f, 3.0f, 0f, 2.65f));    // living: floor-to-ceiling glazing to balcony
            openings.Add(Opening.Window(true, 0f, 9.5f, 1.5f, 1.0f, 2.4f));    // kitchen
            openings.Add(Opening.Window(false, 12f, 2.75f, 1.4f, 1.0f, 2.4f)); // kitchen side
            openings.Add(Opening.Window(false, 0f, 7.85f, 1.8f, 0.5f, 2.65f)); // master bedroom
            openings.Add(Opening.Window(true, 10f, 9.75f, 2.0f, 0.5f, 2.65f)); // guest bedroom
            openings.Add(Opening.Window(true, 10f, 6.0f, 0.7f, 1.7f, 2.4f));   // bathroom
        }

        public int RoomAt(float x, float z)
        {
            for (int i = 0; i < rooms.Count; i++) if (rooms[i].Contains(x, z)) return i;
            return -1;
        }

        // ================================================================== build

        public void Build(Transform parent, BuildContext context)
        {
            ctx = context;
            root = new GameObject("Architecture").transform;
            root.SetParent(parent, false);
            exteriorMat = MatLib.NewPBR("plaster", C(0.9f, 0.89f, 0.86f), 2f, 1f, 0.6f);
            exteriorMat.name = "Exterior";
            frameMat = MatLib.NewPlain(C(0.93f, 0.92f, 0.9f), 0.55f);
            frameMat.name = "Frames";
            doorMat = MatLib.NewPBR("oak_grain", C(0.5f, 0.35f, 0.25f), 1.2f, 0.9f, 0.6f);
            doorMat.name = "Doors";

            for (int i = 0; i < rooms.Count; i++) BuildRoom(i);
            foreach (var o in openings) BuildOpeningTrim(o);
            BuildExterior();
            BuildDecor();
            foreach (var r in rooms) ApplyRoomMaterials(r);
        }

        GameObject Piece(string name, Transform parent, Vector3 center, Vector3 size, Material mat, bool isStatic = true, bool collider = true, bool worldUV = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.AddComponent<MeshFilter>().sharedMesh = worldUV ? MeshUtil.Box(size, center) : MeshUtil.Box(size);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) go.AddComponent<BoxCollider>();
            if (isStatic) ctx.statics.Add(go);
            return go;
        }

        GameObject Surface(string name, Transform parent, Vector3 c, Vector3 s, Room r, int idx, SurfaceKind kind)
        {
            Material m = kind == SurfaceKind.Floor ? r.floorMat : kind == SurfaceKind.Feature ? r.featureMat : kind == SurfaceKind.Ceiling ? frameMat : r.wallMat;
            var go = Piece(name, parent, c, s, m);
            var rs = go.AddComponent<RoomSurface>();
            rs.roomIndex = idx;
            rs.kind = kind;
            return go;
        }

        void BuildRoom(int idx)
        {
            var r = rooms[idx];
            var rt = new GameObject(r.name).transform;
            rt.SetParent(root, false);
            r.floorMat = MatLib.NewPBR("plaster", Color.white, 1f); r.floorMat.name = r.name + "_Floor";
            r.wallMat = MatLib.NewPBR("plaster", Color.white, 1f); r.wallMat.name = r.name + "_Walls";
            r.featureMat = MatLib.NewPBR("plaster", Color.white, 1f); r.featureMat.name = r.name + "_Feature";

            float w = r.W, d = r.D, H = r.height;
            Surface("Floor", rt, new Vector3(r.x0 + w * 0.5f, -0.05f, r.z0 + d * 0.5f), new Vector3(w, 0.1f, d), r, idx, SurfaceKind.Floor);

            var walls = new GameObject("Walls").transform;
            walls.SetParent(rt, false);
            BuildEdge(idx, walls, 'S', true, r.z0, r.x0, r.x1, +1f);
            BuildEdge(idx, walls, 'N', true, r.z1, r.x0, r.x1, -1f);
            BuildEdge(idx, walls, 'W', false, r.x0, r.z0, r.z1, +1f);
            BuildEdge(idx, walls, 'E', false, r.x1, r.z0, r.z1, -1f);

            var ceil = new GameObject("Ceiling").transform;
            ceil.SetParent(rt, false);
            Surface("CeilingSlab", ceil, new Vector3(r.x0 + w * 0.5f, H + 0.05f, r.z0 + d * 0.5f), new Vector3(w, 0.1f, d), r, idx, SurfaceKind.Ceiling);
            if (r.cove) BuildCove(r, idx, ceil);
            else BuildDownlightGrid(r, ceil);
        }

        // ------------------------------------------------------------ ceilings & lights

        const float BandW = 0.5f, BandBottom = 2.72f, BandTop = 2.86f;

        void BuildCove(Room r, int idx, Transform parent)
        {
            float t = WallThick;
            float ix0 = r.x0 + t, ix1 = r.x1 - t, iz0 = r.z0 + t, iz1 = r.z1 - t;
            float bh = BandTop - BandBottom, by = (BandTop + BandBottom) * 0.5f;
            // band (lowered ceiling) all round
            Surface("CoveBand", parent, new Vector3((ix0 + ix1) * 0.5f, by, iz0 + BandW * 0.5f), new Vector3(ix1 - ix0, bh, BandW), r, idx, SurfaceKind.Ceiling);
            Surface("CoveBand", parent, new Vector3((ix0 + ix1) * 0.5f, by, iz1 - BandW * 0.5f), new Vector3(ix1 - ix0, bh, BandW), r, idx, SurfaceKind.Ceiling);
            Surface("CoveBand", parent, new Vector3(ix0 + BandW * 0.5f, by, (iz0 + iz1) * 0.5f), new Vector3(BandW, bh, iz1 - iz0 - BandW * 2f), r, idx, SurfaceKind.Ceiling);
            Surface("CoveBand", parent, new Vector3(ix1 - BandW * 0.5f, by, (iz0 + iz1) * 0.5f), new Vector3(BandW, bh, iz1 - iz0 - BandW * 2f), r, idx, SurfaceKind.Ceiling);
            // upward LED strip near the inner edge
            var led = MatLib.Emissive("Cove");
            float e = 0.09f, sy = BandTop + 0.006f;
            Strip(parent, new Vector3((ix0 + ix1) * 0.5f, sy, iz0 + BandW - e), new Vector3(ix1 - ix0 - BandW * 2f + 0.1f, 0.012f, 0.07f), led);
            Strip(parent, new Vector3((ix0 + ix1) * 0.5f, sy, iz1 - BandW + e), new Vector3(ix1 - ix0 - BandW * 2f + 0.1f, 0.012f, 0.07f), led);
            Strip(parent, new Vector3(ix0 + BandW - e, sy, (iz0 + iz1) * 0.5f), new Vector3(0.07f, 0.012f, iz1 - iz0 - BandW * 2f + 0.1f), led);
            Strip(parent, new Vector3(ix1 - BandW + e, sy, (iz0 + iz1) * 0.5f), new Vector3(0.07f, 0.012f, iz1 - iz0 - BandW * 2f + 0.1f), led);
            // downlights in the band, washing the walls
            float y = BandBottom;
            foreach (var p in Along(ix0 + 0.6f, ix1 - 0.6f, 1.35f)) { Downlight(parent, new Vector3(p, y, iz0 + 0.28f)); Downlight(parent, new Vector3(p, y, iz1 - 0.28f)); }
            foreach (var p in Along(iz0 + 1.1f, iz1 - 1.1f, 1.35f)) { Downlight(parent, new Vector3(ix0 + 0.28f, y, p)); Downlight(parent, new Vector3(ix1 - 0.28f, y, p)); }
        }

        void BuildDownlightGrid(Room r, Transform parent)
        {
            float t = WallThick;
            float y = r.height;
            foreach (var x in Along(r.x0 + t + 0.7f, r.x1 - t - 0.7f, 1.4f))
                foreach (var z in Along(r.z0 + t + 0.6f, r.z1 - t - 0.6f, 1.4f))
                    Downlight(parent, new Vector3(x, y, z));
        }

        static List<float> Along(float a, float b, float step)
        {
            var l = new List<float>();
            if (b <= a) { l.Add((a + b) * 0.5f); return l; }
            int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / step));
            for (int i = 0; i <= n; i++) l.Add(a + (b - a) * i / n);
            return l;
        }

        void Strip(Transform parent, Vector3 c, Vector3 s, Material m)
        {
            var go = Piece("CoveLED", parent, c, s, m, true, false, false);
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            ctx.smallEmitters.Add(r);
        }

        void Downlight(Transform parent, Vector3 p)
        {
            var go = new GameObject("Downlight");
            go.transform.SetParent(parent, false);
            go.transform.position = p + Vector3.down * 0.004f;
            go.transform.localScale = new Vector3(0.085f, 0.008f, 0.085f);
            go.AddComponent<MeshFilter>().sharedMesh = MeshUtil.Cylinder;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MatLib.Emissive("Downlight");
            mr.shadowCastingMode = ShadowCastingMode.Off;
            ctx.statics.Add(go);
            ctx.smallEmitters.Add(mr);

            var lg = new GameObject("DownlightSpot");
            lg.transform.SetParent(parent, false);
            lg.transform.position = p + Vector3.down * 0.03f;
            lg.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Spot;
            l.spotAngle = 95f;
            l.innerSpotAngle = 35f;
            l.range = 4.2f;
            l.intensity = 3.4f;
            l.color = new Color(1f, 0.86f, 0.68f);
            l.shadows = LightShadows.Soft;
            var sl = lg.AddComponent<ScenarioLight>();
            sl.mask = ScenarioLight.Day | ScenarioLight.Evening | ScenarioLight.Night; // soft fill even by day
            sl.baseIntensity = l.intensity;
            sl.bakedOnly = true;
            ctx.bakedLights.Add(l);
            if (!ctx.forBake) l.enabled = false; // without a bake these would be too many realtime lights
        }

        /// <summary>Point light used for pendants and as the single realtime light per room when not baked.</summary>
        public Light PointLight(Transform parent, Vector3 p, float range, float intensity, int mask, bool bakedOnly)
        {
            var lg = new GameObject("PointLight");
            lg.transform.SetParent(parent, false);
            lg.transform.position = p;
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = range;
            l.intensity = intensity;
            l.color = new Color(1f, 0.85f, 0.66f);
            l.shadows = bakedOnly ? LightShadows.Soft : LightShadows.None;
            var sl = lg.AddComponent<ScenarioLight>();
            sl.mask = mask;
            sl.baseIntensity = intensity;
            sl.bakedOnly = bakedOnly;
            if (bakedOnly) ctx.bakedLights.Add(l);
            return l;
        }

        // ------------------------------------------------------------ walls

        void BuildEdge(int idx, Transform parent, char edge, bool alongX, float line, float a, float b, float inward)
        {
            var ops = new List<Opening>();
            foreach (var o in openings)
                if (o.alongX == alongX && Mathf.Abs(o.line - line) < 0.01f && o.center > a && o.center < b) ops.Add(o);
            ops.Sort((p, q) => p.center.CompareTo(q.center));

            var r = rooms[idx];
            SurfaceKind kind = r.featureEdge == edge ? SurfaceKind.Feature : SurfaceKind.Wall;
            bool exterior = IsExterior(alongX, line, (a + b) * 0.5f, inward);
            float H = r.height;
            float cursor = a;
            foreach (var o in ops)
            {
                float o0 = o.center - o.width * 0.5f, o1 = o.center + o.width * 0.5f;
                if (o0 > cursor) Seg(idx, parent, kind, alongX, line, inward, cursor, o0, 0f, H, true, exterior);
                if (o.top < H) Seg(idx, parent, kind, alongX, line, inward, o0, o1, o.top, H, false, exterior);
                if (o.bottom > 0f) Seg(idx, parent, kind, alongX, line, inward, o0, o1, 0f, o.bottom, true, exterior);
                cursor = o1;
            }
            if (cursor < b) Seg(idx, parent, kind, alongX, line, inward, cursor, b, 0f, H, true, exterior);
        }

        bool IsExterior(bool alongX, float line, float mid, float inward)
        {
            float ox = alongX ? mid : line - inward * 0.2f;
            float oz = alongX ? line - inward * 0.2f : mid;
            return RoomAt(ox, oz) < 0;
        }

        void Seg(int idx, Transform parent, SurfaceKind kind, bool alongX, float line, float inward, float s0, float s1, float y0, float y1, bool skirting, bool exterior)
        {
            var r = rooms[idx];
            float t = WallThick, mid = (s0 + s1) * 0.5f, len = s1 - s0, h = y1 - y0;
            if (len < 0.005f || h < 0.005f) return;
            Vector3 c = alongX ? new Vector3(mid, y0 + h * 0.5f, line + inward * t * 0.5f) : new Vector3(line + inward * t * 0.5f, y0 + h * 0.5f, mid);
            Vector3 size = alongX ? new Vector3(len, h, t) : new Vector3(t, h, len);
            Surface(kind == SurfaceKind.Feature ? "FeatureWall" : "Wall", parent, c, size, r, idx, kind);

            if (skirting && y0 <= 0f && kind != SurfaceKind.Feature && r.wallPreset != 7)
            {
                const float sh = 0.1f, st = 0.016f;
                Vector3 sc = alongX ? new Vector3(mid, sh * 0.5f, line + inward * (t + st * 0.5f)) : new Vector3(line + inward * (t + st * 0.5f), sh * 0.5f, mid);
                Vector3 ss = alongX ? new Vector3(len, sh, st) : new Vector3(st, sh, len);
                Piece("Skirting", parent, sc, ss, frameMat, true, false, false);
            }
            if (exterior)
            {
                // facade skin and parapet up to the roof
                float top = y1 >= r.height - 0.01f ? RoofY + 0.2f : y1;
                float hh = top - y0, cy = y0 + hh * 0.5f;
                Vector3 ec = alongX ? new Vector3(mid, cy, line - inward * 0.015f) : new Vector3(line - inward * 0.015f, cy, mid);
                Vector3 es = alongX ? new Vector3(len, hh, 0.03f) : new Vector3(0.03f, hh, len);
                Piece("Facade", parent, ec, es, exteriorMat, true, false);
            }
        }

        // ------------------------------------------------------------ doors & windows

        void BuildOpeningTrim(Opening o)
        {
            var parent = new GameObject(o.window ? "Window" : "Door").transform;
            parent.SetParent(root, false);
            float o0 = o.center - o.width * 0.5f, o1 = o.center + o.width * 0.5f;
            int sideA, sideB;
            if (o.alongX) { sideA = RoomAt(o.center, o.line + 0.2f); sideB = RoomAt(o.center, o.line - 0.2f); }
            else { sideA = RoomAt(o.line + 0.2f, o.center); sideB = RoomAt(o.line - 0.2f, o.center); }
            bool interior = sideA >= 0 && sideB >= 0;
            float inward = sideA >= 0 ? 1f : -1f;
            float depth = interior ? WallThick * 2f + 0.03f : WallThick + 0.06f;
            float off = interior ? 0f : inward * (WallThick * 0.5f - 0.01f);
            const float fw = 0.05f;

            System.Func<float, float, float, float, float, float, Material, bool, string, GameObject> box =
                (s, y, ls, hs, dp, zo, m, col, nm) =>
                {
                    Vector3 c = o.alongX ? new Vector3(s, y, o.line + off + zo) : new Vector3(o.line + off + zo, y, s);
                    Vector3 sz = o.alongX ? new Vector3(ls, hs, dp) : new Vector3(dp, hs, ls);
                    return Piece(nm, parent, c, sz, m, m != MatLib.Fixed(S.Glass), col, false);
                };

            float hgt = o.top - o.bottom;
            Material fm = o.window ? MatLib.Fixed(S.Dark) : frameMat;
            box(o0 + fw * 0.5f, o.bottom + hgt * 0.5f, fw, hgt, depth, 0f, fm, true, "Jamb");
            box(o1 - fw * 0.5f, o.bottom + hgt * 0.5f, fw, hgt, depth, 0f, fm, true, "Jamb");
            box(o.center, o.top - fw * 0.5f, o.width, fw, depth, 0f, fm, false, "Head");

            if (o.window)
            {
                if (o.bottom > 0.05f) box(o.center, o.bottom + 0.02f, o.width + 0.12f, 0.04f, depth + 0.08f, inward * 0.03f, MatLib.Fixed(S.Stone), true, "Sill");
                else box(o.center, 0.01f, o.width, 0.02f, depth, 0f, MatLib.Fixed(S.Dark), false, "Threshold");
                var g = box(o.center, o.bottom + hgt * 0.5f, o.width - fw * 2f, hgt - fw, 0.012f, 0f, MatLib.Fixed(S.Glass), true, "Glass");
                g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                int panes = Mathf.Max(1, Mathf.RoundToInt(o.width / 1.1f));
                for (int i = 1; i < panes; i++)
                    box(o0 + o.width * i / panes, o.bottom + hgt * 0.5f, 0.04f, hgt, 0.06f, 0f, fm, false, "Mullion");
                if (o.top > 2.3f && o.width > 1f && o.bottom < 0.6f) BuildCurtains(o, inward, o0, o1);
            }
            else if (o.entrance)
            {
                box(o.center, (o.top - fw) * 0.5f, o.width - fw * 2f, o.top - fw, 0.05f, 0f, doorMat, true, "DoorLeaf");
                Vector3 hc = o.alongX ? new Vector3(o.center + o.width * 0.3f, 1.0f, o.line + off + inward * 0.05f) : new Vector3(o.line + off + inward * 0.05f, 1.0f, o.center + o.width * 0.3f);
                Piece("Handle", parent, hc, o.alongX ? new Vector3(0.025f, 0.45f, 0.025f) : new Vector3(0.025f, 0.45f, 0.025f), MatLib.Fixed(S.Brass), true, false, false);
            }
            else if (o.leaf != 0)
            {
                // open leaf, hinged at o0, standing perpendicular to the wall on side 'leaf'
                float lw = o.width - fw * 2f - 0.01f, lh = o.top - fw - 0.01f;
                float n = o.leaf * (WallThick + 0.025f);
                Vector3 c = o.alongX ? new Vector3(o0 + fw + 0.02f, lh * 0.5f, o.line + n + o.leaf * lw * 0.5f) : new Vector3(o.line + n + o.leaf * lw * 0.5f, lh * 0.5f, o0 + fw + 0.02f);
                Vector3 sz = o.alongX ? new Vector3(0.04f, lh, lw) : new Vector3(lw, lh, 0.04f);
                Piece("DoorLeaf", parent, c, sz, doorMat, true, true, false);
                Vector3 hc = c + (o.alongX ? new Vector3(0.035f, -lh * 0.5f + 1.0f, o.leaf * lw * 0.4f) : new Vector3(o.leaf * lw * 0.4f, -lh * 0.5f + 1.0f, 0.035f));
                Piece("Handle", parent, hc, new Vector3(0.03f, 0.03f, 0.03f) + (o.alongX ? new Vector3(0, 0, 0.12f) : new Vector3(0.12f, 0, 0)), MatLib.Fixed(S.Brass), true, false, false);
            }
        }

        void BuildCurtains(Opening o, float inward, float o0, float o1)
        {
            var parent = new GameObject("Curtains").transform;
            parent.SetParent(root, false);
            int room = o.alongX ? RoomAt(o.center, o.line + inward * 0.3f) : RoomAt(o.line + inward * 0.3f, o.center);
            float H = room >= 0 ? (rooms[room].cove ? BandBottom : rooms[room].height) : 2.7f;
            var mat = MatLib.Fixed(S.Linen);
            float cw = 0.55f;
            foreach (float s in new[] { o0 - cw * 0.5f + 0.12f, o1 + cw * 0.5f - 0.12f })
            {
                var go = new GameObject("Curtain");
                go.transform.SetParent(parent, false);
                float off = inward * (WallThick + 0.1f);
                go.transform.position = o.alongX ? new Vector3(s, 0.015f, o.line + off) : new Vector3(o.line + off, 0.015f, s);
                go.transform.rotation = Quaternion.Euler(0f, o.alongX ? 0f : 90f, 0f);
                go.AddComponent<MeshFilter>().sharedMesh = MeshUtil.Curtain(cw, H - 0.03f, 0.07f, 0.13f);
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                ctx.statics.Add(go);
            }
        }

        // ------------------------------------------------------------ exterior

        void BuildExterior()
        {
            var ext = new GameObject("Exterior").transform;
            ext.SetParent(root, false);
            Piece("Roof", ext, new Vector3(6f, RoofY + 0.1f, 5f), new Vector3(12.1f, 0.2f, 10.1f), exteriorMat);
            Piece("Plinth", ext, new Vector3(6f, -0.35f, 5f), new Vector3(12.1f, 0.5f, 10.1f), exteriorMat);
            // balcony off the living room
            var deck = MatLib.NewPBR("porcelain", C(0.55f, 0.53f, 0.5f), 1.2f);
            deck.name = "BalconyDeck";
            Piece("BalconyDeck", ext, new Vector3(4.6f, -0.06f, -1.0f), new Vector3(4.0f, 0.12f, 1.95f), deck);
            Piece("BalconySlab", ext, new Vector3(4.6f, -0.3f, -1.0f), new Vector3(4.0f, 0.36f, 1.95f), exteriorMat);
            var glass = MatLib.Fixed(S.Glass);
            var g1 = Piece("Railing", ext, new Vector3(4.6f, 0.52f, -1.95f), new Vector3(3.96f, 1.04f, 0.015f), glass, false);
            var g2 = Piece("Railing", ext, new Vector3(2.62f, 0.52f, -1.0f), new Vector3(0.015f, 1.04f, 1.9f), glass, false);
            var g3 = Piece("Railing", ext, new Vector3(6.58f, 0.52f, -1.0f), new Vector3(0.015f, 1.04f, 1.9f), glass, false);
            foreach (var g in new[] { g1, g2, g3 }) g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var brass = MatLib.Fixed(S.Brass);
            Piece("Handrail", ext, new Vector3(4.6f, 1.06f, -1.95f), new Vector3(4.0f, 0.04f, 0.05f), brass);
            Piece("Handrail", ext, new Vector3(2.62f, 1.06f, -1.0f), new Vector3(0.05f, 0.04f, 1.95f), brass);
            Piece("Handrail", ext, new Vector3(6.58f, 1.06f, -1.0f), new Vector3(0.05f, 0.04f, 1.95f), brass);
        }

        // ------------------------------------------------------------ art & pendants (static decor)

        void BuildDecor()
        {
            var deco = new GameObject("Decor").transform;
            deco.SetParent(root, false);
            // art: (texture, centre, wall normal yaw, width, height)
            Art(deco, "art_arches", new Vector3(2.2f, 1.75f, 5.5f - WallThick), 180f, 1.0f, 1.25f);
            Art(deco, "art_brush", new Vector3(4.15f, 1.6f, 5.5f - WallThick), 180f, 0.6f, 0.78f);
            Art(deco, "art_sunset", new Vector3(0f + WallThick, 1.55f, 6.3f), 90f, 0.5f, 0.62f);
            Art(deco, "art_line", new Vector3(10.0f, 1.6f, 5.5f + WallThick), 0f, 0.8f, 1.0f);

            // dining chandelier: brass bar with 5 glass globes
            var dining = new Vector3(5.45f, 0f, 2.6f);
            Pendants(deco, dining, 5, 0.32f, 2.0f, 3.0f, true);
            // kitchen island pendants
            Pendants(deco, new Vector3(9.58f, 0f, 2.37f), 3, 0.7f, 2.05f, 3.0f, false);
        }

        void Art(Transform parent, string tex, Vector3 wallPoint, float yaw, float w, float h)
        {
            var go = new GameObject("Art_" + tex);
            go.transform.SetParent(parent, false);
            go.transform.position = wallPoint;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var frame = new GameObject("Frame");
            frame.transform.SetParent(go.transform, false);
            frame.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            frame.AddComponent<MeshFilter>().sharedMesh = MeshUtil.Box(new Vector3(w + 0.06f, h + 0.06f, 0.04f));
            frame.AddComponent<MeshRenderer>().sharedMaterial = MatLib.Fixed(S.Brass);
            ctx.statics.Add(frame);
            var canvas = new GameObject("Canvas");
            canvas.transform.SetParent(go.transform, false);
            canvas.transform.localPosition = new Vector3(0f, 0f, 0.0405f);
            canvas.AddComponent<MeshFilter>().sharedMesh = MeshUtil.QuadXY(w, h);
            var m = MatLib.NewPBR(tex, Color.white, 1f, 0.3f, 0.3f);
            m.SetTexture("_BumpMap", MatLib.Tex("linen_normal"));
            m.name = "Art_" + tex;
            canvas.AddComponent<MeshRenderer>().sharedMaterial = m;
            ctx.statics.Add(canvas);
        }

        void Pendants(Transform parent, Vector3 at, int count, float spacing, float y, float ceiling, bool bar)
        {
            var g = new GameObject("Pendants").transform;
            g.SetParent(parent, false);
            var brass = MatLib.Fixed(S.Brass);
            var glow = MatLib.Emissive("Pendant");
            float span = (count - 1) * spacing;
            if (bar)
            {
                Piece("Bar", g, new Vector3(at.x, y + 0.25f, at.z), new Vector3(0.03f, 0.03f, span + 0.2f), brass, true, false, false);
                Rod(g, new Vector3(at.x, y + 0.25f, at.z - span * 0.4f), ceiling, brass);
                Rod(g, new Vector3(at.x, y + 0.25f, at.z + span * 0.4f), ceiling, brass);
            }
            for (int i = 0; i < count; i++)
            {
                float z = at.z - span * 0.5f + spacing * i;
                var p = new Vector3(at.x, y, z);
                if (bar) Rod(g, p + Vector3.up * 0.1f, y + 0.25f, brass);
                else Rod(g, p + Vector3.up * 0.1f, ceiling, brass);
                var globe = new GameObject("Globe");
                globe.transform.SetParent(g, false);
                globe.transform.position = p;
                globe.transform.localScale = Vector3.one * (bar ? 0.2f : 0.28f);
                globe.AddComponent<MeshFilter>().sharedMesh = MeshUtil.Sphere;
                var mr = globe.AddComponent<MeshRenderer>();
                mr.sharedMaterial = glow;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                ctx.statics.Add(globe);
            }
            PointLight(g, new Vector3(at.x, y - 0.15f, at.z), 4.5f, 2.6f, ScenarioLight.Evening | ScenarioLight.Night, true);
        }

        void Rod(Transform parent, Vector3 bottom, float topY, Material m)
        {
            float h = topY - bottom.y;
            if (h <= 0.01f) return;
            var go = new GameObject("Rod");
            go.transform.SetParent(parent, false);
            go.transform.position = bottom + Vector3.up * h * 0.5f;
            go.transform.localScale = new Vector3(0.012f, h, 0.012f);
            go.AddComponent<MeshFilter>().sharedMesh = MeshUtil.Cylinder;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            ctx.statics.Add(go);
        }

        // ================================================================== materials

        public void ApplyRoomMaterials(Room r)
        {
            if (r.floorMat != null) MatLib.ApplySurface(r.floorMat, Palettes.Floors[r.floorPreset], r.floorTint);
            if (r.wallMat != null) MatLib.ApplySurface(r.wallMat, Palettes.Walls[r.wallPreset], r.wallTint);
            if (r.featureMat != null && r.HasFeature) MatLib.ApplySurface(r.featureMat, Palettes.Walls[r.featurePreset], r.featureTint);
        }

        /// <summary>Reset colour/finish choices to the designer defaults.</summary>
        public void ResetRoomChoices()
        {
            var fresh = new FlatLayout();
            for (int i = 0; i < rooms.Count && i < fresh.rooms.Count; i++)
            {
                var a = rooms[i]; var b = fresh.rooms[i];
                a.floorPreset = b.floorPreset; a.floorTint = b.floorTint;
                a.wallPreset = b.wallPreset; a.wallTint = b.wallTint;
                a.featurePreset = b.featurePreset; a.featureTint = b.featureTint;
                ApplyRoomMaterials(a);
            }
        }
    }

    /// <summary>A light that belongs to one or more lighting scenarios.</summary>
    public class ScenarioLight : MonoBehaviour
    {
        public const int Day = 1, Evening = 2, Night = 4;
        public int mask = Evening | Night;
        public float baseIntensity = 1f;
        public bool bakedOnly;
    }
}
