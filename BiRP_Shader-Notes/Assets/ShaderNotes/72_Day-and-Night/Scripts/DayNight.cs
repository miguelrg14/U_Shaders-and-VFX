using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderStudy
{
    /// <summary>
    /// Runs the clock, asks the almanac where everything is, renders the tables of the sky, the shadow of the sun or of
    /// the moon and the mirror of the sea, and develops the picture with an exposure that adapts like an eye
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public class DayNight : MonoBehaviour
    {
        [Range(0, 24)] public float hour = 17.5f;
        [Range(1, 365)] public int day = 120;
        [Range(-70, 70)] public float latitude = 43;
        public bool running = true;
        [Tooltip("Seconds that a whole day takes")] public float daySeconds = 90;
        public bool manyBounces = true, gradients;
        [Range(0, 360)] public float yaw = 295;
        public float pitch = 9, zoom = 58;
        public DayPlace place;
        public Shader tables, sky, sea, post;

        public const float Sun = 10, Moon = 0.05f;
        static readonly Vector3 ShadowMiddle = new Vector3(-55, 10, 60);
        const float ShadowRadius = 150;
        const int WaterLayer = 4, ShadowSize = 2048;

        Camera cam, mirror;
        Material tableMat, skyMat, seaMat, postMat;
        RenderTexture through, bounces, skySun, skyMoon, around, shadow, mirrored, eyeA, eyeB;
        CommandBuffer shadowPass;
        Almanac.Heavens heavens;
        Vector3 doneSun, doneMoon; bool doneMany, doneGradients, fresh = true;
        float elapsed, beat;
        GameObject water;
        int smoothBefore;

        public Almanac.Heavens Heavens => heavens;
        public RenderTexture Through => through;
        public RenderTexture SkySun => skySun;

        void OnEnable()
        {
            cam = GetComponent<Camera>();
            tableMat = new Material(tables) { hideFlags = HideFlags.HideAndDontSave };
            skyMat = new Material(sky) { hideFlags = HideFlags.HideAndDontSave };
            seaMat = new Material(sea) { hideFlags = HideFlags.HideAndDontSave };
            postMat = new Material(post) { hideFlags = HideFlags.HideAndDontSave };
            through = Table(256, 64); bounces = Table(32, 32); skySun = Table(192, 108); skyMoon = Table(96, 54); around = Table(6, 1);
            around.filterMode = FilterMode.Point;
            eyeA = Table(1, 1); eyeB = Table(1, 1);
            shadow = new RenderTexture(ShadowSize, ShadowSize, 24, SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RFloat) ? RenderTextureFormat.RFloat : RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            shadowPass = new CommandBuffer { name = "Day shadow" };
            var m = new GameObject("Mirror") { hideFlags = HideFlags.HideAndDontSave };
            mirror = m.AddComponent<Camera>(); mirror.enabled = false;
            water = new GameObject("Sea", typeof(MeshFilter), typeof(MeshRenderer)) { hideFlags = HideFlags.HideAndDontSave, layer = WaterLayer };
            water.GetComponent<MeshFilter>().sharedMesh = DayPlace.SeaMesh(); water.GetComponent<Renderer>().sharedMaterial = seaMat;
            RenderSettings.skybox = skyMat;
            cam.clearFlags = CameraClearFlags.Skybox; cam.allowHDR = true; cam.allowMSAA = true;
            smoothBefore = QualitySettings.antiAliasing;
            if (Application.isPlaying) QualitySettings.antiAliasing = 4;
            Once();
            fresh = true;
        }

        void OnDisable()
        {
            foreach (var t in new[] { through, bounces, skySun, skyMoon, around, shadow, mirrored, eyeA, eyeB }) if (t != null) { t.Release(); DestroyImmediate(t); }
            mirrored = null;
            foreach (var m in new[] { tableMat, skyMat, seaMat, postMat }) DestroyImmediate(m);
            if (mirror != null) DestroyImmediate(mirror.gameObject);
            if (water != null) { DestroyImmediate(water.GetComponent<MeshFilter>().sharedMesh); DestroyImmediate(water); }
            shadowPass?.Release();
            if (Application.isPlaying) QualitySettings.antiAliasing = smoothBefore;
        }

        static RenderTexture Table(int w, int h) => new RenderTexture(w, h, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };

        // The two tables that do not depend on the time
        void Once()
        {
            Graphics.Blit(null, through, tableMat, 0);
            Shader.SetGlobalTexture("_DayThrough", through);
            Graphics.Blit(null, bounces, tableMat, 1);
            Shader.SetGlobalTexture("_DayBounces", bounces);
        }

        /// <summary> Everything but the drawing. Public so that pictures can be taken without playing </summary>
        public void Tick(float dt)
        {
            elapsed = dt; beat += Mathf.Min(dt, 0.1f);
            if (running && dt < 1)
            {
                hour += dt * 24 / daySeconds;
                if (hour >= 24) { hour -= 24; day = day % 365 + 1; }
            }
            if (!through.IsCreated() || !bounces.IsCreated()) { through.Create(); bounces.Create(); Once(); fresh = true; }
            heavens = Almanac.At(day, hour, latitude);
            float phase = (float)(heavens.moonAge / Almanac.Month), lit = 0.5f - 0.5f * Mathf.Cos(phase * 2 * Mathf.PI);
            // Its light is made far stronger than it is so that a night can be seen, but not while there is day to compare it with
            float night = Mathf.InverseLerp(0.04f, -0.14f, heavens.sun.y);
            float moon = Moon * Mathf.Pow(lit, 1.6f) * Mathf.Lerp(0.08f, 1, night);
            Shader.SetGlobalVector("_DaySunDir", heavens.sun);
            Shader.SetGlobalVector("_DayMoonDir", heavens.moon);
            Shader.SetGlobalVector("_DayLights", new Vector4(Sun, moon, manyBounces ? 1 : 0, gradients ? 1 : 0));
            Shader.SetGlobalVector("_DayClock", new Vector4(hour, Mathf.Asin(heavens.sun.y) * Mathf.Rad2Deg, beat, lit));
            Shader.SetGlobalMatrix("_DayStarTurn", heavens.stars);
            Shader.SetGlobalVector("_DayWind", new Vector4(day * 3.1f + hour * 0.9f, day * 1.7f + hour * 0.25f, 0, 0));
            if (fresh || manyBounces != doneMany || gradients != doneGradients || Vector3.Angle(heavens.sun, doneSun) > 0.03f || Vector3.Angle(heavens.moon, doneMoon) > 0.1f)
            {
                fresh = false; doneSun = heavens.sun; doneMoon = heavens.moon; doneMany = manyBounces; doneGradients = gradients;
                tableMat.SetVector("_Light", heavens.sun); tableMat.SetVector("_Size", new Vector4(192, 108)); Graphics.Blit(null, skySun, tableMat, 2);
                tableMat.SetVector("_Light", heavens.moon); tableMat.SetVector("_Size", new Vector4(96, 54)); Graphics.Blit(null, skyMoon, tableMat, 2);
                Shader.SetGlobalTexture("_DaySkySun", skySun); Shader.SetGlobalTexture("_DaySkyMoon", skyMoon);
                Graphics.Blit(null, around, tableMat, 3);
                Shader.SetGlobalTexture("_DayAround", around);
            }
            else { Shader.SetGlobalTexture("_DaySkySun", skySun); Shader.SetGlobalTexture("_DaySkyMoon", skyMoon); Shader.SetGlobalTexture("_DayAround", around); }
            if (place != null) place.Tick(hour, Mathf.Asin(heavens.sun.y) * Mathf.Rad2Deg, beat);
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            if (Input.GetKeyDown(KeyCode.Space)) running = !running;
            float drag = (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
            if (drag != 0) hour = (hour + drag * Time.deltaTime * (Input.GetKey(KeyCode.LeftShift) ? 0.3f : 2) + 24) % 24;
            if (Input.GetMouseButton(1))
            {
                yaw = (yaw + Input.GetAxis("Mouse X") * 3 + 360) % 360;
                pitch = Mathf.Clamp(pitch + Input.GetAxis("Mouse Y") * 2, -20, 80);
            }
            zoom = Mathf.Clamp(zoom * Mathf.Pow(0.92f, Input.mouseScrollDelta.y), 12, 75);
        }

        void LateUpdate()
        {
            Look();
            Tick(Application.isPlaying ? Time.deltaTime : 1000);
        }

        public void Look()
        {
            cam.transform.rotation = Quaternion.Euler(-pitch, yaw, 0);
            cam.fieldOfView = zoom;
        }

        void OnPreRender()
        {
            if (through == null) return;
            DrawShadow();
            DrawMirror();
        }

        // One map for whichever of the two lights counts: by the time it changes hands, the sun gives nothing
        void DrawShadow()
        {
            bool bySun = heavens.sun.y > -0.03f;
            Vector3 to = bySun ? heavens.sun : heavens.moon;
            to.y = Mathf.Max(to.y, 0.035f); to.Normalize();
            var turn = Quaternion.LookRotation(-to, Mathf.Abs(to.y) > 0.99f ? Vector3.forward : Vector3.up);
            var view = Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.TRS(ShadowMiddle + to * 300, turn, Vector3.one).inverse;
            var lens = Matrix4x4.Ortho(-ShadowRadius, ShadowRadius, -ShadowRadius, ShadowRadius, 1, 600);
            shadowPass.Clear();
            shadowPass.SetRenderTarget(shadow);
            shadowPass.ClearRenderTarget(true, true, new Color(1000, 0, 0, 0));
            shadowPass.SetViewProjectionMatrices(view, lens);
            shadowPass.SetGlobalVector("_DayShadowDir", to);
            if (place != null) foreach (var r in place.Solid) shadowPass.DrawRenderer(r, place.Material, 0, 1);
            Graphics.ExecuteCommandBuffer(shadowPass);
            Shader.SetGlobalTexture("_DayShadow", shadow);
            Shader.SetGlobalMatrix("_DayShadowAt", lens * view);
            Shader.SetGlobalVector("_DayShadowDir", to);
            Shader.SetGlobalVector("_DayShadowOwner", new Vector4(bySun ? 1 : 0, bySun ? 0 : 1, ShadowSize, 0));
        }

        void DrawMirror()
        {
            int w = Mathf.Max(64, cam.pixelWidth / 2), h = Mathf.Max(64, cam.pixelHeight / 2);
            if (mirrored == null || mirrored.width != w || mirrored.height != h)
            {
                if (mirrored != null) { mirrored.Release(); DestroyImmediate(mirrored); }
                mirrored = new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            }
            mirror.CopyFrom(cam);
            mirror.enabled = false;
            mirror.cullingMask = cam.cullingMask & ~(1 << WaterLayer);
            mirror.clearFlags = CameraClearFlags.SolidColor; mirror.backgroundColor = Color.clear;
            mirror.targetTexture = mirrored; mirror.allowMSAA = false;
            var flip = Matrix4x4.Scale(new Vector3(1, -1, 1));
            mirror.worldToCameraMatrix = cam.worldToCameraMatrix * flip;
            mirror.projectionMatrix = cam.projectionMatrix;
            mirror.transform.position = flip.MultiplyPoint(cam.transform.position);
            Shader.SetGlobalTexture("_DayMirrored", Texture2D.blackTexture);
            Shader.SetGlobalFloat("_DayClip", 1);
            GL.invertCulling = true;
            mirror.Render();
            GL.invertCulling = false;
            Shader.SetGlobalFloat("_DayClip", 0);
            Shader.SetGlobalTexture("_DayMirrored", mirrored);
        }

        // Log of the mean brightness, a slow eye, a soft glow round what is bright and the curve of the film

        void OnRenderImage(RenderTexture from, RenderTexture to)
        {
            var small = RenderTexture.GetTemporary(64, 36, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            Graphics.Blit(from, small, postMat, 0);
            for (int w = 16; w >= 1; w /= 4)
            {
                var next = RenderTexture.GetTemporary(w, w == 16 ? 9 : w == 4 ? 3 : 1, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
                Graphics.Blit(small, next, postMat, 1);
                RenderTexture.ReleaseTemporary(small); small = next;
            }
            postMat.SetTexture("_Before", eyeA);
            postMat.SetFloat("_Rate", elapsed >= 1 || !Application.isPlaying ? 1 : 1 - Mathf.Exp(-elapsed * 2.5f));
            Graphics.Blit(small, eyeB, postMat, 2);
            RenderTexture.ReleaseTemporary(small);
            (eyeA, eyeB) = (eyeB, eyeA);
            Shader.SetGlobalTexture("_DayEye", eyeA); // for the lamps of the next picture

            var chain = new List<RenderTexture>();
            var last = from;
            for (int i = 0; i < 5; i++)
            {
                var next = RenderTexture.GetTemporary(Mathf.Max(1, from.width >> (i + 1)), Mathf.Max(1, from.height >> (i + 1)), 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
                Graphics.Blit(last, next, postMat, 3);
                chain.Add(next); last = next;
            }
            for (int i = chain.Count - 1; i > 0; i--) Graphics.Blit(chain[i], chain[i - 1], postMat, 4);
            postMat.SetTexture("_Glow", chain[0]);
            postMat.SetTexture("_Eye", eyeA);
            Graphics.Blit(from, to, postMat, 5);
            foreach (var t in chain) RenderTexture.ReleaseTemporary(t);
        }

        static readonly string[] Months = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };

        public static string Date(int day)
        {
            var d = new System.DateTime(2026, 1, 1).AddDays(day - 1);
            return d.Day + " " + Months[d.Month - 1];
        }

        string PhaseName()
        {
            string[] names = { "new", "young crescent", "first quarter", "waxing gibbous", "full", "waning gibbous", "last quarter", "old crescent" };
            return names[(int)(heavens.moonAge / Almanac.Month * 8 + 0.5) % 8];
        }

        void OnGUI()
        {
            if (!Application.isPlaying) return;
            Vector2 screen = DemoUI.BeginScaled();
            const float width = 320;
            GUILayout.BeginArea(new Rect(screen.x - width - 14, 14, width, 236), DemoUI.PanelStyle);
            int minutes = Mathf.FloorToInt(hour * 60) % 1440;
            GUILayout.Label($"{minutes / 60:00}:{minutes % 60:00}   {Date(day)}", DemoUI.H2);
            float height = Mathf.Asin(heavens.sun.y) * Mathf.Rad2Deg, bearing = (Mathf.Atan2(heavens.sun.x, heavens.sun.z) * Mathf.Rad2Deg + 360) % 360;
            GUILayout.Label(System.FormattableString.Invariant($"Sun {height:0.0}° high, bearing {bearing:0}°\nMoon {heavens.moonAge:0.0} days old, {PhaseName()}"), DemoUI.Body);
            GUILayout.Space(8);
            hour = Slider("Hour", hour, 0, 23.999f, hour.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            day = Mathf.RoundToInt(Slider("Day", day, 1, 365, day.ToString()));
            latitude = Mathf.Round(Slider("Latitude", latitude, -70, 70, Mathf.Abs(latitude).ToString("0") + (latitude < 0 ? "° S" : "° N")));
            GUILayout.Space(6);
            if (GUILayout.Button((running ? "Stop the clock" : "Run the clock") + "  <color=" + DemoUI.MutedHex + ">Space</color>", DemoUI.ButtonStyle, GUILayout.Height(28))) running = !running;
            GUILayout.EndArea();
        }

        static float Slider(string name, float value, float min, float max, string shown)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(24));
            GUILayout.Label(name, DemoUI.Small, GUILayout.Width(62));
            var r = GUILayoutUtility.GetRect(160, 20, GUILayout.ExpandWidth(true));
            r.y += 3;
            value = GUI.HorizontalSlider(r, value, min, max);
            GUILayout.Label(shown, DemoUI.Small, GUILayout.Width(44));
            GUILayout.EndHorizontal();
            return value;
        }
    }
}
