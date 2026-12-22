using UnityEngine;

namespace ShaderStudy
{
    /// <summary> Tells the shaders where the buildings and the lamps are, what time it is and what is shown </summary>
    [ExecuteAlways]
    public class InteriorStreet : MonoBehaviour
    {
        public enum View { Full = 0, Flat = 3, Empty = 4, Landing = 5, Distance = 6 }

        const int Buildings = 7, Lamps = 8;

        public View view = View.Full;
        [Range(0, 24)] public float hour = 21.5f;
        public Transform buildings, lamps;
        public Color[] walls = new Color[0];
        [Tooltip("0 bricks, 1 offices, 2 slabs.")] public int[] styles = new int[0];

        readonly Vector4[] place = new Vector4[Buildings], look = new Vector4[Buildings], wall = new Vector4[Buildings], lamp = new Vector4[Lamps];

        private void LateUpdate()
        {
            if (buildings == null || lamps == null) return;
            for (int i = 0; i < Buildings; i++)
            {
                if (i >= buildings.childCount) { place[i] = new Vector4(0, -5000, 1, 1); look[i] = Vector4.one; continue; }
                Transform b = buildings.GetChild(i); Vector3 p = b.position, s = b.lossyScale;
                place[i] = new Vector4(p.x, p.z, s.x / 2, s.z / 2); look[i] = new Vector4(s.y, styles[i], i + 1, 0); wall[i] = walls[i];
            }
            for (int i = 0; i < Lamps; i++) lamp[i] = i < lamps.childCount ? (Vector4)lamps.GetChild(i).position + new Vector4(0, 0, 0, 1) : Vector4.zero;

            float day = (hour - 6) / 14 * Mathf.PI, height = Mathf.Sin(day); bool up = hour > 6 && hour < 20;
            float light = up ? Mathf.Clamp01(height * 4) : 0, low = up ? 1 - Mathf.Clamp01(height * 1.7f) : 0, night = 1 - Mathf.SmoothStep(0, 1, up ? Mathf.Clamp01(height * 2.2f) : 0);
            Vector3 sun = new Vector3(-Mathf.Cos(day) * 0.9f, Mathf.Max(0.05f, height * 0.7f), -0.6f).normalized;
            Vector4 sunColor = Vector4.Lerp(new Vector4(2.6f, 2.35f, 2f), new Vector4(2.6f, 1.15f, 0.42f), low) * light;
            Vector4 top = Vector4.Lerp(Vector4.Lerp(new Vector4(0.2f, 0.42f, 0.85f), new Vector4(0.17f, 0.2f, 0.42f), low), new Vector4(0.008f, 0.013f, 0.035f), up ? night * 0.7f : 1);
            Vector4 bottom = Vector4.Lerp(Vector4.Lerp(new Vector4(0.62f, 0.76f, 0.92f), new Vector4(0.95f, 0.5f, 0.3f), low), new Vector4(0.035f, 0.036f, 0.06f), up ? night * 0.5f : 1);
            Shader.SetGlobalVectorArray("_InPlace", place); Shader.SetGlobalVectorArray("_InLook", look); Shader.SetGlobalVectorArray("_InWall", wall); Shader.SetGlobalVectorArray("_InLamp", lamp);
            Shader.SetGlobalVector("_InSun", sun); Shader.SetGlobalVector("_InSunColor", sunColor); Shader.SetGlobalVector("_InSkyTop", top); Shader.SetGlobalVector("_InSkyLow", bottom);
            Shader.SetGlobalFloat("_InNight", night); Shader.SetGlobalFloat("_InView", (float)view);
            var c = GetComponent<Camera>(); if (c != null) Shader.SetGlobalFloat("_InPixel", 2 * Mathf.Tan(c.fieldOfView * Mathf.Deg2Rad / 2) / Mathf.Max(1, c.pixelHeight));
        }
    }
}
