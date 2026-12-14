using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FlatWalkthrough
{
    [Serializable] public class SaveRoom { public int fp, wp, xp; public Color ft, wt, xt; }
    [Serializable] public class SaveItem { public string key, id; public int variant, finish; public Color color; public float x, z, rot; }
    [Serializable] public class SaveData
    {
        public int version = 2;
        public List<SaveRoom> rooms = new List<SaveRoom>();
        public List<SaveItem> items = new List<SaveItem>();
        public int scenario;
        public float exposure;
    }

    /// <summary>
    /// Entry point. Uses the apartment saved in the scene (built and baked with Tools > Flat Walkthrough),
    /// or builds an un-baked version on the fly if the scene is empty. Bootstraps itself in any scene.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class FlatApp : MonoBehaviour
    {
        public static FlatApp Instance { get; private set; }
        const string SaveKey = "FlatWalkthrough.Save.v2";

        public FlatLayout Layout { get; private set; }
        public FlatSceneRoot Root { get; private set; }
        public CameraRig Rig { get; private set; }
        public FlatUI UI { get; private set; }

        public readonly List<FurnitureItem> items = new List<FurnitureItem>();
        public FurnitureItem Selected { get; private set; }
        public FurnitureItem Moving { get; private set; }
        public int CurrentRoom { get; set; }
        /// <summary>Which surface the Room panel edits: Wall, Feature or Floor.</summary>
        public SurfaceKind EditKind { get; set; }
        /// <summary>True while the scripted demo is playing (user input is ignored, nothing is saved).</summary>
        public bool DemoActive { get; set; }
        float lastManualPick = -100f, lookTimer;
        public int Scenario { get; private set; }
        public float UserExposure { get; private set; }
        public bool IsBaked { get; private set; }
        public string Toast { get; private set; }
        float toastUntil;

        Transform furnitureRoot;
        SelectionFrame frame;
        readonly List<GameObject> ceilings = new List<GameObject>();
        ReflectionProbe[] probes = new ReflectionProbe[0];
        ColorAdjustments colorAdj;
        Bloom bloom;
        WhiteBalance whiteBalance;
        Vector3 moveOrigPos;
        Quaternion moveOrigRot;
        bool moveIsNew;
        float saveTimer = -1f, probeTimer = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (Instance == null) new GameObject("FlatApp").AddComponent<FlatApp>();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) =>
            {
                if (Instance == null) new GameObject("FlatApp").AddComponent<FlatApp>();
            };
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            Application.targetFrameRate = 60;
            Layout = new FlatLayout();
            Root = FindFirstObjectByType<FlatSceneRoot>();
            if (Root == null)
            {
                Root = FlatFactory.Create(transform, false, new BuildContext(), Layout);
                Debug.Log("[Flat Walkthrough] No baked scene found - built a real-time version. For baked lighting use Tools > Flat Walkthrough.");
            }
            IsBaked = Root.baked && Root.lightingData != null && Root.lightingData.scenarios.Count > 0;
            DisableOtherCamerasAndLights();
            PrepareScene();

            frame = SelectionFrame.Create();
            frame.transform.SetParent(transform, false);

            var player = new GameObject("Player");
            player.transform.SetParent(transform, false);
            Rig = player.AddComponent<CameraRig>();
            var spawn = Layout.rooms[0];
            Rig.Init(spawn.spawn, spawn.spawnYaw);
            SetupPostProcessing();

            UI = gameObject.AddComponent<FlatUI>();
            gameObject.AddComponent<DemoDirector>();

            if (!LoadFromPrefs()) SetScenario(0);
        }

        void DisableOtherCamerasAndLights()
        {
            foreach (var c in Camera.allCameras)
                if (c != null && !c.transform.IsChildOf(transform)) c.gameObject.SetActive(false);
            foreach (var l in Resources.FindObjectsOfTypeAll<Light>())
                if (l != null && l.gameObject.scene.IsValid() && !l.transform.IsChildOf(transform) && !l.transform.IsChildOf(Root.transform))
                    l.enabled = false;
        }

        /// <summary>Give the scene its own material instances so nothing edits the saved assets.</summary>
        void PrepareScene()
        {
            var swap = new Dictionary<Material, Material>();
            // glow groups
            if (Root.emissiveMats != null)
                for (int i = 0; i < Root.emissiveMats.Length && i < MatLib.EmissiveGroups.Length; i++)
                {
                    var src = Root.emissiveMats[i];
                    if (src == null) continue;
                    var inst = new Material(src) { name = src.name + " (runtime)" };
                    swap[src] = inst;
                    MatLib.RegisterEmissive(MatLib.EmissiveGroups[i], inst);
                }
            // room surfaces
            foreach (var rs in Root.GetComponentsInChildren<RoomSurface>(true))
            {
                if (rs.roomIndex < 0 || rs.roomIndex >= Layout.rooms.Count) continue;
                var room = Layout.rooms[rs.roomIndex];
                var r = rs.GetComponent<Renderer>();
                if (r == null) continue;
                switch (rs.kind)
                {
                    case SurfaceKind.Floor: room.floors.Add(r); break;
                    case SurfaceKind.Wall: room.walls.Add(r); break;
                    case SurfaceKind.Feature: room.features.Add(r); break;
                }
            }
            foreach (var room in Layout.rooms)
            {
                room.floorMat = Share(room.floors, swap);
                room.wallMat = Share(room.walls, swap);
                room.featureMat = Share(room.features, swap);
            }
            foreach (var r in Root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool ch = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material n;
                    if (mats[i] != null && swap.TryGetValue(mats[i], out n)) { mats[i] = n; ch = true; }
                }
                if (ch) r.sharedMaterials = mats;
            }
            foreach (var room in Layout.rooms) Layout.ApplyRoomMaterials(room);

            furnitureRoot = Root.transform.Find("Furniture");
            if (furnitureRoot == null) { furnitureRoot = new GameObject("Furniture").transform; furnitureRoot.SetParent(Root.transform, false); }
            items.Clear();
            foreach (var it in Root.GetComponentsInChildren<FurnitureItem>(true))
            {
                it.PrepareRuntime();
                items.Add(it);
            }

            ceilings.Clear();
            foreach (var t in Root.GetComponentsInChildren<Transform>(true))
                if (t.name == "Ceiling" || t.name == "Roof") ceilings.Add(t.gameObject);
            probes = Root.GetComponentsInChildren<ReflectionProbe>(true);
        }

        static Material Share(List<Renderer> rs, Dictionary<Material, Material> swap)
        {
            if (rs.Count == 0) return null;
            var src = rs[0].sharedMaterial;
            if (src == null) return null;
            Material inst;
            if (!swap.TryGetValue(src, out inst)) { inst = new Material(src); swap[src] = inst; }
            return inst;
        }

        void SetupPostProcessing()
        {
            var data = Rig.cam.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;
                data.renderShadows = true;
            }
            var vgo = new GameObject("PostProcessing");
            vgo.transform.SetParent(transform, false);
            var volume = vgo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;
            var tm = profile.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.Neutral); // brighter, truer interior colours than ACES
            bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(0.4f);
            bloom.scatter.Override(0.65f);
            colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(0f);
            colorAdj.contrast.Override(6f);
            colorAdj.saturation.Override(6f);
            whiteBalance = profile.Add<WhiteBalance>(true);
            whiteBalance.temperature.Override(5f);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.18f);
            vig.smoothness.Override(0.45f);
        }

        // ------------------------------------------------------------ lighting

        public void SetScenario(int idx)
        {
            Scenario = Mathf.Clamp(idx, 0, Scenarios.All.Length - 1);
            var s = Scenarios.All[Scenario];
            Scenarios.ApplyCommon(s, Scenario, Root.sun);
            int bit = 1 << Scenario;

            bool bakedApplied = false;
            if (IsBaked)
            {
                var b = Root.lightingData.Find(s.name);
                if (b != null && b.color != null && b.color.Length > 0)
                {
                    var data = new LightmapData[b.color.Length];
                    for (int i = 0; i < data.Length; i++)
                        data[i] = new LightmapData { lightmapColor = b.color[i], lightmapDir = b.dir != null && i < b.dir.Length ? b.dir[i] : null };
                    LightmapSettings.lightmaps = data;
                    var lp = LightmapSettings.lightProbes;
                    if (b.probes != null && lp != null)
                    {
                        var sh = FlatLightingData.Unpack(b.probes);
                        if (sh.Length == lp.count) lp.bakedProbes = sh;
                    }
                    if (b.ambient != null && b.ambient.Length == 27) RenderSettings.ambientProbe = FlatLightingData.Unpack(b.ambient)[0];
                    bakedApplied = true;
                }
            }
            if (!bakedApplied) DynamicGI.UpdateEnvironment();

            foreach (var sl in Root.GetComponentsInChildren<ScenarioLight>(true))
            {
                var l = sl.GetComponent<Light>();
                if (l == null || sl.bakedOnly) continue;
                l.enabled = (sl.mask & bit) != 0;
                l.intensity = sl.baseIntensity * Mathf.Max(0.6f, s.lamps);
            }
            UpdateLampLights();
            ApplyPost();
            probeTimer = 0.05f;
            MarkDirty();
        }

        void UpdateLampLights()
        {
            var s = Scenarios.All[Scenario];
            foreach (var ll in LampLight.All)
            {
                if (ll == null) continue;
                var l = ll.GetComponent<Light>();
                if (l == null) continue;
                l.enabled = s.lamps > 0.01f;
                l.intensity = ll.baseIntensity * s.lamps;
            }
        }

        public void SetUserExposure(float ev)
        {
            UserExposure = Mathf.Clamp(ev, -3f, 3f);
            ApplyPost();
            MarkDirty();
        }

        void ApplyPost()
        {
            var s = Scenarios.All[Scenario];
            if (colorAdj != null) colorAdj.postExposure.Override(s.exposure + UserExposure);
            if (bloom != null) bloom.intensity.Override(s.bloom);
            if (whiteBalance != null) whiteBalance.temperature.Override(s.temperature);
        }

        public void SetCeilingsVisible(bool on)
        {
            foreach (var c in ceilings) if (c != null) c.SetActive(on);
        }

        // ------------------------------------------------------------ furniture

        public FurnitureItem SpawnItem(string id, int variant, Vector3 pos, float rotY, Color? color = null, int finish = -1, string key = "")
        {
            var spec = new FurnitureSpec(id, variant, pos.x, pos.z, rotY, false, color, finish) { key = key };
            var it = FlatFactory.Spawn(furnitureRoot, spec);
            if (it != null) { items.Add(it); UpdateLampLights(); }
            return it;
        }

        public void AddFurniture(string id)
        {
            var def = FurnitureCatalog.Get(id);
            if (def == null) return;
            if (Moving != null) CancelMove();
            var item = SpawnItem(id, 0, Rig.PointInFront(), Rig.Yaw + 180f);
            Select(item);
            BeginMove(item, true);
            ShowToast("Move the mouse to place the " + def.name + " - click to drop it");
        }

        public void Select(FurnitureItem item)
        {
            Selected = item;
            if (item != null && UI != null) UI.tab = 1;
        }

        public void SelectRoom(int idx) { SelectRoom(idx, EditKind); }

        /// <summary>Edit this room's floor / walls / feature wall (called when a surface is clicked).</summary>
        public void SelectRoom(int idx, SurfaceKind kind)
        {
            if (idx < 0 || idx >= Layout.rooms.Count) return;
            CurrentRoom = idx;
            if (kind == SurfaceKind.Ceiling || kind == SurfaceKind.Other) kind = SurfaceKind.Wall;
            if (kind == SurfaceKind.Feature && !Layout.rooms[idx].HasFeature) kind = SurfaceKind.Wall;
            EditKind = kind;
            lastManualPick = Time.unscaledTime;
            if (UI != null) UI.tab = 0;
        }

        /// <summary>Room chosen from the panel arrows: stop auto-following for a while.</summary>
        public void PickRoom(int idx)
        {
            CurrentRoom = idx;
            if (EditKind == SurfaceKind.Feature && !Layout.rooms[idx].HasFeature) EditKind = SurfaceKind.Wall;
            lastManualPick = Time.unscaledTime;
        }

        public void DeleteSelected()
        {
            if (Selected == null) return;
            var it = Selected;
            if (Moving == it) Moving = null;
            items.Remove(it);
            Select(null);
            Destroy(it.gameObject);
            MarkDirty();
        }

        public void DuplicateSelected()
        {
            if (Selected == null) return;
            var s = Selected;
            var copy = SpawnItem(s.defId, s.variant, s.transform.position + new Vector3(0.4f, 0f, 0.4f), s.transform.eulerAngles.y, s.color, s.finish);
            Select(copy);
            BeginMove(copy, true);
        }

        public void RotateSelected(float deg)
        {
            var it = Moving != null ? Moving : Selected;
            if (it == null) return;
            MakeDynamic(it);
            it.transform.Rotate(0f, deg, 0f, Space.World);
            MarkDirty();
        }

        public void ChangeVariant(FurnitureItem it, int v)
        {
            it.SetVariant(v);
            UpdateLampLights();
            MarkDirty();
        }

        /// <summary>A baked (static) item that is moved switches to light-probe lighting.</summary>
        static void MakeDynamic(FurnitureItem it)
        {
            if (!it.isStatic) return;
            it.isStatic = false;
            foreach (var r in it.GetComponentsInChildren<Renderer>())
            {
                r.lightmapIndex = -1;
                r.lightProbeUsage = LightProbeUsage.BlendProbes;
            }
        }

        public void BeginMove(FurnitureItem item, bool isNew = false)
        {
            if (item == null) return;
            MakeDynamic(item);
            Moving = item;
            moveIsNew = isNew;
            moveOrigPos = item.transform.position;
            moveOrigRot = item.transform.rotation;
            item.SetCollidersEnabled(false);
        }

        public void UpdateMove(Ray ray, bool overUI)
        {
            if (Moving == null || overUI) return;
            float d;
            if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out d) && d < 60f)
            {
                Vector3 p = ray.GetPoint(d);
                p.x = Mathf.Clamp(Mathf.Round(p.x * 20f) / 20f, 0f, 12f);
                p.z = Mathf.Clamp(Mathf.Round(p.z * 20f) / 20f, -1.9f, 10f);
                Moving.transform.position = new Vector3(p.x, 0f, p.z);
            }
            float s = InputCompat.Scroll;
            if (s != 0f) Moving.transform.Rotate(0f, s * 15f, 0f, Space.World);
        }

        public void ConfirmMove()
        {
            if (Moving == null) return;
            Moving.SetCollidersEnabled(true);
            Moving = null;
            probeTimer = 0.2f;
            MarkDirty();
        }

        public void CancelMove()
        {
            if (Moving == null) return;
            var it = Moving;
            Moving = null;
            if (moveIsNew)
            {
                items.Remove(it);
                if (Selected == it) Select(null);
                Destroy(it.gameObject);
            }
            else
            {
                it.transform.position = moveOrigPos;
                it.transform.rotation = moveOrigRot;
                it.SetCollidersEnabled(true);
            }
        }

        public void OnWorldClick(Ray ray)
        {
            if (Moving != null) { ConfirmMove(); return; }
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, 200f))
            {
                var item = hit.collider.GetComponentInParent<FurnitureItem>();
                if (item != null) { Select(item); return; }
                var rs = hit.collider.GetComponentInParent<RoomSurface>();
                Select(null);
                if (rs != null) SelectRoom(rs.roomIndex, rs.kind);
                return;
            }
            Select(null);
        }

        public void OnWorldRightClick() { if (Moving != null) CancelMove(); }

        // ------------------------------------------------------------ rooms

        public void SetFloor(int i, int preset, Color tint)
        {
            var r = Layout.rooms[i]; r.floorPreset = preset; r.floorTint = tint; Layout.ApplyRoomMaterials(r); RoomChanged();
        }

        public void SetWall(int i, int preset, Color tint)
        {
            var r = Layout.rooms[i]; r.wallPreset = preset; r.wallTint = tint; Layout.ApplyRoomMaterials(r); RoomChanged();
        }

        public void SetFeature(int i, int preset, Color tint)
        {
            var r = Layout.rooms[i]; r.featurePreset = preset; r.featureTint = tint; Layout.ApplyRoomMaterials(r); RoomChanged();
        }

        void RoomChanged() { probeTimer = 0.4f; MarkDirty(); }

        public void GoToRoom(int idx)
        {
            var r = Layout.rooms[idx];
            if (Moving != null) CancelMove();
            Rig.Teleport(r.spawn, r.spawnYaw);
            CurrentRoom = idx;
            lastManualPick = Time.unscaledTime;
        }

        // ------------------------------------------------------------ save / load

        public void MarkDirty() { if (!DemoActive) saveTimer = 1.0f; }

        SaveData Capture()
        {
            var d = new SaveData { scenario = Scenario, exposure = UserExposure };
            foreach (var r in Layout.rooms)
                d.rooms.Add(new SaveRoom { fp = r.floorPreset, ft = r.floorTint, wp = r.wallPreset, wt = r.wallTint, xp = r.featurePreset, xt = r.featureTint });
            foreach (var it in items)
            {
                if (it == null || it == Moving) continue;
                var p = it.transform.position;
                d.items.Add(new SaveItem { key = it.sceneKey, id = it.defId, variant = it.variant, color = it.color, finish = it.finish, x = p.x, z = p.z, rot = it.transform.eulerAngles.y });
            }
            return d;
        }

        public void SaveToPrefs(bool notify = false)
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Capture()));
            PlayerPrefs.Save();
            if (notify) ShowToast("Design saved in this browser");
        }

        bool LoadFromPrefs()
        {
            if (!PlayerPrefs.HasKey(SaveKey)) return false;
            SaveData d;
            try { d = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey)); }
            catch (Exception) { return false; }
            if (d == null || d.rooms == null || d.items == null) return false;
            Apply(d);
            return true;
        }

        void Apply(SaveData d)
        {
            Select(null);
            for (int i = 0; i < d.rooms.Count && i < Layout.rooms.Count; i++)
            {
                var r = Layout.rooms[i]; var s = d.rooms[i];
                r.floorPreset = Mathf.Clamp(s.fp, 0, Palettes.Floors.Length - 1); r.floorTint = s.ft;
                r.wallPreset = Mathf.Clamp(s.wp, 0, Palettes.Walls.Length - 1); r.wallTint = s.wt;
                r.featurePreset = Mathf.Clamp(s.xp, 0, Palettes.Walls.Length - 1); r.featureTint = s.xt;
                Layout.ApplyRoomMaterials(r);
            }
            var byKey = new Dictionary<string, SaveItem>();
            foreach (var s in d.items) if (!string.IsNullOrEmpty(s.key)) byKey[s.key] = s;
            foreach (var it in items.ToArray())
            {
                if (string.IsNullOrEmpty(it.sceneKey)) { items.Remove(it); Destroy(it.gameObject); continue; }
                SaveItem s;
                if (!byKey.TryGetValue(it.sceneKey, out s)) { items.Remove(it); Destroy(it.gameObject); continue; }
                if (s.variant != it.variant) it.SetVariant(s.variant);
                it.ApplyColor(s.color);
                it.ApplyFinish(s.finish);
                var pos = new Vector3(s.x, 0f, s.z);
                if ((pos - it.transform.position).sqrMagnitude > 0.0001f || Mathf.Abs(Mathf.DeltaAngle(s.rot, it.transform.eulerAngles.y)) > 0.5f)
                {
                    MakeDynamic(it);
                    it.transform.position = pos;
                    it.transform.rotation = Quaternion.Euler(0f, s.rot, 0f);
                }
            }
            foreach (var s in d.items)
                if (string.IsNullOrEmpty(s.key)) SpawnItem(s.id, s.variant, new Vector3(s.x, 0f, s.z), s.rot, s.color, s.finish);
            UserExposure = d.exposure;
            SetScenario(d.scenario);
            saveTimer = -1f;
        }

        public void ResetDesign()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
            ShowToast("Restoring the original design...");
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        public void ShowToast(string msg, float seconds = 3f)
        {
            Toast = msg;
            toastUntil = Time.unscaledTime + seconds;
        }

        // ------------------------------------------------------------ per-frame

        void Update()
        {
            if (Layout == null || Rig == null) return;
            if (DemoActive) { if (Selected != null) frame.Show(Selected.GetBounds()); else frame.Hide(); UpdateTimers(); return; }

            if (InputCompat.Down(K.Escape) && Rig.mode != CameraRig.Mode.Tour)
            {
                if (Moving != null) CancelMove(); else Select(null);
            }
            if (InputCompat.Down(K.V) && Rig.mode != CameraRig.Mode.Tour)
                Rig.SetMode(Rig.mode == CameraRig.Mode.Walk ? CameraRig.Mode.Dollhouse : CameraRig.Mode.Walk);
            if (InputCompat.Down(K.H)) UI.hidden = !UI.hidden;
            if (InputCompat.Down(K.P) && Rig.mode != CameraRig.Mode.Tour && DemoDirector.Instance != null) DemoDirector.Instance.Play();
            if (Selected != null && Rig.mode != CameraRig.Mode.Tour)
            {
                if (InputCompat.Down(K.Delete) || InputCompat.Down(K.Backspace)) DeleteSelected();
                if (InputCompat.Down(K.R)) RotateSelected(45f);
                if (InputCompat.Down(K.Q)) RotateSelected(-15f);
                if (InputCompat.Down(K.E)) RotateSelected(15f);
                if (InputCompat.Down(K.M) && Moving == null) BeginMove(Selected);
            }

            // The Room panel follows the room you are LOOKING at (not the one you stand in), unless you
            // picked a surface or a room yourself in the last few seconds.
            lookTimer -= Time.unscaledDeltaTime;
            if (lookTimer <= 0f && !DemoActive && Rig.mode == CameraRig.Mode.Walk && Moving == null && Time.unscaledTime - lastManualPick > 8f)
            {
                lookTimer = 0.3f;
                RaycastHit hit;
                if (Physics.Raycast(Rig.cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)), out hit, 25f))
                {
                    var rs = hit.collider.GetComponentInParent<RoomSurface>();
                    int room = -1;
                    if (rs != null && rs.kind != SurfaceKind.Ceiling) room = rs.roomIndex;
                    else room = Layout.RoomAt(hit.point.x, hit.point.z);
                    if (room >= 0 && room != CurrentRoom)
                    {
                        CurrentRoom = room;
                        if (EditKind == SurfaceKind.Feature && !Layout.rooms[room].HasFeature) EditKind = SurfaceKind.Wall;
                    }
                }
            }

            if (Selected != null && Rig.mode != CameraRig.Mode.Tour) frame.Show(Selected.GetBounds()); else frame.Hide();
            if (Toast != null && Time.unscaledTime > toastUntil) Toast = null;

            UpdateTimers();
        }

        void UpdateTimers()
        {
            if (Toast != null && Time.unscaledTime > toastUntil) Toast = null;
            if (probeTimer > 0f)
            {
                probeTimer -= Time.unscaledDeltaTime;
                if (probeTimer <= 0f) foreach (var pr in probes) if (pr != null) pr.RenderProbe();
            }
            if (saveTimer > 0f)
            {
                saveTimer -= Time.unscaledDeltaTime;
                if (saveTimer <= 0f) SaveToPrefs();
            }
        }

        void OnApplicationQuit() { if (saveTimer > 0f) SaveToPrefs(); }
    }
}
