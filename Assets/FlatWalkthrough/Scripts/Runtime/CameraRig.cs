using UnityEngine;

namespace FlatWalkthrough
{
    /// <summary>
    /// Camera modes:
    ///  Walk      – first-person: WASD / arrows, drag to look (cursor never locked: WebGL friendly).
    ///  Dollhouse – ceiling removed, orbit around the flat: drag to orbit, scroll to zoom, WASD to pan.
    ///  Tour      – cinematic presentation: slow dolly shots through every room with fades.
    /// Also routes clicks to selection and the furniture move mode.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        public enum Mode { Walk, Dollhouse, Tour }

        public Mode mode = Mode.Walk;
        public Camera cam;
        public float walkSpeed = 1.6f, runSpeed = 3.2f, lookSensitivity = 0.18f;
        public const float EyeHeight = 1.55f;

        CharacterController cc;
        Transform head;
        float yaw, pitch, vy, targetYaw, targetPitch;
        Vector3 velocity;

        Vector3 orbitTarget = new Vector3(6f, 0f, 5f);
        float orbitYaw = 200f, orbitPitch = 55f, orbitDist = 16f;

        bool pressing, pressOverUI, dragging;
        int pressButton;
        Vector2 pressPos, lastMouse;

        // tour
        struct Shot { public Vector3 a, b; public float yawA, yawB, pitch; public string title; }
        Shot[] shots;
        int shotIndex;
        float shotTime;
        const float ShotLength = 7f, Fade = 0.8f;
        public float FadeAlpha { get; private set; }
        public string ShotTitle { get; private set; }

        public void Init(Vector3 spawn, float spawnYaw)
        {
            gameObject.layer = 2; // Ignore Raycast
            cc = gameObject.AddComponent<CharacterController>();
            cc.height = 1.7f;
            cc.radius = 0.22f;
            cc.center = new Vector3(0f, 0.85f, 0f);
            cc.stepOffset = 0.2f;

            head = new GameObject("Head").transform;
            head.SetParent(transform, false);
            head.localPosition = new Vector3(0f, EyeHeight, 0f);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 500f;
            cam.fieldOfView = 62f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.transform.SetParent(head, false);

            Teleport(spawn, spawnYaw);
            lastMouse = InputCompat.MousePosition;
            BuildShots();
        }

        void BuildShots()
        {
            shots = new[]
            {
                S(new Vector3(6.4f, 1.5f, 0.75f), new Vector3(5.9f, 1.45f, 1.2f), -58f, -66f, 4f, "Living room"),
                S(new Vector3(4.6f, 1.6f, -1.55f), new Vector3(4.6f, 1.55f, -0.7f), -8f, 4f, 3f, "Balcony view"),
                S(new Vector3(1.0f, 1.5f, 0.9f), new Vector3(1.5f, 1.5f, 1.3f), 52f, 40f, 5f, "Dining & lounge"),
                S(new Vector3(7.5f, 1.55f, 4.8f), new Vector3(7.9f, 1.5f, 4.5f), 118f, 132f, 6f, "Kitchen"),
                S(new Vector3(3.95f, 1.5f, 6.05f), new Vector3(3.5f, 1.45f, 6.5f), -26f, -36f, 6f, "Master bedroom"),
                S(new Vector3(8.2f, 1.5f, 6.0f), new Vector3(8.6f, 1.45f, 6.3f), 48f, 60f, 5f, "Guest bedroom"),
                S(new Vector3(6.0f, 1.55f, 7.3f), new Vector3(6.0f, 1.5f, 7.6f), 18f, 4f, 6f, "Bathroom"),
            };
        }

        static Shot S(Vector3 a, Vector3 b, float ya, float yb, float pitch, string t)
        {
            return new Shot { a = a, b = b, yawA = ya, yawB = yb, pitch = pitch, title = t };
        }

        public void Teleport(Vector3 pos, float yawDeg)
        {
            if (mode != Mode.Walk) SetMode(Mode.Walk);
            cc.enabled = false;
            transform.position = pos;
            cc.enabled = true;
            yaw = targetYaw = yawDeg;
            pitch = targetPitch = 0f;
            vy = 0f;
            velocity = Vector3.zero;
            ApplyWalkRotation();
        }

        public void SetMode(Mode m)
        {
            var app = FlatApp.Instance;
            var prev = mode;
            mode = m;
            if (m == Mode.Dollhouse)
            {
                cam.transform.SetParent(null, true);
                orbitYaw = yaw + 180f;
                orbitTarget = new Vector3(6f, 0f, 5f);
                cam.fieldOfView = 45f;
                if (app != null) app.SetCeilingsVisible(false);
                UpdateOrbitCamera();
            }
            else if (m == Mode.Tour)
            {
                cam.transform.SetParent(null, true);
                cam.fieldOfView = 58f;
                shotIndex = 0;
                shotTime = 0f;
                if (app != null) app.SetCeilingsVisible(true);
            }
            else
            {
                cam.transform.SetParent(head, false);
                cam.transform.localPosition = Vector3.zero;
                cam.transform.localRotation = Quaternion.identity;
                cam.fieldOfView = 62f;
                FadeAlpha = 0f;
                ShotTitle = null;
                if (app != null) app.SetCeilingsVisible(true);
                if (prev == Mode.Tour)
                {
                    // continue walking from where the tour stopped
                    Vector3 p = cam.transform.position;
                    int room = app != null ? app.Layout.RoomAt(p.x, p.z) : 0;
                    if (room >= 0)
                    {
                        cc.enabled = false;
                        transform.position = new Vector3(p.x, 0f, p.z);
                        cc.enabled = true;
                    }
                }
            }
        }

        void ApplyWalkRotation()
        {
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void UpdateOrbitCamera()
        {
            var rot = Quaternion.Euler(orbitPitch, orbitYaw, 0f);
            cam.transform.position = orbitTarget + rot * new Vector3(0f, 0f, -orbitDist);
            cam.transform.rotation = rot;
        }

        /// <summary>Place the walking camera directly (used by the demo).</summary>
        public void SetPose(Vector3 pos, float yawDeg, float pitchDeg)
        {
            cc.enabled = false;
            transform.position = new Vector3(pos.x, 0f, pos.z);
            cc.enabled = true;
            yaw = targetYaw = yawDeg;
            pitch = targetPitch = pitchDeg;
            velocity = Vector3.zero;
            ApplyWalkRotation();
        }

        /// <summary>Set the dollhouse orbit directly (used by the demo).</summary>
        public void SetOrbit(float yawDeg, float pitchDeg, float dist)
        {
            orbitYaw = yawDeg; orbitPitch = pitchDeg; orbitDist = dist;
            orbitTarget = new Vector3(6f, 0f, 5f);
            if (mode == Mode.Dollhouse) UpdateOrbitCamera();
        }

        public Vector3 PlayerPosition { get { return transform.position; } }
        public float Yaw { get { return yaw; } }

        public Vector3 PointInFront()
        {
            if (mode == Mode.Walk)
            {
                Vector3 p = transform.position + transform.forward * 1.8f;
                p.y = 0f;
                return p;
            }
            return new Vector3(orbitTarget.x, 0f, orbitTarget.z);
        }

        void Update()
        {
            var app = FlatApp.Instance;
            if (app == null || cam == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            Vector2 mp = InputCompat.MousePosition;
            Vector2 delta = mp - lastMouse;
            lastMouse = mp;
            if (app.DemoActive) { pressing = false; return; }   // the demo drives the camera
            bool overUI = FlatUI.IsPointerOverUI(mp);

            if (mode == Mode.Tour)
            {
                UpdateTour(dt);
                bool anyKey = InputCompat.Held(K.W) || InputCompat.Held(K.A) || InputCompat.Held(K.S) || InputCompat.Held(K.D) || InputCompat.Down(K.Escape);
                if (anyKey || ((InputCompat.MouseDown(0) || InputCompat.MouseDown(1)) && !overUI)) SetMode(Mode.Walk);
                return;
            }

            // ---- pointer ----
            for (int b = 0; b < 2; b++)
                if (InputCompat.MouseDown(b) && !pressing)
                {
                    pressing = true; pressButton = b; pressOverUI = overUI; pressPos = mp; dragging = false;
                }

            bool looking = false;
            if (pressing)
            {
                if (!pressOverUI && (mp - pressPos).magnitude > 6f) dragging = true;
                if (!pressOverUI && (dragging || pressButton == 1)) looking = true;
                if (InputCompat.MouseUp(pressButton) || !InputCompat.MouseHeld(pressButton))
                {
                    if (!pressOverUI && !dragging)
                    {
                        if (pressButton == 0) app.OnWorldClick(cam.ScreenPointToRay(mp));
                        else app.OnWorldRightClick();
                    }
                    pressing = false;
                    looking = false;
                }
            }

            if (looking && delta.sqrMagnitude > 0f)
            {
                if (mode == Mode.Walk)
                {
                    targetYaw += delta.x * lookSensitivity;
                    targetPitch = Mathf.Clamp(targetPitch - delta.y * lookSensitivity, -75f, 75f);
                }
                else
                {
                    orbitYaw += delta.x * lookSensitivity * 1.3f;
                    orbitPitch = Mathf.Clamp(orbitPitch - delta.y * lookSensitivity, 12f, 89f);
                }
            }

            if (app.Moving != null) app.UpdateMove(cam.ScreenPointToRay(mp), overUI);

            // ---- keyboard ----
            float fwd = 0f, side = 0f, turn = 0f;
            if (InputCompat.Held(K.W) || InputCompat.Held(K.Up)) fwd += 1f;
            if (InputCompat.Held(K.S) || InputCompat.Held(K.Down)) fwd -= 1f;
            if (InputCompat.Held(K.D)) side += 1f;
            if (InputCompat.Held(K.A)) side -= 1f;
            if (InputCompat.Held(K.Right)) turn += 1f;
            if (InputCompat.Held(K.Left)) turn -= 1f;
            bool run = InputCompat.Held(K.Shift);

            if (mode == Mode.Walk)
            {
                targetYaw += turn * 80f * dt;
                float k = 1f - Mathf.Exp(-dt * 14f);
                yaw = Mathf.LerpAngle(yaw, targetYaw, k);
                pitch = Mathf.Lerp(pitch, targetPitch, k);
                ApplyWalkRotation();
                Vector3 want = transform.forward * fwd + transform.right * side;
                if (want.sqrMagnitude > 1f) want.Normalize();
                want *= run ? runSpeed : walkSpeed;
                velocity = Vector3.Lerp(velocity, want, 1f - Mathf.Exp(-dt * 8f));
                if (cc.isGrounded && vy < 0f) vy = -1f;
                vy += Physics.gravity.y * dt;
                cc.Move(new Vector3(velocity.x, vy, velocity.z) * dt);
            }
            else
            {
                orbitYaw += turn * 60f * dt;
                Vector3 pan = Quaternion.Euler(0f, orbitYaw, 0f) * new Vector3(side, 0f, fwd);
                orbitTarget += pan * (run ? 10f : 5f) * dt;
                orbitTarget.x = Mathf.Clamp(orbitTarget.x, -3f, 15f);
                orbitTarget.z = Mathf.Clamp(orbitTarget.z, -4f, 13f);
                if (!overUI && app.Moving == null)
                {
                    float s = InputCompat.Scroll;
                    if (s != 0f) orbitDist = Mathf.Clamp(orbitDist - s * 1.2f, 4f, 30f);
                }
                UpdateOrbitCamera();
            }
        }

        void UpdateTour(float dt)
        {
            shotTime += dt;
            if (shotTime > ShotLength)
            {
                shotTime = 0f;
                shotIndex = (shotIndex + 1) % shots.Length;
            }
            var s = shots[shotIndex];
            float t = shotTime / ShotLength;
            float e = t * t * (3f - 2f * t);
            cam.transform.position = Vector3.Lerp(s.a, s.b, e);
            cam.transform.rotation = Quaternion.Euler(s.pitch, Mathf.LerpAngle(s.yawA, s.yawB, e), 0f);
            FadeAlpha = Mathf.Max(1f - shotTime / Fade, (shotTime - (ShotLength - Fade)) / Fade, 0f);
            FadeAlpha = Mathf.Clamp01(FadeAlpha);
            ShotTitle = s.title;
        }
    }
}
