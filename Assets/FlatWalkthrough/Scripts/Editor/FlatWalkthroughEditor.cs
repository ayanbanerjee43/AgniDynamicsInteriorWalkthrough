using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace FlatWalkthrough.EditorTools
{
    /// <summary>
    /// Tools > Flat Walkthrough
    ///   1. Setup Project         – URP + WebGL settings, template materials, skyboxes, model prefabs
    ///   2. Build Scene           – generates the apartment as a saved, lightmap-ready scene
    ///   3. Bake Lighting         – bakes Day, Evening and Night and stores them for runtime switching
    ///   4. Build WebGL
    ///   Build Everything (1-3)
    /// </summary>
    [InitializeOnLoad]
    public static class FlatWalkthroughEditor
    {
        public const string Root = "Assets/FlatWalkthrough";
        const string Res = Root + "/Resources/FlatWalkthrough";
        const string TemplatesDir = Res + "/Templates";
        const string SkiesDir = Res + "/Skies";
        const string ModelsOut = Res + "/Models";
        const string TexDir = Res + "/Textures";
        const string ModelsIn = Root + "/Art/Models";
        const string HdriDir = Root + "/Art/HDRI";
        const string SceneDir = Root + "/Scenes";
        public const string ScenePath = SceneDir + "/Residence.unity";
        const string GenDir = Root + "/Generated";
        const string BuildDir = "Builds/WebGL";

        static FlatWalkthroughEditor()
        {
            EditorApplication.delayCall += FirstRun;
        }

        static void FirstRun()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (AssetDatabase.LoadAssetAtPath<Material>(TemplatesDir + "/FlatPBR.mat") == null)
            {
                try { Setup(false); }
                catch (Exception e) { Debug.LogException(e); return; }
            }
            if (!File.Exists(ScenePath) && !SessionState.GetBool("FlatWalkthrough.Asked", false))
            {
                SessionState.SetBool("FlatWalkthrough.Asked", true);
                int c = EditorUtility.DisplayDialogComplex("Flat Walkthrough",
                    "Build the apartment scene now?\n\n'Build + Bake' also bakes Day / Evening / Night lighting (takes a few minutes on a GPU).",
                    "Build + Bake", "Later", "Build only");
                if (c == 0) { BuildScene(false); Bake(false); }
                else if (c == 2) BuildScene(false);
            }
        }

        // ================================================================== menu

        [MenuItem("Tools/Flat Walkthrough/1. Setup Project", false, 1)]
        static void SetupMenu() { Setup(true); }

        [MenuItem("Tools/Flat Walkthrough/2. Build Scene", false, 2)]
        static void BuildSceneMenu() { BuildScene(true); }

        [MenuItem("Tools/Flat Walkthrough/3. Bake Lighting (final quality)", false, 3)]
        static void BakeMenu() { Bake(false); }

        [MenuItem("Tools/Flat Walkthrough/3b. Bake Lighting (quick preview)", false, 4)]
        static void QuickBakeMenu() { Bake(true); }

        [MenuItem("Tools/Flat Walkthrough/4. Build WebGL", false, 20)]
        static void BuildWebGLMenu() { BuildWebGL(); }

        [MenuItem("Tools/Flat Walkthrough/Build Everything (1 + 2 + 3)", false, 40)]
        static void Everything()
        {
            Setup(false);
            if (BuildScene(true)) Bake(false);
        }

        [MenuItem("Tools/Flat Walkthrough/Clear Saved Design (PlayerPrefs)", false, 60)]
        static void ClearSave()
        {
            PlayerPrefs.DeleteKey("FlatWalkthrough.Save.v2");
            PlayerPrefs.Save();
            Debug.Log("[Flat Walkthrough] Saved design cleared.");
        }

        // ================================================================== 1. setup

        public static void Setup(bool dialog)
        {
            if (GraphicsSettings.defaultRenderPipeline == null)
            {
                EditorUtility.DisplayDialog("Flat Walkthrough",
                    "This project needs the Universal Render Pipeline.\n\nCreate the project from the 'Universal 3D' template in Unity Hub (Unity 6), then copy the FlatWalkthrough folder in again.", "OK");
                return;
            }
            EditorUtility.DisplayProgressBar("Flat Walkthrough", "Player settings", 0.1f);
            try
            {
                ApplyPlayerSettings();
                ConfigureURP();
                EditorUtility.DisplayProgressBar("Flat Walkthrough", "Texture import settings", 0.2f);
                FixImportSettings();
                EditorUtility.DisplayProgressBar("Flat Walkthrough", "Template materials", 0.4f);
                CreateTemplates();
                CreateSkies();
                EditorUtility.DisplayProgressBar("Flat Walkthrough", "Furniture models", 0.6f);
                CreateModelPrefabs();
                AssetDatabase.SaveAssets();
            }
            finally { EditorUtility.ClearProgressBar(); }
            if (dialog) EditorUtility.DisplayDialog("Flat Walkthrough", "Setup complete. Next: Tools > Flat Walkthrough > 2. Build Scene.", "OK");
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.productName = "The Residence";
            PlayerSettings.companyName = Branding.Company;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            // Linear colour needs WebGL 2 only. Having WebGL 1 / auto APIs causes
            // "Incompatible color space with graphics API" at build time.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.runInBackground = true;
            if (Directory.Exists("Assets/WebGLTemplates/Residence")) PlayerSettings.WebGL.template = "PROJECT:Residence";
        }

        static void SetProp(SerializedObject so, string name, int v) { var p = so.FindProperty(name); if (p != null) { if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v != 0; else p.intValue = v; /* intValue sets the enum's underlying value */ } }
        static void SetPropF(SerializedObject so, string name, float v) { var p = so.FindProperty(name); if (p != null) p.floatValue = v; }

        static void ConfigureURP()
        {
            var assets = new HashSet<RenderPipelineAsset>();
            if (GraphicsSettings.defaultRenderPipeline != null) assets.Add(GraphicsSettings.defaultRenderPipeline);
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                var a = QualitySettings.GetRenderPipelineAssetAt(i);
                if (a != null) assets.Add(a);
            }
            foreach (var a in assets)
            {
                var so = new SerializedObject(a);
                SetProp(so, "m_SupportsHDR", 1);
                SetProp(so, "m_MSAA", 1);
                SetPropF(so, "m_RenderScale", 1f);
                SetProp(so, "m_MainLightShadowsSupported", 1);
                SetProp(so, "m_MainLightShadowmapResolution", 2048);
                SetProp(so, "m_AdditionalLightsRenderingMode", 1);
                SetProp(so, "m_AdditionalLightsPerObjectLimit", 8);
                SetPropF(so, "m_ShadowDistance", 25f);
                SetProp(so, "m_ShadowCascadeCount", 2);
                SetProp(so, "m_SoftShadowsSupported", 1);
                SetProp(so, "m_MixedLightingSupported", 1);
                SetProp(so, "m_ReflectionProbeBlending", 1);
                SetProp(so, "m_ReflectionProbeBoxProjection", 1);
                SetProp(so, "m_LightProbeSystem", 0);
                so.ApplyModifiedPropertiesWithoutUndo();
                var list = so.FindProperty("m_RendererDataList");
                if (list != null)
                    for (int i = 0; i < list.arraySize; i++)
                    {
                        var rd = list.GetArrayElementAtIndex(i).objectReferenceValue;
                        if (rd == null) continue;
                        var rso = new SerializedObject(rd);
                        SetProp(rso, "m_RenderingMode", 0); // Forward: most reliable on WebGL 2
                        rso.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(rd);
                    }
                EditorUtility.SetDirty(a);
            }
        }

        static void FixImportSettings()
        {
            var paths = new List<string>();
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { TexDir, ModelsIn, HdriDir })) paths.Add(AssetDatabase.GUIDToAssetPath(g));
            var logoImp = AssetImporter.GetAtPath(Res + "/Branding/logo.png") as TextureImporter;
            if (logoImp != null && !logoImp.alphaIsTransparency)
            {
                logoImp.alphaIsTransparency = true; logoImp.mipmapEnabled = false; logoImp.wrapMode = TextureWrapMode.Clamp;
                logoImp.SaveAndReimport();
            }
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var p in paths)
                {
                    var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                    if (ti == null) continue;
                    bool changed = false;
                    string f = Path.GetFileNameWithoutExtension(p);
                    if (p.StartsWith(HdriDir))
                    {
                        int max = f.Contains("2k") ? 2048 : 1024;
                        if (ti.maxTextureSize != max || ti.mipmapEnabled) { ti.maxTextureSize = max; ti.mipmapEnabled = false; ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp; changed = true; }
                    }
                    else if (f.EndsWith("_normal"))
                    {
                        if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; changed = true; }
                    }
                    else if (f.EndsWith("_mask") || f.StartsWith("default_mask") || f == "contact_shadow")
                    {
                        if (ti.sRGBTexture) { ti.sRGBTexture = false; changed = true; }
                    }
                    if (!p.StartsWith(HdriDir))
                    {
                        if (ti.wrapMode != (f.StartsWith("rug_") || f.StartsWith("art_") || f == "contact_shadow" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat))
                        {
                            ti.wrapMode = f.StartsWith("rug_") || f.StartsWith("art_") || f == "contact_shadow" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                            changed = true;
                        }
                        if (ti.anisoLevel < 4) { ti.anisoLevel = 4; changed = true; }
                        if (ti.maxTextureSize > 1024) { ti.maxTextureSize = 1024; changed = true; }
                    }
                    if (changed) ti.SaveAndReimport();
                }
                foreach (var g in AssetDatabase.FindAssets("", new[] { ModelsIn }))
                {
                    var p = AssetDatabase.GUIDToAssetPath(g);
                    if (!p.EndsWith(".obj")) continue;
                    var mi = AssetImporter.GetAtPath(p) as ModelImporter;
                    if (mi == null) continue;
                    mi.importCameras = false;
                    mi.importLights = false;
                    mi.importAnimation = false;
                    mi.isReadable = false;
                    mi.importNormals = ModelImporterNormals.Import;
                    mi.importTangents = ModelImporterTangents.CalculateMikk;
                    mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                    mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
                    mi.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
        }

        // ------------------------------------------------------------ templates

        static Shader URP(string n)
        {
            var s = Shader.Find("Universal Render Pipeline/" + n);
            if (s == null) throw new Exception("URP shader not found: " + n);
            return s;
        }

        static Texture2D T(string name) { return AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + name + ".png"); }

        static Material SaveMat(Material m, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.shader = m.shader;
                existing.CopyPropertiesFromMaterial(m);
                existing.shaderKeywords = m.shaderKeywords;
                existing.renderQueue = m.renderQueue;
                existing.globalIlluminationFlags = m.globalIlluminationFlags;
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void Dir(string d) { if (!Directory.Exists(d)) Directory.CreateDirectory(d); }

        static void CreateTemplates()
        {
            Dir(TemplatesDir);
            var lit = URP("Lit");

            var pbr = new Material(lit) { name = "FlatPBR" };
            pbr.SetTexture("_BaseMap", null);
            pbr.SetTexture("_BumpMap", T("default_normal"));
            pbr.SetTexture("_MetallicGlossMap", T("default_mask"));
            pbr.SetFloat("_Smoothness", 0.5f);
            pbr.EnableKeyword("_NORMALMAP");
            pbr.EnableKeyword("_METALLICSPECGLOSSMAP");
            SaveMat(pbr, TemplatesDir + "/FlatPBR.mat");

            var clip = new Material(lit) { name = "FlatClip" };
            clip.SetFloat("_AlphaClip", 1f);
            clip.SetFloat("_Cutoff", 0.45f);
            clip.SetFloat("_Cull", 0f);
            clip.SetTexture("_BumpMap", T("default_normal"));
            clip.SetFloat("_Smoothness", 0.35f);
            clip.EnableKeyword("_ALPHATEST_ON");
            clip.EnableKeyword("_NORMALMAP");
            clip.SetOverrideTag("RenderType", "TransparentCutout");
            clip.renderQueue = (int)RenderQueue.AlphaTest;
            clip.doubleSidedGI = true;
            SaveMat(clip, TemplatesDir + "/FlatClip.mat");

            var glass = new Material(lit) { name = "FlatGlass" };
            glass.SetFloat("_Surface", 1f);
            glass.SetFloat("_Blend", 0f);
            glass.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            glass.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (glass.HasProperty("_SrcBlendAlpha")) glass.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (glass.HasProperty("_DstBlendAlpha")) glass.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            glass.SetFloat("_ZWrite", 0f);
            glass.SetFloat("_Smoothness", 0.96f);
            glass.SetColor("_BaseColor", new Color(0.85f, 0.92f, 0.95f, 0.18f));
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.SetOverrideTag("RenderType", "Transparent");
            glass.SetShaderPassEnabled("ShadowCaster", false);
            glass.renderQueue = (int)RenderQueue.Transparent;
            SaveMat(glass, TemplatesDir + "/FlatGlass.mat");

            var em = new Material(lit) { name = "FlatEmissive" };
            em.SetColor("_BaseColor", new Color(1f, 0.95f, 0.85f));
            em.SetColor("_EmissionColor", new Color(1f, 0.78f, 0.52f) * 3f);
            em.SetFloat("_Smoothness", 0.4f);
            em.EnableKeyword("_EMISSION");
            em.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            SaveMat(em, TemplatesDir + "/FlatEmissive.mat");

            var unlit = new Material(URP("Unlit")) { name = "FlatUnlit" };
            unlit.SetColor("_BaseColor", Color.white);
            SaveMat(unlit, TemplatesDir + "/FlatUnlit.mat");

            var shSh = Shader.Find("FlatWalkthrough/ContactShadow");
            if (shSh != null)
            {
                var cs = new Material(shSh) { name = "FlatContactShadow" };
                cs.SetTexture("_MainTex", T("contact_shadow"));
                cs.SetFloat("_Strength", 0.6f);
                SaveMat(cs, TemplatesDir + "/FlatContactShadow.mat");
            }
        }

        static void CreateSkies()
        {
            Dir(SkiesDir);
            var pano = Shader.Find("Skybox/Panoramic");
            if (pano == null) { Debug.LogWarning("Skybox/Panoramic shader missing"); return; }
            var map = new Dictionary<string, string> { { "Sky_Day", "san_giuseppe_bridge_2k" }, { "Sky_Evening", "venice_sunset_1k" }, { "Sky_Night", "moonless_golf_1k" } };
            foreach (var kv in map)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture>(HdriDir + "/" + kv.Value + ".hdr");
                var m = new Material(pano) { name = kv.Key };
                m.SetTexture("_MainTex", tex);
                m.SetFloat("_Mapping", 1f);
                m.SetFloat("_ImageType", 0f);
                m.SetFloat("_Exposure", 1f);
                m.SetFloat("_Rotation", 0f);
                m.EnableKeyword("_MAPPING_LATITUDE_LONGITUDE_LAYOUT");
                SaveMat(m, SkiesDir + "/" + kv.Key + ".mat");
            }
        }

        // ------------------------------------------------------------ models

#pragma warning disable 0649
        [Serializable] class ManMat { public string name, role, alpha, albedo, normal, mask, emission; public float[] color; public float metallic, smoothness; }
        [Serializable] class Manifest { public string name; public float[] size; public ManMat[] materials; }
#pragma warning restore 0649

        static void CreateModelPrefabs()
        {
            Dir(ModelsOut);
            foreach (var dir in Directory.GetDirectories(ModelsIn))
            {
                string name = Path.GetFileName(dir);
                string objPath = dir.Replace('\\', '/') + "/" + name + ".obj";
                string jsonPath = dir + "/" + name + ".json";
                if (!File.Exists(objPath) || !File.Exists(jsonPath)) continue;
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(objPath);
                if (model == null) { Debug.LogWarning("[Flat Walkthrough] Could not load " + objPath); continue; }
                var man = JsonUtility.FromJson<Manifest>(File.ReadAllText(jsonPath));
                var byName = new Dictionary<string, ManMat>();
                foreach (var m in man.materials) byName[m.name] = m;

                string matDir = dir.Replace('\\', '/') + "/Materials";
                Dir(matDir);
                var built = new Dictionary<string, Material>();
                var inst = UnityEngine.Object.Instantiate(model);
                inst.name = name;
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    var roles = new string[mats.Length];
                    bool glassy = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        string mn = mats[i] != null ? mats[i].name.Replace(" (Instance)", "") : "";
                        ManMat mm;
                        if (!byName.TryGetValue(mn, out mm))
                        {
                            // single-material fallback: match by renderer / group name
                            foreach (var kv in byName) if (r.name.Contains(kv.Key) || kv.Key.Contains(r.name)) { mm = kv.Value; break; }
                        }
                        if (mm == null) { roles[i] = "keep"; continue; }
                        Material mat;
                        if (!built.TryGetValue(mm.name, out mat))
                        {
                            mat = BuildModelMaterial(mm, dir.Replace('\\', '/'));
                            mat = SaveMat(mat, matDir + "/" + mm.name + ".mat");
                            built[mm.name] = mat;
                        }
                        mats[i] = mat;
                        roles[i] = mm.role;
                        if (mm.role == "glass" || mm.role == "light") glassy = true;
                    }
                    r.sharedMaterials = mats;
                    var part = r.gameObject.AddComponent<ModelPart>();
                    part.roles = roles;
                    if (glassy && mats.Length == 1) r.shadowCastingMode = ShadowCastingMode.Off;
                    if (r.GetComponent<Collider>() == null) r.gameObject.AddComponent<BoxCollider>();
                }
                PrefabUtility.SaveAsPrefabAsset(inst, ModelsOut + "/" + name + ".prefab");
                UnityEngine.Object.DestroyImmediate(inst);
            }
        }

        static Material BuildModelMaterial(ManMat mm, string dir)
        {
            Func<string, Texture2D> load = f => string.IsNullOrEmpty(f) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/" + f);
            var c = mm.color != null && mm.color.Length >= 3 ? new Color(mm.color[0], mm.color[1], mm.color[2], mm.color.Length > 3 ? mm.color[3] : 1f) : Color.white;
            var tpl = AssetDatabase.LoadAssetAtPath<Material>(TemplatesDir + "/" + (mm.role == "glass" ? "FlatGlass" : mm.role == "leaf" ? "FlatClip" : mm.role == "light" ? "FlatEmissive" : "FlatPBR") + ".mat");
            var m = new Material(tpl) { name = mm.name };
            var a = load(mm.albedo); var n = load(mm.normal); var k = load(mm.mask);
            if (mm.role == "glass")
            {
                m.SetColor("_BaseColor", new Color(Mathf.Max(c.r, 0.8f), Mathf.Max(c.g, 0.85f), Mathf.Max(c.b, 0.9f), 0.2f));
                return m;
            }
            if (mm.role == "leaf")
            {
                m.SetTexture("_BaseMap", a);
                if (n != null) m.SetTexture("_BumpMap", n);
                m.SetColor("_BaseColor", c);
                return m;
            }
            if (mm.role == "light") return m;
            m.SetTexture("_BaseMap", a);
            m.SetTexture("_BumpMap", n != null ? n : T("default_normal"));
            if (k != null) { m.SetTexture("_MetallicGlossMap", k); m.SetFloat("_Smoothness", 1f); }
            else
            {
                m.SetTexture("_MetallicGlossMap", T(mm.metallic > 0.5f ? "default_mask_metal" : "default_mask"));
                m.SetFloat("_Smoothness", Mathf.Clamp01(mm.smoothness));
            }
            m.SetColor("_BaseColor", c);
            return m;
        }

        // ================================================================== 2. build scene

        public static bool BuildScene(bool askToSave)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(TemplatesDir + "/FlatPBR.mat") == null) Setup(false);
            if (askToSave && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;

            EditorUtility.DisplayProgressBar("Flat Walkthrough", "Building the apartment...", 0.2f);
            try
            {
                MatLib.ClearCaches();
                MeshUtil.ClearCaches();
                Dir(SceneDir);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var layout = new FlatLayout();
                var ctx = new BuildContext();
                var root = FlatFactory.Create(null, true, ctx, layout);
                var appGo = new GameObject("FlatApp");
                appGo.AddComponent<FlatApp>();

                EditorUtility.DisplayProgressBar("Flat Walkthrough", "Marking static geometry", 0.4f);
                var glass = MatLib.Fixed(S.Glass);
                foreach (var go in ctx.statics)
                    foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    {
                        var r = t.GetComponent<Renderer>();
                        if (r != null && (r.sharedMaterial == glass || (r.sharedMaterial != null && r.sharedMaterial.renderQueue >= 3000))) continue;
                        if (t.GetComponent<LampLight>() != null) continue;
                        if (t.GetComponentInParent<ModelPart>() != null) continue; // imported models stay probe-lit
                        GameObjectUtility.SetStaticEditorFlags(t.gameObject,
                            StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic |
                            StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
                    }
                foreach (var r in ctx.smallEmitters)
                {
                    var mr = r as MeshRenderer;
                    if (mr != null) mr.scaleInLightmap = 6f;
                }
                foreach (var l in root.GetComponentsInChildren<Light>(true))
                {
                    if (l == root.sun) { l.lightmapBakeType = LightmapBakeType.Mixed; l.shadowAngle = 1.2f; continue; }
                    var sl = l.GetComponent<ScenarioLight>();
                    if (sl != null && sl.bakedOnly) { l.lightmapBakeType = LightmapBakeType.Baked; l.shadowRadius = 0.06f; l.enabled = true; }
                    else l.lightmapBakeType = LightmapBakeType.Realtime;
                }

                var lpg = new GameObject("LightProbes").AddComponent<LightProbeGroup>();
                lpg.transform.SetParent(root.transform, false);
                lpg.probePositions = FlatFactory.ProbePositions(layout).ToArray();

                // lighting settings + environment
                Dir(GenDir);
                var lsPath = GenDir + "/ResidenceLighting.lighting";
                var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(lsPath);
                if (ls == null) { ls = new LightingSettings { name = "ResidenceLighting" }; AssetDatabase.CreateAsset(ls, lsPath); }
                ConfigureLighting(ls, false);
                Lightmapping.lightingSettings = ls;
                RegisterEmissives(root);
                Scenarios.ApplyCommon(Scenarios.All[0], 0, root.sun);

                var ldPath = GenDir + "/ResidenceLightingData.asset";
                var ld = AssetDatabase.LoadAssetAtPath<FlatLightingData>(ldPath);
                if (ld == null) { ld = ScriptableObject.CreateInstance<FlatLightingData>(); AssetDatabase.CreateAsset(ld, ldPath); }
                ld.scenarios.Clear();
                EditorUtility.SetDirty(ld);
                root.lightingData = ld;

                EditorUtility.DisplayProgressBar("Flat Walkthrough", "Saving meshes, lightmap UVs and materials", 0.6f);
                SaveGenerated(root.gameObject, ctx);

                EditorSceneManager.SaveScene(scene, ScenePath);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
                AssetDatabase.SaveAssets();
                Debug.Log("[Flat Walkthrough] Scene built: " + ScenePath + ". Next: Tools > Flat Walkthrough > 3. Bake Lighting.");
            }
            finally { EditorUtility.ClearProgressBar(); }
            return true;
        }

        static void RegisterEmissives(FlatSceneRoot root)
        {
            if (root.emissiveMats == null) return;
            for (int i = 0; i < root.emissiveMats.Length && i < MatLib.EmissiveGroups.Length; i++)
                MatLib.RegisterEmissive(MatLib.EmissiveGroups[i], root.emissiveMats[i]);
        }

        static void ConfigureLighting(LightingSettings ls, bool quick)
        {
            ls.bakedGI = true;
            ls.realtimeGI = false;
            ls.autoGenerate = false;
            ls.mixedBakeMode = MixedLightingMode.IndirectOnly;
            ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            ls.lightmapResolution = quick ? 10f : 24f;
            ls.lightmapPadding = 4;
            ls.lightmapMaxSize = 2048;
            ls.directSampleCount = quick ? 16 : 48;
            ls.indirectSampleCount = quick ? 128 : 512;
            ls.environmentSampleCount = quick ? 128 : 384;
            ls.maxBounces = quick ? 2 : 4;
            ls.ao = true;
            ls.aoMaxDistance = 0.6f;
            ls.indirectScale = 1.5f;   // stronger bounce light: brighter, airier rooms
            ls.albedoBoost = 1.2f;
            ls.aoExponentIndirect = 1.2f;
            ls.aoExponentDirect = 0f;
            ls.directionalityMode = LightmapsMode.CombinedDirectional;
            ls.filteringMode = LightingSettings.FilterMode.Auto;
            ls.lightmapCompression = LightmapCompression.NormalQuality;
            EditorUtility.SetDirty(ls);
        }

        static void SaveGenerated(GameObject root, BuildContext ctx)
        {
            var staticMeshes = new HashSet<Mesh>();
            foreach (var go in ctx.statics)
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh != null) staticMeshes.Add(mf.sharedMesh);

            string meshPath = GenDir + "/ResidenceMeshes.asset";
            AssetDatabase.DeleteAsset(meshPath);
            var container = ScriptableObject.CreateInstance<FlatMeshBank>();
            container.name = "ResidenceMeshes";
            AssetDatabase.CreateAsset(container, meshPath);

            var param = new UnwrapParam();
            UnwrapParam.SetDefaults(out param);
            param.packMargin = 0.02f;
            var done = new HashSet<Mesh>();
            int n = 0;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh;
                if (m == null || done.Contains(m) || AssetDatabase.Contains(m)) continue;
                done.Add(m);
                if (staticMeshes.Contains(m)) Unwrapping.GenerateSecondaryUVSet(m, param);
                m.name = m.name + "_" + (n++);
                AssetDatabase.AddObjectToAsset(m, meshPath);
            }

            string matDir = GenDir + "/Materials";
            if (AssetDatabase.IsValidFolder(matDir)) AssetDatabase.DeleteAsset(matDir);
            Dir(matDir);
            AssetDatabase.Refresh();
            var saved = new HashSet<Material>();
            int k = 0;
            Action<Material> save = m =>
            {
                if (m == null || saved.Contains(m) || AssetDatabase.Contains(m)) return;
                saved.Add(m);
                string nm = string.IsNullOrEmpty(m.name) ? "Mat" : m.name;
                foreach (var ch in Path.GetInvalidFileNameChars()) nm = nm.Replace(ch, '_');
                AssetDatabase.CreateAsset(m, matDir + "/" + (k++).ToString("000") + "_" + nm + ".mat");
            };
            foreach (var r in root.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) save(m);
            foreach (var it in root.GetComponentsInChildren<FurnitureItem>(true))
            {
                var so = new SerializedObject(it);
                foreach (var pn in new[] { "primary", "primaryDark", "secondary" })
                {
                    var p = so.FindProperty(pn);
                    if (p != null) save(p.objectReferenceValue as Material);
                }
                var list = so.FindProperty("modelTints");
                if (list != null) for (int i = 0; i < list.arraySize; i++) save(list.GetArrayElementAtIndex(i).objectReferenceValue as Material);
            }
            var rootComp = root.GetComponent<FlatSceneRoot>();
            if (rootComp.emissiveMats != null) foreach (var m in rootComp.emissiveMats) save(m);
            AssetDatabase.SaveAssets();
        }

        // ================================================================== 3. bake

        public static void Bake(bool quick)
        {
            if (!File.Exists(ScenePath)) { if (!BuildScene(true)) return; }
            if (SceneManager.GetActiveScene().path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath);
            }
            var root = UnityEngine.Object.FindFirstObjectByType<FlatSceneRoot>();
            if (root == null) { EditorUtility.DisplayDialog("Flat Walkthrough", "Scene root not found. Run 2. Build Scene first.", "OK"); return; }
            LightingSettings ls;
            if (!Lightmapping.TryGetLightingSettings(out ls) || ls == null)
            {
                ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(GenDir + "/ResidenceLighting.lighting");
                if (ls == null) { ls = new LightingSettings { name = "ResidenceLighting" }; Dir(GenDir); AssetDatabase.CreateAsset(ls, GenDir + "/ResidenceLighting.lighting"); }
                Lightmapping.lightingSettings = ls;
            }
            ConfigureLighting(ls, quick);
            RegisterEmissives(root);

            var ld = root.lightingData;
            if (ld == null)
            {
                ld = ScriptableObject.CreateInstance<FlatLightingData>();
                AssetDatabase.CreateAsset(ld, GenDir + "/ResidenceLightingData.asset");
                root.lightingData = ld;
            }
            ld.scenarios.Clear();
            string lmDir = GenDir + "/Lightmaps";
            Dir(lmDir);

            var lights = root.GetComponentsInChildren<ScenarioLight>(true);
            int[] order = { 2, 1, 0 }; // Day last, so the scene itself is left with the day bake
            var start = DateTime.Now;
            for (int o = 0; o < order.Length; o++)
            {
                int idx = order[o];
                var s = Scenarios.All[idx];
                int bit = 1 << idx;
                Scenarios.ApplyCommon(s, idx, root.sun);
                foreach (var sl in lights)
                {
                    var l = sl.GetComponent<Light>();
                    if (l == null) continue;
                    l.enabled = (sl.mask & bit) != 0;
                    l.intensity = sl.baseIntensity * Mathf.Max(0.01f, s.lamps);
                }
                foreach (var m in root.emissiveMats) if (m != null) EditorUtility.SetDirty(m);

                EditorUtility.DisplayProgressBar("Flat Walkthrough", "Baking " + s.name + " lighting (" + (o + 1) + "/3)...", o / 3f);
                bool ok = Lightmapping.Bake();
                EditorUtility.ClearProgressBar();
                if (!ok) { EditorUtility.DisplayDialog("Flat Walkthrough", "Baking " + s.name + " failed or was cancelled.", "OK"); return; }

                var bs = new BakedScenario { name = s.name };
                var lms = LightmapSettings.lightmaps;
                bs.color = new Texture2D[lms.Length];
                bs.dir = new Texture2D[lms.Length];
                for (int i = 0; i < lms.Length; i++)
                {
                    bs.color[i] = CopyLightmap(lms[i].lightmapColor, lmDir + "/" + s.name + "_" + i + "_color");
                    bs.dir[i] = CopyLightmap(lms[i].lightmapDir, lmDir + "/" + s.name + "_" + i + "_dir");
                }
                if (LightmapSettings.lightProbes != null) bs.probes = FlatLightingData.Pack(LightmapSettings.lightProbes.bakedProbes);
                bs.ambient = FlatLightingData.Pack(new[] { RenderSettings.ambientProbe });
                ld.scenarios.Add(bs);
            }
            EditorUtility.SetDirty(ld);
            EditorUtility.SetDirty(root);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            var mins = (DateTime.Now - start).TotalMinutes;
            EditorUtility.DisplayDialog("Flat Walkthrough", string.Format("Lighting baked for Day, Evening and Night in {0:0.0} min.\n\nPress Play to try it, or Tools > Flat Walkthrough > 4. Build WebGL.", mins), "OK");
        }

        static Texture2D CopyLightmap(Texture2D src, string dstNoExt)
        {
            if (src == null) return null;
            string sp = AssetDatabase.GetAssetPath(src);
            if (string.IsNullOrEmpty(sp)) return null;
            string dst = dstNoExt + Path.GetExtension(sp);
            AssetDatabase.DeleteAsset(dst);
            AssetDatabase.CopyAsset(sp, dst);
            AssetDatabase.ImportAsset(dst);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
        }

        // ================================================================== 4. build

        static void BuildWebGL()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                EditorUtility.DisplayDialog("Flat Walkthrough", "WebGL Build Support is not installed.\nUnity Hub > Installs > your version > Add modules > WebGL Build Support.", "OK");
                return;
            }
            ApplyPlayerSettings();
            if (!File.Exists(ScenePath)) { EditorUtility.DisplayDialog("Flat Walkthrough", "Build the scene first (2. Build Scene).", "OK"); return; }
            var ld = AssetDatabase.LoadAssetAtPath<FlatLightingData>(GenDir + "/ResidenceLightingData.asset");
            if (ld == null || ld.scenarios.Count == 0)
                if (!EditorUtility.DisplayDialog("Flat Walkthrough", "Lighting hasn't been baked yet, so the build will use real-time lighting only.\n\nBake first for the best look (3. Bake Lighting).", "Build anyway", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = BuildDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                EditorUtility.RevealInFinder(BuildDir);
                EditorUtility.DisplayDialog("Flat Walkthrough", "WebGL build ready:\n" + Path.GetFullPath(BuildDir) +
                    "\n\nUpload the folder to any web host (itch.io, Netlify, GitHub Pages) or use File > Build And Run to test locally.", "OK");
            }
            else EditorUtility.DisplayDialog("Flat Walkthrough", "Build failed: " + report.summary.result + ". See the Console.", "OK");
        }
    }
}
