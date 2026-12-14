using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlatWalkthrough
{
    /// <summary>
    /// A placed piece of furniture. Items built in the editor are saved (and, when static, lightmapped)
    /// with the scene; at runtime they only get their own material instances. Changing the style
    /// rebuilds the geometry; colour / finish changes only touch materials.
    /// </summary>
    public class FurnitureItem : MonoBehaviour
    {
        public string defId;
        public int variant;
        public Color color = Color.white;
        public int finish;
        public bool isStatic;          // baked into the lightmaps (kitchen, wardrobes, bathroom...)
        public string sceneKey;        // stable id for items that ship with the scene

        [SerializeField] Material primary, primaryDark, secondary;
        [SerializeField] List<Material> modelTints = new List<Material>();
        bool runtimeReady;

        public FurnitureDef Def { get { return FurnitureCatalog.Get(defId); } }
        public string DisplayName { get { var d = Def; return d == null ? defId : d.name; } }

        public string VariantName
        {
            get
            {
                var d = Def;
                if (d == null || d.variants.Length == 0) return "";
                return d.variants[Mathf.Clamp(variant, 0, d.variants.Length - 1)];
            }
        }

        public Material PrimaryMat { get { return primary; } }
        public Material PrimaryDarkMat { get { return primaryDark; } }
        public Material SecondaryMat { get { return secondary; } }

        // ------------------------------------------------------------ creation

        public void Init(string id, int v, Color c, int f)
        {
            defId = id;
            variant = v;
            color = c;
            finish = f;
            CreateMaterials();
            ApplyColor(c);
            ApplyFinish(f);
            Rebuild();
            runtimeReady = true;
        }

        void CreateMaterials()
        {
            var d = Def;
            string tex = d != null ? d.primaryTex : "";
            float rep = d != null ? d.primaryRepeat : 0.5f;
            primary = string.IsNullOrEmpty(tex) ? MatLib.NewPlain(color, 0.45f) : MatLib.NewPBR(tex, color, rep, 1f, 1f);
            primary.name = "Item_" + defId + "_primary";
            primaryDark = new Material(primary) { name = "Item_" + defId + "_primaryDark" };
            secondary = MatLib.NewPlain(Color.white);
            secondary.name = "Item_" + defId + "_secondary";
            ApplyVariantTexture();
        }

        void ApplyVariantTexture()
        {
            var d = Def;
            if (d == null || d.variantTex == null || primary == null) return;
            string t = d.variantTex[Mathf.Clamp(variant, 0, d.variantTex.Length - 1)];
            MatLib.SetPBR(primary, t, color, 1f, 1f, 1f);
            primary.SetTextureScale("_BaseMap", Vector2.one);
            MatLib.SetPBR(primaryDark, t, Palettes.Darken(color, 0.8f), 1f, 1f, 1f);
            primaryDark.SetTextureScale("_BaseMap", Vector2.one);
        }

        /// <summary>For items saved in the scene: give this item its own material instances
        /// so runtime changes never modify the saved assets.</summary>
        public void PrepareRuntime()
        {
            if (runtimeReady) return;
            runtimeReady = true;
            var map = new Dictionary<Material, Material>();
            if (primary == null || secondary == null || primaryDark == null) { CreateMaterials(); }
            else
            {
                primary = Inst(primary, map);
                primaryDark = Inst(primaryDark, map);
                secondary = Inst(secondary, map);
            }
            for (int i = 0; i < modelTints.Count; i++) modelTints[i] = Inst(modelTints[i], map);
            if (map.Count > 0)
                foreach (var r in GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        Material n;
                        if (mats[i] != null && map.TryGetValue(mats[i], out n)) { mats[i] = n; changed = true; }
                    }
                    if (changed) r.sharedMaterials = mats;
                }
            ApplyColor(color);
            ApplyFinish(finish);
        }

        static Material Inst(Material m, Dictionary<Material, Material> map)
        {
            if (m == null) return null;
            Material n;
            if (map.TryGetValue(m, out n)) return n;
            n = new Material(m);
            map[m] = n;
            return n;
        }

        public void AddModelTint(Material m)
        {
            modelTints.Add(m);
            m.SetColor("_BaseColor", color);
        }

        // ------------------------------------------------------------ edits

        public void ApplyColor(Color c)
        {
            color = c;
            if (primary != null) primary.SetColor("_BaseColor", c);
            if (primaryDark != null) primaryDark.SetColor("_BaseColor", Palettes.Darken(c, 0.72f));
            foreach (var m in modelTints) if (m != null) m.SetColor("_BaseColor", c);
        }

        public void ApplyFinish(int f)
        {
            finish = Mathf.Clamp(f, 0, Palettes.Finishes.Length - 1);
            if (secondary != null) MatLib.ApplyFinish(secondary, Palettes.Finishes[finish]);
        }

        public void SetVariant(int v)
        {
            var d = Def;
            if (d == null) return;
            int n = d.variants.Length;
            variant = ((v % n) + n) % n;
            ApplyVariantTexture();
            ApplyColor(color);
            Rebuild();
            isStatic = false; // rebuilt geometry is lit by light probes from now on
        }

        public void Rebuild()
        {
            var old = new List<Transform>();
            foreach (Transform ch in transform) old.Add(ch);
            foreach (var ch in old)
            {
                ch.SetParent(null, false);
                if (Application.isPlaying) Destroy(ch.gameObject); else DestroyImmediate(ch.gameObject);
            }
            modelTints.Clear();
            var d = Def;
            if (d == null) return;
            var b = new FurnitureBuilder(this);
            d.build(variant, b);
            if (d.contactShadow && !isStatic) AddContactShadow();
        }

        void AddContactShadow()
        {
            var lb = LocalBounds();
            if (lb.size.x < 0.05f || lb.size.z < 0.05f) return;
            var go = new GameObject("ContactShadow");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(lb.center.x, 0.004f, lb.center.z);
            go.transform.localScale = new Vector3(lb.size.x * 1.12f + 0.12f, 1f, lb.size.z * 1.12f + 0.12f);
            go.AddComponent<MeshFilter>().sharedMesh = MeshUtil.QuadXZ;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = MatLib.ContactShadow;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        /// <summary>Bounds of all meshes in this item's local space.</summary>
        public Bounds LocalBounds()
        {
            bool any = false;
            var b = new Bounds();
            var w2l = transform.worldToLocalMatrix;
            foreach (var mf in GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || mf.name == "ContactShadow") continue;
                var mb = mf.sharedMesh.bounds;
                var m = w2l * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(c);
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }

        public Bounds GetBounds()
        {
            var rs = GetComponentsInChildren<Renderer>();
            bool any = false;
            var b = new Bounds(transform.position, Vector3.one * 0.3f);
            foreach (var r in rs)
            {
                if (r.name == "ContactShadow") continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        public void SetCollidersEnabled(bool on)
        {
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = on;
        }
    }

    /// <summary>Marks a light that belongs to a lamp: switched on in the evening / at night.</summary>
    public class LampLight : MonoBehaviour
    {
        public static readonly List<LampLight> All = new List<LampLight>();
        public float baseIntensity = 1f;
        void Awake() { All.Add(this); }
        void OnDestroy() { All.Remove(this); }
    }

    /// <summary>Stored on each renderer of an imported model prefab: the role of every material slot.</summary>
    public class ModelPart : MonoBehaviour
    {
        public string[] roles;
    }

    /// <summary>Helper used by catalog build functions to add parts.
    /// Coordinates are local: +Z is the front of the item, Y=0 is the floor.</summary>
    public class FurnitureBuilder
    {
        readonly FurnitureItem item;
        Transform cur;
        readonly Stack<Transform> stack = new Stack<Transform>();
        int book;

        public FurnitureBuilder(FurnitureItem it)
        {
            item = it;
            cur = it.transform;
        }

        public FurnitureItem Item { get { return item; } }
        public Transform Root { get { return cur; } }

        public void Push(float x, float z, float rotY, float y = 0f)
        {
            var g = new GameObject("group").transform;
            g.SetParent(cur, false);
            g.localPosition = new Vector3(x, y, z);
            g.localRotation = Quaternion.Euler(0f, rotY, 0f);
            stack.Push(cur);
            cur = g;
        }

        public void Pop() { if (stack.Count > 0) cur = stack.Pop(); }

        public Material M(S s)
        {
            switch (s)
            {
                case S.Primary: return item.PrimaryMat;
                case S.PrimaryDark: return item.PrimaryDarkMat;
                case S.Secondary: return item.SecondaryMat;
                case S.Book: return MatLib.Book(book++ * 3 + 1);
                default: return MatLib.Fixed(s);
            }
        }

        GameObject Part(Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 scale, bool collider = true, bool castShadow = true)
        {
            var go = new GameObject(mat != null ? mat.name : "part");
            go.transform.SetParent(cur, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            if (!castShadow) r.shadowCastingMode = ShadowCastingMode.Off;
            if (collider) go.AddComponent<BoxCollider>();
            return go;
        }

        bool Shadow(S s) { return s != S.Glass && s != S.Light; }

        public GameObject Box(S s, float cx, float y0, float cz, float sx, float sy, float sz, float rotY = 0f)
        {
            return Part(MeshUtil.Box(new Vector3(sx, sy, sz)), M(s), new Vector3(cx, y0 + sy * 0.5f, cz), Quaternion.Euler(0f, rotY, 0f), Vector3.one, true, Shadow(s));
        }

        /// <summary>Rounded box with bottom at y0.</summary>
        public GameObject RBox(S s, float cx, float y0, float cz, float sx, float sy, float sz, float r, float rotY = 0f)
        {
            return Part(MeshUtil.RoundedBox(new Vector3(sx, sy, sz), r), M(s), new Vector3(cx, y0 + sy * 0.5f, cz), Quaternion.Euler(0f, rotY, 0f), Vector3.one, true, Shadow(s));
        }

        /// <summary>Rounded box by centre with arbitrary rotation.</summary>
        public GameObject RBoxR(S s, Vector3 c, Vector3 size, float r, Vector3 euler)
        {
            return Part(MeshUtil.RoundedBox(size, r), M(s), c, Quaternion.Euler(euler), Vector3.one, true, Shadow(s));
        }

        public GameObject BoxR(S s, Vector3 center, Vector3 size, Vector3 euler)
        {
            return Part(MeshUtil.Box(size), M(s), center, Quaternion.Euler(euler), Vector3.one, true, Shadow(s));
        }

        public GameObject Cyl(S s, float cx, float y0, float cz, float d, float h)
        {
            return Part(MeshUtil.Cylinder, M(s), new Vector3(cx, y0 + h * 0.5f, cz), Quaternion.identity, new Vector3(d, h, d), true, Shadow(s));
        }

        public GameObject CylE(S s, float cx, float y0, float cz, float dx, float h, float dz)
        {
            return Part(MeshUtil.Cylinder, M(s), new Vector3(cx, y0 + h * 0.5f, cz), Quaternion.identity, new Vector3(dx, h, dz), true, Shadow(s));
        }

        public GameObject CylBetween(S s, Vector3 a, Vector3 b, float d)
        {
            Vector3 dir = b - a;
            return Part(MeshUtil.Cylinder, M(s), (a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, dir), new Vector3(d, dir.magnitude, d), true, Shadow(s));
        }

        public GameObject Sphere(S s, Vector3 c, Vector3 size)
        {
            return Part(MeshUtil.Sphere, M(s), c, Quaternion.identity, size, true, Shadow(s));
        }

        /// <summary>Flat picture/plane facing +Z with its own material.</summary>
        public GameObject Plane(Material m, Vector3 center, float w, float h, float rotY = 0f)
        {
            return Part(MeshUtil.QuadXY(w, h), m, center, Quaternion.Euler(0f, rotY, 0f), Vector3.one, false, false);
        }

        /// <summary>Realtime point light that switches on in the evening and at night.</summary>
        public Light LampLight(Vector3 pos, float range = 2.5f, float intensity = 0.8f)
        {
            var go = new GameObject("LampLight");
            go.transform.SetParent(cur, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = range;
            l.intensity = intensity;
            l.color = new Color(1f, 0.82f, 0.6f);
            l.shadows = LightShadows.None;
            go.AddComponent<LampLight>().baseIntensity = intensity;
            return l;
        }

        /// <summary>Instantiate an imported model (prefab in Resources/FlatWalkthrough/Models).
        /// Material slots marked "primary" follow the item's colour, "secondary" its finish, "light" glows.</summary>
        public GameObject Model(string name, Vector3 pos, float rotY = 0f, float scale = 1f)
        {
            var prefab = Resources.Load<GameObject>("FlatWalkthrough/Models/" + name);
            if (prefab == null)
            {
                Debug.LogWarning("[Flat Walkthrough] Model not found: " + name + " (run Tools > Flat Walkthrough > 1. Setup Project)");
                return null;
            }
            var go = Object.Instantiate(prefab, cur, false);
            go.name = name;
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            go.transform.localScale = Vector3.one * scale;
            foreach (var part in go.GetComponentsInChildren<ModelPart>(true))
            {
                var r = part.GetComponent<Renderer>();
                if (r == null || part.roles == null) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length && i < part.roles.Length; i++)
                {
                    switch (part.roles[i])
                    {
                        case "primary":
                            if (mats[i] != null)
                            {
                                var t = new Material(mats[i]);
                                t.name = mats[i].name + "_tint";
                                item.AddModelTint(t);
                                mats[i] = t;
                            }
                            break;
                        case "secondary": mats[i] = item.SecondaryMat; break;
                        case "light": mats[i] = MatLib.Emissive("Lamp"); break;
                    }
                }
                r.sharedMaterials = mats;
            }
            return go;
        }
    }
}
