using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlatWalkthrough
{
    /// <summary>
    /// Immediate-mode (IMGUI) interface: no Canvas/TextMeshPro/EventSystem needed, works with either
    /// input backend and in WebGL. Actions that change the layout are deferred to Update.
    /// </summary>
    public class FlatUI : MonoBehaviour
    {
        public static FlatUI Instance { get; private set; }

        public int tab;          // 0 = Room, 1 = Furniture
        public bool hidden;
        bool showCredits, leftCollapsed;

        float scale = 1f;
        readonly List<Rect> rects = new List<Rect>();
        Vector2 scroll;
        Action pending;

        GUIStyle accentButtonToggle, panel, title, subtitle, header, label, small, button, accentButton, dangerButton, toast, hint, swatchSel, bigTitle, overlay;
        Texture2D hueTex, blackTex;
        bool stylesReady;
        string customKey;
        Vector3 hsv;

        static readonly Color Gold = new Color(0.83f, 0.68f, 0.43f);

        void Awake() { Instance = this; }

        // ---- control registry (lets the demo cursor land on real buttons) ----
        static readonly Dictionary<string, Rect> screenRects = new Dictionary<string, Rect>();
        static readonly Dictionary<string, Rect> guiRects = new Dictionary<string, Rect>();

        void Reg(string id)
        {
            if (Event.current.type != EventType.Repaint) return;
            screenRects[id] = GUIUtility.GUIToScreenRect(GUILayoutUtility.GetLastRect());
        }

        void RegRect(string id, Rect r)
        {
            if (Event.current.type != EventType.Repaint) return;
            screenRects[id] = GUIUtility.GUIToScreenRect(r);
        }

        /// <summary>Screen position (pixels, y up) of a registered control, or of one cell of a grid.</summary>
        public static bool TryControl(string id, int cell, int count, int cols, out Vector2 screen)
        {
            screen = Vector2.zero;
            Rect r;
            if (Instance == null || !guiRects.TryGetValue(id, out r)) return false;
            float cx = r.center.x, cy = r.center.y;
            if (cell >= 0 && count > 0 && cols > 0)
            {
                int rows = Mathf.CeilToInt(count / (float)cols);
                cx = r.x + (cell % cols + 0.5f) * r.width / cols;
                cy = r.y + (cell / cols + 0.5f) * r.height / rows;
            }
            float sc = Instance.scale;
            screen = new Vector2(cx * sc, Screen.height - cy * sc);
            return true;
        }

        public void ForceExpanded() { leftCollapsed = false; showCredits = false; hidden = false; }
        void Do(Action a) { pending += a; }

        void Update()
        {
            if (pending == null) return;
            var p = pending; pending = null; p();
        }

        public static bool IsPointerOverUI(Vector2 screenPos)
        {
            var ui = Instance;
            if (ui == null) return false;
            if (GUIUtility.hotControl != 0) return true;
            var p = new Vector2(screenPos.x, Screen.height - screenPos.y) / ui.scale;
            foreach (var r in ui.rects) if (r.Contains(p)) return true;
            return false;
        }

        // ------------------------------------------------------------ styles

        static Texture2D Rounded(Color c, int r)
        {
            int s = r * 2 + 2;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, s - r), cy = Mathf.Clamp(y + 0.5f, r, s - r);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    px[y * s + x] = new Color(c.r, c.g, c.b, c.a * Mathf.Clamp01(r - d + 0.5f));
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        GUIStyle MakeButton(Color normal, Color hover, Color active, Color on, Color text, Color onText)
        {
            var b = new GUIStyle(GUI.skin.button);
            b.normal.background = Rounded(normal, 7); b.hover.background = Rounded(hover, 7); b.active.background = Rounded(active, 7);
            b.onNormal.background = Rounded(on, 7); b.onHover.background = Rounded(on, 7); b.onActive.background = Rounded(on, 7);
            b.border = new RectOffset(7, 7, 7, 7);
            b.normal.textColor = b.hover.textColor = b.active.textColor = text;
            b.onNormal.textColor = b.onHover.textColor = b.onActive.textColor = onText;
            b.fontSize = 13;
            b.padding = new RectOffset(8, 8, 6, 6);
            b.margin = new RectOffset(3, 3, 3, 3);
            b.fixedHeight = 30;
            b.wordWrap = false;
            b.clipping = TextClipping.Clip;
            return b;
        }

        void EnsureStyles()
        {
            if (stylesReady) return;
            stylesReady = true;
            panel = new GUIStyle(GUI.skin.box);
            panel.normal.background = Rounded(new Color(0.07f, 0.07f, 0.08f, 0.86f), 14);
            panel.border = new RectOffset(14, 14, 14, 14);
            panel.padding = new RectOffset(16, 16, 14, 16);

            bigTitle = new GUIStyle(GUI.skin.label) { fontSize = 21, fontStyle = FontStyle.Bold };
            bigTitle.normal.textColor = Color.white;
            title = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold, wordWrap = true };
            title.normal.textColor = Color.white;
            subtitle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold };
            subtitle.normal.textColor = Gold;
            header = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold };
            header.normal.textColor = Gold;
            header.margin = new RectOffset(3, 3, 12, 3);
            label = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
            label.normal.textColor = new Color(0.9f, 0.9f, 0.9f);
            small = new GUIStyle(label) { fontSize = 11 };
            small.normal.textColor = new Color(0.62f, 0.62f, 0.64f);

            var white = new Color(0.93f, 0.92f, 0.9f);
            button = MakeButton(new Color(1f, 1f, 1f, 0.08f), new Color(1f, 1f, 1f, 0.16f), new Color(1f, 1f, 1f, 0.04f), Gold, white, new Color(0.1f, 0.08f, 0.05f));
            accentButton = MakeButton(Gold, new Color(0.9f, 0.76f, 0.52f), new Color(0.7f, 0.56f, 0.34f), Gold, new Color(0.1f, 0.08f, 0.05f), new Color(0.1f, 0.08f, 0.05f));
            accentButtonToggle = MakeButton(new Color(1f, 1f, 1f, 0.08f), new Color(1f, 1f, 1f, 0.16f), new Color(1f, 1f, 1f, 0.04f), Gold, new Color(0.93f, 0.92f, 0.9f), new Color(0.1f, 0.08f, 0.05f));
            dangerButton = MakeButton(new Color(0.55f, 0.18f, 0.16f, 0.9f), new Color(0.68f, 0.24f, 0.2f), new Color(0.45f, 0.14f, 0.12f), new Color(0.55f, 0.18f, 0.16f), white, white);

            toast = new GUIStyle(GUI.skin.box) { fontSize = 14, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            toast.normal.background = Rounded(new Color(0.07f, 0.07f, 0.08f, 0.92f), 12);
            toast.border = new RectOffset(12, 12, 12, 12);
            toast.normal.textColor = Gold;
            toast.padding = new RectOffset(18, 18, 10, 10);

            hint = new GUIStyle(GUI.skin.box) { fontSize = 12, alignment = TextAnchor.MiddleCenter };
            hint.normal.background = Rounded(new Color(0f, 0f, 0f, 0.55f), 12);
            hint.border = new RectOffset(12, 12, 12, 12);
            hint.normal.textColor = new Color(0.9f, 0.9f, 0.9f);
            hint.padding = new RectOffset(16, 16, 7, 7);

            overlay = new GUIStyle(GUI.skin.label) { fontSize = 34, alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            overlay.normal.textColor = Color.white;

            swatchSel = new GUIStyle();
            swatchSel.normal.background = Rounded(Gold, 7);
            swatchSel.border = new RectOffset(7, 7, 7, 7);

            hueTex = new Texture2D(128, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 128; i++) hueTex.SetPixel(i, 0, Color.HSVToRGB(i / 127f, 0.85f, 1f));
            hueTex.Apply();
            blackTex = new Texture2D(1, 1);
            blackTex.SetPixel(0, 0, Color.black);
            blackTex.Apply();
        }

        // ------------------------------------------------------------ main

        void OnGUI()
        {
            var app = FlatApp.Instance;
            if (app == null || app.Layout == null || app.Rig == null) return;
            EnsureStyles();
            if (Event.current.type == EventType.Repaint) rects.Clear();

            scale = Mathf.Clamp(Screen.height / 860f, 0.7f, 2f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            float vw = Screen.width / scale, vh = Screen.height / scale;
            foreach (var kv in screenRects) guiRects[kv.Key] = GUIUtility.ScreenToGUIRect(kv.Value);

            if (app.Rig.mode == CameraRig.Mode.Tour)
            {
                DrawTour(app, vw, vh);
                DrawWatermark(vw, vh, true);
                return;
            }

            if (hidden)
            {
                var r = new Rect(14, 14, 120, 30);
                Track(r);
                if (GUI.Button(r, "Show UI (H)", button)) Do(() => hidden = false);
                DrawToast(app, vw);
                DrawWatermark(vw, vh, false);
                return;
            }

            DrawLeft(app, new Rect(14, 14, 250, vh - 80));
            const float rw = 352f;
            DrawRight(app, new Rect(vw - rw - 14, 14, rw, vh - 80));
            DrawHint(app, vw, vh);
            DrawToast(app, vw);
            DrawWatermark(vw, vh, false);
            if (showCredits) DrawCredits(vw, vh);
            DrawDemo(vw, vh);
        }

        void Track(Rect r) { if (Event.current.type == EventType.Repaint) rects.Add(r); }

        void TrackLast(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            var r = GUILayoutUtility.GetLastRect();
            rects.Add(new Rect(area.x + r.x, area.y + r.y, r.width, r.height));
        }

        // ------------------------------------------------------------ left panel

        void DrawLeft(FlatApp app, Rect area)
        {
            GUILayout.BeginArea(area);
            GUILayout.BeginVertical(panel, GUILayout.Width(area.width));
            GUILayout.BeginHorizontal();
            if (Branding.Logo != null) GUILayout.Label(Branding.Logo, GUILayout.Width(46), GUILayout.Height(46));
            GUILayout.BeginVertical();
            GUILayout.Label(Branding.Company.ToUpper(), subtitle);
            GUILayout.Label("The Residence", bigTitle);
            GUILayout.EndVertical();
            if (GUILayout.Button(leftCollapsed ? "+" : "-", button, GUILayout.Width(30))) Do(() => leftCollapsed = !leftCollapsed);
            GUILayout.EndHorizontal();

            if (!leftCollapsed)
            {
                GUILayout.Label("Explore", header);
                int mode = app.Rig.mode == CameraRig.Mode.Walk ? 0 : 1;
                int nm = GUILayout.SelectionGrid(mode, new[] { "Walk", "Dollhouse" }, 2, button);
                Reg("grid.mode");
                if (nm != mode) Do(() => app.Rig.SetMode(nm == 0 ? CameraRig.Mode.Walk : CameraRig.Mode.Dollhouse));
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Guided tour", accentButton)) Do(() => { app.Select(null); app.Rig.SetMode(CameraRig.Mode.Tour); });
                if (GUILayout.Button("Play demo", button)) Do(() => { if (DemoDirector.Instance != null) DemoDirector.Instance.Play(); });
                GUILayout.EndHorizontal();

                GUILayout.Label("Rooms", header);
                var names = new string[app.Layout.rooms.Count];
                for (int i = 0; i < names.Length; i++) names[i] = app.Layout.rooms[i].name;
                int go = GUILayout.SelectionGrid(-1, names, 2, button);
                if (go >= 0) Do(() => app.GoToRoom(go));

                GUILayout.Label("Lighting" + (app.IsBaked ? "  ·  baked" : ""), header);
                int t = GUILayout.SelectionGrid(app.Scenario, Scenarios.Names, 3, button);
                Reg("grid.light");
                if (t != app.Scenario) Do(() => app.SetScenario(t));
                GUILayout.BeginHorizontal();
                GUILayout.Label("Brightness", small, GUILayout.Width(70));
                float ev = GUILayout.HorizontalSlider(app.UserExposure, -3f, 3f);
                GUILayout.EndHorizontal();
                if (Mathf.Abs(ev - app.UserExposure) > 0.001f) app.SetUserExposure(ev);

                GUILayout.Space(10);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Save", button)) app.SaveToPrefs(true);
                if (GUILayout.Button("Reset", dangerButton)) Do(app.ResetDesign);
                if (GUILayout.Button("Credits", button)) Do(() => showCredits = !showCredits);
                GUILayout.EndHorizontal();
                GUILayout.Label("Your design is saved automatically in this browser.", small);
                GUILayout.Label(Branding.Copyright, small);
            }
            GUILayout.EndVertical();
            TrackLast(area);
            GUILayout.EndArea();
        }

        // ------------------------------------------------------------ right panel

        void DrawRight(FlatApp app, Rect area)
        {
            GUILayout.BeginArea(area);
            GUILayout.BeginVertical(panel, GUILayout.Width(area.width));
            int nt = GUILayout.SelectionGrid(tab, new[] { "Room finishes", "Furniture" }, 2, button);
            Reg("grid.tabs");
            if (nt != tab) Do(() => tab = nt);
            GUILayout.Space(4);
            scroll = GUILayout.BeginScrollView(scroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, GUILayout.MaxHeight(area.height - 74));
            if (tab == 0) RoomTab(app); else FurnitureTab(app);
            GUILayout.EndScrollView();
            GUILayout.Label(string.IsNullOrEmpty(GUI.tooltip) ? " " : GUI.tooltip, small);
            GUILayout.EndVertical();
            TrackLast(area);
            GUILayout.EndArea();
        }

        void RoomTab(FlatApp app)
        {
            var rooms = app.Layout.rooms;
            int idx = Mathf.Clamp(app.CurrentRoom, 0, rooms.Count - 1);
            var room = rooms[idx];

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<", button, GUILayout.Width(34))) Do(() => app.PickRoom((idx + rooms.Count - 1) % rooms.Count));
            GUILayout.Label(room.name, new GUIStyle(title) { alignment = TextAnchor.MiddleCenter }, GUILayout.Height(30));
            if (GUILayout.Button(">", button, GUILayout.Width(34))) Do(() => app.PickRoom((idx + 1) % rooms.Count));
            GUILayout.EndHorizontal();
            GUILayout.Label("Click a wall, the feature wall or the floor to edit it directly.", small);

            // which surface to edit
            var kinds = room.HasFeature ? new[] { SurfaceKind.Wall, SurfaceKind.Feature, SurfaceKind.Floor } : new[] { SurfaceKind.Wall, SurfaceKind.Floor };
            var labels = room.HasFeature ? new[] { "Walls", "Feature wall", "Floor" } : new[] { "Walls", "Floor" };
            var kind = app.EditKind;
            if (kind == SurfaceKind.Feature && !room.HasFeature) kind = SurfaceKind.Wall;
            if (kind != SurfaceKind.Feature && kind != SurfaceKind.Floor) kind = SurfaceKind.Wall;
            int sel = System.Array.IndexOf(kinds, kind);
            GUILayout.Space(4);
            int ns = GUILayout.SelectionGrid(sel, labels, labels.Length, accentButtonToggle);
            Reg("grid.section");
            if (ns != sel) { var k = kinds[ns]; Do(() => app.EditKind = k); }

            if (kind == SurfaceKind.Wall)
            {
                GUILayout.Label("WALL FINISH", header);
                int wp = GUILayout.SelectionGrid(room.wallPreset, Palettes.Names(Palettes.Walls), 2, button);
                Reg("grid.walls");
                if (wp != room.wallPreset) app.SetWall(idx, wp, room.wallTint);
                if (Palettes.Walls[room.wallPreset].tintable)
                {
                    GUILayout.Label("WALL COLOUR", header);
                    Color c;
                    if (Swatches(Palettes.WallColors, room.wallTint, out c, "wallc")) app.SetWall(idx, room.wallPreset, c);
                    CustomColor("wall" + idx, room.wallTint, col => app.SetWall(idx, room.wallPreset, col));
                }
                if (GUILayout.Button("Apply walls to every room", button))
                    for (int i = 0; i < rooms.Count; i++) app.SetWall(i, room.wallPreset, room.wallTint);
            }
            else if (kind == SurfaceKind.Feature)
            {
                GUILayout.Label("FEATURE WALL FINISH", header);
                int fp = GUILayout.SelectionGrid(room.featurePreset, Palettes.Names(Palettes.Walls), 2, button);
                Reg("grid.feature");
                if (fp != room.featurePreset) app.SetFeature(idx, fp, room.featureTint);
                if (Palettes.Walls[room.featurePreset].tintable)
                {
                    GUILayout.Label("FEATURE WALL COLOUR", header);
                    Color c;
                    if (Swatches(Palettes.WallColors, room.featureTint, out c, "featc")) app.SetFeature(idx, room.featurePreset, c);
                    CustomColor("feat" + idx, room.featureTint, col => app.SetFeature(idx, room.featurePreset, col));
                }
                else GUILayout.Label("This finish has its own colours.", small);
            }
            else
            {
                GUILayout.Label("FLOOR FINISH", header);
                int flp = GUILayout.SelectionGrid(room.floorPreset, Palettes.Names(Palettes.Floors), 2, button);
                Reg("grid.floor");
                if (flp != room.floorPreset) app.SetFloor(idx, flp, Palettes.Floors[flp].tint);
                GUILayout.Label("FLOOR TINT", header);
                Color fc;
                if (Swatches(Palettes.FloorTints, room.floorTint, out fc, "floorc")) app.SetFloor(idx, room.floorPreset, fc);
                CustomColor("floor" + idx, room.floorTint, col => app.SetFloor(idx, room.floorPreset, col));
                if (GUILayout.Button("Apply floor to every room", button))
                    for (int i = 0; i < rooms.Count; i++) app.SetFloor(i, room.floorPreset, room.floorTint);
            }
        }

        void FurnitureTab(FlatApp app)
        {
            var it = app.Selected;
            if (it == null)
            {
                GUILayout.Label("Click any piece of furniture to change its style, colour or position.", label);
                GUILayout.Label("ADD FURNITURE", header);
                GUILayout.Label("New pieces appear in front of you - move the mouse and click to place.", small);
                foreach (var group in new[] { "Living", "Bedroom", "Decor" })
                {
                    var defs = FurnitureCatalog.All.FindAll(d => d.room == group);
                    if (defs.Count == 0) continue;
                    GUILayout.Label(group, small);
                    var names = defs.ConvertAll(d => "+ " + d.name).ToArray();
                    int pick = GUILayout.SelectionGrid(-1, names, 2, button);
                    Reg("grid.add." + group);
                    if (pick >= 0) { string id = defs[pick].id; Do(() => app.AddFurniture(id)); }
                }
                return;
            }

            var def = it.Def;
            GUILayout.Label(it.DisplayName, title);
            if (app.Moving == it)
            {
                GUILayout.Label("Placing: move the mouse over the floor and click to drop it. Scroll or Q / E rotates. Right-click or Esc cancels.", label);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Rotate -15°", button)) app.RotateSelected(-15f);
                if (GUILayout.Button("Rotate +15°", button)) app.RotateSelected(15f);
                GUILayout.EndHorizontal();
                if (GUILayout.Button("Cancel", dangerButton)) Do(app.CancelMove);
                return;
            }

            if (def != null && def.variants.Length > 1)
            {
                GUILayout.Label("STYLE", header);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("<", button, GUILayout.Width(34))) Do(() => app.ChangeVariant(it, it.variant - 1));
                GUILayout.Label(it.VariantName + "  (" + (it.variant + 1) + "/" + def.variants.Length + ")",
                    new GUIStyle(label) { alignment = TextAnchor.MiddleCenter }, GUILayout.Height(30));
                if (GUILayout.Button(">", button, GUILayout.Width(34))) Do(() => app.ChangeVariant(it, it.variant + 1));
                Reg("btn.variant.next");
                GUILayout.EndHorizontal();
            }

            if (def != null && def.hasPrimary)
            {
                GUILayout.Label(def.primaryLabel.ToUpper(), header);
                Color c;
                var pal = def.variantTex != null ? Palettes.FloorTints : Palettes.Fabrics;
                if (Swatches(pal, it.color, out c, "fabric")) { it.ApplyColor(c); app.MarkDirty(); }
                CustomColor("item" + it.GetInstanceID(), it.color, col => { it.ApplyColor(col); app.MarkDirty(); });
            }

            if (def != null && def.hasSecondary)
            {
                GUILayout.Label((def.secondaryLabel + ":  " + Palettes.Finishes[it.finish].name).ToUpper(), header);
                int f = FinishSwatches(it.finish);
                if (f != it.finish) { it.ApplyFinish(f); app.MarkDirty(); }
            }

            GUILayout.Label("ARRANGE", header);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Rotate -45°", button)) app.RotateSelected(-45f);
            if (GUILayout.Button("Rotate +45°", button)) app.RotateSelected(45f);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Move", accentButton)) Do(() => app.BeginMove(it));
            if (GUILayout.Button("Duplicate", button)) Do(app.DuplicateSelected);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Delete", dangerButton)) Do(app.DeleteSelected);
            Reg("btn.delete");
            if (GUILayout.Button("Done", button)) Do(() => app.Select(null));
            Reg("btn.done");
            GUILayout.EndHorizontal();
            GUILayout.Label("Shortcuts: M move · R rotate · Q/E fine rotate · Del delete · Esc deselect", small);
        }

        // ------------------------------------------------------------ widgets

        bool Swatches(NamedColor[] colors, Color current, out Color picked, string idPrefix = "sw")
        {
            picked = current;
            bool changed = false;
            const int perRow = 7;
            const float size = 38f;
            for (int i = 0; i < colors.Length; i++)
            {
                if (i % perRow == 0) GUILayout.BeginHorizontal();
                Rect r = GUILayoutUtility.GetRect(size, size, GUILayout.Width(size), GUILayout.Height(size));
                r.x += 3; r.y += 3; r.width -= 6; r.height -= 6;
                RegRect(idPrefix + ":" + colors[i].name, r);
                if (Event.current.type == EventType.Repaint)
                {
                    if (Palettes.Same(colors[i].color, current)) swatchSel.Draw(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), false, false, false, false);
                    var old = GUI.color;
                    GUI.color = colors[i].color;
                    GUI.DrawTexture(r, Texture2D.whiteTexture);
                    GUI.color = old;
                }
                if (GUI.Button(r, new GUIContent("", colors[i].name), GUIStyle.none)) { picked = colors[i].color; changed = true; }
                if (i % perRow == perRow - 1 || i == colors.Length - 1) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); }
            }
            return changed;
        }

        int FinishSwatches(int current)
        {
            int result = current;
            var fins = Palettes.Finishes;
            const float size = 38f;
            GUILayout.BeginHorizontal();
            for (int i = 0; i < fins.Length; i++)
            {
                Rect r = GUILayoutUtility.GetRect(size, size, GUILayout.Width(size), GUILayout.Height(size));
                r.x += 3; r.y += 3; r.width -= 6; r.height -= 6;
                if (Event.current.type == EventType.Repaint)
                {
                    if (i == current) swatchSel.Draw(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), false, false, false, false);
                    var old = GUI.color;
                    GUI.color = fins[i].color;
                    GUI.DrawTexture(r, Texture2D.whiteTexture);
                    if (fins[i].metal > 0f)
                    {
                        GUI.color = new Color(1f, 1f, 1f, 0.35f);
                        GUI.DrawTexture(new Rect(r.x, r.y, r.width, r.height * 0.35f), Texture2D.whiteTexture);
                    }
                    GUI.color = old;
                }
                if (GUI.Button(r, new GUIContent("", fins[i].name), GUIStyle.none)) result = i;
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            return result;
        }

        void CustomColor(string key, Color current, Action<Color> onChange)
        {
            if (customKey != key)
            {
                if (GUILayout.Button("Custom colour...", button)) Do(() => { customKey = key; SyncHsv(current); });
                return;
            }
            if (!Palettes.Same(Color.HSVToRGB(hsv.x, hsv.y, hsv.z), current)) SyncHsv(current);
            GUILayout.BeginHorizontal();
            Rect prev = GUILayoutUtility.GetRect(44, 44, GUILayout.Width(44), GUILayout.Height(44));
            if (Event.current.type == EventType.Repaint)
            {
                var old = GUI.color; GUI.color = current; GUI.DrawTexture(prev, Texture2D.whiteTexture); GUI.color = old;
            }
            GUILayout.BeginVertical();
            Vector3 n = hsv;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Hue", small, GUILayout.Width(64));
            Rect hr = GUILayoutUtility.GetRect(100, 14, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint) GUI.DrawTexture(new Rect(hr.x, hr.y + 3, hr.width, 6), hueTex);
            n.x = GUI.HorizontalSlider(hr, n.x, 0f, 1f);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Saturation", small, GUILayout.Width(64));
            n.y = GUILayout.HorizontalSlider(n.y, 0f, 1f);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Brightness", small, GUILayout.Width(64));
            n.z = GUILayout.HorizontalSlider(n.z, 0.02f, 1f);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Close custom colour", button)) Do(() => customKey = null);
            if (n != hsv)
            {
                hsv = n;
                var c = Color.HSVToRGB(n.x, n.y, n.z);
                c.a = 1f;
                onChange(c);
            }
        }

        void SyncHsv(Color c)
        {
            float h, s, v;
            Color.RGBToHSV(c, out h, out s, out v);
            if (s < 0.01f) h = hsv.x;
            hsv = new Vector3(h, s, v);
        }

        // ------------------------------------------------------------ overlays

        void DrawTour(FlatApp app, float vw, float vh)
        {
            var rig = app.Rig;
            // letterbox bars
            float bar = vh * 0.08f;
            GUI.DrawTexture(new Rect(0, 0, vw, bar), blackTex);
            GUI.DrawTexture(new Rect(0, vh - bar, vw, bar), blackTex);
            if (!string.IsNullOrEmpty(rig.ShotTitle))
            {
                var old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 1f - rig.FadeAlpha);
                GUI.Label(new Rect(48, vh - bar - 90, vw * 0.6f, 50), rig.ShotTitle, overlay);
                GUI.Label(new Rect(50, vh - bar - 48, vw * 0.6f, 24), "THE RESIDENCE  ·  " + Scenarios.All[app.Scenario].name.ToUpper(), subtitle);
                GUI.color = old;
            }
            GUI.Label(new Rect(0, vh - bar + bar * 0.25f, vw, 24), "Click or press any key to explore on your own", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            if (rig.FadeAlpha > 0.001f)
            {
                var old = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, rig.FadeAlpha);
                GUI.DrawTexture(new Rect(0, 0, vw, vh), Texture2D.whiteTexture);
                GUI.color = old;
            }
        }

        void DrawHint(FlatApp app, float vw, float vh)
        {
            string text;
            if (app.Moving != null) text = "Click to place · Scroll or Q/E to rotate · Right-click / Esc to cancel";
            else if (app.Rig.mode == CameraRig.Mode.Walk) text = "WASD / arrows: walk · Drag: look · Shift: faster · Click: select · V: dollhouse · H: hide UI";
            else text = "Drag: orbit · Scroll: zoom · WASD: pan · Click: select · V: walk";
            var content = new GUIContent(text);
            Vector2 sz = hint.CalcSize(content);
            sz.x = Mathf.Min(sz.x, vw - 28);
            GUI.Label(new Rect((vw - sz.x) * 0.5f, vh - sz.y - 14, sz.x, sz.y), content, hint);
        }

        void DrawToast(FlatApp app, float vw)
        {
            if (string.IsNullOrEmpty(app.Toast)) return;
            var content = new GUIContent(app.Toast);
            float w = Mathf.Min(440f, vw - 40f);
            float h = toast.CalcHeight(content, w);
            GUI.Label(new Rect((vw - w) * 0.5f, 18, w, h), content, toast);
        }

        void DrawCredits(float vw, float vh)
        {
            var r = new Rect((vw - 560) * 0.5f, (vh - 500) * 0.5f, 560, 500);
            Track(r);
            GUILayout.BeginArea(r, panel);
            GUILayout.BeginHorizontal();
            if (Branding.Logo != null) GUILayout.Label(Branding.Logo, GUILayout.Width(54), GUILayout.Height(54));
            GUILayout.BeginVertical();
            GUILayout.Label(Branding.Company.ToUpper() + "  ·  " + Branding.Handle, subtitle);
            GUILayout.Label("Credits", title);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.Label("CREATED BY", header);
            GUILayout.Label(Branding.AuthorName + "  -  " + Branding.AuthorRole, label);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Portfolio", accentButton)) Application.OpenURL(Branding.PortfolioUrl);
            if (GUILayout.Button("LinkedIn", accentButton)) Application.OpenURL(Branding.LinkedInUrl);
            GUILayout.EndHorizontal();
            GUILayout.Label(Branding.PortfolioUrl + "\n" + Branding.LinkedInUrl, small);
            GUILayout.Label("THIRD-PARTY ASSETS", header);
            GUILayout.Label("3D models: Khronos glTF Sample Assets - GlamVelvetSofa, SheenWoodLeatherSofa, LightsPunctualLamp, " +
                            "DiffuseTransmissionPlant and AnisotropyBarnLamp (CC-BY 4.0, Eric Chadwick / Wayfair, DGG, Rico Cilliers); " +
                            "SheenChair and GlassVaseFlowers (CC0).", small);
            GUILayout.Label("HDRI skies: Poly Haven (CC0). Textures and remaining furniture: made for this project.", small);
            GUILayout.FlexibleSpace();
            GUILayout.Label(Branding.Copyright, small);
            if (GUILayout.Button("Close", button)) Do(() => showCredits = false);
            GUILayout.EndArea();
        }

        void DrawWatermark(float vw, float vh, bool tour)
        {
            var content = new GUIContent(Branding.Copyright);
            var st = new GUIStyle(small) { alignment = TextAnchor.MiddleRight };
            Vector2 sz = st.CalcSize(content);
            float y = tour ? vh - 30 : vh - 26;
            float x = vw - sz.x - 16;
            if (!tour && Event.current.type == EventType.Repaint)
            {
                // keep clear of the right-hand panel's bottom edge
            }
            GUI.Label(new Rect(x, y, sz.x, 20), content, st);
            if (Branding.Logo != null) GUI.DrawTexture(new Rect(x - 26, y - 1, 22, 22), Branding.Logo);
        }

        // ------------------------------------------------------------ demo overlay

        Texture2D cursorTex, ringTex;

        void DrawDemo(float vw, float vh)
        {
            var d = DemoDirector.Instance;
            if (d == null || !d.Running) return;
            if (cursorTex == null) BuildCursorTextures();
            if (!string.IsNullOrEmpty(d.Caption))
            {
                float a = Mathf.Clamp01(d.CaptionAge / 0.35f);
                var content = new GUIContent(d.Caption);
                var st = new GUIStyle(toast) { fontSize = 20 };
                float w = Mathf.Min(st.CalcSize(content).x + 20, vw - 40);
                var old = GUI.color; GUI.color = new Color(1, 1, 1, a);
                GUI.Label(new Rect((vw - w) * 0.5f, 70, w, 46), content, st);
                GUI.color = old;
            }
            if (d.CursorVisible)
            {
                Vector2 p = new Vector2(d.Cursor.x / scale, (Screen.height - d.Cursor.y) / scale);
                if (d.ClickAge < 0.5f)
                {
                    float k = d.ClickAge / 0.5f, rr = 10 + 30 * k;
                    var old = GUI.color; GUI.color = new Color(1, 1, 1, 1 - k);
                    GUI.DrawTexture(new Rect(p.x - rr, p.y - rr, rr * 2, rr * 2), ringTex);
                    GUI.color = old;
                }
                GUI.DrawTexture(new Rect(p.x - 2, p.y - 2, 30, 30), cursorTex);
            }
            if (d.EndCard > 0f)
            {
                var old = GUI.color;
                GUI.color = new Color(0, 0, 0, 0.82f * d.EndCard);
                GUI.DrawTexture(new Rect(0, 0, vw, vh), Texture2D.whiteTexture);
                GUI.color = new Color(1, 1, 1, d.EndCard);
                if (Branding.Logo != null) GUI.DrawTexture(new Rect(vw / 2 - 55, vh / 2 - 175, 110, 110), Branding.Logo);
                GUI.Label(new Rect(0, vh / 2 - 50, vw, 30), Branding.Company.ToUpper() + " PRESENTS", new GUIStyle(subtitle) { alignment = TextAnchor.MiddleCenter, fontSize = 13 });
                GUI.Label(new Rect(0, vh / 2 - 20, vw, 50), "The Residence", new GUIStyle(overlay) { alignment = TextAnchor.MiddleCenter });
                GUI.Label(new Rect(0, vh / 2 + 36, vw, 24), "Interactive 3D walkthrough  ·  finishes, furniture and lighting in real time", new GUIStyle(label) { alignment = TextAnchor.MiddleCenter });
                GUI.Label(new Rect(0, vh / 2 + 80, vw, 22), Branding.AuthorName + "  ·  " + Branding.Copyright, new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
                GUI.color = old;
            }
        }

        void BuildCursorTextures()
        {
            const int n = 64;
            cursorTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color[n * n];
            Vector2 A = new Vector2(2, 2), B = new Vector2(2, 50), Cc = new Vector2(36, 36);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = SignedTri(p, A, B, Cc);
                    Color c = new Color(0, 0, 0, 0);
                    if (d < 0f) c = Color.white;
                    else if (d < 3.5f) c = new Color(0.05f, 0.05f, 0.05f, 1f - d / 3.5f * 0.2f);
                    px[(n - 1 - y) * n + x] = c;
                }
            cursorTex.SetPixels(px); cursorTex.Apply();
            ringTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(r - 0.85f) / 0.12f);
                    px[y * n + x] = new Color(Gold.r, Gold.g, Gold.b, a);
                }
            ringTex.SetPixels(px); ringTex.Apply();
        }

        static float SignedTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Edge(p, a, b), d2 = Edge(p, b, c), d3 = Edge(p, c, a);
            return Mathf.Max(d1, Mathf.Max(d2, d3));
        }

        static float Edge(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 e = b - a;
            Vector2 n = new Vector2(-e.y, e.x).normalized;   // outward for this (clockwise) triangle
            return Vector2.Dot(p - a, n);
        }
    }
}
