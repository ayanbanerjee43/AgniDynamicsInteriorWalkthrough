using System.Collections;
using UnityEngine;

namespace FlatWalkthrough
{
    /// <summary>
    /// Scripted "gameplay" demo: walks through the living room and uses the real UI with an on-screen
    /// cursor to change the feature wall, floor, walls and furniture, adds and deletes a piece, switches
    /// the lighting and shows the dollhouse view. Start it with the "Play demo" button or the P key, and
    /// record it with Unity Recorder / OBS / Xbox Game Bar. Nothing is saved; your design is restored afterwards.
    /// </summary>
    public class DemoDirector : MonoBehaviour
    {
        public static DemoDirector Instance { get; private set; }

        public bool Running { get; private set; }
        public Vector2 Cursor { get; private set; }     // screen pixels, y up
        public bool CursorVisible { get; private set; }
        public float ClickAge { get; private set; } = 99f;
        public string Caption { get; private set; }
        public float CaptionAge { get; private set; }
        public float EndCard { get; private set; }      // 0..1 fade of the closing card

        FlatApp app;

        void Awake() { Instance = this; }

        void Update()
        {
            ClickAge += Time.unscaledDeltaTime;
            CaptionAge += Time.unscaledDeltaTime;
        }

        public void Play()
        {
            if (Running) return;
            app = FlatApp.Instance;
            if (app == null) return;
            StartCoroutine(Run());
        }

        // ------------------------------------------------------------ helpers

        void Say(string text) { Caption = text; CaptionAge = 0f; }

        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        IEnumerator Wait(float s) { float t = 0f; while (t < s) { t += Time.unscaledDeltaTime; yield return null; } }

        IEnumerator MoveCursor(Vector2 target, float dur = 0.8f)
        {
            CursorVisible = true;
            Vector2 a = Cursor;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float e = Ease(t / dur);
                // gentle arc so it feels hand-moved
                Vector2 p = Vector2.Lerp(a, target, e);
                p.y += Mathf.Sin(e * Mathf.PI) * Mathf.Min(60f, (target - a).magnitude * 0.12f);
                Cursor = p;
                yield return null;
            }
            Cursor = target;
        }

        Vector2 World(Vector3 p)
        {
            var s = app.Rig.cam.WorldToScreenPoint(p);
            return new Vector2(s.x, s.y);
        }

        IEnumerator ClickWorld(Vector3 p, float move = 0.9f)
        {
            yield return MoveCursor(World(p), move);
            ClickAge = 0f;
            app.OnWorldClick(app.Rig.cam.ScreenPointToRay(Cursor));
            yield return Wait(0.6f);
        }

        /// <summary>Move to a UI control (optionally a cell of a grid) and run the action as a click.</summary>
        IEnumerator ClickUI(string id, System.Action action, int cell = -1, int count = 1, int cols = 1, float move = 0.8f)
        {
            yield return null; yield return null;   // let the UI lay out once
            Vector2 target;
            if (FlatUI.TryControl(id, cell, count, cols, out target))
                yield return MoveCursor(target, move);
            ClickAge = 0f;
            if (action != null) action();
            yield return Wait(0.7f);
        }

        IEnumerator WalkTo(Vector3 a, float yawA, Vector3 b, float yawB, float dur)
        {
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float e = Ease(t / dur);
                app.Rig.SetPose(Vector3.Lerp(a, b, e), Mathf.LerpAngle(yawA, yawB, e), 3f);
                yield return null;
            }
        }

        static int IndexOf(SurfacePreset[] p, string n) { for (int i = 0; i < p.Length; i++) if (p[i].name == n) return i; return 0; }
        static Color ColorOf(NamedColor[] p, string n) { foreach (var c in p) if (c.name == n) return c.color; return Color.white; }

        // ------------------------------------------------------------ script

        IEnumerator Run()
        {
            Running = true;
            app.DemoActive = true;
            var ui = app.UI;
            ui.hidden = false;
            ui.ForceExpanded();
            app.Select(null);
            if (app.Moving != null) app.CancelMove();
            app.Rig.SetMode(CameraRig.Mode.Walk);
            app.SetScenario(0);
            ui.tab = 0;
            Cursor = new Vector2(Screen.width * 0.5f, Screen.height * 0.45f);
            CursorVisible = false;

            const int living = 0;
            Vector3 view = new Vector3(5.2f, 0f, 0.55f);
            const float viewYaw = -64f;

            // 1. walk in
            Say("Walk freely through every room");
            yield return WalkTo(new Vector3(6.3f, 0f, 0.5f), -5f, view, viewYaw, 4f);
            yield return WalkTo(view, viewYaw, view, viewYaw + 14f, 1.4f);
            yield return WalkTo(view, viewYaw + 14f, view, viewYaw, 1.4f);

            // 2. feature wall
            Say("Click any surface to customise it");
            yield return Wait(0.6f);
            yield return ClickWorld(new Vector3(0.125f, 1.9f, 1.3f));
            app.SelectRoom(living, SurfaceKind.Feature);
            Say("Swap the feature wall finish");
            int fluted = IndexOf(Palettes.Walls, "Fluted Panels");
            yield return ClickUI("grid.feature", () => app.SetFeature(living, fluted, app.Layout.rooms[living].featureTint), fluted, Palettes.Walls.Length, 2);
            var ivory = ColorOf(Palettes.WallColors, "Ivory");
            yield return ClickUI("featc:Ivory", () => app.SetFeature(living, fluted, ivory));
            yield return Wait(1.0f);

            // 3. floor
            Say("Change the flooring");
            yield return ClickWorld(new Vector3(2.2f, 0f, 1.25f));
            app.SelectRoom(living, SurfaceKind.Floor);
            int marble = IndexOf(Palettes.Floors, "Calacatta Marble");
            yield return ClickUI("grid.floor", () => app.SetFloor(living, marble, Palettes.Floors[marble].tint), marble, Palettes.Floors.Length, 2);
            yield return Wait(1.0f);

            // 4. walls
            Say("Repaint the walls");
            yield return WalkTo(view, viewYaw, view, -50f, 1.0f);
            yield return ClickWorld(new Vector3(1.0f, 1.4f, 5.375f));
            app.SelectRoom(living, SurfaceKind.Wall);
            var sage = ColorOf(Palettes.WallColors, "Sage");
            yield return ClickUI("wallc:Sage", () => app.SetWall(living, app.Layout.rooms[living].wallPreset, sage));
            yield return Wait(1.0f);

            // 5. furniture style + colour
            Say("Restyle any piece of furniture");
            yield return ClickWorld(new Vector3(3.35f, 0.55f, 2.9f));
            var sofa = app.Selected;
            if (sofa != null)
            {
                yield return ClickUI("btn.variant.next", () => app.ChangeVariant(sofa, sofa.variant + 1));
                yield return Wait(0.6f);
                var cognac = ColorOf(Palettes.Fabrics, "Cognac");
                yield return ClickUI("fabric:Cognac", () => { sofa.ApplyColor(cognac); });
                yield return Wait(0.8f);
                yield return ClickUI("btn.done", () => app.Select(null));
            }

            // 6. add furniture
            yield return WalkTo(view, -50f, view, viewYaw, 1.0f);
            Say("Add new pieces from the catalogue");
            ui.tab = 1;
            var defs = FurnitureCatalog.All.FindAll(d => d.room == "Living");
            int ai = defs.FindIndex(d => d.id == "armchair");
            yield return ClickUI("grid.add.Living", () => app.AddFurniture("armchair"), ai, defs.Count, 2);
            Say("Move it into place and click to drop it");
            var item = app.Moving;
            if (item != null)
            {
                Vector3 from = item.transform.position, to = new Vector3(1.25f, 0f, 1.45f);
                Vector2 c0 = World(from), c1 = World(to);
                yield return MoveCursor(c0, 0.5f);
                float t = 0f;
                while (t < 2.2f)
                {
                    t += Time.unscaledDeltaTime;
                    Cursor = Vector2.Lerp(c0, c1, Ease(t / 2.2f));
                    app.UpdateMove(app.Rig.cam.ScreenPointToRay(Cursor), false);
                    yield return null;
                }
                app.RotateSelected(-60f);
                yield return Wait(0.4f);
                ClickAge = 0f;
                app.ConfirmMove();
                yield return Wait(0.8f);
                yield return ClickUI("btn.done", () => app.Select(null));
            }

            // 7. delete
            Say("Remove what you don't need");
            yield return WalkTo(view, viewYaw, view, -42f, 1.0f);
            yield return ClickWorld(new Vector3(3.4f, 0.95f, 4.35f));
            if (app.Selected != null && app.Selected.defId == "sidetable")
                yield return ClickUI("btn.delete", app.DeleteSelected);
            yield return Wait(0.8f);

            // 8. lighting moods
            Say("Switch the mood - Day, Evening, Night");
            yield return ClickUI("grid.light", () => app.SetScenario(1), 1, 3, 3);
            yield return Wait(1.6f);
            yield return ClickUI("grid.light", () => app.SetScenario(2), 2, 3, 3);
            yield return Wait(1.6f);
            yield return ClickUI("grid.light", () => app.SetScenario(1), 1, 3, 3);
            yield return Wait(0.8f);

            // 9. dollhouse
            Say("See the whole apartment in dollhouse view");
            yield return ClickUI("grid.mode", () => { app.Rig.SetMode(CameraRig.Mode.Dollhouse); app.Rig.SetOrbit(200f, 52f, 17f); }, 1, 2, 2);
            CursorVisible = false;
            float o = 0f;
            while (o < 6f)
            {
                o += Time.unscaledDeltaTime;
                app.Rig.SetOrbit(200f + 70f * Ease(o / 6f), 52f + 6f * Ease(o / 6f), 17f - 2f * Ease(o / 6f));
                yield return null;
            }

            // 10. closing card
            Say(null);
            float k = 0f;
            while (k < 4.5f) { k += Time.unscaledDeltaTime; EndCard = Mathf.Clamp01(k / 0.8f); yield return null; }

            // restore the visitor's own design (nothing from the demo was saved)
            Running = false;
            app.DemoActive = false;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
    }
}
