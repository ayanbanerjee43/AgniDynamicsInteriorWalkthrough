using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlatWalkthrough
{
    /// <summary>Root of the generated apartment (saved in the scene by the editor builder).</summary>
    public class FlatSceneRoot : MonoBehaviour
    {
        public bool baked;                 // built for lightmapping (static geometry + baked lights)
        public Light sun;
        public Material[] emissiveMats;    // aligned with MatLib.EmissiveGroups
        public FlatLightingData lightingData;
    }

    // ------------------------------------------------------------------ lighting scenarios

    [Serializable]
    public class BakedScenario
    {
        public string name;
        public Texture2D[] color;
        public Texture2D[] dir;
        public float[] probes;   // 27 floats per probe
        public float[] ambient;  // 27 floats
    }

    /// <summary>Lightmaps + probes for each scenario, written by Tools > Flat Walkthrough > 3. Bake Lighting.</summary>
    public class FlatLightingData : ScriptableObject
    {
        public List<BakedScenario> scenarios = new List<BakedScenario>();

        public BakedScenario Find(string n)
        {
            foreach (var s in scenarios) if (s != null && s.name == n) return s;
            return null;
        }

        public static float[] Pack(SphericalHarmonicsL2[] sh)
        {
            var f = new float[sh.Length * 27];
            for (int i = 0; i < sh.Length; i++)
                for (int c = 0; c < 3; c++)
                    for (int k = 0; k < 9; k++) f[i * 27 + c * 9 + k] = sh[i][c, k];
            return f;
        }

        public static SphericalHarmonicsL2[] Unpack(float[] f)
        {
            var sh = new SphericalHarmonicsL2[f.Length / 27];
            for (int i = 0; i < sh.Length; i++)
                for (int c = 0; c < 3; c++)
                    for (int k = 0; k < 9; k++) sh[i][c, k] = f[i * 27 + c * 9 + k];
            return sh;
        }
    }

    /// <summary>Container asset for the generated meshes of the baked scene.</summary>
    public class FlatMeshBank : ScriptableObject { }

    public class ScenarioDef
    {
        public string name, sky;
        public bool sunOn;
        public float sunIntensity, sunElevation, sunU;
        public Color sunColor;
        public float lamps, emission, exposure, temperature, bloom, skyExposure;
        public int Bit(int index) { return 1 << index; }
    }

    public static class Scenarios
    {
        public static readonly ScenarioDef[] All =
        {
            new ScenarioDef { name = "Day", sky = "Sky_Day", sunOn = true, sunIntensity = 3.2f, sunElevation = 32f, sunU = 0.5997f,
                sunColor = new Color(1f, 0.95f, 0.88f), lamps = 0.35f, emission = 0.4f, exposure = 1.0f, temperature = 4f, bloom = 0.3f, skyExposure = 1f },
            new ScenarioDef { name = "Evening", sky = "Sky_Evening", sunOn = true, sunIntensity = 2.4f, sunElevation = 9f, sunU = 0.5997f,
                sunColor = new Color(1f, 0.58f, 0.32f), lamps = 1.3f, emission = 1.3f, exposure = 1.35f, temperature = 10f, bloom = 0.5f, skyExposure = 1f },
            new ScenarioDef { name = "Night", sky = "Sky_Night", sunOn = false, sunIntensity = 0f, sunElevation = 40f, sunU = 0.3f,
                sunColor = Color.white, lamps = 1.5f, emission = 1.5f, exposure = 1.6f, temperature = 6f, bloom = 0.65f, skyExposure = 1.2f },
        };

        public static string[] Names
        {
            get { var n = new string[All.Length]; for (int i = 0; i < n.Length; i++) n[i] = All[i].name; return n; }
        }

        /// <summary>Direction the sun light travels, matching the sun's position in the HDRI.</summary>
        public static Quaternion SunRotation(ScenarioDef s)
        {
            float lon = (0.5f - s.sunU) * Mathf.PI * 2f;
            float el = s.sunElevation * Mathf.Deg2Rad;
            var toSun = new Vector3(Mathf.Cos(el) * Mathf.Cos(lon), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Sin(lon));
            return Quaternion.LookRotation(-toSun);
        }

        /// <summary>Applies the parts of a scenario that are the same in the editor bake and at runtime.</summary>
        public static void ApplyCommon(ScenarioDef s, int index, Light sun)
        {
            var sky = Resources.Load<Material>("FlatWalkthrough/Skies/" + s.sky);
            if (sky != null)
            {
                sky.SetFloat("_Exposure", s.skyExposure);
                RenderSettings.skybox = sky;
            }
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.35f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.fog = false;
            if (sun != null)
            {
                sun.enabled = s.sunOn;
                sun.intensity = s.sunIntensity;
                sun.color = s.sunColor;
                sun.transform.rotation = SunRotation(s);
                RenderSettings.sun = sun;
            }
            foreach (var g in MatLib.EmissiveGroups) MatLib.SetEmission(g, g == "Mirror" ? Mathf.Max(0.6f, s.emission) : s.emission);
        }
    }

    // ------------------------------------------------------------------ factory

    public struct FurnitureSpec
    {
        public string id, key;
        public int variant, finish;
        public float x, z, rot;
        public bool isStatic;
        public Color? color;
        public FurnitureSpec(string id, int v, float x, float z, float rot, bool st = false, Color? c = null, int f = -1)
        { this.id = id; variant = v; this.x = x; this.z = z; this.rot = rot; isStatic = st; color = c; finish = f; key = ""; }
    }

    /// <summary>Builds the whole apartment. Used by the editor (for baking) and at runtime as a fallback
    /// when the scene hasn't been built yet.</summary>
    public static class FlatFactory
    {
        public static readonly FurnitureSpec[] DefaultFurniture =
        {
            // living & dining
            new FurnitureSpec("rug", 1, 2.25f, 2.9f, 90f),
            new FurnitureSpec("tvunit", 0, 0.33f, 2.9f, 90f),
            new FurnitureSpec("sofa", 0, 3.35f, 2.9f, -90f),
            new FurnitureSpec("coffeetable", 0, 2.05f, 2.75f, 90f),
            new FurnitureSpec("armchair", 0, 1.7f, 4.6f, 160f),
            new FurnitureSpec("sidetable", 0, 3.4f, 4.35f, 0f),
            new FurnitureSpec("floorlamp", 1, 0.55f, 4.8f, 0f),
            new FurnitureSpec("dining", 0, 5.45f, 2.6f, 90f),
            new FurnitureSpec("console", 0, 2.2f, 5.2f, 180f),
            new FurnitureSpec("plant", 0, 0.55f, 1.12f, 30f),
            new FurnitureSpec("plant", 2, 6.55f, 0.55f, 0f),
            // balcony
            new FurnitureSpec("plant", 1, 3.0f, -1.55f, 0f),
            new FurnitureSpec("plant", 2, 6.2f, -1.6f, 40f),
            // kitchen
            new FurnitureSpec("kitchen", 0, 11.88f, 0.12f, 0f, true),
            // master bedroom
            new FurnitureSpec("rug", 0, 2.25f, 8.0f, 0f),
            new FurnitureSpec("bed", 0, 2.25f, 8.69f, 180f),
            new FurnitureSpec("nightstand", 0, 0.95f, 9.6f, 180f),
            new FurnitureSpec("nightstand", 0, 3.55f, 9.6f, 180f),
            new FurnitureSpec("wardrobe", 0, 4.07f, 7.8f, -90f, true),
            new FurnitureSpec("desk", 0, 0.42f, 6.25f, 90f),
            new FurnitureSpec("plant", 2, 0.35f, 9.55f, 0f),
            // guest bedroom
            new FurnitureSpec("bed", 1, 10.71f, 7.75f, -90f, false, new Color(0.66f, 0.3f, 0.2f)),
            new FurnitureSpec("nightstand", 1, 11.6f, 9.5f, -90f),
            new FurnitureSpec("nightstand", 1, 11.6f, 6.0f, -90f),
            new FurnitureSpec("wardrobe", 1, 7.93f, 8.4f, 90f, true),
            new FurnitureSpec("armchair", 2, 9.0f, 9.3f, 160f, false, new Color(0.08f, 0.34f, 0.26f)),
            new FurnitureSpec("floorlamp", 1, 8.55f, 9.55f, 0f),
            new FurnitureSpec("bookshelf", 1, 10.4f, 5.87f, 0f),
            // bathroom
            new FurnitureSpec("shower", 0, 5.22f, 9.38f, 180f, true),
            new FurnitureSpec("toilet", 0, 7.1f, 9.3f, -90f, true),
            new FurnitureSpec("vanity", 0, 7.13f, 8.0f, -90f, true),
            new FurnitureSpec("plant", 2, 4.85f, 7.4f, 0f),
            // hallway
            new FurnitureSpec("plant", 2, 7.2f, 6.75f, 0f),
        };

        public static FurnitureItem Spawn(Transform parent, FurnitureSpec s)
        {
            var def = FurnitureCatalog.Get(s.id);
            if (def == null) return null;
            var go = new GameObject(def.name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(s.x, 0f, s.z);
            go.transform.rotation = Quaternion.Euler(0f, s.rot, 0f);
            var item = go.AddComponent<FurnitureItem>();
            item.isStatic = s.isStatic;
            item.sceneKey = s.key;
            item.Init(s.id, s.variant, s.color ?? def.defaultColor, s.finish < 0 ? def.defaultFinish : s.finish);
            return item;
        }

        public static FlatSceneRoot Create(Transform parent, bool forBake, BuildContext ctx, FlatLayout layout)
        {
            var go = new GameObject("FlatWalkthrough Scene");
            if (parent != null) go.transform.SetParent(parent, false);
            var root = go.AddComponent<FlatSceneRoot>();
            root.baked = forBake;
            ctx.forBake = forBake;
            layout.Build(go.transform, ctx);

            // sun
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(go.transform, false);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.92f;
            sun.shadowNormalBias = 0.4f;
            root.sun = sun;

            // one soft realtime light per room when there is no bake
            if (!forBake)
            {
                var lights = new GameObject("RoomLights").transform;
                lights.SetParent(go.transform, false);
                foreach (var r in layout.rooms)
                    layout.PointLight(lights, new Vector3(r.Center.x, r.height - 0.5f, r.Center.z), Mathf.Max(r.W, r.D) * 1.1f + 1.5f, 2.6f,
                        ScenarioLight.Day | ScenarioLight.Evening | ScenarioLight.Night, false);
            }

            // reflection probes, one per room (realtime, rendered after each lighting change)
            var probes = new GameObject("ReflectionProbes").transform;
            probes.SetParent(go.transform, false);
            foreach (var r in layout.rooms)
            {
                var pg = new GameObject("Probe_" + r.name);
                pg.transform.SetParent(probes, false);
                pg.transform.position = new Vector3(r.Center.x, 1.4f, r.Center.z);
                var p = pg.AddComponent<ReflectionProbe>();
                p.mode = ReflectionProbeMode.Realtime;
                p.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                p.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
                p.boxProjection = true;
                p.resolution = 128;
                p.hdr = true;
                p.size = new Vector3(r.W, r.height, r.D);
                p.center = new Vector3(0f, r.height * 0.5f - 1.4f, 0f);
                p.blendDistance = 0.4f;
            }

            // furniture
            var furn = new GameObject("Furniture").transform;
            furn.SetParent(go.transform, false);
            for (int i = 0; i < DefaultFurniture.Length; i++)
            {
                var s = DefaultFurniture[i];
                s.key = "scene" + i;
                var it = Spawn(furn, s);
                if (it != null && s.isStatic) ctx.statics.Add(it.gameObject);
            }

            root.emissiveMats = new Material[MatLib.EmissiveGroups.Length];
            for (int i = 0; i < root.emissiveMats.Length; i++) root.emissiveMats[i] = MatLib.Emissive(MatLib.EmissiveGroups[i]);
            return root;
        }

        /// <summary>Light probe positions: a grid in every room plus the balcony.</summary>
        public static List<Vector3> ProbePositions(FlatLayout layout)
        {
            var l = new List<Vector3>();
            foreach (var r in layout.rooms)
            {
                int nx = Mathf.Max(2, Mathf.RoundToInt(r.W / 0.9f));
                int nz = Mathf.Max(2, Mathf.RoundToInt(r.D / 0.9f));
                foreach (float y in new[] { 0.3f, 1.1f, 1.9f, r.height - 0.35f })
                    for (int i = 0; i <= nx; i++)
                        for (int k = 0; k <= nz; k++)
                            l.Add(new Vector3(Mathf.Lerp(r.x0 + 0.25f, r.x1 - 0.25f, i / (float)nx), y, Mathf.Lerp(r.z0 + 0.25f, r.z1 - 0.25f, k / (float)nz)));
            }
            for (int i = 0; i <= 4; i++)
                foreach (float y in new[] { 0.3f, 1.5f })
                    foreach (float z in new[] { -1.7f, -0.4f })
                        l.Add(new Vector3(2.8f + i * 0.95f, y, z));
            return l;
        }
    }
}
